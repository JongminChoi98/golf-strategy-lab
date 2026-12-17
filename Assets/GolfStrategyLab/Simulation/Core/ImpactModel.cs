using System;
using GolfStrategyLab.Simulation.Core.Terrain;

namespace GolfStrategyLab.Simulation.Core
{
    public readonly struct ImpactResult
    {
        public TerrainSurface? Surface { get; }
        public SurfaceProperties AppliedProperties { get; }
        public BallState Before { get; }
        public BallState After { get; }
        public double NormalImpulse { get; }
        public Vector3d TangentialImpulse { get; }
        public Vector3d SlipBefore { get; }
        public Vector3d SlipAfter { get; }
        internal bool StickingImpulse { get; }

        internal ImpactResult(BallState before, BallState after, double normalImpulse, Vector3d tangentialImpulse,
                              Vector3d slipBefore, Vector3d slipAfter, bool stickingImpulse, TerrainSurface? surface = null,
                              SurfaceProperties properties = null)
        {
            Surface = surface;
            AppliedProperties = properties;
            Before = before;
            After = after;
            NormalImpulse = normalImpulse;
            TangentialImpulse = tangentialImpulse;
            SlipBefore = slipBefore;
            SlipAfter = slipAfter;
            StickingImpulse = stickingImpulse;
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
            return Resolve(before, groundHeight, parameters.Restitution, parameters.Friction);
        }

        internal static ImpactResult Resolve(BallState before, double groundHeight, double restitution, double friction,
                                             TerrainSurface? surface = null, SurfaceProperties properties = null)
        {
            ValidateContact(before, groundHeight);
            if (before.Velocity.Y >= 0)
                throw new ArgumentOutOfRangeException(nameof(before), "An impact requires downward velocity.");

            var slip = ContactSlip(before);
            double normal = -(1 + restitution) * Mass * before.Velocity.Y;
            var tangent = slip * (-Mass * BounceParameters.InertiaFactor / (1 + BounceParameters.InertiaFactor));
            double required = tangent.Length;
            double limit = friction * normal;
            if (!double.IsFinite(required))
                throw new ArithmeticException("Tangential impulse exceeds the supported range.");
            if (required > limit)
                tangent *= limit / required;

            var velocity = new Vector3d(before.Velocity.X + tangent.X / Mass,
                                        -restitution * before.Velocity.Y,
                                        before.Velocity.Z + tangent.Z / Mass);
            // The normal impulse is parallel to the contact arm, so only Jt contributes torque.
            var spin = before.AngularVelocity + Vector3d.Cross(ContactArm, tangent) * (1 / MomentOfInertia);
            var after = new BallState(before.Time, before.Position, velocity, spin);
            return new ImpactResult(before, after, normal, tangent, slip, ContactSlip(after),
                                    required > 0 && required <= limit, surface, properties);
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
