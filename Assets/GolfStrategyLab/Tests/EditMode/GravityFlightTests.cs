using System;
using GolfStrategyLab.Simulation.Core;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Tests
{
    public class GravityFlightTests
    {
        private const double Tolerance = 1e-12;
        private const double Radius = GolfEquipmentSpecs.BallRadius;
        private static readonly Vector3d Spin = new Vector3d(10, -20, 30);

        private static BallState Launch(double heading = 0)
        {
            return new BallState(0, new Vector3d(0, Radius, 0),
                                 LaunchVelocity.FromAngles(15, Math.PI / 6, heading), Spin);
        }

        [Test]
        public void RepresentativeShotMatchesIndependentTimeRangeAndRise()
        {
            // Same-height range = s² sin(2θ)/g; sin(60°) = sqrt(3)/2.
            const double expectedTime = 1.52905198776758409786;
            const double expectedRange = 19.8629679767073084120;
            const double expectedRise = 2.86697247706422018349;
            var initial = Launch();
            var contact = GravityFlight.FirstGroundContact(initial, 0);
            var apex = GravityFlight.EvaluateFreeFlight(initial, expectedTime / 2);
            double rise = apex.Position.Y - initial.Position.Y;
            TestContext.WriteLine($"Time={contact.ElapsedTime:G17}, carry={contact.State.Position.Z:G17}, rise={rise:G17}");
            Assert.That(contact.ElapsedTime, Is.EqualTo(expectedTime).Within(Tolerance));
            Assert.That(contact.State.Position.Z, Is.EqualTo(expectedRange).Within(Tolerance));
            Assert.That(contact.State.Position.X, Is.Zero);
            Assert.That(contact.State.Position.Y, Is.EqualTo(Radius));
            Assert.That(contact.State.Velocity.Y, Is.EqualTo(-7.5).Within(Tolerance));
            Assert.That(apex.Velocity.Y, Is.EqualTo(0).Within(Tolerance));
            Assert.That(rise, Is.EqualTo(expectedRise).Within(Tolerance));
        }

        [Test]
        public void ZeroElapsedReturnsTheCompleteInitialState()
        {
            var state = new BallState(123, new Vector3d(1, 2, 3), new Vector3d(4, 5, 6), Spin);
            Assert.That(GravityFlight.EvaluateFreeFlight(state, 0), Is.EqualTo(state));
        }

        [TestCase(0.3)]
        [TestCase(1.2)]
        public void FlightPreservesHorizontalVelocitySpinAndMechanicalEnergy(double elapsed)
        {
            var initial = Launch(0.6);
            var state = GravityFlight.EvaluateFreeFlight(initial, elapsed);
            Assert.That(state.Velocity.X, Is.EqualTo(initial.Velocity.X));
            Assert.That(state.Velocity.Z, Is.EqualTo(initial.Velocity.Z));
            Assert.That(state.AngularVelocity, Is.EqualTo(Spin));
            Assert.That(Energy(state), Is.EqualTo(Energy(initial)).Within(Tolerance));
        }

        private static double Energy(BallState state)
        {
            return GolfEquipmentSpecs.BallMass * (state.Velocity.LengthSquared / 2 + 9.81 * state.Position.Y);
        }

        [Test]
        public void MirroredHeadingsHaveMirroredImpactPositions()
        {
            var left = GravityFlight.FirstGroundContact(Launch(-0.4), 0);
            var right = GravityFlight.FirstGroundContact(Launch(0.4), 0);
            Assert.That(left.ElapsedTime, Is.EqualTo(right.ElapsedTime));
            Assert.That(right.State.Position.X, Is.GreaterThan(0));
            Assert.That(left.State.Position.X, Is.EqualTo(-right.State.Position.X).Within(Tolerance));
            Assert.That(left.State.Position.Z, Is.EqualTo(right.State.Position.Z).Within(Tolerance));
        }

        [Test]
        public void VerticalLaunchReturnsToItsGroundFootprintAfterLaunch()
        {
            var initial = new BallState(3, new Vector3d(-4, Radius, 7),
                                        LaunchVelocity.FromAngles(9.81, Math.PI / 2, 0.4), Spin);
            var contact = GravityFlight.FirstGroundContact(initial, 0);
            Assert.That(contact.ElapsedTime, Is.EqualTo(2).Within(Tolerance));
            Assert.That(contact.State.Time, Is.EqualTo(5).Within(Tolerance));
            Assert.That(contact.State.Position, Is.EqualTo(initial.Position));
            Assert.That(contact.State.Velocity.Y, Is.EqualTo(-9.81).Within(Tolerance));
        }

        [Test]
        public void ReleaseFromRestFallsVerticallyFromHeight()
        {
            var initial = new BallState(7, new Vector3d(4, 490.5 + Radius, -3), Vector3d.Zero, Spin);
            var contact = GravityFlight.FirstGroundContact(initial, 0);
            Assert.That(contact.ElapsedTime, Is.EqualTo(10).Within(Tolerance));
            Assert.That(contact.State.Time, Is.EqualTo(17).Within(Tolerance));
            Assert.That(contact.State.Position, Is.EqualTo(new Vector3d(4, Radius, -3)));
            Assert.That(contact.State.Velocity.Y, Is.EqualTo(-98.1).Within(Tolerance));
        }

        [TestCase(-2)]
        [TestCase(0)]
        [TestCase(2)]
        public void ElevatedStartReachesRaisedPlaneFromAboveAfterTwoSeconds(double vy)
        {
            const double groundHeight = 3;
            double contactY = groundHeight + Radius;
            // Construct the starting height from a known two-second descent to the target.
            var initial = new BallState(10, new Vector3d(5, contactY + 19.62 - 2 * vy, -8),
                                        new Vector3d(1, vy, 0.5), Spin);
            var contact = GravityFlight.FirstGroundContact(initial, groundHeight);
            Assert.That(contact.ElapsedTime, Is.EqualTo(2).Within(Tolerance));
            Assert.That(contact.State.Time, Is.EqualTo(12).Within(Tolerance));
            Assert.That(contact.State.Position.Y, Is.EqualTo(contactY));
            Assert.That(contact.State.Position.X, Is.EqualTo(7).Within(Tolerance));
            Assert.That(contact.State.Position.Z, Is.EqualTo(-7).Within(Tolerance));
            Assert.That(contact.State.Velocity.Y, Is.EqualTo(vy - 19.62).Within(Tolerance));
            Assert.That(contact.State.AngularVelocity, Is.EqualTo(Spin));
            var flight = GravityFlight.EvaluateFreeFlight(initial, contact.ElapsedTime);
            Assert.That(flight.Position.Y, Is.EqualTo(contactY).Within(Tolerance));
            Assert.That(flight.Time, Is.EqualTo(contact.State.Time));
            Assert.That(GravityFlight.EvaluateFreeFlight(initial, 1.999).Position.Y, Is.GreaterThan(contactY));
            Assert.That(GravityFlight.EvaluateFreeFlight(initial, 2.001).Position.Y, Is.LessThan(contactY));
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void TouchingPlaneWithoutUpwardSpeedReturnsUnmodifiedState(double vy)
        {
            var initial = new BallState(15, new Vector3d(0, Radius, 0), new Vector3d(1, vy, 2), Spin);
            var contact = GravityFlight.FirstGroundContact(initial, 0);
            Assert.That(contact.ElapsedTime, Is.Zero);
            Assert.That(contact.State, Is.EqualTo(initial));
        }

        [Test]
        public void FastDescendingBallKeepsSmallPositiveTimeToContact()
        {
            var initial = new BallState(0, new Vector3d(0, 1 + Radius, 0), new Vector3d(0, -1e200, 0), Spin);
            var contact = GravityFlight.FirstGroundContact(initial, 0);
            Assert.That(contact.ElapsedTime, Is.EqualTo(1e-200).Within(1e-214));
            Assert.That(contact.State.Velocity.Y, Is.EqualTo(-1e200));
        }

        [Test]
        public void RepeatedEvaluationOfTheSameInputIsDeterministic()
        {
            var initial = Launch(1.25);
            Assert.That(GravityFlight.EvaluateFreeFlight(initial, 0.75),
                        Is.EqualTo(GravityFlight.EvaluateFreeFlight(initial, 0.75)));
            Assert.That(GravityFlight.FirstGroundContact(initial, -3),
                        Is.EqualTo(GravityFlight.FirstGroundContact(initial, -3)));
        }

        [TestCase(-1)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void InvalidElapsedTimeIsRejected(double elapsed)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GravityFlight.EvaluateFreeFlight(Launch(), elapsed));
        }

        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void InvalidGroundHeightIsRejected(double ground)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GravityFlight.FirstGroundContact(Launch(), ground));
        }

        [Test]
        public void InitialBallPenetratingEvenSlightlyIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GravityFlight.FirstGroundContact(Launch(), 1e-12));
        }

        [Test]
        public void UnrepresentableTrajectoryAndImpactCoordinatesAreRejected()
        {
            var initial = new BallState(0, new Vector3d(double.MaxValue, Radius, 0),
                                        new Vector3d(double.MaxValue, 10, 0), Spin);
            Assert.Throws<OverflowException>(() => GravityFlight.EvaluateFreeFlight(initial, 2));
            Assert.Throws<OverflowException>(() => GravityFlight.FirstGroundContact(initial, 0));
        }
    }
}
