#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR || UNITY_ANDROID
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;

namespace GolfStrategyLab.Simulation.Tests
{
    // Ordered, invariant records for the independent tools/compare_probability.py audit.
    public static class ProbabilityVerification
    {
        private static string N(double? x) => x?.ToString("G17", CultureInfo.InvariantCulture) ?? "";
        private static string V(Vector3d v) => $"{N(v.X)},{N(v.Y)},{N(v.Z)}";

        public static void Write(string file, ShotSimulator simulator, FlatTestTerrain terrain)
        {
            using var output = new StreamWriter(file, false, new System.Text.UTF8Encoding(false), 65536);
            var random = new RandomSampler(0);
            for (int i = 0; i < 1024; i++) output.WriteLine($"R,{i},{random.NextUInt64():x16}");
            random = new RandomSampler(2026);
            for (int i = 0; i < 100000; i++) output.WriteLine($"N,{i},{N(random.TruncatedNormal())}");

            foreach (var variation in new[] { VariationProfile.Standard, VariationProfile.Wide })
            foreach (LieType lie in Enum.GetValues(typeof(LieType)))
            foreach (ShotType shot in Enum.GetValues(typeof(ShotType)))
            {
                bool wide = variation == VariationProfile.Wide;
                Case($"{variation}.{lie}.{shot}", lie, shot, wide ? 1 : .75, wide ? 30 : 0, variation, 2026, wide ? 5000 : 1000);
            }

            Case("repeat", LieType.Fairway, ShotType.Pitch, .75, 0, VariationProfile.Standard, 2026, 1000);
            Case("prefix", LieType.Fairway, ShotType.Pitch, .75, 0, VariationProfile.Standard, 2026, 100);
            Case("otherSeed", LieType.Fairway, ShotType.Pitch, .75, 0, VariationProfile.Standard, 71, 100);
            Case("narrow", LieType.Rough, ShotType.BumpAndRun, .5, -15, VariationProfile.Narrow, 71, 100);
            Case("fixed", LieType.Fairway, ShotType.Pitch, .75, 0, VariationProfile.NoVariation, 2026, 100);
            Case("zero", LieType.Rough, ShotType.Lob, 0, 0, VariationProfile.Wide, 2026, 100);
            Case("partial", LieType.BareGround, ShotType.Pitch, 1, 30, VariationProfile.Standard, 71, 1000);
            Case("outside", LieType.BareGround, ShotType.Pitch, 1, 30, VariationProfile.NoVariation, 71, 100);
            Case("failure", LieType.Fairway, ShotType.Pitch, .75, 0, VariationProfile.Standard, 9, 5);
            Case("sticking", LieType.Rough, ShotType.Lob, .75, 0, VariationProfile.Wide, 41, 100);
            Case("stickingBare", LieType.BareGround, ShotType.Lob, .75, 0, VariationProfile.Wide, 41, 100);
            Case("wideUI", LieType.Fairway, ShotType.Pitch, .75, 0, VariationProfile.Wide, 71, 5000);
            Case("exitRegression", LieType.Fairway, ShotType.Pitch, .75, 0, VariationProfile.Wide, 2026, 5000);

            void Case(string key, LieType lie, ShotType shot, double power, int aim, VariationProfile variation, ulong seed, int n)
            {
                var start = terrain.RepresentativeStart(lie);
                var input = new ShotInput(lie, shot, start, aim * Math.PI / 180, power);
                var sim = key == "failure" ? new ShotSimulator(new ShotSettings(AerodynamicParameters.DevelopmentL0,
                    new BounceParameters(.4, .3, 0, 1), GroundMotionParameters.DevelopmentL0, .01), terrain) : simulator;
                var request = new MonteCarlo(sim, SurfaceProfile.DevelopmentL0, input, variation, seed, n);
                var result = request.Run();
                var reference = variation == VariationProfile.NoVariation ? simulator.Simulate(input, request.Surfaces) : null;
                output.WriteLine($"C,{key},{lie},{shot},{N(power)},{aim},{variation},{seed},{n},{request.ModelVersion},{request.SamplerVersion},{request.Surfaces.Id},{N(start.X)},{N(start.Z)}");
                int index = 0;
                foreach (var t in result.Trials)
                {
                    var l = t.Launch.Value;
                    var b = l.Initial;
                    if (reference != null && (!b.Equals(reference.Initial) || !t.Stop.Value.Equals(reference.FinalStop.Position)
                        || t.Carry != reference.CarryDistance || t.Run != reference.Run.Length || t.Total != reference.TotalDisplacement.Length))
                        throw new InvalidOperationException("Deterministic reference mismatch: " + key);
                    if (key == "zero" && (b.Velocity.Length != 0 || b.AngularVelocity.Length != 0 || t.Total != 0))
                        throw new InvalidOperationException("Zero power moved");
                    if (key == "failure" && (t.Failure == null || !t.Failure.Contains("Impact limit")))
                        throw new InvalidOperationException("Expected the controlled impact limit");
                    // ShotTrial intentionally omits elapsed time. Audit it by replaying the sampled
                    // state through the same Summary path, outside all performance measurements.
                    var check = t.Stop.HasValue ? sim.SimulateOnSurfaces(b, request.Surfaces) : null;
                    if (check != null && (!check.FinalStop.Position.Equals(t.Stop.Value) || check.ContactSurface != t.ContactSurface
                        || check.FinalSurface != t.FinalSurface || check.CarryDistance != t.Carry || check.Run.Length != t.Run
                        || check.TotalDisplacement.Length != t.Total ||
                        (check.Status == ShotStatus.RestWithinTestTerrain) != (t.Status == TrialStatus.Stopped)))
                        throw new InvalidOperationException($"Summary mismatch: {key}/{index}");
                    output.WriteLine($"T,{index++},{t.Status},{t.ContactSurface},{t.FinalSurface},{N(l.BallSpeed)},{N(l.Elevation)},{N(l.Heading)},{N(b.Time)},{V(b.Position)},{V(b.Velocity)},{V(b.AngularVelocity)},{N(t.Carry)},{N(t.Run)},{N(t.Total)},{(t.Stop.HasValue ? V(t.Stop.Value) : ",,")},{N(check?.ElapsedTime)}");
                }
                var s = result.Statistics;
                string surfaces = string.Join(",", Enum.GetValues(typeof(TerrainSurface)).Cast<TerrainSurface>()
                    .Select(surface => $"{s.StopsOn(surface)},{N(s.RateOn(surface))}"));
                output.WriteLine($"S,{result.Completed},{s.Stopped},{s.Outside},{s.Failed},{N(s.OutsideRate)},{N(s.FailureRate)},{surfaces},{N(s.MeanRemaining)},{N(s.MedianRemaining)},{N(s.MeanCarry)},{N(s.CarryDeviation)},{N(s.MeanTotal)},{N(s.TotalDeviation)}");
            }
        }
    }
}
#endif
