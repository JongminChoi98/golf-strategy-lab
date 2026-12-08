using System;

namespace GolfStrategyLab.Simulation.Core
{
    /// <summary>Analytical motion under uniform downward gravity, in SI units.</summary>
    public static class GravityFlight
    {
        public const double Gravity = 9.81;

        /// <summary>Evaluates the unconstrained parabola after an additional elapsed time in seconds.</summary>
        public static BallState EvaluateFreeFlight(BallState initial, double elapsedTime)
        {
            if (!double.IsFinite(elapsedTime) || elapsedTime < 0)
                throw new ArgumentOutOfRangeException(nameof(elapsedTime));
            if (elapsedTime == 0)
                return initial;

            double halfDeltaV = (Gravity / 2) * elapsedTime;
            double meanVerticalVelocity = initial.Velocity.Y - halfDeltaV;
            double y = initial.Position.Y + meanVerticalVelocity * elapsedTime;
            double vy = initial.Velocity.Y - Gravity * elapsedTime;
            return StateAt(initial, elapsedTime, y, vy);
        }

        /// <summary>Returns seconds from initial and the pre-impact state at an infinite horizontal plane.</summary>
        public static (double ElapsedTime, BallState State) FirstGroundContact(BallState initial, double groundHeight)
        {
            if (!double.IsFinite(groundHeight))
                throw new ArgumentOutOfRangeException(nameof(groundHeight));

            double contactY = groundHeight + GolfEquipmentSpecs.BallRadius;
            double clearance = initial.Position.Y - contactY;
            if (clearance < 0)
                throw new ArgumentOutOfRangeException(nameof(initial), "The ball starts below the contact plane.");
            if (!double.IsFinite(clearance))
                throw new OverflowException("Ground clearance exceeds the double range.");

            double vy = initial.Velocity.Y;
            if (clearance == 0 && vy <= 0)
                return (0, initial);

            // sqrt(vy² + 2*g*clearance), using a scaled norm so neither square needs to fit.
            double dropSpeed = Math.Sqrt(2 * Gravity) * Math.Sqrt(clearance);
            double impactSpeedY = new Vector3d(vy, dropSpeed, 0).Length;
            double elapsed;
            if (clearance == 0)
                elapsed = vy / (Gravity / 2);
            else if (vy >= 0)
                elapsed = vy / Gravity + impactSpeedY / Gravity;
            else
                // Rationalized descending root, avoiding subtraction of nearly equal speeds.
                elapsed = clearance / (impactSpeedY / 2 - vy / 2);

            if (elapsed == 0 || !double.IsFinite(elapsed))
                throw new OverflowException("Positive contact duration is outside the double range.");

            return (elapsed, StateAt(initial, elapsed, contactY, -impactSpeedY));
        }

        private static BallState StateAt(BallState initial, double elapsed, double y, double vy)
        {
            var velocity = initial.Velocity;
            var position = new Vector3d(initial.Position.X + velocity.X * elapsed,
                                        y,
                                        initial.Position.Z + velocity.Z * elapsed);
            double time = initial.Time + elapsed;
            if (!double.IsFinite(time) || !position.IsFinite || !double.IsFinite(vy))
                throw new OverflowException("Flight state exceeds the double range.");

            return new BallState(time, position, new Vector3d(velocity.X, vy, velocity.Z), initial.AngularVelocity);
        }
    }
}
