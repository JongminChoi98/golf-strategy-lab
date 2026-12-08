using GolfStrategyLab.Simulation.Core;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Tests
{
    public class Vector3dTests
    {
        [Test]
        public void ArithmeticUsesEachComponentWithoutModifyingOperands()
        {
            var a = new Vector3d(1, -2, 4);
            var b = new Vector3d(-3, 2, 0.5);
            Assert.That(a + b, Is.EqualTo(new Vector3d(-2, 0, 4.5)));
            Assert.That(a - b, Is.EqualTo(new Vector3d(4, -4, 3.5)));
            Assert.That(b * -2, Is.EqualTo(new Vector3d(6, -4, -1)));
            Assert.That(-2 * b, Is.EqualTo(b * -2));
            Assert.That(a, Is.EqualTo(new Vector3d(1, -2, 4)));
            Assert.That(b, Is.EqualTo(new Vector3d(-3, 2, 0.5)));
        }

        [Test]
        public void LengthUsesAllThreeComponents()
        {
            var v = new Vector3d(2, -3, 6);
            Assert.That(v.LengthSquared, Is.EqualTo(49));
            Assert.That(v.Length, Is.EqualTo(7).Within(1e-12));
            Assert.That(v.IsFinite, Is.True);
        }

        [TestCase(1e200)]
        [TestCase(1e-200)]
        public void RepresentableLengthSurvivesExtremeMagnitudes(double magnitude)
        {
            var v = new Vector3d(0, -magnitude, 0);
            Assert.That(v.Length, Is.EqualTo(magnitude));
        }

        [Test]
        public void ZeroHasThreeZeroComponentsAndZeroLength()
        {
            Assert.That(Vector3d.Zero, Is.EqualTo(new Vector3d(0, 0, 0)));
            Assert.That(Vector3d.Zero.LengthSquared, Is.Zero);
            Assert.That(Vector3d.Zero.Length, Is.Zero);
            Assert.That(Vector3d.Zero.IsFinite, Is.True);
        }

        [TestCase(double.NaN, 0, 0)]
        [TestCase(0, double.PositiveInfinity, 0)]
        [TestCase(0, 0, double.NegativeInfinity)]
        public void NonFiniteComponentIsDetectable(double x, double y, double z)
        {
            Assert.That(new Vector3d(x, y, z).IsFinite, Is.False);
        }
    }
}
