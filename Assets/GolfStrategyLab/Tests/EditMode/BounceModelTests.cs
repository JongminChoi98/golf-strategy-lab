using System;
using GolfStrategyLab.Simulation.Core;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Tests
{
    public class BounceModelTests
    {
        private const double R = GolfEquipmentSpecs.BallRadius;
        private static readonly BounceParameters L0 = BounceParameters.DevelopmentL0;
        private static readonly AerodynamicFlight Vacuum = new AerodynamicFlight(default);
        private static readonly AerodynamicFlight Air = new AerodynamicFlight(AerodynamicParameters.DevelopmentL0);

        private static BallState Contact(double vy, double time = 4) =>
            new BallState(time, new Vector3d(1, R, 2), new Vector3d(2, vy, 3), new Vector3d(4, 5, 6));

        [Test]
        public void ExistingGroundContactEntersWithNoImpulse()
        {
            var s = Contact(0);
            var result = BounceModel.ToGroundEntry(s, 0, L0, Air, 0.01);
            Assert.That(result.Impacts.Count, Is.Zero);
            Assert.That(result.GroundEntry, Is.EqualTo(s));
            Assert.That(result.ElapsedTime, Is.Zero);
            Assert.That(result.OmittedVerticalEnergy, Is.Zero);
        }

        [TestCase(0, 0)]
        [TestCase(0.5, 0.5)]
        public void ThresholdIsInclusiveAndDiscardsOnlyVerticalEnergy(double e, double threshold)
        {
            var result = BounceModel.ToGroundEntry(Contact(-1), 0, new BounceParameters(e, 0, threshold, 1), Air, 0.01);
            Assert.That(result.Impacts.Count, Is.EqualTo(1));
            var last = result.Impacts[0].After;
            var entry = result.GroundEntry;
            Assert.That(last.Velocity.Y, Is.EqualTo(e));
            Assert.That(entry.Velocity, Is.EqualTo(new Vector3d(last.Velocity.X, 0, last.Velocity.Z)));
            Assert.That(entry.AngularVelocity, Is.EqualTo(last.AngularVelocity));
            Assert.That(entry.Position, Is.EqualTo(last.Position));
            Assert.That(entry.Time, Is.EqualTo(last.Time));
            Assert.That(result.OmittedVerticalEnergy, Is.EqualTo(0.5 * GolfEquipmentSpecs.BallMass * e * e));
        }

        [Test]
        public void GravityOnlyReboundSequenceMatchesIndependentSolution()
        {
            var initial = Contact(-8);
            var result = BounceModel.ToGroundEntry(initial, 0, new BounceParameters(0.5, 0, 0.51, 4), Vacuum, 0.01);
            Assert.That(result.Impacts.Count, Is.EqualTo(4));
            for (int i = 0; i < result.Impacts.Count; i++)
            {
                var rebound = result.Impacts[i].After;
                double up = 4 * Math.Pow(0.5, i);
                Assert.That(rebound.Velocity.Y, Is.EqualTo(up).Within(1e-8));
                if (i + 1 == result.Impacts.Count) continue;
                var next = result.Impacts[i + 1].Before;
                double duration = 2 * up / 9.81;
                var apex = Vacuum.EvaluateFreeFlight(rebound, up / 9.81, 0.01);
                Assert.That(apex.Position.Y - R, Is.EqualTo(up * up / (2 * 9.81)).Within(1e-8));
                Assert.That(next.Time - rebound.Time, Is.EqualTo(duration).Within(3e-9));
                Assert.That(next.Position.Z - rebound.Position.Z, Is.EqualTo(3 * duration).Within(1e-8));
                Assert.That(next.AngularVelocity, Is.EqualTo(rebound.AngularVelocity));
                TestContext.WriteLine(FormattableString.Invariant($"VAC {up} {apex.Position.Y - R:G12} {next.Time - rebound.Time:G12}"));
            }
            Assert.That(result.ElapsedTime, Is.EqualTo(14 / 9.81).Within(1e-8));
        }

        [Test]
        public void BudgetExhaustionAndFlightFailureAreNotGroundEntry()
        {
            var elastic = new BounceParameters(1, 0, 0.01, 3);
            Assert.Throws<InvalidOperationException>(() => BounceModel.ToGroundEntry(Contact(-1), 0, elastic, Vacuum, 0.01));
            Assert.Throws<InvalidOperationException>(() => BounceModel.ToGroundEntry(Contact(-4), 0, L0, Air, 1e-8));
            Assert.Throws<ArithmeticException>(() => BounceModel.ToGroundEntry(Contact(-4, 1e18), 0, L0, Air, 0.01));
        }

        [Test]
        public void InvalidContactCannotBypassValidationEvenAtZeroVerticalSpeed()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BounceModel.ToGroundEntry(Contact(0), 0, L0, Air, double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => BounceModel.ToGroundEntry(Contact(0), -1, L0, Air, 0.01));
            Assert.Throws<ArgumentOutOfRangeException>(() => BounceModel.ToGroundEntry(Contact(0), 1, L0, Air, 0.01));
            Assert.Throws<ArgumentOutOfRangeException>(() => BounceModel.ToGroundEntry(Contact(1), 0, L0, Air, 0.01));
            Assert.Throws<ArgumentNullException>(() => BounceModel.ToGroundEntry(Contact(0), 0, null, Air, 0.01));
            Assert.Throws<ArgumentNullException>(() => BounceModel.ToGroundEntry(Contact(0), 0, L0, null, 0.01));
        }

        [TestCase(5, 20, 1000)]
        [TestCase(15, 30, 3000)]
        [TestCase(30, 50, 6000)]
        public void SyntheticBackspinShotsConvergeThroughGroundEntry(double speed, double angle, double rpm)
        {
            var launch = new BallState(0, new Vector3d(0, R, 0),
                LaunchVelocity.FromAngles(speed, angle * Math.PI / 180, 0), new Vector3d(-rpm * (2 * Math.PI / 60), 0, 0));
            var land = Air.FirstGroundContact(launch, 0, 0.01).State;
            var fineLand = Air.FirstGroundContact(launch, 0, 0.0025).State;
            var result = BounceModel.ToGroundEntry(land, 0, L0, Air, 0.01);
            var fine = BounceModel.ToGroundEntry(fineLand, 0, L0, Air, 0.0025);
            var entry = result.GroundEntry;
            double dp = (entry.Position - fine.GroundEntry.Position).Length;
            double dv = (entry.Velocity - fine.GroundEntry.Velocity).Length;
            double dw = (entry.AngularVelocity - fine.GroundEntry.AngularVelocity).Length;
            double dt = Math.Abs(entry.Time - fine.GroundEntry.Time);
            Assert.That(result.Impacts.Count, Is.EqualTo(fine.Impacts.Count));
            Assert.That(dp, Is.LessThan(1e-3));
            Assert.That(dv, Is.LessThan(1e-3));
            Assert.That(dw, Is.LessThan(0.02));
            Assert.That(dt, Is.LessThan(1e-4));
            Assert.That(entry.Velocity.Y, Is.Zero);
            Assert.That(entry.Position.Y, Is.EqualTo(R));
            Assert.That(entry.AngularVelocity, Is.EqualTo(result.Impacts[result.Impacts.Count - 1].After.AngularVelocity));
            Assert.That(BounceModel.ToGroundEntry(land, 0, L0, Air, 0.01).GroundEntry, Is.EqualTo(entry));

            TestContext.WriteLine(FormattableString.Invariant($"SHOT {speed} {land.Position.Z:F7} {land.Time:F7} {entry.Position.Z:F7} {entry.Velocity.Z:F7} {entry.AngularVelocity.X:F7} {entry.Time:F7} {result.ElapsedTime:F7} {result.OmittedVerticalEnergy:E5} {dp:E4} {dv:E4} {dw:E4} {dt:E4}"));
            for (int i = 0; i < result.Impacts.Count; i++)
            {
                var hit = result.Impacts[i];
                var b = hit.Before;
                var a = hit.After;
                const double mass = GolfEquipmentSpecs.BallMass;
                double beforeEnergy = KineticEnergy(b);
                double afterEnergy = KineticEnergy(a);
                var jt = hit.TangentialImpulse;
                double impulseWork = hit.SlipBefore.X * jt.X + hit.SlipBefore.Z * jt.Z
                                   + (7d / (4 * mass)) * jt.LengthSquared
                                   - 0.5 * mass * (1 - L0.Restitution * L0.Restitution) * b.Velocity.Y * b.Velocity.Y;
                Assert.That(afterEnergy - beforeEnergy, Is.EqualTo(impulseWork).Within(1e-12));
                Assert.That(afterEnergy, Is.LessThanOrEqualTo(beforeEnergy + 1e-12));
                TestContext.WriteLine(FormattableString.Invariant($"ENERGY {speed} {i + 1} {beforeEnergy:F8} {afterEnergy:F8}"));
                double distance = 0, peak = 0, duration = 0;
                if (i + 1 < result.Impacts.Count)
                {
                    var next = result.Impacts[i + 1].Before;
                    Assert.That(next.AngularVelocity, Is.EqualTo(a.AngularVelocity));
                    duration = next.Time - a.Time;
                    distance = (next.Position - a.Position).Length;
                    peak = PeakRise(a, duration);
                }
                TestContext.WriteLine(FormattableString.Invariant($"HIT {speed} {i + 1} {b.Velocity.Y:F5} {b.Velocity.Z:F5} {b.AngularVelocity.X:F5} {a.Velocity.Y:F5} {a.Velocity.Z:F5} {a.AngularVelocity.X:F5} {distance:F6} {peak:F6} {duration:F6} {b.Position.Z:F6}"));
            }
            foreach (double threshold in new[] {0.15, 0.30, 0.60})
            {
                var p = new BounceParameters(0.4, 0.3, threshold, 32);
                var trial = BounceModel.ToGroundEntry(land, 0, p, Air, 0.01);
                TestContext.WriteLine(FormattableString.Invariant($"LIMIT {speed} {threshold} {trial.Impacts.Count} {trial.GroundEntry.Position.Z:F6}"));
            }
            var insufficient = new BounceParameters(0.4, 0.3, 0.3, result.Impacts.Count - 1);
            Assert.Throws<InvalidOperationException>(() => BounceModel.ToGroundEntry(land, 0, insufficient, Air, 0.01));
        }

        private static double KineticEnergy(BallState state)
        {
            return GolfEquipmentSpecs.BallMass * (state.Velocity.LengthSquared / 2
                   + R * R * state.AngularVelocity.LengthSquared / 5);
        }

        private static double PeakRise(BallState start, double duration)
        {
            double lo = 0, hi = duration;
            for (int i = 0; i < 36; i++)
            {
                double mid = (lo + hi) / 2;
                if (Air.EvaluateFreeFlight(start, mid, 0.01).Velocity.Y > 0)
                    lo = mid;
                else
                    hi = mid;
            }
            return Air.EvaluateFreeFlight(start, hi, 0.01).Position.Y - R;
        }
    }
}
