using System;

namespace GolfStrategyLab.Simulation.Core
{
    /// <summary>First descending contact with an infinite horizontal plane under uniform gravity.</summary>
    public static class NumericalGravityFlight
    {
        private const double TimeTolerance = 1e-9;
        private const int MaxBisections = 64;
        private static readonly Func<BallState, Vector3d> Acceleration = s => new Vector3d(0, -GravityFlight.Gravity, 0);

        public static (double ElapsedTime, BallState State) FirstGroundContact(BallState initial, double groundHeight,
                                                                              double stepSize)
        {
            RungeKutta4.ValidateStepSize(stepSize);
            if (!double.IsFinite(groundHeight))
                throw new ArgumentOutOfRangeException(nameof(groundHeight));
            double contactY = groundHeight + GolfEquipmentSpecs.BallRadius;
            double clearance = initial.Position.Y - contactY;
            if (clearance < 0 || !double.IsFinite(clearance))
                throw new ArgumentOutOfRangeException(nameof(initial));
            if (clearance == 0 && initial.Velocity.Y <= 0)
                return (0, initial);

            // Uniform gravity is translation invariant. Use height above contact to resolve small displacements.
            var position = new Vector3d(initial.Position.X, clearance, initial.Position.Z);
            var start = new BallState(initial.Time, position, initial.Velocity, initial.AngularVelocity);
            double elapsed = 0;
            for (int i = 1; i <= RungeKutta4.MaxSteps; i++)
            {
                double next = i * stepSize;
                var end = RungeKutta4.Step(start, next - elapsed, initial.Time + next, Acceleration);
                if (IsAtOrBelowPlane(end))
                    return RefineContact(initial.Time, contactY, start, end, elapsed, next);
                elapsed = next;
                start = end;
            }
            throw new InvalidOperationException("No ground contact within the step limit.");
        }

        private static bool IsAtOrBelowPlane(BallState state) => state.Position.Y <= 0 && state.Velocity.Y <= 0;

        private static (double, BallState) RefineContact(double initialTime, double contactY, BallState start,
                                                         BallState end, double startElapsed, double upper)
        {
            double lower = startElapsed;
            for (int i = 0; end.Position.Y != 0 && upper - lower > TimeTolerance; i++)
            {
                if (i == MaxBisections)
                    throw new InvalidOperationException("Ground contact refinement exceeded its iteration limit.");
                double middle = lower + (upper - lower) / 2;
                if (middle <= lower || middle >= upper)
                    throw new ArithmeticException("Contact bracket can no longer be subdivided.");
                var probe = RungeKutta4.Step(start, middle - startElapsed, initialTime + middle, Acceleration);
                if (IsAtOrBelowPlane(probe))
                {
                    upper = middle;
                    end = probe;
                }
                else
                    lower = middle;
            }

            var centre = new Vector3d(end.Position.X, contactY, end.Position.Z);
            return (upper, new BallState(end.Time, centre, end.Velocity, end.AngularVelocity));
        }
    }
}
