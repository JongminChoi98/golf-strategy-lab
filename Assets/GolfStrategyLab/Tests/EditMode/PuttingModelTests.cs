using System;
using GolfStrategyLab.Simulation.Core;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Tests
{
    public class PuttingModelTests
    {
        private static readonly (double X, double Y, double Z) Start = (3, 1.5, -4);
        private static readonly GroundMotionParameters L0 = GroundMotionParameters.DevelopmentL0;
        private const double Tol = 1e-9;

        [TestCase(0, 0, 1)]
        [TestCase(Math.PI / 2, 1, 0)]
        [TestCase(-Math.PI / 2, -1, 0)]
        [TestCase(Math.PI, 0, -1)]
        public void HeadingSetsHorizontalVelocityAndRollingAxis(double heading, double x, double z)
        {
            const double speed = 1.2;
            var motion = PuttingModel.ToRest(Start, speed, heading, PuttingSpin.PureRolling, L0);
            var s = motion.Initial;
            var direction = new Vector3d(x, 0, z);
            Assert.That(s.Time, Is.Zero);
            Assert.That(s.Position, Is.EqualTo(new Vector3d(Start.X, Start.Y + GolfEquipmentSpecs.BallRadius, Start.Z)));
            Assert.That((s.Velocity - direction * speed).Length, Is.LessThan(Tol));
            var expectedSpin = new Vector3d(z, 0, -x) * (speed / GolfEquipmentSpecs.BallRadius);
            Assert.That((s.AngularVelocity - expectedSpin).Length, Is.LessThan(Tol));
            Assert.That(motion.SlideDuration, Is.Zero);
            Assert.That((motion.FinalStop.Position - s.Position - direction * 1.2).Length, Is.LessThan(Tol));
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(5)]
        [TestCase(10)]
        public void SameSpeedWithTwoSpinConditionsMatchesIndependentSolutions(double target)
        {
            const double ar = 0.60;
            const double frictionAcceleration = 0.25 * 9.81;
            double u = Math.Sqrt(2 * ar * target);
            var roll = PuttingModel.ToRest(Start, u, 0, PuttingSpin.PureRolling, L0);
            var slide = PuttingModel.ToRest(Start, u, 0, PuttingSpin.NoSpin, L0);
            double rollTime = Math.Sqrt(2 * target / ar);
            double stopDistance = roll.FinalStop.Position.Z - Start.Z;
            Assert.That(stopDistance, Is.EqualTo(target).Within(Tol));
            Assert.That(roll.TotalDuration, Is.EqualTo(rollTime).Within(Tol));
            var halfway = roll.Evaluate(rollTime / 2);
            Assert.That(halfway.Velocity.Z, Is.EqualTo(u / 2).Within(Tol));
            Assert.That(halfway.Position.Z - Start.Z, Is.EqualTo(0.75 * target).Within(Tol));
            Assert.That(roll.Evaluate(rollTime + 1), Is.EqualTo(roll.FinalStop));

            // Uniform sphere starting without spin: rolling begins after losing 2/7 of u.
            double entrySpeed = 5 * u / 7;
            double slideTime = (2 * u / 7) / frictionAcceleration;
            double slideDistance = (u + entrySpeed) * 0.5 * slideTime;
            double expectedDistance = slideDistance + entrySpeed * entrySpeed / (2 * ar);
            double noSpinDistance = slide.FinalStop.Position.Z - Start.Z;
            Assert.That(slide.Initial.AngularVelocity, Is.EqualTo(Vector3d.Zero));
            Assert.That(slide.Initial.Velocity, Is.EqualTo(roll.Initial.Velocity));
            Assert.That(slide.SlideDuration, Is.EqualTo(slideTime).Within(Tol));
            Assert.That(slide.SlideDisplacement.Z, Is.EqualTo(slideDistance).Within(Tol));
            Assert.That(slide.RollingEntry.Velocity.Z, Is.EqualTo(entrySpeed).Within(Tol));
            Assert.That(slide.RollingEntry.AngularVelocity.X * GolfEquipmentSpecs.BallRadius, Is.EqualTo(entrySpeed).Within(Tol));
            Assert.That(slide.Evaluate(slideTime / 2).Velocity.Z, Is.EqualTo((u + entrySpeed) / 2).Within(Tol));
            Assert.That(slide.TotalDuration, Is.EqualTo(slideTime + entrySpeed / ar).Within(Tol));
            Assert.That(noSpinDistance, Is.EqualTo(expectedDistance).Within(Tol));
            Assert.That(slide.FinalStop.Velocity, Is.EqualTo(Vector3d.Zero));
            Assert.That(slide.FinalStop.AngularVelocity, Is.EqualTo(Vector3d.Zero));
            TestContext.WriteLine(FormattableString.Invariant($"PUTT {target} {u:G12} {stopDistance:G12} {roll.TotalDuration:G12} {slide.SlideDuration:G12} {noSpinDistance:G12} {slide.TotalDuration:G12}"));
        }

        [TestCase(PuttingSpin.PureRolling)]
        [TestCase(PuttingSpin.NoSpin)]
        public void ObliqueHeadingsMirrorAndReplayDeterministically(PuttingSpin spin)
        {
            var right = PuttingModel.ToRest(Start, 2, 0.7, spin, L0);
            var left = PuttingModel.ToRest(Start, 2, -0.7, spin, L0);
            var repeat = PuttingModel.ToRest(Start, 2, 0.7, spin, L0);
            Assert.That(right.FinalStop.Position.X, Is.GreaterThan(Start.X));
            Assert.That(left.FinalStop.Position.X - Start.X, Is.EqualTo(Start.X - right.FinalStop.Position.X).Within(Tol));
            Assert.That(left.FinalStop.Position.Z, Is.EqualTo(right.FinalStop.Position.Z).Within(Tol));
            Assert.That(left.TotalDuration, Is.EqualTo(right.TotalDuration).Within(Tol));
            Assert.That(repeat.RollingEntry, Is.EqualTo(right.RollingEntry));
            Assert.That(repeat.FinalStop, Is.EqualTo(right.FinalStop));
        }

        [TestCase(PuttingSpin.PureRolling)]
        [TestCase(PuttingSpin.NoSpin)]
        public void ZeroSpeedIsAlreadyAtRest(PuttingSpin spin)
        {
            var m = PuttingModel.ToRest(Start, 0, 1.1, spin, L0);
            Assert.That(m.TotalDuration, Is.Zero);
            Assert.That(m.Initial.AngularVelocity, Is.EqualTo(Vector3d.Zero));
            Assert.That(m.Evaluate(3), Is.EqualTo(m.Initial));
        }

        [Test]
        public void CallerControlsRollingResistance()
        {
            var p = new GroundMotionParameters(0.25, 1.2, 20);
            var normal = PuttingModel.ToRest(Start, 2.4, 0, PuttingSpin.PureRolling, L0);
            var slower = PuttingModel.ToRest(Start, 2.4, 0, PuttingSpin.PureRolling, p);
            Assert.That(slower.RollDisplacement.Z, Is.EqualTo(normal.RollDisplacement.Z / 2).Within(Tol));
        }

        [TestCase(-0.1, 0)]
        [TestCase(double.NaN, 0)]
        [TestCase(double.PositiveInfinity, 0)]
        [TestCase(double.NegativeInfinity, 0)]
        [TestCase(0, double.NaN)]
        [TestCase(0, double.NegativeInfinity)]
        [TestCase(0, double.PositiveInfinity)]
        public void InvalidLaunchIsRejected(double speed, double heading)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PuttingModel.ToRest(Start, speed, heading, PuttingSpin.NoSpin, L0));
        }

        [Test]
        public void InvalidGroundSpinOrParametersAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PuttingModel.ToRest((1, double.NaN, 2), 1, 0, PuttingSpin.NoSpin, L0));
            Assert.Throws<ArgumentOutOfRangeException>(() => PuttingModel.ToRest(Start, 1, 0, (PuttingSpin)99, L0));
            Assert.Throws<ArgumentNullException>(() => PuttingModel.ToRest(Start, 1, 0, PuttingSpin.NoSpin, null));
        }
    }
}
