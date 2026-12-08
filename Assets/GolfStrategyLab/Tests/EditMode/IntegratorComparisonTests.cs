using System;
using System.Diagnostics;
using GolfStrategyLab.Simulation.Core;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Tests
{
    public class IntegratorComparisonTests
    {
        public enum Method { Euler, Midpoint, RK4 }
        private static readonly double[] Steps = {0.04, 0.02, 0.01, 0.005};
        private static readonly BallState Initial = new BallState(0, Vector3d.Zero, new Vector3d(3, 4, 12), Vector3d.Zero);
        private static readonly Func<BallState, Vector3d> Decay = s => -2 * s.Velocity;
        private static readonly Func<BallState, Vector3d> Gravity = s => new Vector3d(0, -9.81, 0);

        [TestCase(Method.Euler, 1)]
        [TestCase(Method.Midpoint, 2)]
        [TestCase(Method.RK4, 4)]
        public void LinearDecayExhibitsExpectedOrder(Method method, int order)
        {
            double previous = 0;
            foreach (double h in Steps)
            {
                int calls = 0;
                var result = Integrate(method, h, s => { calls++; return Decay(s); });
                int steps = (int)Math.Round(1 / h);
                Assert.That(calls, Is.EqualTo(steps * order));
                double exponential = Math.Exp(-2);
                double vError = (result.Velocity - Initial.Velocity * exponential).Length;
                double pError = (result.Position - Initial.Velocity * ((1 - exponential) / 2)).Length;
                if (previous != 0)
                    Assert.That(Math.Log(previous / vError, 2), Is.EqualTo(order).Within(0.15));
                Assert.That(pError, Is.EqualTo(vError / 2).Within(1e-13));
                previous = vError;

                var gravity = Integrate(method, h, Gravity);
                var exact = GravityFlight.EvaluateFreeFlight(Initial, 1);
                double gravityError = (gravity.Position - exact.Position).Length;
                double expected = method == Method.Euler ? 9.81 * h / 2 : 0;
                Assert.That(gravityError, Is.EqualTo(expected).Within(1e-12));
                TestContext.WriteLine(FormattableString.Invariant($"COMPARE {method} h={h} steps={steps} calls={calls} p={pError:E5} v={vError:E5} gravP={gravityError:E3}"));
                if (Environment.GetEnvironmentVariable("GSL_RK_BENCH") == "1")
                    Measure(method, h);
            }
        }

        // Explicit Euler and explicit midpoint are comparison methods local to this fixture.
        private static BallState Integrate(Method method, double h, Func<BallState, Vector3d> acceleration)
        {
            if (method == Method.RK4)
                return RungeKutta4.Integrate(Initial, 1, h, acceleration);

            var state = Initial;
            int steps = (int)Math.Round(1 / h);
            for (int i = 1; i <= steps; i++)
            {
                double end = i * h;
                double dt = end - state.Time;
                var velocity = state.Velocity;
                var a = acceleration(state);
                if (method == Method.Midpoint)
                {
                    var middle = new BallState(state.Time + dt / 2, state.Position + velocity * (dt / 2),
                                               velocity + a * (dt / 2), state.AngularVelocity);
                    velocity = middle.Velocity;
                    a = acceleration(middle);
                }
                state = new BallState(end, state.Position + velocity * dt, state.Velocity + a * dt, state.AngularVelocity);
            }
            return state;
        }

        private static void Measure(Method method, double h)
        {
            const int runs = 200;
            for (int i = 0; i < runs; i++)
                Integrate(method, h, Decay);

            var samples = new double[7];
            double checksum = 0;
            for (int batch = 0; batch < samples.Length; batch++)
            {
                var timer = Stopwatch.StartNew();
                for (int i = 0; i < runs; i++)
                    checksum += Integrate(method, h, Decay).Velocity.X;
                timer.Stop();
                samples[batch] = timer.Elapsed.TotalMilliseconds * 1000 / runs;
            }
            Assert.That(checksum, Is.GreaterThan(0));
            Array.Sort(samples);
            TestContext.WriteLine(FormattableString.Invariant($"COST {method} h={h} medianUs={samples[3]:F3}"));
        }
    }
}
