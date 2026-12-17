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
        private readonly ShortGameCamera rig;
        private LineRenderer landing, stop;
        private Vector3 landingCentre, stopCentre;
        private readonly MaterialPropertyBlock style = new MaterialPropertyBlock();
        private readonly List<LineRenderer> pool = new List<LineRenderer>();
        private int used;

        internal ShotTrajectoryView(Transform parent, Material material, ShortGameCamera rig)
        {
            this.material = material;
            this.rig = rig;
            rig.FramingChanged += ProjectEvents;
            root = new GameObject("Shot trajectory").transform;
            root.SetParent(parent, false);
        }

        internal void SetVisible(bool visible) => root.gameObject.SetActive(visible);

        internal void Clear()
        {
            for (int i = 0; i < used; i++) pool[i].enabled = false;
            landing = stop = null;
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
                var color = air ? (bounce ? new Color32(255, 177, 55, 255) : new Color32(198, 243, 255, 255))
                                : (slide ? new Color32(255, 205, 104, 255) : new Color32(255, 251, 212, 255));
                var line = Line(segment.Phase.ToString(), color, 0.105f, bounce ? 4 : slide ? 9 : air ? 0 : 2);
                if (air)
                {
                    line.positionCount = segment.Samples.Count;
                    for (int i = 0; i < segment.Samples.Count; i++)
                        line.SetPosition(i, Position(segment.Samples[i]));
                }
                else DrawGround(line, segment, slide);
            }

            if (shot.FirstContact.HasValue)
            {
                landingCentre = Position(shot.FirstContact.Value);
                landing = Mark("First landing", 24, new Color32(255, 173, 52, 255));
            }
            stopCentre = Position(shot.FinalStop);
            stop = Mark("Final stop", 4, new Color32(255, 251, 212, 255));
        }

        private static Vector3 Position(BallState state) =>
            SceneCoordinates.ToVector3((state.Position.X, state.Position.Y, state.Position.Z));

        private static void DrawGround(LineRenderer line, ShotSegment segment, bool sliding)
        {
            double start = segment.Start.Time;
            double duration = segment.End.Time - start;
            int intervals = Math.Max(2, (int)Math.Min(4094, Math.Ceiling(duration * 60)));
            var fractions = new List<double>(intervals + 3);
            for (int i = 0; i <= intervals; i++) fractions.Add((double)i / intervals);
            if (sliding)
            {
                // Include the turns of both horizontal coordinates even between regular display samples.
                AddTurn(segment.Start.Velocity.X, segment.End.Velocity.X);
                AddTurn(segment.Start.Velocity.Z, segment.End.Velocity.Z);
                fractions.Sort();
            }
            line.positionCount = fractions.Count;
            for (int i = 0; i < fractions.Count; i++)
            {
                var state = i == 0 ? segment.Start :
                            i == fractions.Count - 1 ? segment.End :
                            segment.Evaluate(start + duration * fractions[i]);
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

        private LineRenderer Mark(string name, int corners, Color color)
        {
            var line = Line(name, color, .15f, 0);
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = corners;
            for (int i = 0; i < corners; i++)
            {
                float angle = i * Mathf.PI * 2 / corners;
                line.SetPosition(i, new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0));
            }
            return line;
        }

        private void ProjectEvents(Camera lens)
        {
            if (landing) Project(landing, landingCentre, lens, 10);
            if (stop) Project(stop, stopCentre, lens, 13);
        }

        // Project a small outline on the centre ray. Move it along that ray just enough to
        // clear the ground. The screen centre follows the same event in every projection.
        private static void Project(LineRenderer marker, Vector3 centre, Camera lens, float radiusPixels)
        {
            Vector3 screen = lens.WorldToScreenPoint(centre);
            marker.enabled = screen.z > lens.nearClipPlane;
            if (!marker.enabled) return;
            float scale = Mathf.Min(lens.pixelHeight, lens.pixelWidth) / 720f;
            float units = lens.orthographic ? 2 * lens.orthographicSize :
                2 * screen.z * Mathf.Tan(lens.fieldOfView * Mathf.Deg2Rad * .5f);
            float radius = radiusPixels * scale * units / lens.pixelHeight;
            if (!lens.orthographic)
            {
                // Leave a gap around the physical cover even when the camera has caught up.
                float minRadius = (float)GolfEquipmentSpecs.BallRadius * (marker.positionCount == 4 ? 1.85f : 1.35f);
                radius = Mathf.Max(radius, minRadius);
            }
            float clearance = Mathf.Max(0, radius * 1.15f * Mathf.Abs(lens.transform.up.y)
                - (float)GolfEquipmentSpecs.BallRadius + .003f);
            var ray = lens.ScreenPointToRay(screen);
            float shift = Mathf.Min(screen.z * .45f, clearance / Mathf.Max(.02f, -ray.direction.y));
            Vector3 anchor = centre - ray.direction * shift;
            if (!lens.orthographic)
                radius *= lens.WorldToScreenPoint(anchor).z / screen.z;
            marker.transform.SetPositionAndRotation(anchor, lens.transform.rotation);
            marker.transform.localScale = Vector3.one * radius;
            // LineRenderer width is in world space, independent of the local point scale.
            marker.widthMultiplier = radius * .23f;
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
            line.useWorldSpace = true;
            line.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            line.transform.localScale = Vector3.one;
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
            if (rig) rig.FramingChanged -= ProjectEvents;
            if (!root) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(root.gameObject);
            else UnityEngine.Object.DestroyImmediate(root.gameObject);
        }
    }
}
