using System;

namespace GolfStrategyLab.Simulation.Core
{
    /// <summary>Still-air translation with constant angular velocity (rad/s) in world coordinates.</summary>
    public sealed class AerodynamicFlight
    {
        private static readonly Vector3d Gravity = new Vector3d(0, -GravityFlight.Gravity, 0);
        private readonly AerodynamicParameters parameters;
        private readonly double forceScale;
        private readonly Func<BallState, Vector3d> acceleration;

        public AerodynamicFlight(AerodynamicParameters parameters)
        {
            this.parameters = parameters;
            double area = Math.PI * GolfEquipmentSpecs.BallRadius * GolfEquipmentSpecs.BallRadius;
            forceScale = parameters.AirDensity * (0.5 * area / GolfEquipmentSpecs.BallMass);
            acceleration = Acceleration;
        }

        public Vector3d Acceleration(BallState state)
        {
            if (forceScale == 0)
                return Gravity;
            double speed = state.Velocity.Length;
            if (speed == 0)
                return Gravity;
            if (!double.IsFinite(speed))
                throw new ArithmeticException("Speed exceeds the supported range.");

            var direction = Divide(state.Velocity, speed);
            double scale = forceScale * speed;
            var total = Gravity - direction * (scale * parameters.DragCoefficient * speed);
            if (parameters.LiftSlope > 0 && parameters.MaxLiftCoefficient > 0)
                total += Lift(state.AngularVelocity, state.Velocity, speed, scale);
            if (!total.IsFinite)
                throw new ArithmeticException("Aerodynamic acceleration exceeds the supported range.");
            return total;
        }

        private Vector3d Lift(Vector3d spin, Vector3d velocity, double speed, double scale)
        {
            // Scale both inputs before crossing to avoid overflow from forming omega x v.
            double spinScale = MaxComponent(spin);
            if (spinScale == 0)
                return Vector3d.Zero;
            var scaledVelocity = Divide(velocity, MaxComponent(velocity));
            var cross = Vector3d.Cross(Divide(spin, spinScale), scaledVelocity);
            double length = cross.Length;
            if (length == 0)
                return Vector3d.Zero;

            double transverseSpin = spinScale * (length / scaledVelocity.Length);
            // speed * Cl = min(speed * ClMax, k * r * transverseSpin).
            double liftSpeed = Math.Min(speed * parameters.MaxLiftCoefficient,
                                        parameters.LiftSlope * GolfEquipmentSpecs.BallRadius * transverseSpin);
            return Divide(cross, length) * (scale * liftSpeed);
        }

        private static double MaxComponent(Vector3d v) => Math.Max(Math.Abs(v.X), Math.Max(Math.Abs(v.Y), Math.Abs(v.Z)));
        private static Vector3d Divide(Vector3d v, double by) => new Vector3d(v.X / by, v.Y / by, v.Z / by);

        public BallState EvaluateFreeFlight(BallState initial, double elapsedTime, double stepSize) =>
            RungeKutta4.Integrate(initial, elapsedTime, stepSize, acceleration);

        public (double ElapsedTime, BallState State, int AccelerationEvaluations) FirstGroundContact(
            BallState initial, double groundHeight, double stepSize) =>
            FirstGroundContact(initial, groundHeight, stepSize, null);

        internal (double ElapsedTime, BallState State, int AccelerationEvaluations) FirstGroundContact(
            BallState initial, double groundHeight, double stepSize, Action<BallState> accepted) =>
            PlaneContact.Find(initial, groundHeight + GolfEquipmentSpecs.BallRadius, stepSize, acceleration, accepted);
    }
}
