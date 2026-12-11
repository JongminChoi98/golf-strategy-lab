using System;
using GolfStrategyLab.Simulation.Core.Terrain;

namespace GolfStrategyLab.Simulation.Core
{
    public sealed class SurfaceProperties
    {
        public double Restitution { get; }
        public double ImpactFriction { get; }
        public GroundMotionParameters Ground { get; }

        public SurfaceProperties(double restitution, double impactFriction, GroundMotionParameters ground)
        {
            if (!double.IsFinite(restitution) || restitution < 0 || restitution > 1)
                throw new ArgumentOutOfRangeException(nameof(restitution));
            if (!double.IsFinite(impactFriction) || impactFriction < 0)
                throw new ArgumentOutOfRangeException(nameof(impactFriction));
            Restitution = restitution;
            ImpactFriction = impactFriction;
            Ground = ground ?? throw new ArgumentNullException(nameof(ground));
        }
    }

    public sealed class SurfaceProfile
    {
        public string Id { get; }
        public string EvidenceLevel => "L0";
        private readonly SurfaceProperties[] surfaces;

        public static SurfaceProfile DevelopmentL0 { get; } = new SurfaceProfile("surface-l0-v1",
            green: new SurfaceProperties(0.35, 0.28, new GroundMotionParameters(0.21, 0.48, 16)),
            fairway: new SurfaceProperties(0.40, 0.30, GroundMotionParameters.DevelopmentL0),
            rough: new SurfaceProperties(0.27, 0.42, new GroundMotionParameters(0.34, 1.05, 28)),
            bareGround: new SurfaceProperties(0.52, 0.24, new GroundMotionParameters(0.18, 0.52, 14)));

        public SurfaceProfile(string id, SurfaceProperties green, SurfaceProperties fairway,
                              SurfaceProperties rough, SurfaceProperties bareGround)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Profile ID required.", nameof(id));
            Id = id;
            surfaces = new[] { green, fairway, rough, bareGround };
            if (Array.Exists(surfaces, p => p == null)) throw new ArgumentException("All four surfaces are required.");
        }

        public SurfaceProperties this[TerrainSurface surface] => surfaces[(int)surface];
    }
}
