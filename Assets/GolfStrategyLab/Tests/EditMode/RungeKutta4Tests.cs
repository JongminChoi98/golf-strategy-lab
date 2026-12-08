using System;
using System.Collections.Generic;
using NUnit.Framework;
using GolfStrategyLab.Simulation.Core;

namespace GolfStrategyLab.Simulation.Tests
{
    public class RungeKutta4Tests
    {
        private static readonly Vector3d Spin = new Vector3d(1, -2, 3);
        private static readonly Func<BallState, Vector3d> Gravity = s => new Vector3d(0, -9.81, 0);

        [Test]
        public void AllStagesUseCorrespondingAbsoluteTimePositionAndVelocity()
        {
            var initial = new BallState(4, new Vector3d(2, 0, 0), new Vector3d(3, 0, 0), Spin);
            var stages = new List<BallState>();
            RungeKutta4.Integrate(initial, 0.5, 0.5, s =>
            {
                stages.Add(s);
                return new Vector3d(s.Time + s.Position.X + s.Velocity.X, 0, 0);
            });
            double[] times = {4, 4.25, 4.25, 4.5};
            double[] positions = {2, 2.75, 3.3125, 5.03125};
            double[] velocities = {3, 5.25, 6.0625, 9.8125};
            Assert.That(stages.Count, Is.EqualTo(4));
            for (int i = 0; i < 4; i++)
            {
                Assert.That(stages[i].Time, Is.EqualTo(times[i]));
                Assert.That(stages[i].Position.X, Is.EqualTo(positions[i]));
                Assert.That(stages[i].Velocity.X, Is.EqualTo(velocities[i]));
                Assert.That(stages[i].AngularVelocity, Is.EqualTo(Spin));
            }
        }

        [Test]
        public void FinalPartialStepStopsAtRequestedTimeAndZeroDurationDoesNoWork()
        {
            var initial = new BallState(7, Vector3d.Zero, Vector3d.Zero, Spin);
            int calls = 0;
            Func<BallState, Vector3d> force = s => { calls++; return Gravity(s); };
            Assert.That(RungeKutta4.Integrate(initial, 0, 0.04, force), Is.EqualTo(initial));
            Assert.That(calls, Is.Zero);
            var result = RungeKutta4.Integrate(initial, 0.093, 0.04, force);
            Assert.That(calls, Is.EqualTo(12));
            Assert.That(result.Time, Is.EqualTo(7 + 0.093));
            var exact = GravityFlight.EvaluateFreeFlight(initial, 0.093);
            Assert.That((result.Position - exact.Position).Length, Is.LessThan(1e-14));
            Assert.That(result.AngularVelocity, Is.EqualTo(Spin));
        }

        [TestCase(0, 0.9, 0.3, 3)]
        [TestCase(7, 0.9, 0.3, 3)]
        [TestCase(0, 0.90000000000001, 0.3, 4)]
        [TestCase(0, 1e-18, 0.3, 1)]
        [TestCase(0, 30000, 0.3, RungeKutta4.MaxSteps)]
        [TestCase(0, 29000, 0.29, RungeKutta4.MaxSteps)]
        public void LastIntervalUsesRequestedEndpoint(double start, double duration, double step, int steps)
        {
            var initial = new BallState(start, Vector3d.Zero, new Vector3d(1, 0, 0), Spin);
            int calls = 0;
            var end = RungeKutta4.Integrate(initial, duration, step, s => { calls++; return Vector3d.Zero; });
            Assert.That(calls, Is.EqualTo(4 * steps));
            Assert.That(end.Time, Is.EqualTo(start + duration));
            Assert.That(end.Position.X, Is.EqualTo(duration).Within(duration * 1e-12));
        }

        [Test]
        public void OneUlpBeyondAnExactGridStillHonoursProgressAndStepLimits()
        {
            double pastOne = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(1d) + 1);
            Assert.Throws<ArithmeticException>(() => RungeKutta4.Integrate(default, pastOne, 1, Gravity));
            double pastLimit = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(RungeKutta4.MaxSteps) + 1);
            Assert.Throws<InvalidOperationException>(() => RungeKutta4.Integrate(default, pastLimit, 1, Gravity));
        }

        [TestCase(0.04)]
        [TestCase(0.02)]
        [TestCase(0.01)]
        [TestCase(0.005)]
        public void GravityAgreesAtCommonTimesAndAtFirstContact(double h)
        {
            const double radius = GolfEquipmentSpecs.BallRadius;
            VerifyShot(new BallState(0, new Vector3d(0, radius, 0),
                       LaunchVelocity.FromAngles(15, Math.PI / 6, 0), Spin), 0, h, true);
            VerifyShot(new BallState(5, new Vector3d(2, 3 + radius, 4),
                       LaunchVelocity.FromAngles(7, -0.4, 0.9), Spin), -1, h, false);
            VerifyShot(new BallState(2, new Vector3d(1, radius, 2),
                       LaunchVelocity.FromAngles(3, Math.PI / 2, 0), Spin), 0, h, false);
        }

        private static void VerifyShot(BallState initial, double ground, double h, bool report)
        {
            var numerical = NumericalGravityFlight.FirstGroundContact(initial, ground, h);
            var exact = GravityFlight.FirstGroundContact(initial, ground);
            double apexTime = Math.Max(0, initial.Velocity.Y / GravityFlight.Gravity);
            var apex = RungeKutta4.Integrate(initial, apexTime, h, Gravity);
            double rise = apex.Position.Y - initial.Position.Y;
            double apexError = Math.Abs(apex.Position.Y - GravityFlight.EvaluateFreeFlight(initial, apexTime).Position.Y);
            double gridTime = Math.Round(apexTime / h) * h;
            double sampledApexError = Math.Abs(GravityFlight.EvaluateFreeFlight(initial, gridTime).Position.Y -
                                               GravityFlight.EvaluateFreeFlight(initial, apexTime).Position.Y);
            var timeError = Math.Abs(numerical.ElapsedTime - exact.ElapsedTime);
            var contactError = (numerical.State.Position - exact.State.Position).Length;
            var impactVelocityError = (numerical.State.Velocity - exact.State.Velocity).Length;
            double carryError = Math.Abs(Carry(numerical.State, initial) - Carry(exact.State, initial));
            double t = exact.ElapsedTime * 0.73;
            var flight = RungeKutta4.Integrate(initial, t, h, Gravity);
            var reference = GravityFlight.EvaluateFreeFlight(initial, t);
            double positionError = (flight.Position - reference.Position).Length;
            double velocityError = (flight.Velocity - reference.Velocity).Length;
            double energyError = Math.Abs(Energy(flight) - Energy(initial));
            Assert.That(flight.Time, Is.EqualTo(reference.Time));
            Assert.That(positionError, Is.LessThan(1e-11));
            Assert.That(velocityError, Is.LessThan(1e-11));
            Assert.That(energyError, Is.LessThan(1e-11));
            Assert.That(apexError, Is.LessThan(1e-11));
            Assert.That(timeError, Is.LessThanOrEqualTo(1e-6));
            Assert.That(contactError, Is.LessThanOrEqualTo(1e-4));
            Assert.That(carryError, Is.LessThanOrEqualTo(1e-4));
            Assert.That(impactVelocityError, Is.LessThan(1e-7));
            Assert.That(numerical.State.Time, Is.EqualTo(initial.Time + numerical.ElapsedTime));
            Assert.That(numerical.State.Position.Y, Is.EqualTo(ground + GolfEquipmentSpecs.BallRadius));
            Assert.That(numerical.State.Velocity.Y, Is.LessThan(0));
            Assert.That(numerical.State.AngularVelocity, Is.EqualTo(initial.AngularVelocity));
            Assert.That(NumericalGravityFlight.FirstGroundContact(initial, ground, h), Is.EqualTo(numerical));
            if (report)
                TestContext.WriteLine(FormattableString.Invariant($"GRAV h={h} t={numerical.ElapsedTime:G17} carry={Carry(numerical.State, initial):G17} rise={rise:G17} dt={timeError:E3} contact={contactError:E3} impactV={impactVelocityError:E3} p={positionError:E3} v={velocityError:E3} energy={energyError:E3} apex={apexError:E3} grid={sampledApexError:E3}"));
        }

        private static double Carry(BallState end, BallState start)
        {
            var delta = end.Position - start.Position;
            return new Vector3d(delta.X, 0, delta.Z).Length;
        }

        private static double Energy(BallState s) =>
            GolfEquipmentSpecs.BallMass * (0.5 * s.Velocity.LengthSquared + GravityFlight.Gravity * s.Position.Y);

        [TestCase(-1)]
        [TestCase(0)]
        public void ImmediateContactReturnsOriginalState(double vy)
        {
            var s = new BallState(9, new Vector3d(0, GolfEquipmentSpecs.BallRadius, 0), new Vector3d(1, vy, 0), Spin);
            var hit = NumericalGravityFlight.FirstGroundContact(s, 0, 0.04);
            Assert.That(hit.ElapsedTime, Is.Zero);
            Assert.That(hit.State, Is.EqualTo(s));
        }

        [Test]
        public void LaunchAndLandingInOneStepFindsDescendingRoot()
        {
            var s = new BallState(0, new Vector3d(0, GolfEquipmentSpecs.BallRadius, 0), new Vector3d(2, 0.01, 0), Spin);
            var hit = NumericalGravityFlight.FirstGroundContact(s, 0, 0.04);
            Assert.That(hit.ElapsedTime, Is.EqualTo(0.02 / 9.81).Within(1e-9));
            Assert.That(hit.State.Velocity.Y, Is.EqualTo(-0.01).Within(1e-8));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void InvalidStepRejectedByBothPaths(double step)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RungeKutta4.Integrate(default, 0, step, Gravity));
            Assert.Throws<ArgumentOutOfRangeException>(() => NumericalGravityFlight.FirstGroundContact(default, 0, step));
        }

        [TestCase(-1)]
        [TestCase(double.NaN)]
        [TestCase(double.NegativeInfinity)]
        public void InvalidDurationRejected(double duration)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RungeKutta4.Integrate(default, duration, 1, Gravity));
        }

        [Test]
        public void BadPlaneAndPenetrationRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => NumericalGravityFlight.FirstGroundContact(default, double.NaN, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => NumericalGravityFlight.FirstGroundContact(default, 0, 1));
        }

        [Test]
        public void LimitsAndUnrepresentableStageTimesFailExplicitly()
        {
            Assert.Throws<InvalidOperationException>(() => RungeKutta4.Integrate(default, RungeKutta4.MaxSteps + 1, 1, Gravity));
            var airborne = new BallState(0, new Vector3d(0, 1e10, 0), Vector3d.Zero, Spin);
            Assert.Throws<InvalidOperationException>(() => NumericalGravityFlight.FirstGroundContact(airborne, 0, 0.001));
            var late = new BallState(1e18, Vector3d.Zero, Vector3d.Zero, Spin);
            Assert.Throws<ArithmeticException>(() => RungeKutta4.Integrate(late, 0.01, 0.01, Gravity));
            Assert.Throws<InvalidOperationException>(() => NumericalGravityFlight.FirstGroundContact(airborne, 0, 1e20));
        }

        [Test]
        public void InvalidDerivativeAndStageOverflowCannotBecomeResults()
        {
            Assert.Throws<ArgumentNullException>(() => RungeKutta4.Integrate(default, 1, 1, null));
            int calls = 0;
            Assert.Throws<ArithmeticException>(() => RungeKutta4.Integrate(default, 1, 1,
                s => ++calls == 3 ? new Vector3d(0, double.NaN, 0) : Gravity(s)));
            var fast = new BallState(0, Vector3d.Zero, new Vector3d(double.MaxValue, 0, 0), Spin);
            Assert.Throws<ArgumentOutOfRangeException>(() => RungeKutta4.Integrate(fast, 4, 4, Gravity));
        }
    }
}
