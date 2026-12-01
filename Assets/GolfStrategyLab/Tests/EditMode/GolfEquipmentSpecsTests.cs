using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Tests
{
    public class GolfEquipmentSpecsTests
    {
        [Test]
        public void RepresentativeBallUsesMinimumDiameterAndMaximumMassInSI()
        {
            Assert.That(GolfEquipmentSpecs.BallDiameter, Is.EqualTo(0.04267));
            Assert.That(GolfEquipmentSpecs.BallRadius, Is.EqualTo(0.021335));
            Assert.That(GolfEquipmentSpecs.BallMass, Is.EqualTo(0.04593));
        }

        [Test]
        public void RepresentativeHoleUsesRuleDiameterAndMinimumDepthInSI()
        {
            Assert.That(GolfEquipmentSpecs.HoleDiameter, Is.EqualTo(0.108));
            Assert.That(GolfEquipmentSpecs.HoleRadius, Is.EqualTo(0.054));
            Assert.That(GolfEquipmentSpecs.HoleDepth, Is.EqualTo(0.1016));
        }

        [Test]
        public void BallTouchesTheTerrainAtItsStartingPoint()
        {
            var terrain = new FlatTestTerrain();
            var center = GolfEquipmentSpecs.BallCenter(terrain.Start);
            Assert.That(center, Is.EqualTo((0d, 0.021335d, 0d)));
            Assert.That(center.Y - GolfEquipmentSpecs.BallRadius,
                Is.EqualTo(terrain.Sample(center.X, center.Z).Value.Height));
        }

        [Test]
        public void PlacementKeepsHorizontalCoordinatesAndUsesTheSuppliedGroundHeight()
        {
            var center = GolfEquipmentSpecs.BallCenter((2d, 1.5d, -3d));
            Assert.That(center.X, Is.EqualTo(2d));
            Assert.That(center.Z, Is.EqualTo(-3d));
            Assert.That(center.Y - GolfEquipmentSpecs.BallRadius, Is.EqualTo(1.5d).Within(1e-12));
        }
    }
}
