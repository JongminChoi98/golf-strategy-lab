using System;
using System.Diagnostics;
using GolfStrategyLab.Simulation.Core;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Tests
{
    public class AerodynamicComparisonTests
    {
        private static readonly double[] Steps = {0.04, 0.02, 0.01, 0.005};

        [TestCase(5, 20, 1000)]
        [TestCase(15, 30, 3000)]
        [TestCase(30, 50, 6000)]
        public void SyntheticFlightsConverge(double speed, double angle, double rpm)
        {
            var velocity = LaunchVelocity.FromAngles(speed, angle * Math.PI / 180, 0);
            foreach (string mode in new[] {"gravity", "drag", "back", "top", "right", "left"})
            {
                var parameters = mode == "gravity" ? default : AerodynamicParameters.DevelopmentL0;
                var flight = new AerodynamicFlight(parameters);
                double spinRate = rpm * (2 * Math.PI / 60);
                var omega = Vector3d.Zero;
                switch (mode)
                {
                    case "back": omega = new Vector3d(-spinRate, 0, 0); break;
                    case "top": omega = new Vector3d(spinRate, 0, 0); break;
                    case "right": omega = new Vector3d(0, spinRate, 0); break;
                    case "left": omega = new Vector3d(0, -spinRate, 0); break;
                }
                var initial = new BallState(0, new Vector3d(0, GolfEquipmentSpecs.BallRadius, 0), velocity, omega);
                var fine = flight.FirstGroundContact(initial, 0, 0.000625);
                var check = flight.FirstGroundContact(initial, 0, 0.00125);
                Assert.That(Math.Abs(fine.ElapsedTime - check.ElapsedTime), Is.LessThan(1e-7));
                Assert.That((fine.State.Position - check.State.Position).Length, Is.LessThan(1e-6));
                Assert.That((fine.State.Velocity - check.State.Velocity).Length, Is.LessThan(1e-6));
                foreach (double h in Steps)
                {
                    var hit = flight.FirstGroundContact(initial, 0, h);
                    double dt = Math.Abs(hit.ElapsedTime - fine.ElapsedTime);
                    double dp = (hit.State.Position - fine.State.Position).Length;
                    double dv = (hit.State.Velocity - fine.State.Velocity).Length;
                    TestContext.WriteLine(FormattableString.Invariant($"ERR {speed} {mode} {h} {dt:E6} {dp:E6} {dv:E6} {hit.AccelerationEvaluations}"));
                    // 0.01 s is the candidate; coarser candidates are measured as well.
                    if (h <= 0.01)
                    {
                        Assert.That(dt, Is.LessThanOrEqualTo(1e-4));
                        Assert.That(dp, Is.LessThanOrEqualTo(1e-3));
                        Assert.That(dv, Is.LessThanOrEqualTo(1e-3));
                    }
                    if (h == 0.01)
                    {
                        var p = hit.State.Position;
                        var v = hit.State.Velocity;
                        double carry = new Vector3d(p.X, 0, p.Z).Length;
                        double descent = Math.Atan2(-v.Y, new Vector3d(v.X, 0, v.Z).Length) * 180 / Math.PI;
                        double peak = PeakCentre(flight, initial, hit.ElapsedTime, h);
                        TestContext.WriteLine(FormattableString.Invariant($"SHOT {speed} {mode} {hit.ElapsedTime:F6} {carry:F6} {peak:F6} {p.X:F6} {v.Length:F6} {descent:F5} {p.Z:F6}"));
                    }
                    if (speed == 15 && mode == "back" && Environment.GetEnvironmentVariable("GSL_AERO_BENCH") == "1")
                        Measure(flight, initial, h);
                }
            }
        }

        // For these single-apex cases, find vy = 0 instead of reporting the highest grid sample.
        private static double PeakCentre(AerodynamicFlight flight, BallState initial, double end, double h)
        {
            double lo = 0, hi = end;
            for (int i = 0; i < 40; i++)
            {
                double mid = (lo + hi) / 2;
                if (flight.EvaluateFreeFlight(initial, mid, h).Velocity.Y > 0)
                    lo = mid;
                else
                    hi = mid;
            }
            return flight.EvaluateFreeFlight(initial, hi, h).Position.Y;
        }

        private static void Measure(AerodynamicFlight flight, BallState initial, double h)
        {
            const int repeats = 100;
            for (int i = 0; i < repeats; i++)
                flight.FirstGroundContact(initial, 0, h);
            var times = new double[7];
            double checksum = 0;
            for (int batch = 0; batch < times.Length; batch++)
            {
                var timer = Stopwatch.StartNew();
                for (int i = 0; i < repeats; i++)
                    checksum += flight.FirstGroundContact(initial, 0, h).ElapsedTime;
                timer.Stop();
                times[batch] = timer.Elapsed.TotalMilliseconds * 1000 / repeats;
            }
            Assert.That(checksum, Is.GreaterThan(0));
            Array.Sort(times);
            TestContext.WriteLine(FormattableString.Invariant($"COST {h} {times[3]:F3}"));
        }
    }
}
