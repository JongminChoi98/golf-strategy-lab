using System;
using System.Collections.Generic;
using System.Linq;
using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;
using GolfStrategyLab.Simulation.Tests;
using NUnit.Framework;

namespace GolfStrategyLab.Presentation.Tests
{
    public class PlatformShotVerificationTests
    {
        [Test]
        public void RecountProbabilityCellsAndExportOnRequest()
        {
            var terrain = new FlatTestTerrain(true);
            var sim = ShotVerification.NewSimulator(terrain);
            var input = new ShotInput(LieType.BareGround, ShotType.Pitch,
                terrain.RepresentativeStart(LieType.BareGround), Math.PI / 6, 1);
            var result = new MonteCarlo(sim, SurfaceProfile.DevelopmentL0, input, VariationProfile.Standard, 71).Run();
            var stops = result.Trials.Where(t => t.Status == TrialStatus.Stopped).Select(t => t.Stop.Value);
            var cells = stops.GroupBy(p => (Math.Floor(4 * p.X), Math.Floor(4 * p.Z))).ToArray();
            Assert.That(cells.Sum(group => group.Count()), Is.EqualTo(result.Statistics.Stopped));
            Assert.That(result.Statistics.Outside, Is.EqualTo(894));
            Assert.That(result.Statistics.Failed, Is.Zero);
            var file = Environment.GetEnvironmentVariable("GSL_PROBABILITY_OUT");
            if (!string.IsNullOrEmpty(file)) ProbabilityVerification.Write(file, sim, terrain);
        }

        [Test]
        public void EmitRepeatablePlatformReference()
        {
            var terrain = new FlatTestTerrain(true);
            var sim = ShotVerification.NewSimulator(terrain);
            var rows = new List<string>();
            ShotVerification.Write(sim, terrain, rows.Add);
            foreach (string row in rows) TestContext.WriteLine(row);
            var cases = ShotVerification.Cases(sim,terrain).ToArray();
            Assert.That(cases.Select(c => c.Name).Distinct().Count(), Is.EqualTo(25));
            foreach (var scenario in cases)
            foreach (var mode in new[] {ShotRecording.Summary, ShotRecording.Trajectory})
            {
                var r = scenario.Run(mode);
                string key = "|" + scenario.Name + "|" + mode + "|";
                var first = rows.Where(row => row.Contains(key + "0|")).Select(row => row.Replace(key + "0|", key)).ToArray();
                var second = rows.Where(row => row.Contains(key + "1|")).Select(row => row.Replace(key + "1|", key));
                // Result, displacement, labels and five shared states; one optional contact,
                // three rows per hit or ground section, plus one playback midpoint per segment.
                int expected = 8 + (r.FirstContact.HasValue ? 1 : 0) + 3*r.Impacts.Count +
                               3*r.GroundMotion.Sections.Count + r.Segments.Count;
                Assert.That(first.Length, Is.EqualTo(expected), scenario.Name);
                Assert.That(second.ToArray(), Is.EqualTo(first));
            }
            ShotVerification.VerifyGrid(sim,terrain,TestContext.WriteLine);
        }
    }
}
