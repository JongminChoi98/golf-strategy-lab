using System;
using System.Linq;
using GolfStrategyLab.Simulation.Core;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Tests
{
    public class CoreProbeTests
    {
        [TestCase(8, -8, 0L)]
        [TestCase(int.MaxValue, 1, 2147483648L)]
        [TestCase(int.MinValue, -1, -2147483649L)]
        public void AddReturnsTheExactSum(int left, int right, long expected)
        {
            Assert.That(CoreProbe.Add(left, right), Is.EqualTo(expected));
        }

        [Test]
        public void CoreAssemblyHasNoUnityReferences()
        {
            var unityReferences = typeof(CoreProbe).Assembly.GetReferencedAssemblies()
                .Where(reference => reference.Name.StartsWith("Unity", StringComparison.Ordinal));
            Assert.That(unityReferences, Is.Empty);
        }
    }
}
