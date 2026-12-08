using System;
using System.Diagnostics;
using GolfStrategyLab.Simulation.Core;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Tests
{
    public class GroundMotionShotTests
    {
        private static readonly GroundMotionParameters L0 = GroundMotionParameters.DevelopmentL0;
        private static readonly AerodynamicFlight Air = new AerodynamicFlight(AerodynamicParameters.DevelopmentL0);

        [TestCase(5, 20, 1000, 2)]
        [TestCase(15, 30, 3000, 4)]
        [TestCase(30, 50, 6000, 5)]
        public void SyntheticBackspinShotsReachRest(double speed, double angle, double rpm, int expectedImpacts)
        {
            var launch = new BallState(0, new Vector3d(0, GolfEquipmentSpecs.BallRadius, 0),
                LaunchVelocity.FromAngles(speed, angle * Math.PI / 180, 0), new Vector3d(-rpm * (2 * Math.PI / 60), 0, 0));
            var shot = Simulate(launch, 0.01);
            var fine = Simulate(launch, 0.0025);
            var motion = shot.ground;
            var stop = motion.FinalStop;
            var postLanding = stop.Position - shot.landing.Position;
            var fromLaunch = stop.Position - launch.Position;
            Assert.That(shot.bounce.Impacts.Count, Is.EqualTo(expectedImpacts));
            Assert.That(fine.bounce.Impacts.Count, Is.EqualTo(expectedImpacts));
            Assert.That(motion.Initial, Is.EqualTo(shot.bounce.GroundEntry));
            Assert.That(stop.Velocity, Is.EqualTo(Vector3d.Zero));
            Assert.That(stop.AngularVelocity, Is.EqualTo(Vector3d.Zero));
            Assert.That(stop.Position.Y, Is.EqualTo(GolfEquipmentSpecs.BallRadius));
            Assert.That((motion.Initial.Position + motion.SlideDisplacement + motion.RollDisplacement - stop.Position).Length,
                        Is.LessThan(1e-11));
            Assert.That(Simulate(launch, 0.01).ground.FinalStop, Is.EqualTo(stop));
            double dp = (fine.ground.FinalStop.Position - stop.Position).Length;
            double dt = Math.Abs(fine.ground.FinalStop.Time - stop.Time);
            Assert.That(dp, Is.LessThan(1e-3));
            Assert.That(dt, Is.LessThan(1e-4));
            TestContext.WriteLine(FormattableString.Invariant($"GROUND {speed} {shot.landing.Position.Z:G12} {expectedImpacts} {motion.Initial.Position.Z:G12} {motion.SlideDisplacement.Z:G12} {motion.RollDisplacement.Z:G12} {postLanding.Z:G12} {fromLaunch.Z:G12} {stop.Time:G12} {dp:E5} {dt:E5} {motion.SlideDuration:G12} {motion.RollDuration:G12}"));
            foreach (var p in new[] {new GroundMotionParameters(0.20, 0.60, 20), new GroundMotionParameters(0.30, 0.60, 20),
                                     new GroundMotionParameters(0.25, 0.48, 20), new GroundMotionParameters(0.25, 0.72, 20)})
            {
                var variant = GroundMotionModel.ToRest(motion.Initial, 0, p);
                TestContext.WriteLine(FormattableString.Invariant($"SENS {speed} {p.SlidingFriction} {p.RollingDeceleration} {variant.FinalStop.Position.Z:F8} {variant.FinalStop.Time:F8}"));
            }
            if (Environment.GetEnvironmentVariable("GSL_GROUND_BENCH") == "1")
                Measure(launch, speed);
        }

        private static (BallState landing, BounceResult bounce, GroundMotionResult ground) Simulate(BallState launch, double h)
        {
            var landing = Air.FirstGroundContact(launch, 0, h).State;
            var bounce = BounceModel.ToGroundEntry(landing, 0, BounceParameters.DevelopmentL0, Air, h);
            return (landing, bounce, GroundMotionModel.ToRest(bounce.GroundEntry, 0, L0));
        }

        private static void Measure(BallState launch, double speed)
        {
            const int runs = 100;
            for (int i = 0; i < runs; i++)
                Simulate(launch, 0.01);
            var batches = new double[7];
            double checksum = 0;
            for (int batch = 0; batch < batches.Length; batch++)
            {
                var timer = Stopwatch.StartNew();
                for (int i = 0; i < runs; i++)
                    checksum += Simulate(launch, 0.01).ground.FinalStop.Position.Z;
                timer.Stop();
                batches[batch] = timer.Elapsed.TotalMilliseconds * 1000 / runs;
            }
            Assert.That(checksum, Is.GreaterThan(0));
            Array.Sort(batches);
            TestContext.WriteLine(FormattableString.Invariant($"COST {speed} {batches[3]:F3}"));
        }
    }
}
