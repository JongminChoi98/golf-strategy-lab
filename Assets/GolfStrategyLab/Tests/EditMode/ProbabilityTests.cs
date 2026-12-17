using System;
using System.Linq;
using System.Threading;
using GolfStrategyLab.Simulation.Core.Terrain;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Core.Tests
{
    public class ProbabilityTests
    {
        private static readonly FlatTestTerrain Terrain = new FlatTestTerrain(true);
        private static readonly SurfaceProfile Profile = SurfaceProfile.DevelopmentL0;
        private static readonly ShotSimulator Simulator = Create(BounceParameters.DevelopmentL0);

        private static ShotSimulator Create(BounceParameters bounce) => new ShotSimulator(
            new ShotSettings(AerodynamicParameters.DevelopmentL0, bounce, GroundMotionParameters.DevelopmentL0, .01), Terrain);

        private static ShotInput Input(LieType lie = LieType.Fairway, ShotType shot = ShotType.Pitch,
                                       double power = .75, double aim = 0) =>
            new ShotInput(lie, shot, Terrain.RepresentativeStart(lie), aim, power);

        [Test]
        public void SplitMix64KnownStreamAndTruncation()
        {
            var random = new RandomSampler(0);
            Assert.That(random.NextUInt64(), Is.EqualTo(0xe220a8397b1dcdafUL));
            Assert.That(random.NextUInt64(), Is.EqualTo(0x6e789e6aa1b965f4UL));
            Assert.That(random.NextUInt64(), Is.EqualTo(0x06c45d188009454fUL));
            const int n = 100000;
            double sum = 0, sum2 = 0, max = 0, product = 0, previous = 0;
            for (int i = 0; i < n; i++)
            {
                double z = random.TruncatedNormal();
                max = Math.Max(max, Math.Abs(z));
                sum += z;
                sum2 += z * z;
                product += z * previous;
                previous = z;
            }
            Assert.That(max, Is.InRange(2.97, 3.0));
            Assert.That(sum / n, Is.EqualTo(0).Within(.012));
            Assert.That(sum2 / n, Is.EqualTo(.973337).Within(.015));
            Assert.That(product / n, Is.EqualTo(0).Within(.012));
        }

        [Test]
        public void ScalesApplyToIndependentLaunchVariablesAndRotateTheSpinAxis()
        {
            var input = Input(LieType.BareGround, ShotType.BumpAndRun, 1, .24);
            var normal = input.Launch();
            foreach (var pair in new[] { (VariationProfile.Narrow, .5), (VariationProfile.Standard, 1d), (VariationProfile.Wide, 2d) })
            {
                var model = new PlayerModel(input, pair.Item1);
                var actual = new RandomSampler(77);
                var draws = new RandomSampler(77);
                double scale = pair.Item2;
                bool higher = false, lower = false;
                for (int i = 0; i < 100; i++)
                {
                    var sample = model.Sample(actual);
                    double speed = normal.BallSpeed * (1 + .1 * scale * draws.TruncatedNormal());
                    double heading = normal.Heading + Math.PI / 60 * scale * draws.TruncatedNormal();
                    double angle = normal.Elevation + Math.PI / 90 * scale * draws.TruncatedNormal();
                    double spin = normal.Initial.AngularVelocity.Length * (1 + .15 * scale * draws.TruncatedNormal());
                    Assert.That(sample.BallSpeed, Is.EqualTo(speed).Within(1e-12));
                    Assert.That(sample.Heading, Is.EqualTo(heading).Within(1e-12));
                    Assert.That(sample.Elevation, Is.EqualTo(angle).Within(1e-12));
                    Assert.That(angle, Is.InRange(.01, Math.PI / 2));
                    Assert.That(sample.Initial.Velocity.Length, Is.EqualTo(speed).Within(1e-12));
                    Assert.That(sample.Initial.AngularVelocity.X, Is.EqualTo(-Math.Cos(heading) * spin).Within(1e-11));
                    Assert.That(sample.Initial.AngularVelocity.Z, Is.EqualTo(Math.Sin(heading) * spin).Within(1e-11));
                    higher |= speed > normal.BallSpeed;
                    lower |= speed < normal.BallSpeed;
                }
                Assert.That(higher && lower && input.Strength == 1, Is.True);
            }
        }

        [TestCaseSource(typeof(SurfaceShotTests), nameof(SurfaceShotTests.Combinations))]
        public void AllCombinationsPreserveDeterminismAndAccountForEachShot(LieType lie, ShotType shot)
        {
            var input = Input(lie, shot);
            var deterministic = Simulator.Simulate(input, Profile);
            var fixedRun = new MonteCarlo(Simulator, Profile, input, VariationProfile.NoVariation, 2, 4).Run();
            foreach (var trial in fixedRun.Trials)
            {
                Assert.That(trial.Launch.Value.Initial, Is.EqualTo(deterministic.Initial));
                Assert.That(trial.Stop, Is.EqualTo(deterministic.FinalStop.Position));
                Assert.That(trial.Run, Is.EqualTo(deterministic.Run.Length));
            }
            Assert.That(fixedRun.Statistics.TotalDeviation, Is.Zero);
            var request = new MonteCarlo(Simulator, Profile, input, VariationProfile.Wide, 41, 100);
            var result = request.Run();
            Assert.That(result.Trials, Is.EqualTo(request.Run().Trials));
            Assert.That(result.Request.Surfaces, Is.SameAs(Profile));
            Assert.That(result.Request.Terrain, Is.SameAs(Terrain));
            Assert.That(result.Completed, Is.EqualTo(request.Requested));
            Assert.That(result.Statistics.Failed, Is.Zero);
            foreach (var trial in result.Trials)
            {
                var state = trial.Launch.Value.Initial;
                var direct = Simulator.SimulateOnSurfaces(state, Profile);
                Assert.That(trial.Stop, Is.EqualTo(direct.FinalStop.Position));
                Assert.That(trial.ContactSurface, Is.EqualTo(direct.ContactSurface));
                Assert.That(trial.FinalSurface, Is.EqualTo(Terrain.Sample(trial.Stop.Value.X, trial.Stop.Value.Z)?.Surface));
                Assert.That(trial.Status == TrialStatus.Stopped, Is.EqualTo(direct.Status == ShotStatus.RestWithinTestTerrain));
                Assert.That(trial.Total, Is.EqualTo(direct.TotalDisplacement.Length));
                if (shot == ShotType.Putting)
                {
                    Assert.That(state.Velocity.Y, Is.Zero);
                    Assert.That(state.AngularVelocity.X, Is.EqualTo(state.Velocity.Z / GolfEquipmentSpecs.BallRadius).Within(1e-12));
                    Assert.That(state.AngularVelocity.Z, Is.EqualTo(-state.Velocity.X / GolfEquipmentSpecs.BallRadius).Within(1e-12));
                    Assert.That(trial.Carry, Is.Zero);
                }
            }
            var still = new MonteCarlo(Simulator, Profile, Input(lie, shot, 0), VariationProfile.Wide, 41, 4).Run();
            foreach (var trial in still.Trials)
            {
                Assert.That(trial.Launch.Value.Initial.Velocity, Is.EqualTo(Vector3d.Zero));
                Assert.That(trial.Launch.Value.Initial.AngularVelocity, Is.EqualTo(Vector3d.Zero));
                Assert.That(trial.Total, Is.Zero);
            }
        }

        [TestCase(100)]
        [TestCase(101)]
        public void IndependentRecountUsesAllAttemptsForRatesAndOnlyInRangeForDistances(int n)
        {
            var input = Input(LieType.BareGround, ShotType.Pitch, 1, Math.PI / 6);
            var result = new MonteCarlo(Simulator, Profile, input, VariationProfile.Wide, 7, n).Run();
            var stats = result.Statistics;
            var stops = result.Trials.Where(t => t.Status == TrialStatus.Stopped).ToArray();
            Assert.That(stats.Stopped, Is.EqualTo(stops.Length));
            Assert.That(stats.Outside, Is.InRange(1, n - 1));
            Assert.That(stats.Failed, Is.Zero);
            Assert.That(stats.Outside + stats.Failed + stats.Stopped, Is.EqualTo(n));
            Assert.That(stats.OutsideRate, Is.EqualTo((n - stops.Length) / (double)n));
            foreach (TerrainSurface surface in Enum.GetValues(typeof(TerrainSurface)))
            {
                int count = stops.Count(s => s.FinalSurface == surface);
                Assert.That(stats.StopsOn(surface), Is.EqualTo(count));
                Assert.That(stats.RateOn(surface), Is.EqualTo(count / (double)n));
            }
            var distances = stops.Select(t => new Vector3d(t.Stop.Value.X - Terrain.Hole.X, 0,
                t.Stop.Value.Z - Terrain.Hole.Z).Length).OrderBy(d => d).ToArray();
            double median = distances[distances.Length / 2];
            if (distances.Length % 2 == 0) median = (median + distances[distances.Length / 2 - 1]) / 2;
            Assert.That(stats.MedianRemaining, Is.EqualTo(median).Within(1e-12));
            Assert.That(stats.MeanRemaining, Is.EqualTo(distances.Average()).Within(1e-12));
            CheckSpread(stops.Select(t => t.Carry.Value).ToArray(), stats.MeanCarry, stats.CarryDeviation);
            CheckSpread(stops.Select(t => t.Total.Value).ToArray(), stats.MeanTotal, stats.TotalDeviation);
        }

        private static void CheckSpread(double[] values, double? mean, double? deviation)
        {
            double average = values.Average();
            Assert.That(mean, Is.EqualTo(average).Within(1e-12));
            Assert.That(deviation, Is.EqualTo(Math.Sqrt(values.Average(v => Math.Pow(v - average, 2)))).Within(1e-12));
        }

        [Test]
        public void OutsideAndPhysicsFailuresRemainInTheDenominatorWithNoFalseStops()
        {
            var outside = new MonteCarlo(Simulator, Profile, Input(LieType.BareGround, ShotType.Pitch, 1, Math.PI / 6),
                VariationProfile.NoVariation, 9, 5).Run();
            Assert.That(outside.Statistics.OutsideRate, Is.EqualTo(1));
            Assert.That(outside.Statistics.MeanRemaining, Is.Null);
            Assert.That(outside.Statistics.MedianRemaining, Is.Null);
            Assert.That(outside.Statistics.MeanTotal, Is.Null);
            var limited = Create(new BounceParameters(.4, .3, 0, 1));
            var failed = new MonteCarlo(limited, Profile, Input(), VariationProfile.Standard, 9, 5).Run();
            Assert.That(failed.Completed, Is.EqualTo(5));
            Assert.That(failed.Statistics.FailureRate, Is.EqualTo(1));
            Assert.That(failed.Statistics.MeanCarry, Is.Null);
            Assert.That(failed.Statistics.TotalDeviation, Is.Null);
            Assert.That(failed.Trials.All(t => t.Launch.HasValue && t.Failure != null && !t.Stop.HasValue), Is.True);
        }

        [Test]
        public void CancellationNeverPublishesPartialResultsOrConsumesTheNextRun()
        {
            var run = new MonteCarlo(Simulator, Profile, Input(), VariationProfile.Standard, 42);
            Assert.That(run.Requested, Is.EqualTo(1000));
            using (var cancel = new CancellationTokenSource())
            {
                int completed = 0;
                Assert.Throws<OperationCanceledException>(() => run.Run(cancel.Token, i =>
                {
                    completed = i;
                    if (i == 3) cancel.Cancel();
                }));
                Assert.That(completed, Is.EqualTo(3));
            }
            var result = run.Run();
            var prefix = new MonteCarlo(Simulator, Profile, Input(), VariationProfile.Standard, 42, 5).Run();
            Assert.That(result.Trials.Take(5), Is.EqualTo(prefix.Trials));
            Assert.That(new MonteCarlo(Simulator, Profile, Input(), VariationProfile.Standard, 43, 5).Run().Trials[0].Launch,
                Is.Not.EqualTo(result.Trials[0].Launch));
            Assert.That(result.Trials[0].Launch.Value, Is.Not.EqualTo(result.Trials[1].Launch.Value));
        }

        [Test]
        public void StickingLobEntersRollingWithoutAResidualSubUlpSlide()
        {
            // Rough/Lob, 75%, Wide, seed 41. The same input failed even outside the sampler.
            const double heading = -.11194008295848495;
            const double spin = 257.914264423321;
            var state = new BallState(0, new Vector3d(7, GolfEquipmentSpecs.BallRadius, 2),
                LaunchVelocity.FromAngles(4.299766906751577, .9816750066236875, heading),
                new Vector3d(-Math.Cos(heading) * spin, 0, Math.Sin(heading) * spin));
            var shot = Simulator.SimulateOnSurfaces(state, Profile, ShotRecording.Trajectory);
            var last = shot.Impacts.Last();
            Assert.That(last.TangentialImpulse.Length, Is.LessThan(last.AppliedProperties.ImpactFriction * last.NormalImpulse));
            Assert.That(last.SlipAfter.Length, Is.LessThan(1e-14));
            Assert.That(shot.GroundMotion.SlideDuration, Is.Zero);
            Assert.That(shot.GroundEntry.AngularVelocity, Is.EqualTo(last.After.AngularVelocity));
            Assert.That(shot.FinalStop.Time, Is.GreaterThan(shot.GroundEntry.Time));
            Assert.That(Simulator.SimulateOnSurfaces(state, Profile).FinalStop, Is.EqualTo(shot.FinalStop));
            // A tiny real slip from an arbitrary input has no sticking provenance and must still fail.
            var tiny = new BallState(1, state.Position, new Vector3d(1e-18, 0, 0), Vector3d.Zero);
            Assert.Throws<ArithmeticException>(() => Simulator.SimulateOnSurfaces(tiny, Profile));
        }

        [Test]
        public void WidePitchLeavesGreenOnceWithoutRevisitingTheRoundedExit()
        {
            var model = new PlayerModel(Input(), VariationProfile.Wide);
            var random = new RandomSampler(2026);
            for (int i = 0; i < 4264; i++) model.Sample(random);
            var launch = model.Sample(random);
            Assert.That(launch.BallSpeed, Is.EqualTo(8.35044553485958).Within(1e-12));
            var shot = Simulator.SimulateOnSurfaces(launch.Initial, Profile, ShotRecording.Trajectory);
            var sections = shot.GroundMotion.Sections.Where(s => s.Phase == ShotPhase.Rolling).ToArray();
            Assert.That(sections.Select(s => s.Surface), Is.EqualTo(new[]
                { TerrainSurface.Fairway, TerrainSurface.Green, TerrainSurface.Rough }));
            Assert.That(sections[1].End, Is.EqualTo(sections[2].Start));
            Assert.That(sections[2].Start.Position.Z, Is.EqualTo(27.998001145272028).Within(1e-8));
            Assert.That(shot.FinalSurface, Is.EqualTo(TerrainSurface.Rough));
            Assert.That(shot.FinalStop, Is.EqualTo(Simulator.SimulateOnSurfaces(launch.Initial, Profile).FinalStop));
        }

        [Test]
        public void InvalidRequestsFailBeforeDrawing()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MonteCarlo(Simulator, Profile, Input(), (VariationProfile)4, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MonteCarlo(Simulator, Profile, Input(), VariationProfile.Wide, 1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MonteCarlo(Simulator, Profile, Input(), VariationProfile.Wide, 1, 5001));
            Assert.Throws<ArgumentNullException>(() => new MonteCarlo(Simulator, null, Input(), VariationProfile.Wide, 1));
            Assert.Throws<ArgumentNullException>(() => new MonteCarlo(Simulator, Profile, null, VariationProfile.Wide, 1));
            Assert.Throws<ArgumentException>(() => new MonteCarlo(Simulator, Profile,
                new ShotInput(LieType.Rough, ShotType.Lob, Terrain.Start, 0, 1), VariationProfile.Wide, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Input(aim: double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => Input(power: double.PositiveInfinity));
        }
    }
}
