using System;
using System.Collections.Generic;

namespace GolfStrategyLab.Simulation.Core
{
    public sealed class ShotSegment
    {
        public ShotPhase Phase { get; }
        public IReadOnlyList<BallState> Samples { get; }
        public BallState Start => Samples[0];
        public BallState End => Samples[Samples.Count - 1];
        private readonly GroundMotionResult ground;

        internal ShotSegment(ShotPhase phase, List<BallState> accepted)
        {
            Phase = phase;
            Samples = accepted.AsReadOnly();
        }

        internal ShotSegment(ShotPhase phase, BallState start, BallState end, GroundMotionResult ground)
        {
            Phase = phase;
            this.ground = ground;
            Samples = Array.AsReadOnly(phase == ShotPhase.Rest ? new[] {end} : new[] {start, end});
        }

        // Called only inside this segment. Air interpolation is exclusively for playback.
        public BallState Evaluate(double time)
        {
            if (!double.IsFinite(time) || time < Start.Time || time > End.Time)
                throw new ArgumentOutOfRangeException(nameof(time));
            if (time == Start.Time) return Start;
            if (time == End.Time) return End;
            if (ground != null) return ground.Evaluate(time - ground.Initial.Time);

            int lo = 0, hi = Samples.Count - 1;
            while (hi - lo > 1)
            {
                int mid = lo + (hi - lo) / 2;
                if (Samples[mid].Time <= time) lo = mid;
                else hi = mid;
            }
            var a = Samples[lo];
            var b = Samples[hi];
            if (time == a.Time) return a;
            double f = (time - a.Time) / (b.Time - a.Time);
            return new BallState(time, a.Position * (1 - f) + b.Position * f,
                                 a.Velocity * (1 - f) + b.Velocity * f, a.AngularVelocity);
        }
    }
}
