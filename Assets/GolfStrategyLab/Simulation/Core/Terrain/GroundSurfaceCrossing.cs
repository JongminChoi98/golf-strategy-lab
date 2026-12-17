using System;
using System.Collections.Generic;

namespace GolfStrategyLab.Simulation.Core.Terrain
{
    // Each homogeneous sliding/rolling phase traces a quadratic in normalized time u in [0,1].
    // Partition at all rectangle and ellipse roots; a midpoint labels each open interval.
    internal static class GroundSurfaceCrossing
    {
        internal static bool FirstChange(FlatTestTerrain terrain, BallState start, BallState end, double duration,
                                         TerrainSurface? current, out double fraction, out TerrainSurface? next,
                                         bool onGreenEdge = false)
        {
            var p = start.Position;
            var b = start.Velocity * duration;
            var c = (end.Velocity - start.Velocity) * (0.5 * duration);
            var cuts = new List<double> { 0, 1 };
            Rectangle(terrain.Bounds);
            Rectangle(terrain.FairwayBounds);
            if (terrain.IncludesBareGround) Rectangle(terrain.BareGroundBounds);

            double x = (p.X - terrain.GreenCenter.X) / terrain.GreenRadiusX;
            double z = (p.Z - terrain.GreenCenter.Z) / terrain.GreenRadiusZ;
            double bx = b.X / terrain.GreenRadiusX, bz = b.Z / terrain.GreenRadiusZ;
            double cx = c.X / terrain.GreenRadiusX, cz = c.Z / terrain.GreenRadiusZ;
            double radiusSquared = x*x + z*z;
            // A just-resolved ellipse crossing is a known root at u=0. Re-evaluating
            // its rounded position can create a second root and alternate labels at restarts.
            Roots(new[] { onGreenEdge ? 0 : Difference(radiusSquared, 1), 2*(x*bx + z*bz),
                bx*bx + bz*bz + 2*(x*cx + z*cz), 2*(bx*cx + bz*cz), cx*cx + cz*cz }, cuts);

            cuts.Sort();
            double left = 0;
            foreach (double right in cuts)
            {
                if (right - left <= 2e-14) continue; // coincident cuts in normalized phase time
                double u = (left + right) * 0.5;
                var label = terrain.Sample(p.X + u*(b.X + u*c.X), p.Z + u*(b.Z + u*c.Z))?.Surface;
                if (label != current)
                {
                    next = label;
                    fraction = left;
                    return true;
                }
                left = right;
            }
            next = current;
            fraction = 1;
            return false;

            void Rectangle(TerrainBounds bounds)
            {
                Roots(new[] { Difference(p.X, bounds.MinX), b.X, c.X }, cuts);
                Roots(new[] { Difference(p.X, bounds.MaxX), b.X, c.X }, cuts);
                Roots(new[] { Difference(p.Z, bounds.MinZ), b.Z, c.Z }, cuts);
                Roots(new[] { Difference(p.Z, bounds.MaxZ), b.Z, c.Z }, cuts);
            }
        }

        // A restarted solution can round a boundary point by a few ulps.
        private static double Difference(double a, double b)
        {
            double d = a - b;
            return Math.Abs(d) <= 8 * 2.2204460492503131e-16 * Math.Max(1, Math.Max(Math.Abs(a), Math.Abs(b))) ? 0 : d;
        }

        // Derivative roots separate monotone intervals (degree <= 4). Include critical points as
        // harmless extra cuts, so a tangent cannot by itself create a surface event.
        private static void Roots(double[] coefficients, List<double> cuts)
        {
            int degree = coefficients.Length - 1;
            while (degree > 0 && coefficients[degree] == 0) degree--;
            if (degree == 0) return;
            if (degree == 1)
            {
                double root = -coefficients[0] / coefficients[1];
                if (root > 0 && root < 1) cuts.Add(root);
                return;
            }

            var derivative = new double[degree];
            for (int i = 1; i <= degree; i++)
            {
                derivative[i-1] = i * coefficients[i];
                if (!double.IsFinite(derivative[i-1])) throw new ArithmeticException("Surface polynomial overflow.");
            }
            var limits = new List<double> { 0, 1 };
            Roots(derivative, limits);
            limits.Sort();
            for (int i = 1; i < limits.Count; i++)
            {
                double lo = limits[i-1], hi = limits[i];
                if (hi < 1) cuts.Add(hi);
                int sign = Math.Sign(Value(lo));
                int other = Math.Sign(Value(hi));
                if (sign == 0 || other == 0 || sign == other) continue;
                for (int j = 0; j < 64; j++)
                {
                    double mid = (lo + hi) * 0.5;
                    if (mid == lo || mid == hi) break;
                    double value = Value(mid);
                    if (value == 0) { lo = hi = mid; break; }
                    if (Math.Sign(value) == sign) lo = mid;
                    else hi = mid;
                }
                cuts.Add((lo + hi) * 0.5);
            }

            double Value(double u)
            {
                double v = coefficients[degree];
                for (int i = degree - 1; i >= 0; i--) v = v*u + coefficients[i];
                if (!double.IsFinite(v)) throw new ArithmeticException("Surface polynomial overflow.");
                return v;
            }
        }
    }
}
