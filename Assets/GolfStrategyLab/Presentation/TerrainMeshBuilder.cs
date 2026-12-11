using System;
using System.Collections.Generic;
using GolfStrategyLab.Simulation.Core.Terrain;
using UnityEngine;

namespace GolfStrategyLab.Presentation
{
    public static class TerrainMeshBuilder
    {
        public const double GridSpacing = 0.25;

        /// <summary>Creates a mesh in terrain coordinates (metres). The caller owns the returned mesh.</summary>
        public static Mesh Build(FlatTestTerrain terrain)
        {
            if (terrain == null)
                throw new ArgumentNullException(nameof(terrain));

            var bounds = terrain.Bounds;
            double[] xs = GridCoordinates(bounds.MinX, bounds.MaxX);
            double[] zs = GridCoordinates(bounds.MinZ, bounds.MaxZ);
            var vertices = new Vector3[xs.Length * zs.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new List<int>[terrain.IncludesBareGround ? 4 : 3];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = new List<int>();

            for (int row = 0; row < zs.Length; row++)
            {
                double z = zs[row];
                for (int column = 0; column < xs.Length; column++)
                {
                    double x = xs[column];
                    double height = terrain.Sample(x, z).Value.Height;
                    int index = row * xs.Length + column;
                    vertices[index] = SceneCoordinates.ToVector3((x, height, z));
                    uv[index] = new Vector2(
                        (float)((x - bounds.MinX) / (bounds.MaxX - bounds.MinX)),
                        (float)((z - bounds.MinZ) / (bounds.MaxZ - bounds.MinZ)));
                }
            }

            for (int row = 0; row < zs.Length - 1; row++)
            {
                for (int column = 0; column < xs.Length - 1; column++)
                {
                    int sw = row * xs.Length + column;
                    int se = sw + 1;
                    int nw = sw + xs.Length;
                    int ne = nw + 1;
                    double west = xs[column], east = xs[column + 1];
                    double south = zs[row], north = zs[row + 1];
                    AddTriangle(sw, nw, se, (west + west + east) / 3, (south + north + south) / 3);
                    AddTriangle(se, nw, ne, (east + west + east) / 3, (south + north + north) / 3);
                }
            }

            var mesh = new Mesh
            {
                name = "Short Game Terrain",
                hideFlags = HideFlags.DontSave,
                vertices = vertices,
                uv = uv,
                subMeshCount = triangles.Length
            };
            for (int surface = 0; surface < triangles.Length; surface++)
                mesh.SetTriangles(triangles[surface], surface, false);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;

            void AddTriangle(int a, int b, int c, double centerX, double centerZ)
            {
                TerrainSurface surface = terrain.Sample(centerX, centerZ).Value.Surface;
                List<int> indices = triangles[(int)surface];
                indices.Add(a);
                indices.Add(b);
                indices.Add(c);
            }
        }

        private static double[] GridCoordinates(double min, double max)
        {
            int cells = (int)Math.Ceiling((max - min) / GridSpacing);
            var coordinates = new double[cells + 1];
            for (int i = 0; i < cells; i++)
                coordinates[i] = min + i * GridSpacing;
            coordinates[cells] = max;
            return coordinates;
        }
    }
}
