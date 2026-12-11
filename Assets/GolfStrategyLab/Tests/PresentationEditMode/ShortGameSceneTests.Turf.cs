using System.Collections;
using System.Linq;
using GolfStrategyLab.Presentation;
using GolfStrategyLab.Simulation.Core.Terrain;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GolfStrategyLab.Presentation.Tests
{
    public partial class ShortGameSceneTests
    {
        [UnityTest]
        public IEnumerator GreenEdgeCanCrossTheInteriorOfOneRenderedTriangle()
        {
            var view = Components<TerrainMeshView>().Single();
            var terrain = view.Terrain;
            var mesh = view.GetComponent<MeshFilter>().sharedMesh;
            var vertices = mesh.vertices;
            var indices = mesh.triangles;
            Vector3 inside = default, outside = default;
            bool found = false;
            // Choose actual points strictly inside one triangle. Centroid colouring cannot pass here.
            for (int i = 0; i < indices.Length && !found; i += 3)
            {
                Vector3 a = vertices[indices[i]], b = vertices[indices[i + 1]], c = vertices[indices[i + 2]];
                if (a.x < 6.3f || a.x > 9 || a.z >= terrain.GreenCenter.Z)
                    continue;
                Vector3 centre = (a + b + c) / 3;
                bool green = false, rough = false;
                foreach (var vertex in new[]
                {
                    a,
                    b,
                    c
                }

                )
                {
                    Vector3 point = Vector3.Lerp(vertex, centre, .14f);
                    float x = (float)((point.x - terrain.GreenCenter.X) / terrain.GreenRadiusX);
                    float z = (float)((point.z - terrain.GreenCenter.Z) / terrain.GreenRadiusZ);
                    float edge = Mathf.Sqrt(x * x + z * z) - 1;
                    if (edge < -.002f && terrain.Sample(point.x, point.z)?.Surface == TerrainSurface.Green)
                    {
                        inside = point;
                        green = true;
                    }

                    if (edge > .002f && terrain.Sample(point.x, point.z)?.Surface == TerrainSurface.Rough)
                    {
                        outside = point;
                        rough = true;
                    }
                }

                found = green && rough;
            }

            Assert.That(found, Is.True, "Missing triangle across the analytic green boundary");
            Components<Canvas>().Single().enabled = false;
            camera.GetComponent<ShortGameCamera>().enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = .40f;
            camera.transform.SetPositionAndRotation((inside + outside) * .5f + Vector3.up * 4, Quaternion.Euler(90, 0, 0));
            yield return RenderView(512, 512, "GSL_GREEN_EDGE_CAPTURE", false, (img, _, first) =>
            {
                if (first)
                    return;
                Assert.That(PixelAt(img, inside).g - PixelAt(img, outside).g, Is.GreaterThan(.035f), "Both sides of the true green edge must be visible inside a single grid triangle.");
            });
        }
    }
}
