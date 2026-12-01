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

        [SerializeField, Min(0.01f)] private float markerDiameterMeters = 0.8f;

        public float MarkerDiameterMeters
        {
            get => markerDiameterMeters;
            set
            {
                if (!(value > 0f) || float.IsInfinity(value))
                    throw new ArgumentOutOfRangeException(nameof(value));

                markerDiameterMeters = value;
                ApplyMarkerSize();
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

            var terrain = new FlatTestTerrain();
            Vector3 start = ToVector3(terrain.Start);
            Vector3 hole = ToVector3(terrain.Hole);

            ball.localPosition = ToVector3(GolfEquipmentSpecs.BallCenter(terrain.Start));
            ball.localScale = Vector3.one * (float)GolfEquipmentSpecs.BallDiameter;

            // The built-in cylinder is one unit across and two units tall.
            float opening = (float)GolfEquipmentSpecs.HoleDiameter;
            holeDisc.localPosition = hole + Vector3.up * (DiscTopOffset - DiscThickness / 2f);
            holeDisc.localScale = new Vector3(opening, DiscThickness / 2f, opening);
            flagstick.localPosition = hole + Vector3.up * (FlagstickHeight / 2f);
            flagstick.localScale = new Vector3(FlagstickDiameter, FlagstickHeight / 2f, FlagstickDiameter);
            flag.localPosition = hole + new Vector3(FlagLength / 2f, FlagstickHeight - FlagHeight / 2f, 0f);
            flag.localScale = new Vector3(FlagLength, FlagHeight, FlagThickness);

            ballMarker.localPosition = start + Vector3.up * MarkerOffset;
            holeMarker.localPosition = hole + Vector3.up * MarkerOffset;
            ApplyMarkerSize();
        }

        private void ApplyMarkerSize()
        {
            var scale = new Vector3(markerDiameterMeters, 1f, markerDiameterMeters);
            if (ballMarker != null)
                ballMarker.localScale = scale;
            if (holeMarker != null)
                holeMarker.localScale = scale;
        }

        private static Vector3 ToVector3((double X, double Y, double Z) point) =>
            new Vector3((float)point.X, (float)point.Y, (float)point.Z);
    }
}
