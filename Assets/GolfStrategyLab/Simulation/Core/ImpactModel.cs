using System;

namespace GolfStrategyLab.Simulation.Core
{
    public readonly struct ImpactResult
    {
        public BallState Before { get; }
        public BallState After { get; }
        public double NormalImpulse { get; }
        public Vector3d TangentialImpulse { get; }
        public Vector3d SlipBefore { get; }
        public Vector3d SlipAfter { get; }

        internal ImpactResult(BallState before, BallState after, double normalImpulse, Vector3d tangentialImpulse,
                              Vector3d slipBefore, Vector3d slipAfter)
        {
            Before = before;
            After = after;
            NormalImpulse = normalImpulse;
            TangentialImpulse = tangentialImpulse;
            SlipBefore = slipBefore;
            SlipAfter = slipAfter;
        }
    }

    public static class ImpactModel
    {
        private const double Mass = GolfEquipmentSpecs.BallMass;
        private const double Radius = GolfEquipmentSpecs.BallRadius;
        public const double MomentOfInertia = BounceParameters.InertiaFactor * Mass * Radius * Radius;
        internal static readonly Vector3d ContactArm = new Vector3d(0, -Radius, 0);

        internal static void ValidateContact(BallState state, double groundHeight)
        {
            if (!double.IsFinite(groundHeight))
                throw new ArgumentOutOfRangeException(nameof(groundHeight));
            if (state.Position.Y != groundHeight + Radius)
                throw new ArgumentOutOfRangeException(nameof(state), "Centre must be at the plane contact height.");
        }

        public static ImpactResult Resolve(BallState before, double groundHeight, BounceParameters parameters)
        {
            if (parameters == null)
                throw new ArgumentNullException(nameof(parameters));
            ValidateContact(before, groundHeight);
            if (before.Velocity.Y >= 0)
                throw new ArgumentOutOfRangeException(nameof(before), "An impact requires downward velocity.");

            var slip = ContactSlip(before);
            double normal = -(1 + parameters.Restitution) * Mass * before.Velocity.Y;
            var tangent = slip * (-Mass * BounceParameters.InertiaFactor / (1 + BounceParameters.InertiaFactor));
            double required = tangent.Length;
            double limit = parameters.Friction * normal;
            if (!double.IsFinite(required))
                throw new ArithmeticException("Tangential impulse exceeds the supported range.");
            if (required > limit)
                tangent *= limit / required;

            var velocity = new Vector3d(before.Velocity.X + tangent.X / Mass,
                                        -parameters.Restitution * before.Velocity.Y,
                                        before.Velocity.Z + tangent.Z / Mass);
            // The normal impulse is parallel to the contact arm, so only Jt contributes torque.
            var spin = before.AngularVelocity + Vector3d.Cross(ContactArm, tangent) * (1 / MomentOfInertia);
            var after = new BallState(before.Time, before.Position, velocity, spin);
            return new ImpactResult(before, after, normal, tangent, slip, ContactSlip(after));
        }

        internal static Vector3d ContactSlip(BallState state)
        {
            var v = state.Velocity + Vector3d.Cross(state.AngularVelocity, ContactArm);
            var slip = new Vector3d(v.X, 0, v.Z);
            if (!slip.IsFinite)
                throw new ArithmeticException("Contact-point velocity exceeds the supported range.");
            return slip;
        }
    }
}
