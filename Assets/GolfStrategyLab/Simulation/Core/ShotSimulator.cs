using System;
using System.Collections.Generic;
using GolfStrategyLab.Simulation.Core.Terrain;

namespace GolfStrategyLab.Simulation.Core
{
    public sealed class ShotSimulator
    {
        private readonly ShotSettings settings;
        private readonly AerodynamicFlight flight;
        private readonly double height;
        private readonly FlatTestTerrain terrain;
        private readonly SurfaceProperties outside;
        internal FlatTestTerrain Terrain => terrain;
        internal ShotSettings Settings => settings;

        public ShotSimulator(ShotSettings settings, double groundHeight = 0)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (!double.IsFinite(groundHeight))
                throw new ArgumentOutOfRangeException(nameof(groundHeight));
            height = groundHeight;
            flight = new AerodynamicFlight(settings.Air);
        }

        public ShotSimulator(ShotSettings settings, FlatTestTerrain terrain)
            : this(settings, (terrain ?? throw new ArgumentNullException(nameof(terrain))).GroundHeight)
        {
            this.terrain = terrain;
            outside = new SurfaceProperties(settings.Bounce.Restitution, settings.Bounce.Friction, settings.Ground);
        }

        public ShotResult Simulate(ShotInput input, SurfaceProfile profile, ShotRecording mode = ShotRecording.Summary)
        {
            ValidateSelection(input, profile);
            var launch = input.Launch();
            return SimulateCore(launch.Initial, mode, profile, input, launch);
        }

        internal void ValidateSelection(ShotInput input, SurfaceProfile profile)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            RequireProfile(profile);
            var p = input.GroundStart;
            if (p.Y != height || terrain.Sample(p.X, p.Z)?.Surface != input.StartSurface)
                throw new ArgumentException("Selected lie must match the ground start.", nameof(input));
        }

        public ShotResult SimulateOnSurfaces(BallState initial, SurfaceProfile profile, ShotRecording mode = ShotRecording.Summary)
        {
            RequireProfile(profile);
            return SimulateCore(initial, mode, profile);
        }

        private void RequireProfile(SurfaceProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (terrain == null) throw new InvalidOperationException("Surface-aware shots require a terrain.");
        }

        public ShotResult Simulate(BallState initial, ShotRecording mode = ShotRecording.Summary)
            => SimulateCore(initial, mode, null);

        private ShotResult SimulateCore(BallState initial, ShotRecording mode, SurfaceProfile profile,
                                        ShotInput input = null, LaunchConditions? launch = null)
        {
            var path = Begin(initial.Position.X, initial.Position.Z, mode);
            BallState? contact = null;
            BounceResult bounce = null;
            var entry = initial;
            if (initial.Position.Y != height + GolfEquipmentSpecs.BallRadius || initial.Velocity.Y != 0)
            {
                contact = path.Fly(initial, ShotPhase.Flight);
                bounce = BounceModel.ToGroundEntry(contact.Value, height, settings.Bounce, flight, settings.StepSize,
                                                  outgoing => path.Fly(outgoing, ShotPhase.Bounce), profile == null ? (Func<BallState, ImpactResult>)null : Resolve);
                entry = bounce.GroundEntry;
            }
            var ground = profile == null ? GroundMotionModel.ToRest(entry, height, settings.Ground) :
                SurfaceGroundMotion.ToRest(entry, terrain, profile, outside,
                    bounce != null && bounce.Impacts.Count > 0 && bounce.Impacts[bounce.Impacts.Count - 1].StickingImpulse);
            return path.Finish(initial, contact, bounce, ground, profile, input, launch);

            ImpactResult Resolve(BallState incoming)
            {
                var surface = terrain.Sample(incoming.Position.X, incoming.Position.Z)?.Surface;
                var properties = surface.HasValue ? profile[surface.Value] : outside;
                return ImpactModel.Resolve(incoming, height, properties.Restitution, properties.ImpactFriction, surface, properties);
            }
        }

        public ShotResult Putt((double X, double Y, double Z) groundStart, double speed, double heading,
                               PuttingSpin spin, ShotRecording mode = ShotRecording.Summary)
        {
            if (groundStart.Y != height)
                throw new ArgumentOutOfRangeException(nameof(groundStart), "Start must lie on the simulation plane.");
            var path = Begin(groundStart.X, groundStart.Z, mode);
            var ground = PuttingModel.ToRest(groundStart, speed, heading, spin, settings.Ground);
            return path.Finish(ground.Initial, null, null, ground);
        }

        private Path Begin(double x, double z, ShotRecording mode)
        {
            if (mode != ShotRecording.Summary && mode != ShotRecording.Trajectory)
                throw new ArgumentOutOfRangeException(nameof(mode));
            if (terrain != null && !terrain.Contains(x, z))
                throw new ArgumentOutOfRangeException("initial", "Start must lie within the test terrain.");
            return new Path(this, mode);
        }

        // All mutable recording and bounds state belongs to one simulation.
        private sealed class Path
        {
            private readonly ShotSimulator simulator;
            private readonly ShotRecording mode;
            private readonly List<ShotSegment> segments;
            private readonly Action<BallState> observe;
            private List<BallState> samples;
            private bool leftTerrain;
            private long evaluations;

            internal Path(ShotSimulator simulator, ShotRecording mode)
            {
                this.simulator = simulator;
                this.mode = mode;
                if (mode == ShotRecording.Trajectory)
                    segments = new List<ShotSegment>();
                if (segments != null || simulator.terrain != null)
                    observe = Accept;
            }

            internal BallState Fly(BallState start, ShotPhase phase)
            {
                if (segments != null)
                    samples = new List<BallState>();
                var hit = simulator.flight.FirstGroundContact(start, simulator.height, simulator.settings.StepSize, observe);
                evaluations += hit.AccelerationEvaluations;
                if (samples != null && hit.ElapsedTime > 0)
                    segments.Add(new ShotSegment(phase, samples));
                return hit.State;
            }

            private void Accept(BallState state)
            {
                Check(state.Position);
                samples?.Add(state);
            }

            private void Check(Vector3d p)
            {
                if (simulator.terrain != null && !simulator.terrain.Contains(p.X, p.Z))
                    leftTerrain = true;
            }

            internal ShotResult Finish(BallState initial, BallState? contact, BounceResult bounce, GroundMotionResult ground,
                                       SurfaceProfile profile = null, ShotInput input = null, LaunchConditions? launch = null)
            {
                if (profile != null)
                {
                    foreach (var piece in ground.Sections)
                    {
                        if (!piece.Surface.HasValue) leftTerrain = true;
                        segments?.Add(new ShotSegment(piece.Phase, piece.Start, piece.End, piece.Solution));
                    }
                }
                else if (simulator.terrain != null)
                {
                    Check(ground.Initial.Position);
                    Check(ground.RollingEntry.Position);
                    Check(ground.FinalStop.Position);
                    var extremumX = ground.SlideTurningPoint(true);
                    var extremumZ = ground.SlideTurningPoint(false);
                    if (extremumX.HasValue) Check(extremumX.Value);
                    if (extremumZ.HasValue) Check(extremumZ.Value);
                }

                if (segments != null && profile == null)
                {
                    AddGroundPhase(ShotPhase.Sliding, ground.Initial, ground.RollingEntry, ground);
                    AddGroundPhase(ShotPhase.Rolling, ground.RollingEntry, ground.TranslationStop, ground);
                    AddGroundPhase(ShotPhase.SpinOnly, ground.TranslationStop, ground.FinalStop, ground);
                    segments.Add(new ShotSegment(ShotPhase.Rest, ground.FinalStop, ground.FinalStop, ground));
                }
                return new ShotResult(initial, contact, bounce, ground, simulator.settings, simulator.height,
                                      simulator.terrain, leftTerrain, mode, segments, evaluations, profile, input, launch);
            }

            private void AddGroundPhase(ShotPhase phase, BallState start, BallState end, GroundMotionResult ground)
            {
                if (start.Time < end.Time)
                    segments.Add(new ShotSegment(phase, start, end, ground));
            }
        }
    }
}
