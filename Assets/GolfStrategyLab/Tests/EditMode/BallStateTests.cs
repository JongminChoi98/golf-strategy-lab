using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Tests
{
    public class BallStateTests
    {
        [Test]
        public void SnapshotStoresInputsInDoublePrecision()
        {
            var position = new Vector3d(1.000000001, 2, -4);
            var velocity = new Vector3d(0.125, -0.25, 1.5);
            var spin = new Vector3d(-25, 100, 1);
            var state = new BallState(2.000000001, position, velocity, spin);
            Assert.That(state.Time, Is.EqualTo(2.000000001));
            Assert.That(state.Position, Is.EqualTo(position));
            Assert.That(state.Velocity, Is.EqualTo(velocity));
            Assert.That(state.AngularVelocity, Is.EqualTo(spin));
        }

        [TestCase(typeof(Vector3d))]
        [TestCase(typeof(BallState))]
        public void SnapshotAndComponentsAreReadonlyValueTypes(Type type)
        {
            Assert.That(type.IsValueType, Is.True);
            Assert.That(type.IsDefined(typeof(IsReadOnlyAttribute), false), Is.True);
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                Assert.That(property.CanWrite, Is.False, property.Name);
        }

        [Test]
        public void LaunchPositionUsesTheBallCentreAboveTheGroundStart()
        {
            var start = new FlatTestTerrain().Start;
            var centre = GolfEquipmentSpecs.BallCenter(start);
            var state = new BallState(0, new Vector3d(centre.X, centre.Y, centre.Z),
                                      Vector3d.Zero, Vector3d.Zero);
            Assert.That(state.Position.X, Is.EqualTo(start.X));
            Assert.That(state.Position.Y, Is.EqualTo(start.Y + GolfEquipmentSpecs.BallRadius));
            Assert.That(state.Position.Z, Is.EqualTo(start.Z));
        }

        [TestCase(-0.01)]
        [TestCase(double.NaN)]
        [TestCase(double.NegativeInfinity)]
        [TestCase(double.PositiveInfinity)]
        public void InvalidTimeIsRejected(double time)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new BallState(time, Vector3d.Zero, Vector3d.Zero, Vector3d.Zero));
        }

        [Test]
        public void EachVectorMustBeFinite()
        {
            var zero = Vector3d.Zero;
            var invalid = new Vector3d(0, double.NaN, 0);
            Assert.Throws<ArgumentOutOfRangeException>(() => new BallState(0, invalid, zero, zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BallState(0, zero, invalid, zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BallState(0, zero, zero, invalid));
        }
    }
}
