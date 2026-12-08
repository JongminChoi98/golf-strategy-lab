using System;
using System.Collections.Generic;
using System.Linq;
using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Tests
{
    public class ShotSimulatorTests
    {
        private const double R = GolfEquipmentSpecs.BallRadius;
        private static readonly ShotSettings Settings = new ShotSettings(AerodynamicParameters.DevelopmentL0,
            BounceParameters.DevelopmentL0, GroundMotionParameters.DevelopmentL0, 0.01);

        private static BallState Launch(double speed, double angle, double rpm) =>
            new BallState(0, new Vector3d(0, R, 0), LaunchVelocity.FromAngles(speed, angle * Math.PI / 180, 0),
                          new Vector3d(-rpm * (2 * Math.PI / 60), 0, 0));

        private static GroundMotionResult Direct(BallState start, AerodynamicFlight flight, out BallState contact, out BounceResult bounce)
        {
            contact = flight.FirstGroundContact(start, 0, Settings.StepSize).State;
            bounce = BounceModel.ToGroundEntry(contact, 0, Settings.Bounce, flight, Settings.StepSize);
            return GroundMotionModel.ToRest(bounce.GroundEntry, 0, Settings.Ground);
        }

        [TestCase(5, 20, 1000, 9.403988, true)]
        [TestCase(15, 30, 3000, 58.323985, false)]
        [TestCase(30, 50, 6000, 93.350088, false)]
        public void BothModesMatchIndividualModels(double speed, double angle, double rpm, double expectedZ, bool inside)
        {
            var initial = Launch(speed, angle, rpm);
            var terrain = new FlatTestTerrain();
            var sim = new ShotSimulator(Settings, terrain);
            var summary = sim.Simulate(initial);
            var trace = sim.Simulate(initial, ShotRecording.Trajectory);
            var flight = new AerodynamicFlight(Settings.Air);
            var direct = Direct(initial, flight, out var contact, out var bounce);
            foreach (var result in new[] {summary, trace})
            {
                Assert.That(result.FirstContact.Value, Is.EqualTo(contact));
                Assert.That(result.Impacts, Is.EqualTo(bounce.Impacts));
                Assert.That(result.GroundEntry, Is.EqualTo(bounce.GroundEntry));
                Assert.That(result.RollingEntry, Is.EqualTo(direct.RollingEntry));
                Assert.That(result.FinalStop, Is.EqualTo(direct.FinalStop));
                Assert.That(result.FinalStop.Position.Z, Is.EqualTo(expectedZ).Within(1e-6));
                Assert.That(result.ElapsedTime, Is.EqualTo(direct.FinalStop.Time));
                Assert.That(result.Status, Is.EqualTo(inside ? ShotStatus.RestWithinTestTerrain : ShotStatus.PathLeftTestTerrain));
                Assert.That(result.InitialSurface, Is.EqualTo(TerrainSurface.Fairway));
                Assert.That(result.ContactSurface, Is.EqualTo(terrain.Sample(contact.Position.X, contact.Position.Z)?.Surface));
                Assert.That(result.GroundEntrySurface, Is.EqualTo(terrain.Sample(direct.Initial.Position.X, direct.Initial.Position.Z)?.Surface));
                Assert.That(result.FinalSurface, Is.EqualTo(terrain.Sample(0, expectedZ)?.Surface));
                Assert.That(result.CarryDistance, Is.EqualTo(contact.Position.Z));
                Assert.That(result.Run.Z, Is.EqualTo(direct.FinalStop.Position.Z - contact.Position.Z));
                Assert.That(result.TotalDisplacement.Z, Is.EqualTo(direct.FinalStop.Position.Z));
                Assert.That(result.Settings, Is.SameAs(Settings));
                Assert.That(result.Settings.EvidenceLevel, Is.EqualTo("L0"));
            }
            Assert.That(summary.Segments, Is.Empty);
            Assert.That(trace.AccelerationEvaluations, Is.EqualTo(summary.AccelerationEvaluations));
            Assert.That(sim.Simulate(initial).FinalStop, Is.EqualTo(summary.FinalStop));
            CheckTrajectory(trace);
            Assert.Throws<InvalidOperationException>(() => summary.EvaluateForPlayback(0));
#if !UNITY_5_3_OR_NEWER
            if (Environment.GetEnvironmentVariable("GSL_SHOT_BENCH") == "1")
            {
                // Same-host comparison on an infinite plane, matching Step 2.7's original scope.
                var plane = new ShotSimulator(Settings);
                Measure(speed, "direct", () => Direct(initial, flight, out _, out _).FinalStop);
                foreach (var mode in new[] {ShotRecording.Summary, ShotRecording.Trajectory})
                {
                    var example = plane.Simulate(initial, mode);
                    int samples = example.Segments.Sum(segment => segment.Samples.Count);
                    TestContext.WriteLine($"COUNTS {speed} {mode} {example.AccelerationEvaluations} {samples}");
                    Measure(speed, mode.ToString(), () => plane.Simulate(initial, mode).FinalStop);
                }
            }
#endif
        }

        private static void CheckTrajectory(ShotResult shot)
        {
            var ground = shot.GroundMotion;
            Assert.That(shot.Segments.Count(s => s.Phase == ShotPhase.Sliding), Is.EqualTo(ground.SlideDuration > 0 ? 1 : 0));
            Assert.That(shot.Segments.Count(s => s.Phase == ShotPhase.Rolling), Is.EqualTo(ground.RollDuration > 0 ? 1 : 0));
            Assert.That(shot.Segments.Count(s => s.Phase == ShotPhase.SpinOnly), Is.EqualTo(ground.SpinOnlyDuration > 0 ? 1 : 0));
            double previousTime = shot.Initial.Time;
            var previousPosition = shot.Initial.Position;
            foreach (var segment in shot.Segments)
            {
                Assert.That(segment.Start.Time, Is.EqualTo(previousTime));
                Assert.That(segment.Start.Position, Is.EqualTo(previousPosition));
                Assert.That(shot.EvaluateForPlayback(segment.Start.Time), Is.EqualTo(segment.Start));
                for (int i = 1; i < segment.Samples.Count; i++)
                {
                    var a = segment.Samples[i - 1];
                    var b = segment.Samples[i];
                    Assert.That(b.Time, Is.GreaterThan(a.Time));
                    Assert.That(b.Position.Y, Is.GreaterThanOrEqualTo(shot.GroundHeight + R));
                }
                previousTime = segment.End.Time;
                previousPosition = segment.End.Position;
            }
            Assert.That(shot.Segments.Last().Phase, Is.EqualTo(ShotPhase.Rest));
            Assert.That(shot.Segments.Last().End, Is.EqualTo(shot.FinalStop));
            Assert.That(shot.EvaluateForPlayback(shot.FinalStop.Time + 1), Is.EqualTo(shot.FinalStop));
            var flight = shot.Segments.SingleOrDefault(s => s.Phase == ShotPhase.Flight);
            bool hasFlight = shot.FirstContact.HasValue && shot.FirstContact.Value.Time > shot.Initial.Time;
            Assert.That(flight != null, Is.EqualTo(hasFlight));
            if (hasFlight) Assert.That(flight.End, Is.EqualTo(shot.FirstContact.Value));
            var rebounds = shot.Segments.Where(s => s.Phase == ShotPhase.Bounce).ToArray();
            Assert.That(rebounds.Length, Is.EqualTo(Math.Max(0, shot.Impacts.Count - 1)));
            for (int i = 0; i < shot.Impacts.Count; i++)
            {
                var impact = shot.Impacts[i];
                Assert.That(i == 0 ? shot.FirstContact.Value : rebounds[i - 1].End, Is.EqualTo(impact.Before));
                Assert.That(impact.Before.Time, Is.EqualTo(impact.After.Time));
                Assert.That(impact.Before.Position, Is.EqualTo(impact.After.Position));
                if (i < rebounds.Length)
                    Assert.That(rebounds[i].Start, Is.EqualTo(impact.After));
            }
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(5)]
        [TestCase(10)]
        public void PuttsShareGroundResultWithoutInventingLanding(double target)
        {
            var terrain = new FlatTestTerrain();
            var sim = new ShotSimulator(Settings, terrain);
            double speed = Math.Sqrt(1.2 * target);
            foreach (PuttingSpin spin in new[] {PuttingSpin.PureRolling, PuttingSpin.NoSpin})
            {
                var direct = PuttingModel.ToRest(terrain.Start, speed, 0, spin, Settings.Ground);
                foreach (ShotRecording mode in new[] {ShotRecording.Summary, ShotRecording.Trajectory})
                {
                    var result = sim.Putt(terrain.Start, speed, 0, spin, mode);
                    Assert.That(result.FirstContact, Is.Null);
                    Assert.That(result.Impacts, Is.Empty);
                    Assert.That(result.ContactSurface, Is.Null);
                    Assert.That(result.AccelerationEvaluations, Is.Zero);
                    Assert.That(result.Carry, Is.EqualTo(Vector3d.Zero));
                    Assert.That(result.Run, Is.EqualTo(result.TotalDisplacement));
                    Assert.That(result.FinalStop, Is.EqualTo(direct.FinalStop));
                    if (spin == PuttingSpin.PureRolling)
                        Assert.That(result.Run.Z, Is.EqualTo(target).Within(1e-9));
                    if (mode == ShotRecording.Trajectory)
                    {
                        CheckTrajectory(result);
                        double t = direct.TotalDuration / 2;
                        Assert.That(result.EvaluateForPlayback(t), Is.EqualTo(direct.Evaluate(t)));
                    }
                }
            }
        }

        [TestCase(0, 0)]
        [TestCase(300, 0)]
        [TestCase(0, 300)]
        [TestCase(0, -300)]
        public void AirPlaybackUsesOnlyAcceptedSamples(double wx, double wy)
        {
            var sim = new ShotSimulator(Settings);
            var s = new BallState(3, new Vector3d(4, 2, -1), new Vector3d(0, 3, 8), new Vector3d(wx, wy, 0));
            var r = sim.Simulate(s, ShotRecording.Trajectory);
            var arc = r.Segments[0];
            var at = arc.Samples[1];
            Assert.That(arc.Phase, Is.EqualTo(ShotPhase.Flight));
            Assert.That(at.Time, Is.EqualTo(3 + Settings.StepSize));
            Assert.That(at, Is.EqualTo(new AerodynamicFlight(Settings.Air).EvaluateFreeFlight(s, Settings.StepSize, Settings.StepSize)));
            Assert.That(r.EvaluateForPlayback(at.Time), Is.EqualTo(at));
            double mid = (s.Time + at.Time) / 2;
            Assert.That((r.EvaluateForPlayback(mid).Position - (s.Position + at.Position) * 0.5).Length, Is.LessThan(1e-12));
            Assert.That(r.ElapsedTime, Is.EqualTo(r.FinalStop.Time - 3));
            Assert.That(r.Status, Is.EqualTo(ShotStatus.RestOnInfinitePlane));
            CheckTrajectory(r);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SlidingTurnCanLeaveAndReenterTerrain(bool xAxis)
        {
            var sim = new ShotSimulator(Settings, new FlatTestTerrain());
            var p = xAxis ? new Vector3d(14.9, R, 0) : new Vector3d(0, R, 34.9);
            var v = xAxis ? new Vector3d(1, 0, 0) : new Vector3d(0, 0, 1);
            var w = xAxis ? new Vector3d(0, 0, 10 / R) : new Vector3d(-10 / R, 0, 0);
            var s = new BallState(2, p, v, w);
            foreach (var mode in new[] {ShotRecording.Summary, ShotRecording.Trajectory})
            {
                var r = sim.Simulate(s, mode);
                Assert.That(r.FirstContact, Is.Null);
                Assert.That(r.AccelerationEvaluations, Is.Zero);
                Assert.That(r.FinalSurface.HasValue, Is.True);
                Assert.That(r.Status, Is.EqualTo(ShotStatus.PathLeftTestTerrain));
                Assert.That(xAxis ? r.Run.X : r.Run.Z, Is.LessThan(0));
                if (mode == ShotRecording.Trajectory) CheckTrajectory(r);
            }
        }

        [Test]
        public void AirSamplesDetectExcursionBetweenInBoundsEvents()
        {
            var terrain = new FlatTestTerrain();
            var settings = new ShotSettings(Settings.Air, Settings.Bounce, new GroundMotionParameters(0.25, 10, 20), 0.01);
            var sim = new ShotSimulator(settings, terrain);
            var s = new BallState(0, new Vector3d(14.99, R, -4), new Vector3d(0.2, 5, 10), new Vector3d(0, -600, 0));
            var r = sim.Simulate(s, ShotRecording.Trajectory);
            Assert.That(r.Segments[0].Samples.Any(p => !terrain.Contains(p.Position.X, p.Position.Z)), Is.True);
            Assert.That(r.ContactSurface.HasValue && r.GroundEntrySurface.HasValue && r.FinalSurface.HasValue, Is.True);
            Assert.That(sim.Simulate(s).Status, Is.EqualTo(ShotStatus.PathLeftTestTerrain));
        }

        [TestCase(0)]
        [TestCase(-20)]
        public void RestAndSpinOnlyOnClosedBoundary(double wy)
        {
            var sim = new ShotSimulator(Settings, new FlatTestTerrain());
            var s = new BallState(4, new Vector3d(15, R, 35), Vector3d.Zero, new Vector3d(0, wy, 0));
            var r = sim.Simulate(s, ShotRecording.Trajectory);
            Assert.That(r.Segments.Select(p => p.Phase), Is.EqualTo(wy == 0 ? new[] {ShotPhase.Rest} :
                        new[] {ShotPhase.SpinOnly, ShotPhase.Rest}));
            Assert.That(r.Status, Is.EqualTo(ShotStatus.RestWithinTestTerrain));
            Assert.That(r.FinalStop.Time, Is.EqualTo(4 + Math.Abs(wy) / 20));
            Assert.That(r.TotalDisplacement, Is.EqualTo(Vector3d.Zero));
            CheckTrajectory(r);
        }

        [Test]
        public void ImmediateImpactHasNoZeroLengthAirSegment()
        {
            var s = new BallState(2, new Vector3d(0, R, 0), new Vector3d(1, -0.2, 0), Vector3d.Zero);
            var r = new ShotSimulator(Settings).Simulate(s, ShotRecording.Trajectory);
            Assert.That(r.FirstContact.Value, Is.EqualTo(s));
            Assert.That(r.Impacts.Count, Is.EqualTo(1));
            Assert.That(r.Segments.Any(p => p.Phase == ShotPhase.Flight || p.Phase == ShotPhase.Bounce), Is.False);
            Assert.That(r.EvaluateForPlayback(2), Is.EqualTo(r.GroundEntry));
            Assert.That(r.AccelerationEvaluations, Is.Zero);
            CheckTrajectory(r);
        }

        [Test]
        public void ResultCollectionsAreReadOnly()
        {
            var r = new ShotSimulator(Settings).Simulate(Launch(5, 20, 1000), ShotRecording.Trajectory);
            Assert.Throws<NotSupportedException>(() => ((IList<ShotSegment>)r.Segments).Clear());
            Assert.Throws<NotSupportedException>(() => ((IList<BallState>)r.Segments[0].Samples).Clear());
            Assert.Throws<NotSupportedException>(() => ((IList<ImpactResult>)r.Impacts).Clear());
        }

        [Test]
        public void InvalidInputsAndCalculationLimitsFail()
        {
            var terrain = new FlatTestTerrain();
            var sim = new ShotSimulator(Settings, terrain);
            var s = Launch(5, 20, 1000);
            Assert.Throws<ArgumentNullException>(() => new ShotSimulator(null));
            Assert.Throws<ArgumentNullException>(() => new ShotSettings(Settings.Air, null, Settings.Ground, 0.01));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ShotSettings(Settings.Air, Settings.Bounce, Settings.Ground, double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => sim.Simulate(default));
            Assert.Throws<ArgumentOutOfRangeException>(() => sim.Simulate(s, (ShotRecording)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => sim.Putt((16, 0, 0), 1, 0, PuttingSpin.NoSpin));
            Assert.Throws<ArgumentOutOfRangeException>(() => sim.Putt((0, 2, 0), 1, 0, PuttingSpin.NoSpin));
            var limit = new ShotSettings(default, new BounceParameters(1, 0, 0, 1), Settings.Ground, 0.01);
            Assert.Throws<InvalidOperationException>(() => new ShotSimulator(limit).Simulate(s, ShotRecording.Trajectory));
        }

#if !UNITY_5_3_OR_NEWER
        private static void Measure(double speed, string mode, Func<BallState> run)
        {
            const int runs = 100;
            for (int i = 0; i < runs; i++) run();
            var times = new double[7];
            var bytes = new long[7];
            double checksum = 0;
            for (int i = 0; i < times.Length; i++)
            {
                long allocated = GC.GetAllocatedBytesForCurrentThread();
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                for (int n = 0; n < runs; n++) checksum += run().Position.Z;
                times[i] = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds / runs;
                bytes[i] = (GC.GetAllocatedBytesForCurrentThread() - allocated) / runs;
            }
            Assert.That(checksum, Is.GreaterThan(0));
            Array.Sort(times);
            Array.Sort(bytes);
            TestContext.WriteLine(FormattableString.Invariant($"MEASURE {speed} {mode} {times[3]:F3} {bytes[3]}"));
        }
#endif
    }
}
