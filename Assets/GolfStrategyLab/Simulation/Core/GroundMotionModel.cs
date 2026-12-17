using System;
using System.Collections.Generic;

namespace GolfStrategyLab.Simulation.Core
{
    public static class GroundMotionModel
    {
        internal static Vector3d RollingSpin(Vector3d velocity, double wy) =>
            new Vector3d(velocity.Z / GolfEquipmentSpecs.BallRadius, wy, -velocity.X / GolfEquipmentSpecs.BallRadius);

        public static GroundMotionResult ToRest(BallState initial, double groundHeight, GroundMotionParameters parameters) =>
            ToRest(initial, groundHeight, parameters, false);

        internal static GroundMotionResult ToRest(BallState initial, double groundHeight, GroundMotionParameters parameters,
                                                   bool stickingEntry)
        {
            if (parameters == null)
                throw new ArgumentNullException(nameof(parameters));
            ImpactModel.ValidateContact(initial, groundHeight);
            if (initial.Velocity.Y != 0)
                throw new ArgumentOutOfRangeException(nameof(initial), "Ground motion requires zero vertical velocity.");
            return new GroundMotionResult(initial, parameters, stickingEntry);
        }
    }

    /// <summary>Analytical phases. Durations are relative seconds; state timestamps are cumulative seconds.</summary>
    public sealed class GroundMotionResult
    {
        private const double Radius = GolfEquipmentSpecs.BallRadius;
        private const double Mass = GolfEquipmentSpecs.BallMass;
        private const double Inertia = ImpactModel.MomentOfInertia;
        private const double SlipFraction = Inertia / (Inertia + Mass * Radius * Radius);
        private const double RelativeRoundoff = 4 * 2.2204460492503131e-16;

        public BallState Initial { get; }
        public BallState RollingEntry { get; }
        public BallState TranslationStop { get; }
        public BallState FinalStop { get; }
        public double SlideDuration { get; }
        public double RollDuration { get; }
        public double TranslationDuration { get; }
        public double TotalDuration { get; }
        public double SpinOnlyDuration => TotalDuration - TranslationDuration;
        public Vector3d SlideDisplacement { get; }
        public Vector3d RollDisplacement { get; }

        public IReadOnlyList<GroundSection> Sections { get; } = Array.Empty<GroundSection>();

        internal GroundMotionResult(BallState initial, List<GroundSection> sections)
        {
            Initial = initial;
            Sections = sections.AsReadOnly();
            RollingEntry = initial;
            TranslationStop = initial;
            foreach (var piece in sections)
            {
                if (piece.Phase == ShotPhase.Sliding) RollingEntry = piece.End;
                if (piece.Phase == ShotPhase.Sliding || piece.Phase == ShotPhase.Rolling) TranslationStop = piece.End;
            }
            FinalStop = sections[sections.Count - 1].End;
            SlideDuration = RollingEntry.Time - initial.Time;
            RollDuration = TranslationStop.Time - RollingEntry.Time;
            TranslationDuration = TranslationStop.Time - initial.Time;
            TotalDuration = FinalStop.Time - initial.Time;
            SlideDisplacement = RollingEntry.Position - initial.Position;
            RollDisplacement = TranslationStop.Position - RollingEntry.Position;
        }

        private readonly double spinDuration;
        private readonly Vector3d slideDeltaV;
        private readonly Vector3d slideDeltaOmega;

        internal GroundMotionResult(BallState initial, GroundMotionParameters parameters, bool stickingEntry)
        {
            Initial = initial;
            var v = initial.Velocity;
            var w = initial.AngularVelocity;
            var slip = ImpactModel.ContactSlip(initial);
            // Compare cancellation separately per axis, without an absolute low-speed cutoff.
            if (Roundoff(slip.X, v.X, Radius * w.Z) && Roundoff(slip.Z, v.Z, Radius * w.X))
                slip = Vector3d.Zero;

            SlideDuration = Duration(slip.Length, parameters.SlidingFriction * GravityFlight.Gravity / SlipFraction);
            // An unclipped sticking impulse already removed slip analytically. Only discard its
            // numerical residue if no distinct end time exists. Free inputs still require progress.
            if (stickingEntry && initial.Time + SlideDuration == initial.Time)
            {
                slip = Vector3d.Zero;
                SlideDuration = 0;
            }

            // Integrate F and its torque over Tslide once; intermediate increments scale with t/Tslide.
            slideDeltaV = slip * -SlipFraction;
            slideDeltaOmega = Vector3d.Cross(ImpactModel.ContactArm, slideDeltaV) * (Mass / Inertia);
            if (!slideDeltaOmega.IsFinite)
                throw new ArithmeticException("Sliding spin increment exceeds the supported range.");
            spinDuration = Duration(Math.Abs(w.Y), parameters.VerticalSpinDeceleration);
            Advance(initial.Time, spinDuration);

            var endV = v + slideDeltaV;
            endV = new Vector3d(Roundoff(endV.X, v.X, slideDeltaV.X) ? 0 : endV.X, 0,
                                Roundoff(endV.Z, v.Z, slideDeltaV.Z) ? 0 : endV.Z);
            SlideDisplacement = SlideOffset(slideDeltaV, SlideDuration);
            RollingEntry = new BallState(Advance(initial.Time, SlideDuration), initial.Position + SlideDisplacement,
                                         endV, GroundMotionModel.RollingSpin(endV, VerticalSpin(SlideDuration)));

            RollDuration = Duration(endV.Length, parameters.RollingDeceleration);
            TranslationDuration = Advance(SlideDuration, RollDuration);
            RollDisplacement = endV * (0.5 * RollDuration);
            double stopTime = Advance(initial.Time, TranslationDuration);
            RequireProgress(RollingEntry.Time, stopTime, RollDuration);
            TranslationStop = new BallState(stopTime, RollingEntry.Position + RollDisplacement, Vector3d.Zero,
                                            new Vector3d(0, VerticalSpin(TranslationDuration), 0));
            TotalDuration = Math.Max(TranslationDuration, spinDuration);
            double finalTime = Advance(initial.Time, TotalDuration);
            RequireProgress(stopTime, finalTime, SpinOnlyDuration);
            FinalStop = new BallState(finalTime, TranslationStop.Position, Vector3d.Zero, Vector3d.Zero);
        }

        public BallState Evaluate(double elapsedTime)
        {
            if (!double.IsFinite(elapsedTime) || elapsedTime < 0)
                throw new ArgumentOutOfRangeException(nameof(elapsedTime));
            if (elapsedTime == 0)
                return Initial;
            if (elapsedTime >= TotalDuration)
                return FinalStop;

            double time = Advance(Initial.Time, elapsedTime);
            if (Sections.Count > 0)
            {
                foreach (var piece in Sections)
                    if (time < piece.End.Time)
                        return time == piece.Start.Time ? piece.Start : piece.Solution.Evaluate(time - piece.Solution.Initial.Time);
                return FinalStop;
            }
            double wy = VerticalSpin(elapsedTime);
            if (elapsedTime < SlideDuration)
            {
                double fraction = elapsedTime / SlideDuration;
                var dv = slideDeltaV * fraction;
                var w = Initial.AngularVelocity + slideDeltaOmega * fraction;
                return new BallState(time, Initial.Position + SlideOffset(dv, elapsedTime),
                                     Initial.Velocity + dv, new Vector3d(w.X, wy, w.Z));
            }

            if (elapsedTime < TranslationDuration)
            {
                double t = elapsedTime - SlideDuration;
                RequireProgress(RollingEntry.Time, time, t);
                double remaining = Math.Max(0, 1 - t / RollDuration);
                var v = RollingEntry.Velocity * remaining;
                var displacement = RollingEntry.Velocity * (0.5 * (1 + remaining) * t);
                return new BallState(time, RollingEntry.Position + displacement, v, GroundMotionModel.RollingSpin(v, wy));
            }

            RequireProgress(TranslationStop.Time, time, elapsedTime - TranslationDuration);
            return new BallState(time, TranslationStop.Position, Vector3d.Zero, new Vector3d(0, wy, 0));
        }

        private Vector3d SlideOffset(Vector3d dv, double elapsed) => (Initial.Velocity + dv * 0.5) * elapsed;

        // During sliding each component of velocity is affine in elapsed time.
        internal Vector3d? SlideTurningPoint(bool xAxis)
        {
            double dv = xAxis ? slideDeltaV.X : slideDeltaV.Z;
            if (dv == 0) return null;
            double fraction = -(xAxis ? Initial.Velocity.X : Initial.Velocity.Z) / dv;
            if (fraction <= 0 || fraction >= 1) return null;
            return Initial.Position + SlideOffset(slideDeltaV * fraction, SlideDuration * fraction);
        }

        private double VerticalSpin(double elapsed) => elapsed >= spinDuration ? 0 :
            Initial.AngularVelocity.Y * (1 - elapsed / spinDuration);

        private static bool Roundoff(double difference, double a, double b) =>
            Math.Abs(difference) <= RelativeRoundoff * Math.Max(Math.Abs(a), Math.Abs(b));

        private static double Duration(double magnitude, double rate)
        {
            if (magnitude == 0)
                return 0;
            double duration = magnitude / rate;
            if (!double.IsFinite(rate) || !double.IsFinite(duration) || duration == 0)
                throw new ArithmeticException("Ground motion duration exceeds the supported range.");
            return duration;
        }

        private static double Advance(double origin, double duration)
        {
            double end = origin + duration;
            RequireProgress(origin, end, duration);
            return end;
        }

        private static void RequireProgress(double origin, double end, double duration)
        {
            if (!double.IsFinite(end) || (duration > 0 && end <= origin))
                throw new ArithmeticException("Ground motion time cannot advance at this precision.");
        }
    }
}
