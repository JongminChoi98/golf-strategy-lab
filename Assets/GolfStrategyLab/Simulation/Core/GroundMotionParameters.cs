using System;

namespace GolfStrategyLab.Simulation.Core
{
    public sealed class GroundMotionParameters
    {
        public double SlidingFriction { get; }
        public double RollingDeceleration { get; }
        public double VerticalSpinDeceleration { get; }
        public static GroundMotionParameters DevelopmentL0 { get; } = new GroundMotionParameters(0.25, 0.60, 20);

        public GroundMotionParameters(double slidingFriction, double rollingDeceleration, double verticalSpinDeceleration)
        {
            SlidingFriction = Positive(slidingFriction, nameof(slidingFriction));
            RollingDeceleration = Positive(rollingDeceleration, nameof(rollingDeceleration));
            VerticalSpinDeceleration = Positive(verticalSpinDeceleration, nameof(verticalSpinDeceleration));
        }

        private static double Positive(double value, string name)
        {
            if (!double.IsFinite(value) || value <= 0)
                throw new ArgumentOutOfRangeException(name);
            return value;
        }
    }
}
