using System;
using GolfStrategyLab.Simulation.Core;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Tests
{
    public class GroundMotionTests
    {
        private const double R = GolfEquipmentSpecs.BallRadius;
        private const double A = 0.25 * 9.81;
        private const double Tolerance = 1e-9;
        private static readonly GroundMotionParameters L0 = GroundMotionParameters.DevelopmentL0;

        private static GroundMotionResult Solve(Vector3d v, Vector3d spin, double time = 0) =>
            GroundMotionModel.ToRest(new BallState(time, new Vector3d(-2, 3 + R, 4), v, spin), 3, L0);

        [Test]
        public void NoSpinReferenceMatchesBothAnalyticalPhases()
        {
            var m = Solve(new Vector3d(0, 0, 3.5), Vector3d.Zero, 2);
            // Independent scalar solution: impulse per kg = (2/7)*3.5 = 1 m/s.
            Assert.That(m.SlideDuration, Is.EqualTo(1 / A).Within(Tolerance));
            Assert.That(m.SlideDisplacement.Z, Is.EqualTo(3 / A).Within(Tolerance));
            Assert.That(m.RollingEntry.Velocity.Z, Is.EqualTo(2.5).Within(Tolerance));
            Assert.That(m.RollingEntry.AngularVelocity.X, Is.EqualTo(2.5 / R).Within(Tolerance));
            Assert.That(m.RollDuration, Is.EqualTo(2.5 / 0.60).Within(Tolerance));
            Assert.That(m.RollDisplacement.Z, Is.EqualTo(6.25 / 1.20).Within(Tolerance));
            Assert.That(m.FinalStop.Time, Is.EqualTo(2 + 1 / A + 2.5 / 0.60).Within(Tolerance));
            Assert.That(m.FinalStop.Position.Z, Is.EqualTo(4 + 3 / A + 6.25 / 1.2).Within(Tolerance));
            Assert.That(m.Evaluate(m.SlideDuration), Is.EqualTo(m.RollingEntry));
            Assert.That(m.Evaluate(m.TranslationDuration), Is.EqualTo(m.TranslationStop));
            Assert.That(m.Evaluate(m.TotalDuration + 10), Is.EqualTo(m.FinalStop));
            TestContext.WriteLine(FormattableString.Invariant($"REFERENCE {m.SlideDuration:G17} {m.SlideDisplacement.Z:G17} {m.RollingEntry.Velocity.Z:G17} {m.RollDuration:G17} {m.RollDisplacement.Z:G17}"));
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void PureRollingAndIndependentVerticalSpin(double sign)
        {
            var v = new Vector3d(0.6, 0, 0.8);
            var w = new Vector3d(v.Z / R, sign * 80, -v.X / R);
            var m = Solve(v, w, 3);
            Assert.That(m.SlideDuration, Is.Zero);
            Assert.That(m.TranslationDuration, Is.EqualTo(1 / 0.6).Within(Tolerance));
            Assert.That(m.TranslationStop.Position.X, Is.EqualTo(-2 + v.X / 1.2).Within(Tolerance));
            Assert.That(m.TranslationStop.Position.Z, Is.EqualTo(4 + v.Z / 1.2).Within(Tolerance));
            var halfway = m.Evaluate(m.RollDuration / 2);
            Assert.That((halfway.Velocity - 0.5 * v).Length, Is.LessThan(Tolerance));
            AssertRolling(halfway);
            Assert.That(m.TranslationStop.AngularVelocity.Y, Is.EqualTo(sign * (80 - 20 / 0.6)).Within(Tolerance));
            Assert.That(m.Evaluate(3).AngularVelocity.Y, Is.EqualTo(sign * 20).Within(Tolerance));
            Assert.That(m.TotalDuration, Is.EqualTo(4));
            Assert.That(m.SpinOnlyDuration, Is.EqualTo(4 - 1 / 0.6).Within(Tolerance));
            Assert.That(m.FinalStop.Position, Is.EqualTo(m.TranslationStop.Position));
            Assert.That(m.FinalStop.AngularVelocity, Is.EqualTo(Vector3d.Zero));
        }

        [TestCase(0)]
        [TestCase(27)]
        [TestCase(-27)]
        public void StationaryCentreWithOnlyVerticalSpin(double wy)
        {
            var m = Solve(Vector3d.Zero, new Vector3d(0, wy, 0));
            Assert.That(m.TranslationDuration, Is.Zero);
            Assert.That(m.TotalDuration, Is.EqualTo(Math.Abs(wy) / 20));
            Assert.That(m.FinalStop.Position, Is.EqualTo(m.Initial.Position));
            Assert.That(m.Evaluate(20).AngularVelocity, Is.EqualTo(Vector3d.Zero));
        }

        [Test]
        public void BackspinCanPassThroughZeroAndReverseDuringSliding()
        {
            var m = Solve(new Vector3d(0, 0, 1), new Vector3d(-10 / R, 0, 0));
            var turn = m.Evaluate(1 / A);
            Assert.That(turn.Velocity.Length, Is.LessThan(Tolerance));
            Assert.That(turn.AngularVelocity.X, Is.LessThan(0));
            Assert.That(m.RollingEntry.Velocity.Z, Is.EqualTo(-15d / 7).Within(Tolerance));
            double forward = turn.Position.Z - m.Initial.Position.Z;
            double backwards = turn.Position.Z - m.RollingEntry.Position.Z;
            double path = forward + backwards;
            Assert.That(forward, Is.EqualTo(1 / (2 * A)).Within(Tolerance));
            Assert.That(backwards, Is.EqualTo(Math.Pow(15d / 7, 2) / (2 * A)).Within(Tolerance));
            Assert.That(path, Is.GreaterThan(m.SlideDisplacement.Length));
            TestContext.WriteLine(FormattableString.Invariant($"REVERSAL {m.SlideDisplacement.Z:G12} {path:G12}"));
        }

        [TestCase(0)]
        [TestCase(2)]
        public void HorizontalSpinTransfersEnergyToTranslation(double vz)
        {
            var m = Solve(new Vector3d(0, 0, vz), new Vector3d(10 / R, 0, 0));
            Assert.That(m.RollingEntry.Velocity.Z, Is.EqualTo(vz + 2d / 7 * (10 - vz)).Within(Tolerance));
            Assert.That(m.RollingEntry.Velocity.Length, Is.GreaterThan(vz));
            Assert.That(Energy(m.RollingEntry), Is.LessThan(Energy(m.Initial)));
            AssertRolling(m.RollingEntry);
        }

        [Test]
        public void OffAxisPathIsContinuousSymmetricAndDissipative()
        {
            var a = Solve(new Vector3d(2, 0, 3), new Vector3d(-140, 2, 80));
            var b = Solve(new Vector3d(-2, 0, 3), new Vector3d(-140, -2, -80));
            // Solve one interior point from F and torque in components, independently of phase interpolation.
            const double probeTime = 0.1;
            double sx = 2 + R * 80, sz = 3 + R * 140;
            double slipSpeed = Math.Sqrt(sx * sx + sz * sz);
            double ax = -A * sx / slipSpeed, az = -A * sz / slipSpeed;
            var probe = a.Evaluate(probeTime);
            Assert.That(probe.Position.X, Is.EqualTo(-2 + 2 * probeTime + 0.5 * ax * probeTime * probeTime).Within(Tolerance));
            Assert.That(probe.Velocity.Z, Is.EqualTo(3 + az * probeTime).Within(Tolerance));
            Assert.That(probe.AngularVelocity.X, Is.EqualTo(-140 - 2.5 * az / R * probeTime).Within(Tolerance));
            Assert.That(probe.AngularVelocity.Z, Is.EqualTo(80 + 2.5 * ax / R * probeTime).Within(Tolerance));
            var previous = a.Initial;
            double path = 0;
            for (int i = 1; i <= 1000; i++)
            {
                double t = a.SlideDuration * i / 1000;
                var s = a.Evaluate(t);
                var mirror = b.Evaluate(t);
                Assert.That(s.Position.X - a.Initial.Position.X, Is.EqualTo(b.Initial.Position.X - mirror.Position.X).Within(Tolerance));
                Assert.That(s.Position.Z, Is.EqualTo(mirror.Position.Z).Within(Tolerance));
                Assert.That(s.Time, Is.GreaterThan(previous.Time));
                Assert.That(Energy(s), Is.LessThanOrEqualTo(Energy(previous) + 1e-13));
                path += (s.Position - previous.Position).Length;
                previous = s;
            }
            Assert.That(path, Is.GreaterThan(a.SlideDisplacement.Length));
            foreach (double boundary in new[] {a.SlideDuration, a.TranslationDuration})
            {
                var left = a.Evaluate(boundary - 1e-9);
                var right = a.Evaluate(boundary + 1e-9);
                Assert.That((right.Position - left.Position).Length, Is.LessThan(1e-7));
                Assert.That((right.Velocity - left.Velocity).Length, Is.LessThan(1e-7));
                Assert.That((right.AngularVelocity - left.AngularVelocity).Length, Is.LessThan(1e-6));
            }
            AssertRolling(a.RollingEntry);
            Assert.That(a.Evaluate(a.SlideDuration).AngularVelocity.Y, Is.Zero);
            Assert.That(Energy(a.Evaluate(a.SlideDuration + a.RollDuration / 2)), Is.LessThan(Energy(a.RollingEntry)));
            Assert.That(a.FinalStop.Velocity, Is.EqualTo(Vector3d.Zero));
            TestContext.WriteLine(FormattableString.Invariant($"CURVE {a.SlideDisplacement.Length:G12} {path:G12}"));
        }

        private static double Energy(BallState s) => 0.5 * (GolfEquipmentSpecs.BallMass * s.Velocity.LengthSquared
                                                              + ImpactModel.MomentOfInertia * s.AngularVelocity.LengthSquared);

        private static void AssertRolling(BallState s)
        {
            Assert.That(s.Velocity.Z - R * s.AngularVelocity.X, Is.EqualTo(0).Within(Tolerance));
            Assert.That(s.Velocity.X + R * s.AngularVelocity.Z, Is.EqualTo(0).Within(Tolerance));
            Assert.That(s.Velocity.Y, Is.Zero);
        }

        [Test]
        public void RoundoffRuleIsLocalToEachAxisAndScale()
        {
            double adjacent = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(1d) + 1);
            var near = Solve(new Vector3d(0, 0, adjacent), new Vector3d(1 / R, 0, 0));
            Assert.That(near.SlideDuration, Is.Zero);
            Assert.That(Math.Abs(Energy(near.RollingEntry) - Energy(near.Initial)), Is.LessThan(1e-15));
            var actual = Solve(new Vector3d(0, 0, 1 + 1e-12), new Vector3d(1 / R, 0, 0));
            Assert.That(actual.SlideDuration, Is.GreaterThan(0));
            Assert.That(Solve(new Vector3d(1e-19, 0, 1), new Vector3d(1 / R, 0, 0)).SlideDuration, Is.GreaterThan(0));
        }

        [TestCase(0, 0.6, 20)]
        [TestCase(-1, 0.6, 20)]
        [TestCase(0.25, double.NaN, 20)]
        [TestCase(0.25, 0, 20)]
        [TestCase(0.25, 0.6, double.PositiveInfinity)]
        [TestCase(0.25, 0.6, 0)]
        public void ResistancesMustBeFiniteAndPositive(double mu, double ar, double ay)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new GroundMotionParameters(mu, ar, ay));
        }

        [Test]
        public void ContactTimeAndRangeAreValidated()
        {
            var ground = new BallState(0, new Vector3d(0, R, 0), Vector3d.Zero, Vector3d.Zero);
            Assert.Throws<ArgumentNullException>(() => GroundMotionModel.ToRest(ground, 0, null));
            foreach (double height in new[] {0.1, -0.1, double.NaN})
                Assert.Throws<ArgumentOutOfRangeException>(() => GroundMotionModel.ToRest(ground, height, L0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Solve(new Vector3d(0, 1e-12, 0), Vector3d.Zero));
            Assert.Throws<ArithmeticException>(() => Solve(new Vector3d(1, 0, 1), Vector3d.Zero, 1e18));
            Assert.Throws<ArithmeticException>(() => Solve(new Vector3d(double.MaxValue, 0, double.MaxValue), Vector3d.Zero));
            var m = Solve(new Vector3d(0, 0, 3.5), Vector3d.Zero, 2);
            foreach (double t in new[] {-0.1, double.NaN, double.PositiveInfinity})
                Assert.Throws<ArgumentOutOfRangeException>(() => m.Evaluate(t));
            Assert.Throws<ArithmeticException>(() => m.Evaluate(double.Epsilon));
        }
    }
}
