using System;

namespace GolfStrategyLab.Simulation.Core
{
    internal static class PlaneContact
    {
        private const double TimeTolerance = 1e-9;
        private const int MaxBisections = 64;

        internal static (double ElapsedTime, BallState State, int AccelerationEvaluations) Find(
            BallState initial, double planeY, double stepSize, Func<BallState, Vector3d> acceleration,
            Action<BallState> accepted = null)
        {
            RungeKutta4.ValidateStepSize(stepSize);
            if (!double.IsFinite(planeY))
                throw new ArgumentOutOfRangeException(nameof(planeY));
            if (initial.Position.Y < planeY)
                throw new ArgumentOutOfRangeException(nameof(initial));
            if (IsAtOrBelowPlane(initial, planeY))
                return (0, initial, 0);

            accepted?.Invoke(initial);
            var start = initial;
            int evaluations = 0;
            double elapsed = 0;
            for (int i = 1; i <= RungeKutta4.MaxSteps; i++)
            {
                double next = i * stepSize;
                var end = RungeKutta4.Step(start, next - elapsed, initial.Time + next, acceleration);
                evaluations += 4;
                if (IsAtOrBelowPlane(end, planeY))
                {
                    var hit = RefineContact(initial.Time, planeY, start, end, elapsed, next, acceleration, evaluations);
                    accepted?.Invoke(hit.State);
                    return hit;
                }
                accepted?.Invoke(end);
                elapsed = next;
                start = end;
            }
            throw new InvalidOperationException("No ground contact within the step limit.");
        }

        private static bool IsAtOrBelowPlane(BallState state, double planeY) => state.Position.Y <= planeY && state.Velocity.Y <= 0;

        private static (double ElapsedTime, BallState State, int AccelerationEvaluations) RefineContact(
            double initialTime, double contactY, BallState start, BallState end, double startElapsed, double upper,
            Func<BallState, Vector3d> acceleration, int evaluations)
        {
            double lower = startElapsed;
            for (int i = 0; end.Position.Y != contactY && upper - lower > TimeTolerance; i++)
            {
                if (i == MaxBisections)
                    throw new InvalidOperationException("Ground contact refinement exceeded its iteration limit.");
                double middle = lower + (upper - lower) / 2;
                if (middle <= lower || middle >= upper)
                    throw new ArithmeticException("Contact bracket can no longer be subdivided.");
                var probe = RungeKutta4.Step(start, middle - startElapsed, initialTime + middle, acceleration);
                evaluations += 4;
                if (IsAtOrBelowPlane(probe, contactY))
                {
                    upper = middle;
                    end = probe;
                }
                else
                    lower = middle;
            }

            var centre = new Vector3d(end.Position.X, contactY, end.Position.Z);
            return (upper, new BallState(end.Time, centre, end.Velocity, end.AngularVelocity), evaluations);
        }
    }
}
