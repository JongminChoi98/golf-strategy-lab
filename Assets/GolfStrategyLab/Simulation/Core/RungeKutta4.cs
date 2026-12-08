using System;

namespace GolfStrategyLab.Simulation.Core
{
    /// <summary>Fixed-step RK4 for translation. Acceleration reads absolute state time (s) and returns m/s².</summary>
    public static class RungeKutta4
    {
        public const int MaxSteps = 100000;

        public static BallState Integrate(BallState initial, double elapsedTime, double stepSize,
                                          Func<BallState, Vector3d> acceleration)
        {
            ValidateStepSize(stepSize);
            if (acceleration == null)
                throw new ArgumentNullException(nameof(acceleration));
            if (!double.IsFinite(elapsedTime) || elapsedTime < 0)
                throw new ArgumentOutOfRangeException(nameof(elapsedTime));
            if (!ReachesEndpoint(MaxSteps, stepSize, MaxSteps * stepSize, elapsedTime))
                throw new InvalidOperationException("Integration exceeds the step limit.");

            var state = initial;
            double elapsed = 0;
            for (int i = 1; elapsed < elapsedTime && i <= MaxSteps; i++)
            {
                double gridTime = i * stepSize;
                double next = ReachesEndpoint(i, stepSize, gridTime, elapsedTime) ? elapsedTime : gridTime;
                state = Step(state, next - elapsed, initial.Time + next, acceleration);
                elapsed = next;
            }

            if (elapsed < elapsedTime)
                throw new InvalidOperationException("Integration did not reach the requested time.");
            return state;
        }

        // Both times are nonnegative. A product can round one representable value below
        // the requested endpoint (e.g. 3 * 0.3). Integrate the full remaining duration.
        private static bool ReachesEndpoint(int steps, double stepSize, double gridTime, double requested)
        {
            return gridTime >= requested ||
                   (BitConverter.DoubleToInt64Bits(gridTime) + 1 == BitConverter.DoubleToInt64Bits(requested)
                    && requested / steps == stepSize);
        }

        internal static void ValidateStepSize(double stepSize)
        {
            if (!double.IsFinite(stepSize) || stepSize <= 0)
                throw new ArgumentOutOfRangeException(nameof(stepSize));
        }

        internal static BallState Step(BallState start, double h, double endTime, Func<BallState, Vector3d> acceleration)
        {
            double half = h / 2;
            double middle = start.Time + half;
            if (!double.IsFinite(endTime) || !(start.Time < middle && middle < endTime))
                throw new ArithmeticException("RK4 stage times cannot advance at this precision.");

            var a1 = Evaluate(acceleration, start);
            var s2 = Offset(start, middle, half, start.Velocity, a1);
            var a2 = Evaluate(acceleration, s2);
            var s3 = Offset(start, middle, half, s2.Velocity, a2);
            var a3 = Evaluate(acceleration, s3);
            var s4 = Offset(start, endTime, h, s3.Velocity, a3);
            var a4 = Evaluate(acceleration, s4);
            var meanV = WeightedMean(start.Velocity, s2.Velocity, s3.Velocity, s4.Velocity);
            var meanA = WeightedMean(a1, a2, a3, a4);
            return Offset(start, endTime, h, meanV, meanA);
        }

        private static Vector3d WeightedMean(Vector3d k1, Vector3d k2, Vector3d k3, Vector3d k4)
        {
            return k1 * (1d / 6) + k2 * (1d / 3) + k3 * (1d / 3) + k4 * (1d / 6);
        }

        private static Vector3d Evaluate(Func<BallState, Vector3d> acceleration, BallState state)
        {
            var value = acceleration(state);
            if (!value.IsFinite)
                throw new ArithmeticException("Acceleration must be finite at every stage.");
            return value;
        }

        private static BallState Offset(BallState start, double time, double h, Vector3d dp, Vector3d dv)
        {
            // BallState validates intermediate and final positions and velocities.
            return new BallState(time, start.Position + dp * h, start.Velocity + dv * h, start.AngularVelocity);
        }
    }
}
