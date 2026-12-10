#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Globalization;
using System.Linq;
using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;

namespace GolfStrategyLab.Simulation.Tests
{
    // Identical inputs, event keys and round-trip doubles on desktop, Mono and IL2CPP.
    public static class ShotVerification
    {
        public static readonly string[] Presets = { "Baseline", "HighArc", "Putt" };

        public static ShotResult Calculate(ShotSimulator sim, string preset, ShotRecording mode)
        {
            if (preset == "Putt")
                return sim.Putt((0, 0, 15), Math.Sqrt(2 * GroundMotionParameters.DevelopmentL0.RollingDeceleration * 3),
                                0, PuttingSpin.PureRolling, mode);
            bool high = preset == "HighArc";
            if (!high && preset != "Baseline") throw new ArgumentOutOfRangeException(nameof(preset));
            return sim.Simulate(new BallState(0, new Vector3d(0, GolfEquipmentSpecs.BallRadius, 0),
                LaunchVelocity.FromAngles(high ? 8 : 5, (high ? 45 : 20) * Math.PI / 180, 0),
                new Vector3d(-(high ? 2000 : 1000) * (2 * Math.PI / 60), 0, 0)), mode);
        }

        public static ShotSimulator NewSimulator() => new ShotSimulator(new ShotSettings(AerodynamicParameters.DevelopmentL0,
            BounceParameters.DevelopmentL0, GroundMotionParameters.DevelopmentL0, 0.01), new FlatTestTerrain());

        public static void Write(ShotSimulator simulator, Action<string> write)
        {
            foreach (var preset in Presets)
            foreach (var mode in new[] { ShotRecording.Summary, ShotRecording.Trajectory })
            for (int repeat = 0; repeat < 2; repeat++)
                WriteResult(Calculate(simulator, preset, mode), $"{preset}|{mode}|{repeat}", write);
        }

        public static void WriteResult(ShotResult r, string key, Action<string> write)
        {
            write(FormattableString.Invariant($"GSL_RESULT|{key}|{r.Status}|{r.Impacts.Count}|{r.CarryDistance:G17}|{r.ElapsedTime:G17}|{r.AccelerationEvaluations}|{r.Segments.Sum(s => s.Samples.Count)}"));
            State("initial", r.Initial);
            if (r.FirstContact.HasValue) State("first", r.FirstContact.Value);
            for (int i = 0; i < r.Impacts.Count; i++)
            {
                State($"impact{i}.before", r.Impacts[i].Before);
                State($"impact{i}.after", r.Impacts[i].After);
            }
            State("ground", r.GroundEntry);
            State("rolling", r.RollingEntry);
            State("translationStop", r.TranslationStop);
            State("final", r.FinalStop);
            for (int i = 0; i < r.Segments.Count; i++)
            {
                var seg = r.Segments[i];
                State($"mid{i}.{seg.Phase}", r.EvaluateForPlayback(seg.Start.Time + (seg.End.Time - seg.Start.Time) / 2));
            }

            void State(string name, BallState s)
            {
                string V(Vector3d v) => FormattableString.Invariant($"{v.X:G17}|{v.Y:G17}|{v.Z:G17}");
                write("GSL_STATE|" + key + "|" + name + "|" + s.Time.ToString("G17", CultureInfo.InvariantCulture) +
                      "|" + V(s.Position) + "|" + V(s.Velocity) + "|" + V(s.AngularVelocity));
            }
        }
    }
}
#endif
