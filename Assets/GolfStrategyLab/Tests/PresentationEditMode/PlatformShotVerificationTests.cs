using System.Collections.Generic;
using System.Linq;
using GolfStrategyLab.Simulation.Tests;
using NUnit.Framework;

namespace GolfStrategyLab.Presentation.Tests
{
    public class PlatformShotVerificationTests
    {
        [Test]
        public void EmitRepeatablePlatformReference()
        {
            var rows = new List<string>();
            ShotVerification.Write(ShotVerification.NewSimulator(), rows.Add);
            foreach (string row in rows) TestContext.WriteLine(row);
            foreach (var preset in ShotVerification.Presets)
            foreach (var mode in new[] {"Summary", "Trajectory"})
            {
                string key = "|" + preset + "|" + mode + "|";
                var first = rows.Where(r => r.Contains(key + "0|")).Select(r => r.Replace(key + "0|", key));
                var second = rows.Where(r => r.Contains(key + "1|")).Select(r => r.Replace(key + "1|", key));
                int expected = preset == "Baseline" ? 11 : preset == "HighArc" ? 15 : 6;
                if (mode == "Trajectory") expected += preset == "Baseline" ? 5 : preset == "HighArc" ? 6 : 2;
                Assert.That(first.Count(), Is.EqualTo(expected));
                Assert.That(second.ToArray(), Is.EqualTo(first.ToArray()));
            }
        }
    }
}
