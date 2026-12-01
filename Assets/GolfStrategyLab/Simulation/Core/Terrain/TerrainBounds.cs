namespace GolfStrategyLab.Simulation.Core.Terrain
{
    public readonly struct TerrainBounds
    {
        public double MinX { get; }
        public double MaxX { get; }
        public double MinZ { get; }
        public double MaxZ { get; }

        internal TerrainBounds(double minX, double maxX, double minZ, double maxZ)
        {
            MinX = minX;
            MaxX = maxX;
            MinZ = minZ;
            MaxZ = maxZ;
        }

        public bool Contains(double x, double z)
        {
            return MinX <= x && x <= MaxX && MinZ <= z && z <= MaxZ;
        }
    }
}
