using System;
using GolfStrategyLab.Simulation.Core;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Tests
{
    public class AerodynamicFlightTests
    {
        private static readonly AerodynamicParameters L0 = AerodynamicParameters.DevelopmentL0;
        private static readonly AerodynamicFlight Flight = new AerodynamicFlight(L0);
        private static readonly Vector3d Gravity = new Vector3d(0, -9.81, 0);
        private static readonly double Scale = 0.5 * L0.AirDensity * Math.PI * GolfEquipmentSpecs.BallRadius *
                                               GolfEquipmentSpecs.BallRadius / GolfEquipmentSpecs.BallMass;

        private static BallState State(Vector3d v, Vector3d spin) =>
            new BallState(4, new Vector3d(5, 2 + GolfEquipmentSpecs.BallRadius, 7), v, spin);

        [Test]
        public void DragOpposesVelocityAndRemovesMechanicalEnergy()
        {
            var s = State(new Vector3d(3, 4, 12), Vector3d.Zero);
            var expected = s.Velocity * (-Scale * L0.DragCoefficient * 13);
            Assert.That((Flight.Acceleration(s) - Gravity - expected).Length, Is.LessThan(1e-13));
            var end = Flight.EvaluateFreeFlight(s, 0.25, 0.01);
            Assert.That(Energy(end), Is.LessThan(Energy(s)));
        }

        private static double Energy(BallState s) =>
            GolfEquipmentSpecs.BallMass * (0.5 * s.Velocity.LengthSquared + 9.81 * s.Position.Y);

        [TestCase(-1, 0, 0, 1)]
        [TestCase(1, 0, 0, -1)]
        [TestCase(0, 1, 1, 0)]
        [TestCase(0, -1, -1, 0)]
        public void ForwardSpinSignsAndCappedMagnitude(double wx, double wy, double lx, double ly)
        {
            var velocity = new Vector3d(0, 0, 15);
            var noSpin = Flight.Acceleration(State(velocity, Vector3d.Zero));
            var spin = new Vector3d(wx, wy, 0) * (6000 * 2 * Math.PI / 60);
            var lift = Flight.Acceleration(State(velocity, spin)) - noSpin;
            var expected = new Vector3d(lx, ly, 0) * (Scale * 225 * L0.MaxLiftCoefficient);
            Assert.That((lift - expected).Length, Is.LessThan(1e-13));
        }

        [Test]
        public void OnlyTransverseSpinContributesBelowCap()
        {
            var v = new Vector3d(3, 4, 0);
            var parallel = v * 77;
            var baseline = Flight.Acceleration(State(v, Vector3d.Zero));
            Assert.That(Flight.Acceleration(State(v, parallel)), Is.EqualTo(baseline));
            var lift = Flight.Acceleration(State(v, parallel + new Vector3d(0, 0, 10))) - baseline;
            double cl = L0.LiftSlope * GolfEquipmentSpecs.BallRadius * 10 / 5;
            Assert.That(lift.Length, Is.EqualTo(Scale * 25 * cl).Within(1e-13));
            Assert.That(lift.X * v.X + lift.Y * v.Y, Is.EqualTo(0).Within(1e-13));
            Assert.That(Flight.Acceleration(State(Vector3d.Zero, parallel)), Is.EqualTo(Gravity));
        }

        [TestCase(-1, 0, 0, 0)]
        [TestCase(1, double.NaN, 1, 1)]
        [TestCase(1, 1, double.PositiveInfinity, 1)]
        [TestCase(1, 1, 1, -1)]
        public void InvalidCoefficientsAreRejected(double density, double cd, double k, double cap)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new AerodynamicParameters(density, cd, k, cap));
        }

        [Test]
        public void InvalidStatesAndUnrepresentableAccelerationAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => State(new Vector3d(0, double.NaN, 0), Vector3d.Zero));
            Assert.Throws<ArithmeticException>(() => Flight.Acceleration(State(new Vector3d(0, 0, 1e250), Vector3d.Zero)));
        }

        [Test]
        public void DisabledForcesRecoverGravityAndWorldCoordinates()
        {
            var flight = new AerodynamicFlight(new AerodynamicParameters(1.225, 0, 0, 0));
            var s = State(new Vector3d(2, 7, 9), new Vector3d(1, 2, 3));
            var exact = GravityFlight.FirstGroundContact(s, 1.5);
            var hit = flight.FirstGroundContact(s, 1.5, 0.01);
            Assert.That(hit.ElapsedTime, Is.EqualTo(exact.ElapsedTime).Within(1e-9));
            Assert.That(hit.State.Time, Is.EqualTo(s.Time + hit.ElapsedTime));
            Assert.That((hit.State.Position - exact.State.Position).Length, Is.LessThan(1e-7));
            Assert.That((hit.State.Velocity - exact.State.Velocity).Length, Is.LessThan(1e-7));
            Assert.That(hit.State.AngularVelocity, Is.EqualTo(s.AngularVelocity));
            Assert.That(flight.FirstGroundContact(s, 1.5, 0.01), Is.EqualTo(hit));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void ImmediateContactDoesNoWork(double vy)
        {
            var s = State(new Vector3d(1, vy, 3), Vector3d.Zero);
            var hit = Flight.FirstGroundContact(s, 2, 0.01);
            Assert.That(hit.State, Is.EqualTo(s));
            Assert.That(hit.ElapsedTime, Is.Zero);
            Assert.That(hit.AccelerationEvaluations, Is.Zero);
        }

        [Test]
        public void OneStepLaunchReturnsDescendingRootWithSpin()
        {
            var s = State(new Vector3d(0, 0.01, 1), new Vector3d(-5, 0, 0));
            var hit = Flight.FirstGroundContact(s, 2, 0.04);
            var fine = Flight.FirstGroundContact(s, 2, 0.0001);
            Assert.That(hit.ElapsedTime, Is.GreaterThan(0));
            Assert.That(hit.ElapsedTime, Is.LessThan(0.04));
            Assert.That(hit.ElapsedTime, Is.EqualTo(fine.ElapsedTime).Within(1e-9));
            Assert.That(hit.State.Velocity.Y, Is.LessThan(0));
            Assert.That(hit.State.AngularVelocity, Is.EqualTo(s.AngularVelocity));
            Assert.That(hit.State.Position.Y, Is.EqualTo(s.Position.Y));
        }

        [Test]
        public void ContactLimitsAndInvalidInputsDoNotReturnAnImpact()
        {
            var s = State(Vector3d.Zero, Vector3d.Zero);
            Assert.Throws<InvalidOperationException>(() => Flight.FirstGroundContact(s, 0, 1e-8));
            Assert.Throws<ArgumentOutOfRangeException>(() => Flight.FirstGroundContact(s, 3, 0.01));
            Assert.Throws<ArgumentOutOfRangeException>(() => Flight.FirstGroundContact(s, double.NaN, 0.01));
            Assert.Throws<ArgumentOutOfRangeException>(() => Flight.FirstGroundContact(s, 2, 0));
            var vacuum = new AerodynamicFlight(default);
            Assert.Throws<InvalidOperationException>(() => vacuum.FirstGroundContact(s, 0, 1e20));
        }

        [Test]
        public void OppositeSidespinMirrorsLanding()
        {
            var v = LaunchVelocity.FromAngles(20, 0.5, 0);
            var s = State(v, new Vector3d(0, 300, 0));
            var positive = Flight.FirstGroundContact(s, 2, 0.01);
            var negative = Flight.FirstGroundContact(State(v, new Vector3d(0, -300, 0)), 2, 0.01);
            Assert.That(positive.State.Position.X, Is.GreaterThan(s.Position.X));
            Assert.That(negative.State.Position.X - s.Position.X, Is.EqualTo(s.Position.X - positive.State.Position.X).Within(1e-12));
            Assert.That(positive.State.Position.Z, Is.EqualTo(negative.State.Position.Z).Within(1e-12));
            Assert.That(positive.ElapsedTime, Is.EqualTo(negative.ElapsedTime).Within(1e-12));
            Assert.That(Flight.FirstGroundContact(s, 2, 0.01), Is.EqualTo(positive));
        }
    }
}
