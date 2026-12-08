using System;

namespace GolfStrategyLab.Simulation.Core
{
    public readonly struct AerodynamicParameters
    {
        public double AirDensity { get; }
        public double DragCoefficient { get; }
        public double LiftSlope { get; }
        public double MaxLiftCoefficient { get; }

        // Synthetic short-game comparison parameters. Not a calibration for a ball model.
        public static AerodynamicParameters DevelopmentL0 => new AerodynamicParameters(1.225, 0.30, 0.60, 0.30);

        public AerodynamicParameters(double airDensity, double dragCoefficient, double liftSlope, double maxLiftCoefficient)
        {
            AirDensity = Nonnegative(airDensity, nameof(airDensity));
            DragCoefficient = Nonnegative(dragCoefficient, nameof(dragCoefficient));
            LiftSlope = Nonnegative(liftSlope, nameof(liftSlope));
            MaxLiftCoefficient = Nonnegative(maxLiftCoefficient, nameof(maxLiftCoefficient));
        }

        private static double Nonnegative(double value, string name)
        {
            if (!double.IsFinite(value) || value < 0)
                throw new ArgumentOutOfRangeException(name);
            return value;
        }
    }
}
