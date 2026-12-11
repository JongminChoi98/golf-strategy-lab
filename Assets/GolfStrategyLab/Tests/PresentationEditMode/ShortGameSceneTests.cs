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
    public partial class ShortGameSceneTests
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
        public void SceneConnectsTerrainToFourUrpMaterialsAndADirectionalLight()
        {
            var view = Components<TerrainMeshView>().Single();
            Assert.That(view.GetComponent<MeshFilter>().sharedMesh, Is.Not.Null);
            var materials = view.GetComponent<MeshRenderer>().sharedMaterials;
            Assert.That(materials.Distinct().Count(), Is.EqualTo(4));
            Assert.That(materials.Length, Is.EqualTo(4));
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
                camera.GetComponent<ShortGameCamera>().Select(CameraPreset.Overview);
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

        [UnityTest, Order(0)]
        public IEnumerator PortraitRenderShowsFourSurfacesAndPracticePerimeter() =>
            CheckOverview(720, 1280, "GSL_TERRAIN_CAPTURE");

        [UnityTest]
        public IEnumerator WideRenderShowsBothLandmarkMarkers() =>
            CheckOverview(1280, 720, "GSL_EQUIPMENT_LANDSCAPE_CAPTURE");

        private IEnumerator CheckOverview(int width, int height, string outputVariable)
        {
            var terrain = new FlatTestTerrain();
            var landmarks = Components<GolfLandmarksView>().Single();
            camera.GetComponent<ShortGameCamera>().Select(CameraPreset.Overview);
            var markers = new[] { Part(landmarks, "Ball Marker"), Part(landmarks, "Hole Marker") };
            return RenderView(width, height, outputVariable, true, (image, target, firstFrame) =>
            {
                var b = terrain.Bounds;
                var colors = new[] {
                    GroundPixel(terrain.GreenCenter.X + terrain.GreenRadiusX / 2, terrain.GreenCenter.Z),
                    GroundPixel((terrain.Start.X + terrain.FairwayBounds.MaxX) / 2, terrain.Start.Z),
                    GroundPixel(b.MinX + TerrainMeshBuilder.GridSpacing, b.MinZ + TerrainMeshBuilder.GridSpacing),
                    GroundPixel(10, 2),
                    GroundPixel(b.MinX - .23, b.MinZ + 4)
                };
                bool distinct = true;
                for (int i = 0; i < colors.Length; i++)
                for (int j = 0; j < i; j++)
                    distinct &= ((Vector4)(colors[i] - colors[j])).magnitude > 0.05f;
                if (firstFrame)
                    Debug.Log($"GSL_FIRST_FRAME {width}x{height} fiveDistinct={distinct}, samples={string.Join(", ", colors)}");
                else
                {
                    Assert.That(distinct, Is.True, "Settled frame must distinguish four surfaces and the perimeter apron.");
                    CheckMarkerPixels(image, target, markers);
                }

                Color GroundPixel(double x, double z) =>
                    PixelAt(image, new Vector3((float)x, (float)terrain.GroundHeight, (float)z));
            });
        }

        private void CheckMarkerPixels(Texture2D image, RenderTexture target, MeshRenderer[] markers)
        {
            // The extra render differs only in marker visibility. Physical equipment stays visible.
            const int patch = 40;
            var origins = new Vector2Int[markers.Length];
            var marked = new Color[markers.Length][];
            for (int i = 0; i < markers.Length; i++)
            {
                var p = ToPixel(image, markers[i].bounds.center);
                origins[i] = p - new Vector2Int(patch / 2, patch / 2);
                marked[i] = image.GetPixels(origins[i].x, origins[i].y, patch, patch);
            }
            try
            {
                foreach (var marker in markers)
                    marker.enabled = false;
                RenderAndRead(image, target);
                for (int i = 0; i < markers.Length; i++)
                {
                    var bare = image.GetPixels(origins[i].x, origins[i].y, patch, patch);
                    int minX = patch, minY = patch, maxX = -1, maxY = -1;
                    for (int n = 0; n < bare.Length; n++)
                    {
                        if (((Vector4)(bare[n] - marked[i][n])).sqrMagnitude < 0.01f)
                            continue;
                        minX = Math.Min(minX, n % patch);
                        maxX = Math.Max(maxX, n % patch);
                        minY = Math.Min(minY, n / patch);
                        maxY = Math.Max(maxY, n / patch);
                    }
                    int width = maxX - minX + 1;
                    int height = maxY - minY + 1;
                    float projected = markers[i].transform.localScale.x * target.height / (2 * camera.orthographicSize);
                    Debug.Log($"GSL_MARKER_PIXELS {target.width}x{target.height} {markers[i].name} {width}x{height}");
                    Assert.That(width, Is.EqualTo(projected).Within(2f));
                    Assert.That(height, Is.EqualTo(projected).Within(2f));
                    if (target.width == 720)
                    {
                        Assert.That(width, Is.EqualTo(15).Within(2));
                        Assert.That(height, Is.EqualTo(15).Within(2));
                    }
                }
            }
            finally
            {
                foreach (var marker in markers)
                    marker.enabled = true;
            }
        }

        [UnityTest]
        public IEnumerator SideViewShowsFlagAndHoleDisc()
        {
            var terrain = new FlatTestTerrain();
            var landmarks = Components<GolfLandmarksView>().Single();
            var flag = Part(landmarks, "Flag");
            var hole = Part(landmarks, "Hole Disc");
            var centre = new Vector3((float)terrain.Hole.X, (float)terrain.Hole.Y, (float)terrain.Hole.Z);
            // Only this test's scene instance sees the temporary pose.
            camera.GetComponent<ShortGameCamera>().enabled = false;
            camera.orthographic = false;
            camera.fieldOfView = 45f;
            camera.transform.position = centre + new Vector3(1.8f, 1.35f, 3.1f);
            camera.transform.LookAt(centre + new Vector3(0f, 0.7f, -3f));
            return RenderView(1280, 720, "GSL_EQUIPMENT_OBLIQUE_CAPTURE", false, (image, target, firstFrame) =>
            {
                if (firstFrame)
                    return;
                Color flagColor = PixelAt(image, flag.bounds.center);
                Assert.That(flagColor.r, Is.GreaterThan(flagColor.g + 0.15f), "Flag must be visible.");
                var disc = hole.bounds;
                Color cupColor = PixelAt(image, disc.center + Vector3.right * (0.65f * disc.extents.x));
                Assert.That(Mathf.Max(cupColor.r, cupColor.g, cupColor.b), Is.LessThan(0.3f),
                    "Dark hole mark must be visible beside the shaft.");
            });
        }

        private IEnumerator RenderView(int width, int height, string outputVariable, bool overview,
            Action<Texture2D, RenderTexture, bool> inspect)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("The render check needs a graphics device.");

            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            bool allowAsync = ShaderUtil.allowAsyncCompilation;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                if (overview)
                    camera.GetComponent<ShortGameCamera>().Fit();
                ShaderUtil.allowAsyncCompilation = false;
                var request = new RenderPipeline.StandardRequest { destination = target };
                Assert.That(RenderPipeline.SupportsRenderRequest(camera, request), Is.True);
                RenderAndRead(image, target);
                inspect(image, target, true);
                yield return null;
                RenderAndRead(image, target);

                string path = Environment.GetEnvironmentVariable(outputVariable);
                if (!string.IsNullOrEmpty(path))
                    File.WriteAllBytes(path, image.EncodeToPNG());
                inspect(image, target, false);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = allowAsync;
                camera.targetTexture = null;
                RenderTexture.active = previous;
                Object.DestroyImmediate(image);
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private void RenderAndRead(Texture2D image, RenderTexture target)
        {
            RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
        }

        private Vector2Int ToPixel(Texture2D image, Vector3 position)
        {
            Vector3 uv = camera.WorldToViewportPoint(position);
            Assert.That(uv.x, Is.InRange(0f, 0.99999f));
            Assert.That(uv.y, Is.InRange(0f, 0.99999f));
            return new Vector2Int((int)(uv.x * image.width), (int)(uv.y * image.height));
        }

        private Color PixelAt(Texture2D image, Vector3 position)
        {
            var p = ToPixel(image, position);
            return image.GetPixel(p.x, p.y);
        }
    }
}
