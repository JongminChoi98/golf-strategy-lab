using System;

namespace GolfStrategyLab.Simulation.Core
{
    public sealed class BounceParameters
    {
        // I/(m*r²) for the homogeneous sphere assumed by the impact model.
        public const double InertiaFactor = 2d / 5;
        public double Restitution { get; }
        public double Friction { get; }
        public double ExitVerticalSpeed { get; }
        public int MaxImpacts { get; }
        public static BounceParameters DevelopmentL0 { get; } = new BounceParameters(0.40, 0.30, 0.30, 32);

        public BounceParameters(double restitution, double friction, double exitVerticalSpeed, int maxImpacts)
        {
            if (!double.IsFinite(restitution) || restitution < 0 || restitution > 1)
                throw new ArgumentOutOfRangeException(nameof(restitution));
            if (!double.IsFinite(friction) || friction < 0)
                throw new ArgumentOutOfRangeException(nameof(friction));
            if (!double.IsFinite(exitVerticalSpeed) || exitVerticalSpeed < 0)
                throw new ArgumentOutOfRangeException(nameof(exitVerticalSpeed));
            if (maxImpacts < 1)
                throw new ArgumentOutOfRangeException(nameof(maxImpacts));

            Restitution = restitution;
            Friction = friction;
            ExitVerticalSpeed = exitVerticalSpeed;
            MaxImpacts = maxImpacts;
        }
    }
}
