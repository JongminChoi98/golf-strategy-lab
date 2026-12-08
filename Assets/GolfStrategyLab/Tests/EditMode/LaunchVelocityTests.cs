using System;
using GolfStrategyLab.Simulation.Core;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Tests
{
    public class LaunchVelocityTests
    {
        private const double Tolerance = 1e-12;

        [TestCase(0, 0, 15)]
        [TestCase(Math.PI / 2, 15, 0)]
        [TestCase(-Math.PI / 2, -15, 0)]
        [TestCase(3 * Math.PI, 0, -15)]
        public void HorizontalLaunchUsesForwardAndRightAxes(double heading, double expectedX, double expectedZ)
        {
            var v = LaunchVelocity.FromAngles(15, 0, heading);
            Assert.That(v.X, Is.EqualTo(expectedX).Within(Tolerance));
            Assert.That(v.Y, Is.Zero);
            Assert.That(v.Z, Is.EqualTo(expectedZ).Within(Tolerance));
        }

        [TestCase(Math.PI / 2, 15)]
        [TestCase(-Math.PI / 2, -15)]
        public void VerticalLaunchHasNoHorizontalSpeed(double elevation, double expectedY)
        {
            var v = LaunchVelocity.FromAngles(15, elevation, 1.23);
            Assert.That(v, Is.EqualTo(new Vector3d(0, expectedY, 0)));
        }

        [Test]
        public void FifteenMetresPerSecondAtThirtyDegreesSplitsUpAndForward()
        {
            var v = LaunchVelocity.FromAngles(15, Math.PI / 6, 0);
            Assert.That(v.X, Is.Zero);
            Assert.That(v.Y, Is.EqualTo(7.5).Within(Tolerance));
            Assert.That(v.Z, Is.EqualTo(12.99038105676658).Within(Tolerance));
        }

        [Test]
        public void ReversingHeadingMirrorsOnlyTheLateralComponent()
        {
            var right = LaunchVelocity.FromAngles(10, -0.2, 0.7);
            var left = LaunchVelocity.FromAngles(10, -0.2, -0.7);
            Assert.That(right.X, Is.GreaterThan(0));
            Assert.That(right.Y, Is.LessThan(0));
            Assert.That(left.X, Is.EqualTo(-right.X).Within(Tolerance));
            Assert.That(left.Y, Is.EqualTo(right.Y).Within(Tolerance));
            Assert.That(left.Z, Is.EqualTo(right.Z).Within(Tolerance));
        }

        [TestCase(0, 0.5, 1.0)]
        [TestCase(15, Math.PI / 6, 0)]
        [TestCase(37.25, -0.75, 14.3)]
        public void ConversionPreservesSpeed(double speed, double elevation, double heading)
        {
            var v = LaunchVelocity.FromAngles(speed, elevation, heading);
            Assert.That(v.Length, Is.EqualTo(speed).Within(Tolerance));
        }

        [TestCase(-1, 0, 0)]
        [TestCase(double.NaN, 0, 0)]
        [TestCase(double.PositiveInfinity, 0, 0)]
        [TestCase(double.NegativeInfinity, 0, 0)]
        [TestCase(0, double.NaN, 0)]
        [TestCase(0, double.PositiveInfinity, 0)]
        [TestCase(0, double.NegativeInfinity, 0)]
        [TestCase(0, Math.PI / 2 + 1e-12, 0)]
        [TestCase(0, -Math.PI / 2 - 1e-12, 0)]
        [TestCase(0, 0, double.NaN)]
        [TestCase(0, 0, double.PositiveInfinity)]
        [TestCase(0, 0, double.NegativeInfinity)]
        public void InvalidLaunchInputsAreRejected(double speed, double elevation, double heading)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LaunchVelocity.FromAngles(speed, elevation, heading));
        }
    }
}
