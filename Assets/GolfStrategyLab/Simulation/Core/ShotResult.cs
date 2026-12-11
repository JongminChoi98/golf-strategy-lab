using System;
using System.Collections.Generic;
using GolfStrategyLab.Simulation.Core.Terrain;

namespace GolfStrategyLab.Simulation.Core
{
    public enum ShotRecording { Summary, Trajectory }
    public enum ShotPhase { Flight, Bounce, Sliding, Rolling, SpinOnly, Rest }
    public enum ShotStatus { RestOnInfinitePlane, RestWithinTestTerrain, PathLeftTestTerrain }

    public sealed class ShotSettings
    {
        public AerodynamicParameters Air { get; }
        public BounceParameters Bounce { get; }
        public GroundMotionParameters Ground { get; }
        public double StepSize { get; }
        public string EvidenceLevel => "L0";

        public ShotSettings(AerodynamicParameters air, BounceParameters bounce, GroundMotionParameters ground, double stepSize)
        {
            RungeKutta4.ValidateStepSize(stepSize);
            Air = air;
            Bounce = bounce ?? throw new ArgumentNullException(nameof(bounce));
            Ground = ground ?? throw new ArgumentNullException(nameof(ground));
            StepSize = stepSize;
        }
    }

    public sealed class ShotResult
    {
        public ShotInput Input { get; }
        public LaunchConditions? Launch { get; }
        public SurfaceProfile Profile { get; }
        public BallState Initial { get; }
        public BallState? FirstContact { get; }
        public IReadOnlyList<ImpactResult> Impacts { get; }
        public GroundMotionResult GroundMotion { get; }
        public BallState GroundEntry => GroundMotion.Initial;
        public BallState RollingEntry => GroundMotion.RollingEntry;
        public BallState TranslationStop => GroundMotion.TranslationStop;
        public BallState FinalStop => GroundMotion.FinalStop;
        public double ElapsedTime => FinalStop.Time - Initial.Time;
        public Vector3d Carry { get; }
        public double CarryDistance => Carry.Length;
        public Vector3d Run { get; }
        public Vector3d TotalDisplacement { get; }
        public ShotSettings Settings { get; }
        public double GroundHeight { get; }
        public ShotStatus Status { get; }
        public TerrainSurface? InitialSurface { get; }
        public TerrainSurface? ContactSurface { get; }
        public TerrainSurface? GroundEntrySurface { get; }
        public TerrainSurface? FinalSurface { get; }
        public ShotRecording Recording { get; }
        public IReadOnlyList<ShotSegment> Segments { get; }
        public long AccelerationEvaluations { get; }

        internal ShotResult(BallState initial, BallState? contact, BounceResult bounce, GroundMotionResult ground,
                            ShotSettings settings, double height, FlatTestTerrain terrain, bool leftTerrain,
                            ShotRecording recording, List<ShotSegment> segments, long evaluations,
                            SurfaceProfile profile, ShotInput input, LaunchConditions? launch)
        {
            Input = input;
            Launch = launch;
            Profile = profile;
            Initial = initial;
            FirstContact = contact;
            Impacts = bounce?.Impacts ?? Array.Empty<ImpactResult>();
            GroundMotion = ground;
            var runStart = contact ?? initial;
            Carry = HorizontalDelta(initial, runStart);
            Run = HorizontalDelta(runStart, ground.FinalStop);
            TotalDisplacement = HorizontalDelta(initial, ground.FinalStop);
            Settings = settings;
            GroundHeight = height;
            Status = terrain == null ? ShotStatus.RestOnInfinitePlane :
                     leftTerrain ? ShotStatus.PathLeftTestTerrain : ShotStatus.RestWithinTestTerrain;
            InitialSurface = Surface(terrain, initial);
            ContactSurface = contact.HasValue ? Surface(terrain, contact.Value) : null;
            GroundEntrySurface = Surface(terrain, ground.Initial);
            FinalSurface = Surface(terrain, ground.FinalStop);
            Recording = recording;
            Segments = segments == null ? (IReadOnlyList<ShotSegment>)Array.Empty<ShotSegment>() : segments.AsReadOnly();
            AccelerationEvaluations = evaluations;
        }

        // Absolute simulation time. A shared boundary belongs to the following phase.
        public BallState EvaluateForPlayback(double time)
        {
            if (Recording != ShotRecording.Trajectory)
                throw new InvalidOperationException("Playback requires trajectory recording.");
            if (!double.IsFinite(time) || time < Initial.Time)
                throw new ArgumentOutOfRangeException(nameof(time));
            for (int i = 0; i < Segments.Count; i++)
            {
                var segment = Segments[i];
                if (time < segment.End.Time)
                    return segment.Evaluate(time);
            }
            return FinalStop;
        }

        private static TerrainSurface? Surface(FlatTestTerrain terrain, BallState s) =>
            terrain?.Sample(s.Position.X, s.Position.Z)?.Surface;

        private static Vector3d HorizontalDelta(BallState start, BallState end)
        {
            var d = new Vector3d(end.Position.X - start.Position.X, 0, end.Position.Z - start.Position.Z);
            if (!d.IsFinite || !double.IsFinite(d.Length))
                throw new ArithmeticException("Horizontal displacement exceeds the supported range.");
            return d;
        }
    }
}
