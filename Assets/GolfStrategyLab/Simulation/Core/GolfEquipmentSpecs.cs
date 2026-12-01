namespace GolfStrategyLab.Simulation.Core
{
    /// <summary>Representative ball and cup dimensions in metres, and ball mass in kilograms.</summary>
    public static class GolfEquipmentSpecs
    {
        public const double BallDiameter = 0.04267; // Minimum permitted diameter.
        public const double BallRadius = BallDiameter / 2;
        public const double BallMass = 0.04593;     // Maximum permitted mass.
        public const double HoleDiameter = 0.108;
        public const double HoleRadius = HoleDiameter / 2;
        public const double HoleDepth = 0.1016;     // Minimum permitted depth.

        public static (double X, double Y, double Z) BallCenter((double X, double Y, double Z) ground)
        {
            return (ground.X, ground.Y + BallRadius, ground.Z);
        }
    }
}
