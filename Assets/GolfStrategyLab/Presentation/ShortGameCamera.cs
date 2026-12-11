using System;
using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;
using UnityEngine;
using UnityEngine.Rendering;

namespace GolfStrategyLab.Presentation
{
    public enum CameraPreset { Overview, Player, Side }

    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class ShortGameCamera : MonoBehaviour
    {
        [SerializeField] private GolfLandmarksView landmarks;
        [SerializeField] private CameraPresetControls controls;
        [SerializeField] private ShortGameSceneContext context;
        public FlatTestTerrain Terrain => ShortGameSceneContext.RequireTerrain(context, this);
        private Camera lens;
        private Rect markerArea;
        private Vector2Int lastSize;
        private Rect lastSafeArea;
        private float lastMarkerPixels;
        private ShotResult playbackPath;
        private ShotInput input;
        internal void SetShotInput(ShotInput selection)
        {
            if (input == selection) return;
            input = selection;
            Fit();
        }

        internal void SetPlaybackFraming(ShotResult path)
        {
            if (playbackPath == path) return;
            playbackPath = path;
            Fit();
        }

        public CameraPreset Selected { get; private set; }

        private void OnEnable()
        {
            lens = GetComponent<Camera>();
            if (landmarks != null) landmarks.BallCenterChanged += RefreshMarkers;
            Select(CameraPreset.Overview);
            RenderPipelineManager.beginCameraRendering += BeforeRender;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeRender;
            if (landmarks != null) landmarks.BallCenterChanged -= RefreshMarkers;
            if (lens != null) lens.ResetAspect();
        }

        public void Select(CameraPreset preset)
        {
            Selected = preset;
            Fit();
        }

        private void BeforeRender(ScriptableRenderContext context, Camera renderingCamera)
        {
            if (renderingCamera != lens) return;
            if (lastSize.x != lens.pixelWidth || lastSize.y != lens.pixelHeight || lastSafeArea != SafeArea()
                || (landmarks != null && lastMarkerPixels != landmarks.MarkerDiameterPixels))
                Fit();
        }

        private Rect SafeArea()
        {
            if (lens.targetTexture != null || Screen.width <= 0 || Screen.height <= 0)
                return new Rect(0, 0, 1, 1);

            var safe = Screen.safeArea;
            return Rect.MinMaxRect(safe.xMin / Screen.width, safe.yMin / Screen.height,
                safe.xMax / Screen.width, safe.yMax / Screen.height);
        }

        public void Fit()
        {
            if (lens == null) lens = GetComponent<Camera>();
            lastSize = new Vector2Int(lens.pixelWidth, lens.pixelHeight);
            if (lastSize.x <= 0 || lastSize.y <= 0) return;
            lastSafeArea = SafeArea();
            var content = lastSafeArea;
            if (controls != null)
                content = controls.Layout(Selected, lastSafeArea, lastSize);

            float aspect = (float)lastSize.x / lastSize.y;
            lens.aspect = aspect;
            var terrain = Terrain;
            var b = terrain.Bounds;
            var start = SceneCoordinates.ToVector3(terrain.Start);
            var hole = SceneCoordinates.ToVector3(terrain.Hole);
            if (input != null)
            {
                float referenceLength = Vector3.Distance(start, hole);
                start = SceneCoordinates.ToVector3(input.GroundStart);
                hole = start + new Vector3((float)Math.Sin(input.Heading), 0, (float)Math.Cos(input.Heading)) * referenceLength;
            }
            Vector3 forward = (hole - start).normalized;
            float width = (float)(b.MaxX - b.MinX);
            float length = (float)(b.MaxZ - b.MinZ);
            lens.orthographic = Selected != CameraPreset.Player;
            switch (Selected)
            {
                case CameraPreset.Overview:
                    Vector3 middle = SceneCoordinates.ToVector3(((b.MinX + b.MaxX) / 2, terrain.Start.Y,
                        (b.MinZ + b.MaxZ) / 2));
                    transform.SetPositionAndRotation(middle + Vector3.up * length, Quaternion.Euler(90, 0, 0));
                    Frame(width / 2, length / 2);
                    break;
                case CameraPreset.Player:
                    lens.fieldOfView = 50;
                    Vector3 eye = start - 3 * forward + 1.6f * Vector3.up;
                    // A fixed offset separates the outgoing and returning arcs in the player projection.
                    if (playbackPath != null) eye -= Vector3.Cross(Vector3.up, forward) * 1.1f;
                    // Place the grounded start above the playback panel, retaining the fixed eye and FOV.
                    float startElevation = -Mathf.Atan2(1.6f, 3f);
                    float rayAngle = Mathf.Atan((2 * (content.yMin + 0.055f) - 1) * Mathf.Tan(lens.fieldOfView * Mathf.Deg2Rad / 2));
                    Vector3 nearSight = Vector3.ProjectOnPlane(start - eye, Vector3.up).normalized;
                    Vector3 farSight = Vector3.ProjectOnPlane(hole - eye, Vector3.up).normalized;
                    Vector3 sight = (nearSight + farSight).normalized;
                    Vector3 direction = sight + Vector3.up * Mathf.Tan(startElevation - rayAngle);
                    transform.SetPositionAndRotation(eye, Quaternion.LookRotation(direction, Vector3.up));
                    break;
                case CameraPreset.Side:
                    Vector3 aim = (start + hole) / 2 + 3 * Vector3.up;
                    Vector3 offset = Vector3.Cross(Vector3.up, forward) * width + 5 * Vector3.up;
                    transform.SetPositionAndRotation(aim + offset, Quaternion.LookRotation(-offset, Vector3.up));
                    Frame(Vector3.Distance(start, hole) / 2 + 2, 6);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(Selected));
            }
            if (playbackPath != null && Selected != CameraPreset.Overview)
                FitRecordedPath(content, aspect);
            markerArea = content;
            RefreshMarkers();

            void Frame(float halfWidth, float halfHeight)
            {
                float size = 1.05f * Mathf.Max(halfWidth / (aspect * Mathf.Max(0.1f, content.width)),
                    halfHeight / Mathf.Max(0.1f, content.height));
                lens.orthographicSize = size;
                transform.position += (0.5f - content.center.x) * 2 * size * aspect * transform.right
                    + (0.5f - content.center.y) * 2 * size * transform.up;
            }
        }

        // Fit once per shot/view/layout. Keep the optical axis, FOV and the usable screen centre.
        private void FitRecordedPath(Rect content, float aspect)
        {
            float extentX = content.width * 0.47f;
            float extentY = content.height * 0.47f;
            float tangent = Mathf.Tan(lens.fieldOfView * Mathf.Deg2Rad / 2);
            float retreat = 0;
            float zoom = 1;
            foreach (var segment in playbackPath.Segments)
            foreach (var sample in segment.Samples)
            {
                var p = sample.Position;
                var uv = lens.WorldToViewportPoint(SceneCoordinates.ToVector3((p.X,p.Y,p.Z)));
                float ratio = Mathf.Max(Mathf.Abs(uv.x - content.center.x) / extentX,
                                        Mathf.Abs(uv.y - content.center.y) / extentY);
                if (lens.orthographic) zoom = Mathf.Max(zoom, ratio);
                else retreat = Mathf.Max(retreat, (ratio - 1) * uv.z);
            }
            Vector3 centreOffset = (2*content.center.x - 1)*aspect*transform.right +
                                   (2*content.center.y - 1)*transform.up;
            if (lens.orthographic)
            {
                float size = lens.orthographicSize;
                transform.position -= centreOffset * (size * (zoom - 1));
                lens.orthographicSize = size * zoom;
            }
            else transform.position -= retreat * (transform.forward + tangent*centreOffset);
        }

        private void RefreshMarkers()
        {
            if (landmarks == null || markerArea.width <= 0 || markerArea.height <= 0) return;
            lastMarkerPixels = landmarks.MarkerDiameterPixels;
            landmarks.ProjectMarkers(lens, Selected == CameraPreset.Overview, markerArea);
        }
    }
}
