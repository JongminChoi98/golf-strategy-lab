using System;
using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;
using UnityEngine;
using UnityEngine.Rendering;

namespace GolfStrategyLab.Presentation
{
    public enum CameraPreset
    {
        Overview,
        Player,
        Side
    }

    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class ShortGameCamera : MonoBehaviour
    {
        [SerializeField]
        private GolfLandmarksView landmarks;
        [SerializeField]
        private CameraPresetControls controls;
        [SerializeField]
        private ShortGameSceneContext context;
        public FlatTestTerrain Terrain => ShortGameSceneContext.RequireTerrain(context, this);
        public CameraPreset Selected { get; private set; }
        internal event Action<Camera> FramingChanged;

        private Camera lens;
        private ShotInput input;
        private ShotResult path;
        private (double X, double Y, double Z)? address;
        private double playbackTime;
        private Vector3 playbackSubject;
        private Rect safe, content;
        private Vector2Int pixels;
        private float markerPixels;
        private void OnEnable()
        {
            lens = GetComponent<Camera>();
            if (landmarks)
                landmarks.BallCenterChanged += RefreshMarkers;
            Select(CameraPreset.Player);
            RenderPipelineManager.beginCameraRendering += BeforeRender;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeRender;
            if (landmarks)
                landmarks.BallCenterChanged -= RefreshMarkers;
            if (lens)
                lens.ResetAspect();
        }

        internal void SetShotInput(ShotInput selection, (double X, double Y, double Z) start)
        {
            input = selection;
            address = start;
            Fit();
        }

        internal void SetPlaybackFraming(ShotResult result)
        {
            path = result;
            playbackTime = result?.Initial.Time ?? 0;
            if (result != null)
                playbackSubject = Point(result.Initial);
            Fit();
        }

        internal void SetPlaybackTime(double time, Vector3 centre)
        {
            playbackTime = time;
            playbackSubject = centre;
            if (path != null && Selected == CameraPreset.Player && content.height > 0)
            {
                PlacePlayer();
                RefreshMarkers();
                FramingChanged?.Invoke(lens);
            }
        }

        public void Select(CameraPreset view)
        {
            Selected = view;
            Fit();
        }

        private Rect SafeArea()
        {
            if (lens.targetTexture || Screen.width <= 0 || Screen.height <= 0)
                return new Rect(0, 0, 1, 1);
            var r = Screen.safeArea;
            return Rect.MinMaxRect(r.xMin / Screen.width, r.yMin / Screen.height, r.xMax / Screen.width, r.yMax / Screen.height);
        }

        private void BeforeRender(ScriptableRenderContext renderContext, Camera rendering)
        {
            if (rendering == lens && (pixels.x != lens.pixelWidth || pixels.y != lens.pixelHeight || safe != SafeArea() || (landmarks && markerPixels != landmarks.MarkerDiameterPixels)))
                Fit();
        }

        public void Fit()
        {
            if (!lens)
                lens = GetComponent<Camera>();
            pixels = new Vector2Int(lens.pixelWidth, lens.pixelHeight);
            if (pixels.x <= 0 || pixels.y <= 0)
                return;
            lens.aspect = (float)pixels.x / pixels.y;
            safe = SafeArea();
            content = controls ? controls.Layout(Selected, safe, pixels) : safe;
            lens.orthographic = Selected != CameraPreset.Player;
            if (Selected == CameraPreset.Player)
                PlacePlayer();
            else
                PlaceAnalysis();
            RefreshMarkers();
            FramingChanged?.Invoke(lens);
        }

        private Vector3 StartPosition => path != null ? Point(path.Initial) : SceneCoordinates.ToVector3(address ?? Terrain.Start);

        private static Vector3 Point(BallState s) => SceneCoordinates.ToVector3((s.Position.X, s.Position.Y, s.Position.Z));
        private void PlacePlayer()
        {
            lens.fieldOfView = 53;
            var start = StartPosition;
            var hole = SceneCoordinates.ToVector3(Terrain.Hole);
            Vector3 pinHeading = Vector3.ProjectOnPlane(hole - start, Vector3.up).normalized;
            if (pinHeading.sqrMagnitude < .01f)
                pinHeading = Vector3.forward;
            Vector3 aim = input == null ? pinHeading :
                new Vector3((float)Math.Sin(input.Heading), 0, (float)Math.Cos(input.Heading));
            float aimOffset = Vector3.SignedAngle(pinHeading, aim, Vector3.up);
            float ground = (float)Terrain.GroundHeight;
            Vector3 subject = path == null ? start + Vector3.up * (float)GolfEquipmentSpecs.BallRadius : playbackSubject;
            Vector3 focus = subject;
            float pullback = 0;
            if (path != null)
            {
                // Frame a recent and a current position from the immutable recording. Seeking, pausing
                // or rendering at another frame rate produces the same pose for the same time.
                double t = Math.Max(path.Initial.Time, Math.Min(playbackTime, path.FinalStop.Time));
                var trailing = Point(path.EvaluateForPlayback(Math.Max(path.Initial.Time, t - .18)));
                focus = Vector3.Lerp(trailing, subject, .68f);
                pullback = Mathf.SmoothStep(0, 1, (float)(t - path.Initial.Time) / .95f);
            }

            // Ease out of steering near or past the pin so that a putt through the cup never flips the view.
            Vector3 toPin = Vector3.ProjectOnPlane(hole - focus, Vector3.up);
            float pinAhead = Vector3.Dot(toPin, pinHeading);
            float steer = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.5f, 6, pinAhead));
            Vector3 forward = pinHeading;
            if (steer > 0)
                forward = Vector3.Slerp(pinHeading, toPin.normalized, steer);

            // A narrow phone needs room on the aimed side for the ground chevrons and the outgoing path.
            float narrow = Mathf.InverseLerp(.95f, .46f, lens.aspect * content.width);
            float divergence = Mathf.Clamp(aimOffset / 55f, -1, 1) * (1 - pullback);
            forward = Quaternion.AngleAxis(aimOffset * .17f * (1 - pullback), Vector3.up) * forward;
            float rise = Mathf.Max(0, focus.y - ground - (float)GolfEquipmentSpecs.BallRadius);
            var side = Vector3.Cross(Vector3.up, forward);
            float distance = 1.53f + .94f * pullback + .35f * narrow * Mathf.Abs(divergence);
            var eye = focus - forward * distance + side * (.14f + .27f * pullback) +
                Vector3.up * (.39f + .24f * pullback - .30f * rise);
            transform.position = eye;
            Vector3 direction = (subject - eye).normalized;
            float tangent = Mathf.Tan(lens.fieldOfView * Mathf.Deg2Rad / 2);
            float x = content.center.x - (.065f + .105f * narrow * divergence) * content.width;
            float addressHeight = pixels.x > pixels.y ? .25f : .12f;
            float airborne = Mathf.SmoothStep(0, .16f, rise / 1.8f);
            float y = Mathf.Lerp(content.yMin, content.yMax, Mathf.Lerp(addressHeight, .32f, pullback) + airborne);
            // Aim the subject's camera-local ray at an inset viewport position without rolling the horizon.
            float rayX = (2 * x - 1) * tangent * lens.aspect, rayY = (2 * y - 1) * tangent;
            float rayLength = Mathf.Sqrt(1 + rayX * rayX + rayY * rayY);
            float pitch = Mathf.Asin(Mathf.Clamp(direction.y * rayLength / Mathf.Sqrt(1 + rayY * rayY), -1, 1)) - Mathf.Atan(rayY);
            float yaw = Mathf.Atan2(direction.x, direction.z) - Mathf.Atan2(rayX, Mathf.Cos(pitch) - rayY * Mathf.Sin(pitch));
            transform.rotation = Quaternion.Euler(-pitch * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, 0);
        }

        private void PlaceAnalysis()
        {
            var b = Terrain.Bounds;
            Vector3 start = StartPosition;
            var hole = SceneCoordinates.ToVector3(Terrain.Hole);
            var heading = input == null ? Vector3.forward : new Vector3((float)Math.Sin(input.Heading), 0, (float)Math.Cos(input.Heading));
            transform.rotation = Selected == CameraPreset.Overview ? Quaternion.Euler(65, -9, 0) : Quaternion.LookRotation(-Vector3.Cross(Vector3.up, heading) - Vector3.up * .22f, Vector3.up);
            Vector3 right = transform.right, up = transform.up;
            Vector2 lo = new Vector2(float.PositiveInfinity, float.PositiveInfinity), hi = -lo;
            var panel = controls ? controls.Analysis : null;
            bool analysis = panel?.IsOpen == true;
            if (analysis && panel.Result?.Statistics.Stopped > 0)
            {
                foreach (var trial in panel.Result.Trials)
                {
                    if (trial.Status != TrialStatus.Stopped) continue;
                    var p = trial.Stop.Value;
                    Include(SceneCoordinates.ToVector3((p.X, p.Y, p.Z)));
                }
                Include(hole);
            }
            else if (!analysis && path != null)
            {
                foreach (var segment in path.Segments)
                {
                    foreach (var sample in segment.Samples)
                        Include(Point(sample));
                    if (segment.Phase == ShotPhase.Sliding)
                    {
                        IncludeTurn(segment, right);
                        IncludeTurn(segment, up);
                    }
                }
            }
            else if (Selected == CameraPreset.Overview)
            {
                float ground = (float)Terrain.GroundHeight;
                Include(new Vector3((float)b.MinX, ground, (float)b.MinZ));
                Include(new Vector3((float)b.MaxX, ground, (float)b.MinZ));
                Include(new Vector3((float)b.MinX, ground, (float)b.MaxZ));
                Include(new Vector3((float)b.MaxX, ground, (float)b.MaxZ));
            }
            else
            {
                Include(start);
                Include(hole + Vector3.up * 2.4f);
            }

            if (Selected == CameraPreset.Overview)
                Include(hole + Vector3.up * 1.8f);
            float pad = path == null ? 1.2f : 1.0f;
            Vector2 half = (hi - lo) * .5f + Vector2.one * pad;
            float size = Mathf.Max(2.4f, half.x / (lens.aspect * content.width), half.y / content.height);
            lens.orthographicSize = size;
            Vector2 mid = (lo + hi) * .5f;
            // The side lens sits at the field boundary so foreground scenery cannot obscure the shot.
            float depth = 52;
            if (Selected == CameraPreset.Side)
            {
                Vector3 towardsLens = -transform.forward;
                var corner = new Vector3((float)(towardsLens.x >= 0 ? b.MaxX : b.MinX), 3, (float)(towardsLens.z >= 0 ? b.MaxZ : b.MinZ));
                depth = Mathf.Max(4, Vector3.Dot(corner - start, towardsLens) + .6f);
            }

            transform.position = start + right * (mid.x + (.5f - content.center.x) * 2 * size * lens.aspect) + up * (mid.y + (.5f - content.center.y) * 2 * size) - transform.forward * depth;
            void IncludeTurn(ShotSegment segment, Vector3 axis)
            {
                var v0 = segment.Start.Velocity;
                var v1 = segment.End.Velocity;
                double first = v0.X * axis.x + v0.Z * axis.z, last = v1.X * axis.x + v1.Z * axis.z;
                if (first * last < 0)
                {
                    double u = first / (first - last);
                    Include(Point(segment.Evaluate(segment.Start.Time + u * (segment.End.Time - segment.Start.Time))));
                }
            }

            void Include(Vector3 p)
            {
                Vector3 d = p - start;
                var projected = new Vector2(Vector3.Dot(right, d), Vector3.Dot(up, d));
                lo = Vector2.Min(lo, projected);
                hi = Vector2.Max(hi, projected);
            }
        }

        private void RefreshMarkers()
        {
            if (!landmarks || content.height <= 0)
                return;
            if (controls)
            {
                var p = landmarks.CurrentBallCenter;
                var hole = Terrain.Hole;
                double dx = p.X - hole.X, dz = p.Z - hole.Z;
                controls.SetDistance(Math.Sqrt(dx * dx + dz * dz));
            }

            markerPixels = landmarks.MarkerDiameterPixels;
            landmarks.ProjectMarkers(lens, Selected == CameraPreset.Overview, content);
        }
    }
}
