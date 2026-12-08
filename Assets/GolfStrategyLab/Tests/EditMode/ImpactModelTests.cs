using System;
using GolfStrategyLab.Simulation.Core;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Tests
{
    public class ImpactModelTests
    {
        private const double M = GolfEquipmentSpecs.BallMass;
        private const double R = GolfEquipmentSpecs.BallRadius;
        private const double I = (2d / 5) * M * R * R;

        private static ImpactResult Hit(Vector3d velocity, Vector3d spin, double e, double mu)
        {
            var before = new BallState(1.25, new Vector3d(5, 2 + R, -3), velocity, spin);
            var hit = ImpactModel.Resolve(before, 2, new BounceParameters(e, mu, 0.3, 32));
            Assert.That(hit.After.Time, Is.EqualTo(before.Time));
            Assert.That(hit.After.Position, Is.EqualTo(before.Position));
            Assert.That(hit.NormalImpulse, Is.EqualTo(-M * (1 + e) * velocity.Y).Within(1e-14));
            Assert.That(hit.TangentialImpulse.Length, Is.LessThanOrEqualTo(mu * hit.NormalImpulse + 1e-14));
            Assert.That(Energy(hit.After), Is.LessThanOrEqualTo(Energy(before) + 1e-12));
            return hit;
        }

        private static double Energy(BallState s) => 0.5 * (M * s.Velocity.LengthSquared + I * s.AngularVelocity.LengthSquared);

        [TestCase(0)]
        [TestCase(0.4)]
        [TestCase(1)]
        public void VerticalDropRestitution(double e)
        {
            var hit = Hit(new Vector3d(0, -5, 0), Vector3d.Zero, e, 0.3);
            Assert.That(hit.After.Velocity, Is.EqualTo(new Vector3d(0, 5 * e, 0)));
            Assert.That(hit.After.AngularVelocity, Is.EqualTo(Vector3d.Zero));
            Assert.That(hit.TangentialImpulse, Is.EqualTo(Vector3d.Zero));
        }

        [TestCase(0.4)]
        [TestCase(1)]
        public void ObliqueFrictionlessImpactPreservesHorizontalMotionAndSpin(double e)
        {
            var spin = new Vector3d(101, 31, -93);
            var hit = Hit(new Vector3d(3, -4, 5), spin, e, 0);
            Assert.That(hit.After.Velocity, Is.EqualTo(new Vector3d(3, 4 * e, 5)));
            Assert.That(hit.After.AngularVelocity, Is.EqualTo(spin));
            Assert.That(Energy(hit.Before) - Energy(hit.After), Is.EqualTo(0.5 * M * 16 * (1 - e * e)).Within(1e-13));
        }

        [TestCase(0.01, false)]
        [TestCase(1, true)]
        public void FrictionUsesContactSlipAndGeneratesSpin(double mu, bool sticks)
        {
            var hit = Hit(new Vector3d(3, -4, 4), Vector3d.Zero, 0.5, mu);
            // Tangential speed is 5. Specific impulse is capped at mu * 6 m/s.
            double j = Math.Min(10d / 7, mu * 6);
            var jt = new Vector3d(-0.6 * j, 0, -0.8 * j);
            Assert.That((hit.TangentialImpulse - M * jt).Length, Is.LessThan(1e-14));
            Assert.That(hit.SlipBefore, Is.EqualTo(new Vector3d(3, 0, 4)));
            Assert.That(hit.After.AngularVelocity.X, Is.EqualTo(-2.5 * jt.Z / R).Within(1e-12));
            Assert.That(hit.After.AngularVelocity.Z, Is.EqualTo(2.5 * jt.X / R).Within(1e-12));
            Assert.That(hit.SlipAfter.Length, Is.EqualTo(sticks ? 0 : 5 - 3.5 * j).Within(1e-13));
            Assert.That(hit.After.Velocity.Z, Is.EqualTo(4 + jt.Z).Within(1e-14));
        }

        [Test]
        public void ForwardPureRollHasZeroSlipAndNoFrictionImpulse()
        {
            var spin = new Vector3d(100, 7, 0);
            var hit = Hit(new Vector3d(0, -2, 100 * R), spin, 0.4, 1);
            Assert.That(hit.SlipBefore, Is.EqualTo(Vector3d.Zero));
            Assert.That(hit.TangentialImpulse, Is.EqualTo(Vector3d.Zero));
            Assert.That(hit.After.AngularVelocity, Is.EqualTo(spin));
        }

        [Test]
        public void BackspinCanReverseTranslationAndTopspinCanIncreaseSpeed()
        {
            var v = new Vector3d(0, -2, 2);
            var back = Hit(v, new Vector3d(-10 / R, 0, 0), 0.4, 5);
            var top = Hit(v, new Vector3d(10 / R, 0, 0), 0.4, 5);
            Assert.That(back.After.Velocity.Z, Is.EqualTo(2 - 24d / 7).Within(1e-13));
            Assert.That(top.After.Velocity.Z, Is.EqualTo(2 + 16d / 7).Within(1e-13));
            Assert.That(top.After.Velocity.Length, Is.GreaterThan(v.Length));
            Assert.That(back.SlipAfter.Length, Is.LessThan(1e-13));
        }

        [Test]
        public void MirroringLateralMotionReflectsAxialSpinAndImpulse()
        {
            var a = Hit(new Vector3d(2, -4, 7), new Vector3d(-20, 8, 40), 0.4, 0.3);
            var b = Hit(new Vector3d(-2, -4, 7), new Vector3d(-20, -8, -40), 0.4, 0.3);
            var v = a.After.Velocity;
            var w = a.After.AngularVelocity;
            Assert.That(b.After.Velocity, Is.EqualTo(new Vector3d(-v.X, v.Y, v.Z)));
            Assert.That(b.After.AngularVelocity, Is.EqualTo(new Vector3d(w.X, -w.Y, -w.Z)));
            Assert.That(b.TangentialImpulse.X, Is.EqualTo(-a.TangentialImpulse.X));
        }

        [TestCase(-0.1, 1, 0, 1)]
        [TestCase(1.01, 1, 0, 1)]
        [TestCase(double.NaN, 1, 0, 1)]
        [TestCase(0, -0.1, 0, 1)]
        [TestCase(0, double.PositiveInfinity, 0, 1)]
        [TestCase(0, 1, -1, 1)]
        [TestCase(0, 1, double.NaN, 1)]
        [TestCase(0, 1, 0, 0)]
        public void InvalidParametersAreRejected(double e, double mu, double threshold, int count)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BounceParameters(e, mu, threshold, count));
        }

        [TestCase(0, -1, 0)]
        [TestCase(1, -1, 0)]
        [TestCase(R, 0, 0)]
        [TestCase(R, 1, 0)]
        [TestCase(R, -1, double.NaN)]
        public void OnlyDescendingPlaneContactCanReceiveImpulse(double height, double vy, double ground)
        {
            var state = new BallState(0, new Vector3d(0, height, 0), new Vector3d(1, vy, 2), Vector3d.Zero);
            Assert.Throws<ArgumentOutOfRangeException>(() => ImpactModel.Resolve(state, ground, BounceParameters.DevelopmentL0));
        }
    }
}
