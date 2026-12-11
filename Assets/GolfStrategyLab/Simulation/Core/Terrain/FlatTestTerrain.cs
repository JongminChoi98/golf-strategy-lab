using System;

namespace GolfStrategyLab.Simulation.Core.Terrain
{
    /// <summary>The initial flat layout. All coordinates and lengths are L0 assumptions in metres.</summary>
    public sealed class FlatTestTerrain
    {
        public const string EvidenceLevel = "L0";

        public bool IncludesBareGround { get; }
        public TerrainBounds BareGroundBounds { get; } = new TerrainBounds(8, 12, 0, 4);

        public FlatTestTerrain() : this(false) { }

        public FlatTestTerrain(bool includeBareGround) => IncludesBareGround = includeBareGround;

        public (double X, double Y, double Z) RepresentativeStart(LieType lie)
        {
            switch (lie)
            {
                case LieType.Fairway: return (0, GroundHeight, 2);
                case LieType.Rough: return (7, GroundHeight, 2);
                case LieType.BareGround when IncludesBareGround:
                    return ((BareGroundBounds.MinX + BareGroundBounds.MaxX) / 2, GroundHeight,
                            (BareGroundBounds.MinZ + BareGroundBounds.MaxZ) / 2);
                default: throw new ArgumentOutOfRangeException(nameof(lie));
            }
        }

        public TerrainBounds Bounds { get; } = new TerrainBounds(-15, 15, -5, 35);
        public TerrainBounds FairwayBounds { get; } = new TerrainBounds(-6, 6, -5, 20);
        public (double X, double Z) GreenCenter => (0, 20);
        public double GreenRadiusX => 10;
        public double GreenRadiusZ => 8;
        public double GroundHeight => 0;
        public (double X, double Y, double Z) Start => (0, GroundHeight, 0);
        public (double X, double Y, double Z) Hole => (GreenCenter.X, GroundHeight, GreenCenter.Z);

        public bool Contains(double x, double z) => Bounds.Contains(x, z);

        /// <summary>Returns null for points outside the terrain, including non-finite coordinates.</summary>
        public (double Height, TerrainSurface Surface)? Sample(double x, double z)
        {
            if (!Contains(x, z))
                return null;

            if (IsOnGreen(x, z))
                return (GroundHeight, TerrainSurface.Green);

            if (IncludesBareGround && BareGroundBounds.Contains(x, z))
                return (GroundHeight, TerrainSurface.BareGround);

            return (GroundHeight, FairwayBounds.Contains(x, z) ? TerrainSurface.Fairway : TerrainSurface.Rough);
        }

        private bool IsOnGreen(double x, double z)
        {
            double dx = Math.Abs(x - GreenCenter.X);
            if (dx > GreenRadiusX)
                return false;

            // Solve the ellipse equation for its closed world-Z interval at this X.
            double halfSpanZ = GreenRadiusZ * Math.Sqrt((GreenRadiusX - dx) * (GreenRadiusX + dx)) / GreenRadiusX;
            return GreenCenter.Z - halfSpanZ <= z && z <= GreenCenter.Z + halfSpanZ;
        }
    }
}
