using System;

namespace GolfStrategyLab.Simulation.Core
{
    /// <summary>First descending contact with an infinite horizontal plane under uniform gravity.</summary>
    public static class NumericalGravityFlight
    {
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
            var hit = PlaneContact.Find(start, 0, stepSize, Acceleration);
            var centre = new Vector3d(hit.State.Position.X, contactY, hit.State.Position.Z);
            return (hit.ElapsedTime, new BallState(hit.State.Time, centre, hit.State.Velocity, hit.State.AngularVelocity));
        }
    }
}
