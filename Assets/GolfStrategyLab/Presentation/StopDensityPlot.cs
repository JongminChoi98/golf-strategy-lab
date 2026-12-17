using System;
using System.Collections.Generic;
using GolfStrategyLab.Simulation.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GolfStrategyLab.Presentation
{
    /// <summary>Group all valid stops in fixed world cells. Only projection changes on resize.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StopDensityPlot : MaskableGraphic
    {
        internal const double CellMetres = .25;
        internal static readonly Color Sparse = new Color32(130, 246, 255, 255);
        internal static readonly Color Medium = new Color32(255, 233, 111, 255);
        internal static readonly Color Dense = new Color32(255, 116, 53, 255);
        private readonly List<(Vector3 point, int count)> cells = new List<(Vector3, int)>();
        private Vector3 pin;
        internal int Peak => cells.Count == 0 ? 0 : cells[cells.Count - 1].count;
        internal int Plotted { get; private set; }
        internal int CellCount => cells.Count;
        internal (Vector3 point, int count) Cell(int index) => cells[index];

        internal void SetStops(SimulationResult result)
        {
            Plotted = 0;
            cells.Clear();
            if (result != null)
            {
                pin = SceneCoordinates.ToVector3(result.Request.Terrain.Hole);
                var bins = new Dictionary<(int, int), (Vector3d sum, int count)>();
                foreach (var trial in result.Trials)
                {
                    if (trial.Status != TrialStatus.Stopped) continue;
                    var p = trial.Stop.Value;
                    var key = ((int)Math.Floor(p.X / CellMetres), (int)Math.Floor(p.Z / CellMetres));
                    bins.TryGetValue(key, out var bin);
                    bins[key] = (bin.sum + p, bin.count + 1);
                    Plotted++;
                }
                foreach (var bin in bins.Values)
                {
                    var p = bin.sum * (1.0 / bin.count);
                    cells.Add((SceneCoordinates.ToVector3((p.X, p.Y, p.Z)), bin.count));
                }
                cells.Sort((a, b) => a.count.CompareTo(b.count));
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (cells.Count == 0 || !canvas) return;
            var lens = canvas.worldCamera;
            // 11 vertices per cell, including the centre. Even 5,000 unique cells fit a uGUI mesh.
            float logPeak = Mathf.Log(Mathf.Max(2, Peak));
            foreach (var cell in cells)
            {
                Vector2 centre = Project(cell.point);
                float density = Mathf.Log(cell.count) / logPeak;
                Color colour = density < .5f ? Color.Lerp(Sparse, Medium, density * 2) :
                                               Color.Lerp(Medium, Dense, density * 2 - 1);
                float radius = 2.6f + 3f * density;
                int first = mesh.currentVertCount;
                mesh.AddVert(centre, colour, Vector2.zero);
                for (int i = 0; i < 10; i++)
                {
                    float angle = i * (2 * Mathf.PI / 10);
                    mesh.AddVert(centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius,
                        Color.Lerp(colour, new Color32(7, 42, 44, 255), .32f), Vector2.zero);
                    mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % 10);
                }
            }

            // Keep the existing pin diamond identifiable even when a dense group covers the hole.
            Vector2 hole = Project(pin);
            Diamond(8, Color.white);
            Diamond(6, new Color32(191, 49, 25, 255));
            Diamond(3, Color.white);

            Vector2 Project(Vector3 point)
            {
                var viewport = lens.WorldToViewportPoint(point);
                viewport.z = canvas.planeDistance;
                return rectTransform.InverseTransformPoint(lens.ViewportToWorldPoint(viewport));
            }

            void Diamond(float radius, Color tint)
            {
                int i = mesh.currentVertCount;
                mesh.AddVert(hole + Vector2.up * radius, tint, Vector2.zero);
                mesh.AddVert(hole + Vector2.right * radius, tint, Vector2.zero);
                mesh.AddVert(hole + Vector2.down * radius, tint, Vector2.zero);
                mesh.AddVert(hole + Vector2.left * radius, tint, Vector2.zero);
                mesh.AddTriangle(i, i + 1, i + 2);
                mesh.AddTriangle(i, i + 2, i + 3);
            }
        }
    }
}
