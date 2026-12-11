using System;
using System.Collections.Generic;
using GolfStrategyLab.Presentation;
using GolfStrategyLab.Simulation.Core.Terrain;
using NUnit.Framework;
using UnityEngine;

namespace GolfStrategyLab.Presentation.Tests
{
    public class TerrainMeshTests
    {
        private readonly FlatTestTerrain terrain = new FlatTestTerrain();
        private const float Spacing = 0.25f;
        private Mesh mesh;

        [OneTimeSetUp]
        public void BuildMesh()
        {
            mesh = TerrainMeshBuilder.Build(terrain);
        }

        [OneTimeTearDown]
        public void ReleaseMesh()
        {
            UnityEngine.Object.DestroyImmediate(mesh);
        }

        [Test]
        public void SharedGridHasTheCoreHeightsUpwardNormalsAndNormalizedUvs()
        {
            Assert.That(mesh.vertexCount, Is.EqualTo(19481));
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var uvs = mesh.uv;
            Assert.That(normals.Length, Is.EqualTo(vertices.Length));
            Assert.That(uvs.Length, Is.EqualTo(vertices.Length));

            var bounds = terrain.Bounds;
            var seen = new HashSet<Vector2Int>();
            for (int i = 0; i < vertices.Length; i++)
            {
                var v = vertices[i];
                var sample = terrain.Sample(v.x, v.z);
                if (!sample.HasValue || v.y != sample.Value.Height)
                    Assert.Fail($"Vertex {i} is outside or above/below the analytic surface: {v}");

                double column = (v.x - bounds.MinX) / Spacing;
                double row = (v.z - bounds.MinZ) / Spacing;
                if (column != (int)column || row != (int)row || !seen.Add(new Vector2Int((int)column, (int)row)))
                    Assert.Fail($"Expected one shared vertex at each grid point, got {v} at {i}");

                double expectedU = (v.x - bounds.MinX) / (bounds.MaxX - bounds.MinX);
                double expectedV = (v.z - bounds.MinZ) / (bounds.MaxZ - bounds.MinZ);
                if (!(Math.Abs(uvs[i].x - expectedU) <= 1e-6 && Math.Abs(uvs[i].y - expectedV) <= 1e-6))
                    Assert.Fail($"Incorrect UV at vertex {i}: {uvs[i]}");
                if (!(Vector3.Dot(normals[i], Vector3.up) > 0.99999f && Mathf.Abs(normals[i].magnitude - 1f) < 1e-5f))
                    Assert.Fail($"Incorrect normal at vertex {i}: {normals[i]}");
            }

            float y = (float)terrain.GroundHeight;
            Assert.That(mesh.bounds.min, Is.EqualTo(new Vector3((float)bounds.MinX, y, (float)bounds.MinZ)));
            Assert.That(mesh.bounds.max, Is.EqualTo(new Vector3((float)bounds.MaxX, y, (float)bounds.MaxZ)));
        }

        [Test]
        public void EveryCellHasExactlyTwoComplementaryUpwardTriangles()
        {
            var vertices = mesh.vertices;
            int[] indices = mesh.triangles;
            Assert.That(indices.Length, Is.EqualTo(38400 * 3));

            var bounds = terrain.Bounds;
            int columns = (int)((bounds.MaxX - bounds.MinX) / Spacing);
            int rows = (int)((bounds.MaxZ - bounds.MinZ) / Spacing);
            var missingCorners = new int[columns, rows];
            double area = 0;
            for (int i = 0; i < indices.Length; i += 3)
            {
                for (int j = i; j < i + 3; j++)
                    if ((uint)indices[j] >= (uint)vertices.Length)
                        Assert.Fail($"Triangle {i / 3} has invalid vertex index {indices[j]}");

                Vector3 a = vertices[indices[i]], b = vertices[indices[i + 1]], c = vertices[indices[i + 2]];
                var min = Vector3.Min(a, Vector3.Min(b, c));
                var max = Vector3.Max(a, Vector3.Max(b, c));
                var cross = Vector3.Cross(b - a, c - a);
                if (max.x - min.x != Spacing || max.z - min.z != Spacing || cross.y != Spacing * Spacing)
                    Assert.Fail($"Triangle {i / 3} must span half of one cell, facing +Y");
                area += cross.y / 2d;

                int column = (int)((min.x - bounds.MinX) / Spacing);
                int row = (int)((min.z - bounds.MinZ) / Spacing);
                int corners = CornerBit(a, min) | CornerBit(b, min) | CornerBit(c, min);
                int omitted = 15 ^ corners;
                if ((missingCorners[column, row] & omitted) != 0)
                    Assert.Fail($"Duplicate triangle in cell ({column}, {row})");
                missingCorners[column, row] |= omitted;
            }

            // Two complementary right triangles omit diagonally opposite corners.
            foreach (int mask in missingCorners)
                if (mask != 0b1001 && mask != 0b0110)
                    Assert.Fail($"Incomplete or overlapping cell, omitted-corner mask {mask}");
            Assert.That(area, Is.EqualTo(1200d));
        }

        private static int CornerBit(Vector3 point, Vector3 cellMin)
        {
            int column = point.x == cellMin.x ? 0 : 1;
            int row = point.z == cellMin.z ? 0 : 1;
            return 1 << (row * 2 + column);
        }

        [Test]
        public void EachSubmeshMatchesTheCoreAtEveryTriangleCentroid()
        {
            var vertices = mesh.vertices;
            var surfaces = new[] { TerrainSurface.Green, TerrainSurface.Fairway, TerrainSurface.Rough };
            Assert.That(mesh.subMeshCount, Is.EqualTo(surfaces.Length));
            for (int submesh = 0; submesh < surfaces.Length; submesh++)
            {
                Assert.That(mesh.GetTopology(submesh), Is.EqualTo(MeshTopology.Triangles));
                var indices = mesh.GetTriangles(submesh);
                Debug.Log($"Terrain submesh {surfaces[submesh]}: {indices.Length / 3} triangles");
                Assert.That(indices.Length, Is.GreaterThan(0));
                Assert.That(indices.Length % 3, Is.Zero);
                for (int i = 0; i < indices.Length; i += 3)
                {
                    Vector3 a = vertices[indices[i]], b = vertices[indices[i + 1]], c = vertices[indices[i + 2]];
                    double x = ((double)a.x + b.x + c.x) / 3d;
                    double z = ((double)a.z + b.z + c.z) / 3d;
                    if (terrain.Sample(x, z)?.Surface != surfaces[submesh])
                        Assert.Fail($"Triangle {i / 3} in {surfaces[submesh]} disagrees at ({x}, {z})");
                }
            }
        }

        [Test]
        public void ExtendedLayoutCentroidsMatchFourSurfacesAndPreserveTheSharedGrid()
        {
            var extended = new FlatTestTerrain(true);
            var four = TerrainMeshBuilder.Build(extended);
            try
            {
                Assert.That(four.vertexCount, Is.EqualTo(mesh.vertexCount));
                var vertices = four.vertices;
                var expected = new[] { 8056, 6720, 23112, 512 };
                Assert.That(four.subMeshCount, Is.EqualTo(expected.Length));
                for (int s = 0; s < expected.Length; s++)
                {
                    var indices = four.GetTriangles(s);
                    Assert.That(indices.Length, Is.EqualTo(3 * expected[s]));
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        var sum = vertices[indices[i]] + vertices[indices[i+1]] + vertices[indices[i+2]];
                        if ((int)extended.Sample(sum.x / 3d, sum.z / 3d).Value.Surface != s)
                            Assert.Fail($"Wrong surface in submesh {s} at triangle {i/3}");
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(four); }
        }

        [Test]
        public void ViewReleasesOwnedMeshesAcrossRebuildDisableAndDestruction()
        {
            var go = new GameObject("Terrain mesh lifetime test");
            Mesh lastMesh = null;
            try
            {
                go.SetActive(false);
                var context = go.AddComponent<ShortGameSceneContext>();
                var view = go.AddComponent<TerrainMeshView>();
                var serialized = new UnityEditor.SerializedObject(view);
                serialized.FindProperty("context").objectReferenceValue = context;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                go.SetActive(true);
                var filter = go.GetComponent<MeshFilter>();
                for (int i = 0; i < 3; i++)
                {
                    var previous = filter.sharedMesh;
                    Assert.That(previous != null, Is.True);
                    view.Rebuild();
                    Assert.That(filter.sharedMesh != null, Is.True);
                    Assert.That(previous == filter.sharedMesh || previous == null, Is.True,
                        "A replaced mesh must be destroyed, or its instance reused");
                }
                var activeMesh = filter.sharedMesh;
                view.enabled = false;
                Assert.That(activeMesh == null && filter.sharedMesh == null, Is.True);
                view.enabled = true;
                lastMesh = filter.sharedMesh;
                Assert.That(lastMesh != null, Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
            Assert.That(lastMesh == null, Is.True);
        }
    }
}
