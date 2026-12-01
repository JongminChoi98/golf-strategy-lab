using System;
using GolfStrategyLab.Simulation.Core.Terrain;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Tests
{
    public class FlatTestTerrainTests
    {
        private readonly FlatTestTerrain terrain = new FlatTestTerrain();

        [Test]
        public void LayoutExposesTheL0DimensionsInMetres()
        {
            var bounds = terrain.Bounds;
            var fairway = terrain.FairwayBounds;
            Assert.That(FlatTestTerrain.EvidenceLevel, Is.EqualTo("L0"));
            Assert.That((bounds.MinX, bounds.MaxX, bounds.MinZ, bounds.MaxZ), Is.EqualTo((-15d, 15d, -5d, 35d)));
            Assert.That((fairway.MinX, fairway.MaxX, fairway.MinZ, fairway.MaxZ), Is.EqualTo((-6d, 6d, -5d, 20d)));
            Assert.That(terrain.GreenCenter, Is.EqualTo((0d, 20d)));
            Assert.That((terrain.GreenRadiusX, terrain.GreenRadiusZ), Is.EqualTo((10d, 8d)));
        }

        [Test]
        public void GroundLandmarksAreTwentyMetresApartAlongPositiveZ()
        {
            var start = terrain.Start;
            var hole = terrain.Hole;
            Assert.That(start, Is.EqualTo((0d, 0d, 0d)));
            Assert.That(hole, Is.EqualTo((0d, 0d, 20d)));
            Assert.That(terrain.Sample(start.X, start.Z)?.Height, Is.EqualTo(start.Y));
            Assert.That(terrain.Sample(hole.X, hole.Z)?.Height, Is.EqualTo(hole.Y));

            double dx = hole.X - start.X;
            double dz = hole.Z - start.Z;
            Assert.That(Math.Sqrt(dx * dx + dz * dz), Is.EqualTo(20d));
        }

        [TestCase(-15, -5)]
        [TestCase(15, -5)]
        [TestCase(-15, 35)]
        [TestCase(15, 35)]
        [TestCase(-15, 15)]
        [TestCase(15, 15)]
        [TestCase(0, -5)]
        [TestCase(0, 35)]
        public void TerrainIncludesItsEdgesAndCorners(double x, double z)
        {
            Assert.That(terrain.Contains(x, z), Is.True);
            Assert.That(terrain.Sample(x, z)?.Height, Is.EqualTo(0d));
        }

        [TestCase(-15.000000001, 15)]
        [TestCase(15.000000001, 15)]
        [TestCase(0, -5.000000001)]
        [TestCase(0, 35.000000001)]
        [TestCase(double.NaN, 20)]
        [TestCase(0, double.NaN)]
        [TestCase(double.PositiveInfinity, 20)]
        [TestCase(double.NegativeInfinity, 20)]
        [TestCase(0, double.PositiveInfinity)]
        [TestCase(0, double.NegativeInfinity)]
        public void OutsideOrNonFiniteCoordinatesHaveNoGround(double x, double z)
        {
            Assert.That(terrain.Contains(x, z), Is.False);
            Assert.That(terrain.Sample(x, z).HasValue, Is.False);
        }

        [TestCase(0, 20, TerrainSurface.Green)]
        [TestCase(-10, 20, TerrainSurface.Green)]
        [TestCase(10, 20, TerrainSurface.Green)]
        [TestCase(0, 12, TerrainSurface.Green)]
        [TestCase(0, 28, TerrainSurface.Green)]
        [TestCase(0, 11.999999999, TerrainSurface.Fairway)]
        [TestCase(-8, 15.2, TerrainSurface.Green)]
        [TestCase(6, 13.6, TerrainSurface.Green)]
        [TestCase(6, 13.599999999, TerrainSurface.Fairway)]
        [TestCase(0, 0, TerrainSurface.Fairway)]
        [TestCase(-6, -5, TerrainSurface.Fairway)]
        [TestCase(6, -5, TerrainSurface.Fairway)]
        [TestCase(-6.000000001, 0, TerrainSurface.Rough)]
        [TestCase(6.000000001, 0, TerrainSurface.Rough)]
        [TestCase(9, 26, TerrainSurface.Rough)]
        [TestCase(0, 28.000000001, TerrainSurface.Rough)]
        public void SamplesReturnTheSurfaceAtZeroHeight(double x, double z, TerrainSurface expected)
        {
            var sample = terrain.Sample(x, z);
            Assert.That(sample?.Surface, Is.EqualTo(expected));
            Assert.That(sample?.Height, Is.EqualTo(0d));
        }

        [Test]
        public void GreenTakesPriorityOnTheFairwayBoundary()
        {
            Assert.That(terrain.FairwayBounds.Contains(6, 20), Is.True);
            Assert.That(terrain.FairwayBounds.Contains(6, 20.000000001), Is.False);
            Assert.That(terrain.Sample(6, 20)?.Surface, Is.EqualTo(TerrainSurface.Green));
        }

        [Test]
        public void ObliqueGreenEdgeIncludesTheEndpointAndExcludesTheNextDouble()
        {
            const double edgeZ = 24.8;
            double nextZ = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(edgeZ) + 1);
            Assert.That(terrain.Sample(8, edgeZ)?.Surface, Is.EqualTo(TerrainSurface.Green));
            Assert.That(terrain.Sample(8, nextZ)?.Surface, Is.EqualTo(TerrainSurface.Rough));
        }
    }
}
