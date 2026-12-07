using System;
using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;
using UnityEngine;

namespace GolfStrategyLab.Presentation
{
    /// <summary>Places the authored meshes in terrain coordinates; all display dimensions are in metres.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class GolfLandmarksView : MonoBehaviour
    {
        [SerializeField] private ShortGameSceneContext context;
        public FlatTestTerrain Terrain => ShortGameSceneContext.RequireTerrain(context, this);
        [NonSerialized] private (double X, double Y, double Z)? currentBallCenter;
        public (double X, double Y, double Z) CurrentBallCenter =>
            currentBallCenter ?? GolfEquipmentSpecs.BallCenter(Terrain.Start);
        internal event Action BallCenterChanged;

        [SerializeField] private Transform ball;
        [SerializeField] private Transform holeDisc;
        [SerializeField] private Transform flagstick;
        [SerializeField] private Transform flag;
        [SerializeField] private Transform ballMarker;
        [SerializeField] private Transform holeMarker;

        // L0 presentation choices. The thin cylinder represents the opening at its top face.
        private const float DiscTopOffset = 0.003f;
        private const float DiscThickness = 0.001f;
        private const float MarkerOffset = 0.005f;
        private const float FlagstickHeight = 1.8f;
        private const float FlagstickDiameter = 0.018f;
        private const float FlagLength = 0.45f;
        private const float FlagHeight = 0.30f;
        private const float FlagThickness = 0.012f;

        [SerializeField, Min(1f)] private float markerDiameterPixels = 20f;
        public float MarkerDiameterPixels
        {
            get => markerDiameterPixels;
            set
            {
                if (!(value > 0f) || float.IsInfinity(value))
                    throw new ArgumentOutOfRangeException(nameof(value));
                markerDiameterPixels = value;
            }
        }
        private void OnEnable() => ApplyLayout();

        [ContextMenu("Apply Landmark Layout")]
        public void ApplyLayout()
        {
            // An author can add the component before assigning the child mesh references.
            if (ball == null || holeDisc == null || flagstick == null || flag == null ||
                ballMarker == null || holeMarker == null)
                return;

            Vector3 hole = SceneCoordinates.ToVector3(Terrain.Hole);

            ball.localScale = Vector3.one * (float)GolfEquipmentSpecs.BallDiameter;

            // The built-in cylinder is one unit across and two units tall.
            float opening = (float)GolfEquipmentSpecs.HoleDiameter;
            holeDisc.localPosition = hole + Vector3.up * (DiscTopOffset - DiscThickness / 2f);
            holeDisc.localScale = new Vector3(opening, DiscThickness / 2f, opening);
            flagstick.localPosition = hole + Vector3.up * (FlagstickHeight / 2f);
            flagstick.localScale = new Vector3(FlagstickDiameter, FlagstickHeight / 2f, FlagstickDiameter);
            flag.localPosition = hole + new Vector3(FlagLength / 2f, FlagstickHeight - FlagHeight / 2f, 0f);
            flag.localScale = new Vector3(FlagLength, FlagHeight, FlagThickness);
            SetBallCenter(CurrentBallCenter);
        }

        /// <summary>Shows a calculated ball centre in metres, including its supplied height above or below ground.</summary>
        public void SetBallCenter((double X, double Y, double Z) center)
        {
            Vector3 position = SceneCoordinates.ToVector3(center);
            ball.localPosition = position;
            currentBallCenter = center;
            BallCenterChanged?.Invoke();
        }

        public void ResetBallCenter() => SetBallCenter(GolfEquipmentSpecs.BallCenter(Terrain.Start));

        public void ProjectMarkers(Camera lens, bool overhead, Rect visibleArea)
        {
            if (!ball || !holeDisc || !ballMarker || !holeMarker || lens.pixelHeight <= 0) return;
            Place(ballMarker, ball.position, true);
            Place(holeMarker, holeDisc.position, false);

            void Place(Transform marker, Vector3 anchor, bool isBall)
            {
                var uv = lens.WorldToViewportPoint(anchor);
                bool visible = uv.z >= lens.nearClipPlane && uv.z <= lens.farClipPlane &&
                    uv.x > 0 && uv.x < 1 && uv.y > 0 && uv.y < 1;
                float worldHeight = lens.orthographic ? 2 * lens.orthographicSize :
                    2 * uv.z * Mathf.Tan(lens.fieldOfView * Mathf.Deg2Rad / 2);
                float diameter = worldHeight * markerDiameterPixels / lens.pixelHeight *
                    (Mathf.Min(lens.pixelWidth, lens.pixelHeight) / 720f);
                if (isBall && GolfEquipmentSpecs.BallDiameter >= diameter * 0.65f)
                    visible = false;
                Vector3 position = overhead
                    ? anchor + Vector3.up * (MarkerOffset - (isBall ? (float)GolfEquipmentSpecs.BallRadius :
                        DiscTopOffset - DiscThickness / 2))
                    : anchor + (lens.transform.up + (isBall ? -lens.transform.right : lens.transform.right)) * (diameter * 0.72f);
                if (visible)
                {
                    var centre = (Vector2)lens.WorldToViewportPoint(position);
                    float halfHeight = diameter / (2 * worldHeight);
                    var margin = new Vector2(halfHeight / lens.aspect, halfHeight);
                    visible = visibleArea.Contains(centre - margin) && visibleArea.Contains(centre + margin);
                }
                marker.gameObject.SetActive(visible);
                if (!visible) return;
                marker.SetPositionAndRotation(position, lens.transform.rotation * Quaternion.Euler(-90, 0, 0));
                marker.localScale = new Vector3(diameter, 1, diameter);
            }
        }
    }
}
