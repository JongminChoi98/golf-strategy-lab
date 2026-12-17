using System;

namespace GolfStrategyLab.Simulation.Core
{
    /// <summary>One ordered stream per run. Never shared with Unity or another run.</summary>
    public sealed class RandomSampler
    {
        public const string Version = "splitmix64-polar-trunc3-v1";
        private ulong state;

        public RandomSampler(ulong seed) => state = seed;

        public ulong NextUInt64()
        {
            unchecked
            {
                ulong z = state += 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        private double SignedUniform() => (NextUInt64() >> 11) * (2.0 / 9007199254740992.0) - 1;

        public double TruncatedNormal()
        {
            // Marsaglia polar. Keep only the first variate. Reject tails, never clamp to the endpoints.
            while (true)
            {
                double x = SignedUniform(), y = SignedUniform();
                double s = x * x + y * y;
                if (s == 0 || s >= 1) continue;
                double z = x * Math.Sqrt(-2 * Math.Log(s) / s);
                if (Math.Abs(z) <= 3) return z;
            }
        }
    }
}
