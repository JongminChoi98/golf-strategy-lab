using System;
using System.Collections.Generic;
using GolfStrategyLab.Simulation.Core;
using UnityEngine;

namespace GolfStrategyLab.Presentation
{
    internal sealed class ShotTrajectoryView
    {
        private readonly Transform root;
        private readonly Material material;
        private readonly MaterialPropertyBlock style = new MaterialPropertyBlock();
        private readonly List<LineRenderer> pool = new List<LineRenderer>();
        private int used;

        internal ShotTrajectoryView(Transform parent, Material material)
        {
            this.material = material;
            root = new GameObject("Shot trajectory").transform;
            root.SetParent(parent, false);
        }

        internal void Clear()
        {
            for (int i = 0; i < used; i++) pool[i].enabled = false;
            used = 0;
        }

        internal void Show(ShotResult shot)
        {
            Clear();
            foreach (var segment in shot.Segments)
            {
                bool air = segment.Phase == ShotPhase.Flight || segment.Phase == ShotPhase.Bounce;
                if (!air && segment.Phase != ShotPhase.Sliding && segment.Phase != ShotPhase.Rolling) continue;
                bool bounce = segment.Phase == ShotPhase.Bounce;
                bool slide = segment.Phase == ShotPhase.Sliding;
                var color = air ? (bounce ? new Color32(255, 173, 64, 255) : new Color32(117, 230, 255, 255))
                                : (slide ? new Color32(255, 198, 237, 255) : new Color32(252, 246, 183, 255));
                // Keep at least two raster columns in the widest overview. The shader caps near-view width.
                var line = Line(segment.Phase.ToString(), color, 0.22f, bounce ? 4 : slide ? 9 : air ? 0 : 2);
                if (air)
                {
                    line.positionCount = segment.Samples.Count;
                    for (int i = 0; i < segment.Samples.Count; i++)
                        line.SetPosition(i, Position(segment.Samples[i]));
                }
                else DrawGround(line, shot.GroundMotion, slide);
            }

            if (shot.FirstContact.HasValue) Mark("First landing", shot.FirstContact.Value, 3, new Color32(255, 173, 64, 255));
            Mark("Final stop", shot.FinalStop, 4, new Color32(252, 246, 183, 255));
        }

        private static Vector3 Position(BallState state) =>
            SceneCoordinates.ToVector3((state.Position.X, state.Position.Y, state.Position.Z));

        private static void DrawGround(LineRenderer line, GroundMotionResult ground, bool sliding)
        {
            double start = sliding ? 0 : ground.SlideDuration;
            double duration = sliding ? ground.SlideDuration : ground.RollDuration;
            int intervals = Math.Max(2, (int)Math.Min(4094, Math.Ceiling(duration * 60)));
            var fractions = new List<double>(intervals + 3);
            for (int i = 0; i <= intervals; i++) fractions.Add((double)i / intervals);
            if (sliding)
            {
                // Include the turns of both horizontal coordinates even between regular display samples.
                AddTurn(ground.Initial.Velocity.X, ground.RollingEntry.Velocity.X);
                AddTurn(ground.Initial.Velocity.Z, ground.RollingEntry.Velocity.Z);
                fractions.Sort();
            }
            line.positionCount = fractions.Count;
            for (int i = 0; i < fractions.Count; i++)
            {
                var state = i == 0 ? (sliding ? ground.Initial : ground.RollingEntry) :
                            i == fractions.Count - 1 ? (sliding ? ground.RollingEntry : ground.TranslationStop) :
                            ground.Evaluate(start + duration * fractions[i]);
                line.SetPosition(i, Position(state));
            }

            void AddTurn(double first, double last)
            {
                if (Math.Sign(first) * Math.Sign(last) < 0)
                {
                    double fraction = first / (first - last);
                    if (!fractions.Contains(fraction)) fractions.Add(fraction);
                }
            }
        }

        private void Mark(string name, BallState state, int corners, Color color)
        {
            var line = Line(name, color, 0.16f, 0);
            line.loop = true;
            line.positionCount = corners;
            // A slanted marker plane keeps both outlines visible from overhead, side and player views.
            Vector3 across = new Vector3(1, 0, 1).normalized;
            Vector3 up = new Vector3(-1, 1.4f, 1).normalized;
            for (int i = 0; i < corners; i++)
            {
                float angle = i * Mathf.PI * 2 / corners + (corners == 4 ? Mathf.PI / 4 : 0);
                line.SetPosition(i, Position(state) + Vector3.up * 0.34f +
                    (across * Mathf.Sin(angle) + up * Mathf.Cos(angle)) * 0.46f);
            }
        }

        private LineRenderer Line(string name, Color color, float width, float repeats)
        {
            if (used == pool.Count)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                var created = go.AddComponent<LineRenderer>();
                created.sharedMaterial = material;
                created.useWorldSpace = true;
                created.textureMode = LineTextureMode.Tile;
                created.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                created.receiveShadows = false;
                pool.Add(created);
            }
            var line = pool[used++];
            line.name = name;
            line.loop = false;
            line.enabled = true;
            line.widthMultiplier = width;
            style.SetColor("_Tint", color);
            style.SetFloat("_Repeats", repeats);
            line.SetPropertyBlock(style);
            return line;
        }

        internal void Dispose()
        {
            if (!root) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(root.gameObject);
            else UnityEngine.Object.DestroyImmediate(root.gameObject);
        }
    }
}
