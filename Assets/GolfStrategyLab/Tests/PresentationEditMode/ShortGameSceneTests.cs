using System;
using System.Collections;
using System.IO;
using System.Linq;
using GolfStrategyLab.Presentation;
using GolfStrategyLab.Simulation.Core.Terrain;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GolfStrategyLab.Presentation.Tests
{
    public class ShortGameSceneTests
    {
        private const string ScenePath = "Assets/GolfStrategyLab/Scenes/ShortGameTest.unity";
        private Scene scene;
        private Scene previousScene;
        private Camera camera;

        [SetUp]
        public void OpenScene()
        {
            previousScene = SceneManager.GetActiveScene();
            var existing = SceneManager.GetSceneByPath(ScenePath);
            if (existing.IsValid() && existing.isLoaded)
                scene = EditorSceneManager.OpenPreviewScene(ScenePath);
            else
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
            }
            camera = Components<Camera>().Single();
            camera.scene = scene;
        }

        [TearDown]
        public void CloseScene()
        {
            if (!scene.IsValid())
                return;
            if (EditorSceneManager.IsPreviewScene(scene))
                EditorSceneManager.ClosePreviewScene(scene);
            else
            {
                if (previousScene.isLoaded)
                    SceneManager.SetActiveScene(previousScene);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private T[] Components<T>() where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>()).ToArray();

        [Test]
        public void SceneConnectsTerrainToThreeUrpMaterialsAndADirectionalLight()
        {
            var view = Components<TerrainMeshView>().Single();
            Assert.That(view.GetComponent<MeshFilter>().sharedMesh, Is.Not.Null);
            var materials = view.GetComponent<MeshRenderer>().sharedMaterials;
            Assert.That(materials.Distinct().Count(), Is.EqualTo(3));
            Assert.That(materials.Length, Is.EqualTo(3));
            foreach (TerrainSurface surface in Enum.GetValues(typeof(TerrainSurface)))
            {
                var material = materials[(int)surface];
                Assert.That(material.name, Is.EqualTo(surface.ToString()));
                Assert.That(material.GetTag("RenderPipeline", false), Is.EqualTo("UniversalPipeline"));
            }
            Assert.That(Components<Light>().Single().type, Is.EqualTo(LightType.Directional));
        }

        [TestCase(720, 1560)]
        [TestCase(1280, 720)]
        public void OverviewKeepsEveryCornerInsideTheViewport(int width, int height)
        {
            var target = new RenderTexture(width, height, 24);
            try
            {
                camera.targetTexture = target;
                camera.GetComponent<TerrainOverviewCamera>().Fit();
                var terrain = new FlatTestTerrain();
                var b = terrain.Bounds;
                foreach (double x in new[] { b.MinX, b.MaxX })
                foreach (double z in new[] { b.MinZ, b.MaxZ })
                {
                    Vector3 point = camera.WorldToViewportPoint(new Vector3((float)x, (float)terrain.GroundHeight, (float)z));
                    Assert.That(point.x, Is.InRange(0.001f, 0.999f));
                    Assert.That(point.y, Is.InRange(0.001f, 0.999f));
                    Assert.That(point.z, Is.InRange(camera.nearClipPlane, camera.farClipPlane));
                }
            }
            finally
            {
                camera.targetTexture = null;
                Object.DestroyImmediate(target);
            }
        }

        [UnityTest]
        public IEnumerator PortraitRenderShowsThreeSurfacesAgainstTheBackground()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("The render check needs a graphics device.");

            var terrain = new FlatTestTerrain();
            var target = RenderTexture.GetTemporary(720, 1280, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            bool allowAsyncCompilation = ShaderUtil.allowAsyncCompilation;
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.GetComponent<TerrainOverviewCamera>().Fit();
                var b = terrain.Bounds;
                var green = PixelAt(terrain.Hole.X, terrain.Hole.Z);
                var fairway = PixelAt(terrain.Start.X, terrain.Start.Z);
                var rough = PixelAt(b.MinX + TerrainMeshBuilder.GridSpacing, b.MinZ + TerrainMeshBuilder.GridSpacing);
                ShaderUtil.allowAsyncCompilation = false;
                var request = new RenderPipeline.StandardRequest { destination = target };
                Assert.That(RenderPipeline.SupportsRenderRequest(camera, request), Is.True);
                // Let the first URP frame initialize newly imported materials before sampling a displayed frame.
                RenderPipeline.SubmitRenderRequest(camera, request);
                yield return null;
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                pixels.Apply();

                string capture = Environment.GetEnvironmentVariable("GSL_TERRAIN_CAPTURE");
                if (!string.IsNullOrEmpty(capture))
                    File.WriteAllBytes(capture, pixels.EncodeToPNG());

                var colors = new[] {
                    pixels.GetPixel(green.x, green.y),
                    pixels.GetPixel(fairway.x, fairway.y),
                    pixels.GetPixel(rough.x, rough.y),
                    pixels.GetPixel(1, 1)
                };
                for (int i = 0; i < colors.Length; i++)
                for (int j = 0; j < i; j++)
                    Assert.That(((Vector4)(colors[i] - colors[j])).magnitude, Is.GreaterThan(0.05f),
                        $"Rendered color samples {i} and {j} overlap: {colors[i]} / {colors[j]}");

                Vector2Int PixelAt(double x, double z)
                {
                    Vector3 uv = camera.WorldToViewportPoint(new Vector3((float)x, (float)terrain.GroundHeight, (float)z));
                    return new Vector2Int((int)(uv.x * pixels.width), (int)(uv.y * pixels.height));
                }
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = allowAsyncCompilation;
                camera.targetTexture = null;
                RenderTexture.active = previous;
                Object.DestroyImmediate(pixels);
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}
