using System;
using GolfStrategyLab.Simulation.Core.Terrain;

namespace GolfStrategyLab.Simulation.Core
{
    public enum LieType { Fairway, Rough, BareGround }
    public enum ShotType { Putting, BumpAndRun, Pitch, Lob }

    /// <summary>Deterministic L0 input. Strength is a fraction of the shot's reference ball speed.</summary>
    public sealed class ShotInput
    {
        public LieType Lie { get; }
        public ShotType Shot { get; }
        public (double X, double Y, double Z) GroundStart { get; }
        public double Heading { get; }
        public double Strength { get; }

        public ShotInput(LieType lie, ShotType shot, (double X, double Y, double Z) groundStart,
                         double heading, double strength)
        {
            if (!Enum.IsDefined(typeof(LieType), lie)) throw new ArgumentOutOfRangeException(nameof(lie));
            if (!Enum.IsDefined(typeof(ShotType), shot)) throw new ArgumentOutOfRangeException(nameof(shot));
            if (!double.IsFinite(groundStart.X) || !double.IsFinite(groundStart.Y) || !double.IsFinite(groundStart.Z))
                throw new ArgumentOutOfRangeException(nameof(groundStart));
            if (!double.IsFinite(heading)) throw new ArgumentOutOfRangeException(nameof(heading));
            if (!double.IsFinite(strength) || strength < 0 || strength > 1)
                throw new ArgumentOutOfRangeException(nameof(strength));
            Lie = lie;
            Shot = shot;
            GroundStart = groundStart;
            Heading = heading;
            Strength = strength;
        }

        internal TerrainSurface StartSurface => Lie == LieType.Fairway ? TerrainSurface.Fairway :
                                                Lie == LieType.Rough ? TerrainSurface.Rough : TerrainSurface.BareGround;

        public LaunchConditions Launch()
        {
            // Synthetic ball outputs, not club speed or club loft. Angles in degrees, backspin in rpm.
            (double speed, double angle, double rpm) reference;
            switch (Shot)
            {
                case ShotType.Putting: reference = (3, 0, 0); break;
                case ShotType.BumpAndRun: reference = (6, 15, 1000); break;
                case ShotType.Pitch: reference = (8, 35, 2400); break;
                default: reference = (9, 55, 3600); break;
            }
            (double speed, double angle, double spin) lie = Lie == LieType.Rough ? (0.85, 3, 0.70) :
                Lie == LieType.BareGround ? (1.05, -2, 0.90) : (1, 0, 1);
            double speed = Strength * reference.speed * lie.speed;
            double angle = Shot == ShotType.Putting ? 0 : (reference.angle + lie.angle) * Math.PI / 180;
            double backspin = Strength * reference.rpm * lie.spin * (2 * Math.PI / 60);
            return LaunchAt(speed, angle, Heading, backspin);
        }

        internal LaunchConditions LaunchAt(double speed, double angle, double heading, double backspin)
        {
            if (Shot == ShotType.Putting)
                return new LaunchConditions(speed, 0, heading,
                    PuttingModel.CreateInitial(GroundStart, speed, heading, PuttingSpin.PureRolling));

            var omega = new Vector3d(-Math.Cos(heading) * backspin, 0, Math.Sin(heading) * backspin);
            var centre = GolfEquipmentSpecs.BallCenter(GroundStart);
            var state = new BallState(0, new Vector3d(centre.X, centre.Y, centre.Z),
                LaunchVelocity.FromAngles(speed, angle, heading), omega);
            return new LaunchConditions(speed, angle, heading, state);
        }
    }

    public readonly struct LaunchConditions
    {
        public double BallSpeed { get; }
        public double Elevation { get; }
        public double Heading { get; }
        public BallState Initial { get; }

        internal LaunchConditions(double speed, double elevation, double heading, BallState initial)
        {
            BallSpeed = speed;
            Elevation = elevation;
            Heading = heading;
            Initial = initial;
        }
    }
}
