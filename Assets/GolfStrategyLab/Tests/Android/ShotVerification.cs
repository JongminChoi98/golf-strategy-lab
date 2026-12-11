#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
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

        public static ShotSimulator NewSimulator(FlatTestTerrain terrain) => new ShotSimulator(new ShotSettings(AerodynamicParameters.DevelopmentL0,
            BounceParameters.DevelopmentL0, GroundMotionParameters.DevelopmentL0, 0.01), terrain);

        public sealed class Scenario
        {
            public readonly string Name;
            public readonly Func<ShotRecording, ShotResult> Run;
            public Scenario(string name, Func<ShotRecording, ShotResult> run) { Name = name; Run = run; }
        }

        public static IEnumerable<Scenario> Cases(ShotSimulator simulator, FlatTestTerrain terrain)
        {
            foreach (var preset in Presets)
                yield return new Scenario(preset, mode => Calculate(simulator, preset, mode));

            var profile = SurfaceProfile.DevelopmentL0;
            foreach (LieType lie in Enum.GetValues(typeof(LieType)))
            foreach (ShotType shot in Enum.GetValues(typeof(ShotType)))
                yield return Selected(lie, shot, .75, 0, $"{lie}.{shot}");
            yield return Selected(LieType.Rough, ShotType.Lob, 0, 0, "Zero");
            foreach (var shot in new[] {ShotType.BumpAndRun, ShotType.Pitch, ShotType.Lob})
                yield return Selected(LieType.BareGround, shot, 1, Math.PI / 6, "Outside." + shot);

            double r = GolfEquipmentSpecs.BallRadius;
            var impact = new BallState(0, new Vector3d(0,r,12), new Vector3d(0,-4,-4), Vector3d.Zero);
            yield return new Scenario("MixedImpacts", m => simulator.SimulateOnSurfaces(impact, profile, m));
            var reverse = new BallState(0, new Vector3d(0,r,11.9), new Vector3d(.6,0,1), new Vector3d(-10/r,0,-.6/r));
            yield return new Scenario("SlideReverse", m => simulator.SimulateOnSurfaces(reverse, profile, m));
            var green = PuttingModel.CreateInitial((0,0,15), 2, 0, PuttingSpin.PureRolling);
            yield return new Scenario("GreenPutt", m => simulator.SimulateOnSurfaces(green, profile, m));

            var crossing = PuttingModel.CreateInitial((0,0,11), 2, 0, PuttingSpin.PureRolling);
            var neutral = new SurfaceProperties(BounceParameters.DevelopmentL0.Restitution,
                BounceParameters.DevelopmentL0.Friction, GroundMotionParameters.DevelopmentL0);
            var uniform = new SurfaceProfile("neutral", neutral, neutral, neutral, neutral);
            yield return new Scenario("RollCross", m => simulator.SimulateOnSurfaces(crossing, profile, m));
            yield return new Scenario("NeutralCross", m => simulator.SimulateOnSurfaces(crossing, uniform, m));
            yield return new Scenario("UniformCross", m => simulator.Simulate(crossing, m));

            Scenario Selected(LieType lie, ShotType type, double strength, double direction, string name)
            {
                var input = new ShotInput(lie,type,terrain.RepresentativeStart(lie),direction,strength);
                return new Scenario(name, m => simulator.Simulate(input,profile,m));
            }
        }

        public static void Write(ShotSimulator simulator, FlatTestTerrain terrain, Action<string> write)
        {
            foreach (var scenario in Cases(simulator, terrain))
            foreach (var mode in new[] { ShotRecording.Summary, ShotRecording.Trajectory })
            for (int repeat = 0; repeat < 2; repeat++)
                WriteResult(scenario.Run(mode), $"{scenario.Name}|{mode}|{repeat}", write);
        }

        public static void VerifyGrid(ShotSimulator simulator, FlatTestTerrain terrain, Action<string> write)
        {
            int inside = 0, outside = 0;
            foreach (LieType lie in Enum.GetValues(typeof(LieType)))
            foreach (ShotType shot in Enum.GetValues(typeof(ShotType)))
            foreach (double q in new[] {0d, .25, .5, .75, 1})
            foreach (int degrees in new[] {-30,-15,0,15,30})
            {
                var input = new ShotInput(lie, shot, terrain.RepresentativeStart(lie), degrees*Math.PI/180, q);
                var s = simulator.Simulate(input, SurfaceProfile.DevelopmentL0);
                var t = simulator.Simulate(input, SurfaceProfile.DevelopmentL0, ShotRecording.Trajectory);
                bool leaves = lie == LieType.BareGround && shot != ShotType.Putting && q == 1 && degrees == 30;
                if (s.Status != (leaves ? ShotStatus.PathLeftTestTerrain : ShotStatus.RestWithinTestTerrain) ||
                    s.Status != t.Status || !s.FinalStop.Equals(t.FinalStop) || !s.Impacts.SequenceEqual(t.Impacts) ||
                    !s.Carry.Equals(t.Carry) || !s.Run.Equals(t.Run) || !s.TotalDisplacement.Equals(t.TotalDisplacement) ||
                    s.GroundMotion.Sections.Count != t.GroundMotion.Sections.Count)
                    throw new InvalidOperationException($"Grid mismatch: {lie}/{shot}/{q}/{degrees}");
                for (int i=0; i<s.GroundMotion.Sections.Count; i++)
                {
                    var a = s.GroundMotion.Sections[i];
                    var b = t.GroundMotion.Sections[i];
                    if (a.Phase != b.Phase || a.Surface != b.Surface || !a.Start.Equals(b.Start) || !a.End.Equals(b.End))
                        throw new InvalidOperationException("Grid ground history mismatch.");
                }
                if (leaves) outside++; else inside++;
            }
            write($"GSL_GRID inside={inside} outside={outside} total={inside+outside}");
        }

        public static void WriteResult(ShotResult r, string key, Action<string> write)
        {
            write(FormattableString.Invariant($"GSL_RESULT|{key}|{r.Status}|{r.Impacts.Count}|{r.CarryDistance:G17}|{r.ElapsedTime:G17}|{r.AccelerationEvaluations}|{r.Segments.Sum(s => s.Samples.Count)}"));
            write($"GSL_VECTOR|{key}|displacement|{V(r.Carry)}|{V(r.Run)}|{V(r.TotalDisplacement)}");
            for (int i = 0; i < r.Impacts.Count; i++)
            {
                var impact = r.Impacts[i];
                // Legacy uniform shots still report the uniform coefficients actually applied.
                Properties($"hit{i}", impact.Surface?.ToString() ?? (r.Profile == null ? "Uniform" : "Outside"),
                    impact.AppliedProperties);
            }
            for (int i = 0; i < r.GroundMotion.Sections.Count; i++)
            {
                var piece = r.GroundMotion.Sections[i];
                string id = $"piece{i}.{piece.Phase}";
                Properties(id, piece.Surface?.ToString() ?? "Outside", piece.Properties);
                State(id + ".start", piece.Start);
                State(id + ".end", piece.End);
            }
            write($"GSL_LABEL|{key}|surfaces|{r.Profile?.Id ?? "uniform"}|{r.InitialSurface}|{r.ContactSurface}|{r.GroundEntrySurface}|{r.FinalSurface}|{r.GroundMotion.Sections.Count}");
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

            string V(Vector3d v) => FormattableString.Invariant($"{v.X:G17}|{v.Y:G17}|{v.Z:G17}");
            void Properties(string name, string surface, SurfaceProperties p)
            {
                var g = p?.Ground ?? r.Settings.Ground;
                write(FormattableString.Invariant($"GSL_PROP|{key}|{name}|{surface}|{p?.Restitution ?? r.Settings.Bounce.Restitution:G17}|{p?.ImpactFriction ?? r.Settings.Bounce.Friction:G17}|{g.SlidingFriction:G17}|{g.RollingDeceleration:G17}|{g.VerticalSpinDeceleration:G17}"));
            }

            void State(string name, BallState s)
            {
                write("GSL_STATE|" + key + "|" + name + "|" + s.Time.ToString("G17", CultureInfo.InvariantCulture) +
                      "|" + V(s.Position) + "|" + V(s.Velocity) + "|" + V(s.AngularVelocity));
            }
        }
    }
}
#endif
