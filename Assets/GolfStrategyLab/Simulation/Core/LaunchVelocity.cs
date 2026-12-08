using System;

namespace GolfStrategyLab.Simulation.Core
{
    public static class LaunchVelocity
    {
        /// <summary>Converts speed (m/s), elevation and heading (radians) into an XYZ velocity.
        /// Heading is measured from forward (+Z) towards right (+X).</summary>
        public static Vector3d FromAngles(double speed, double elevation, double heading)
        {
            const double halfPi = Math.PI / 2;
            if (!double.IsFinite(speed) || speed < 0)
                throw new ArgumentOutOfRangeException(nameof(speed), "Speed must be finite and nonnegative.");
            if (!double.IsFinite(elevation) || elevation < -halfPi || elevation > halfPi)
                throw new ArgumentOutOfRangeException(nameof(elevation), "Elevation must be within [-pi/2, pi/2].");
            if (!double.IsFinite(heading))
                throw new ArgumentOutOfRangeException(nameof(heading), "Heading must be finite.");

            if (Math.Abs(elevation) == halfPi)
                return new Vector3d(0, elevation > 0 ? speed : -speed, 0);

            double horizontalSpeed = speed * Math.Cos(elevation);
            return new Vector3d(horizontalSpeed * Math.Sin(heading),
                                speed * Math.Sin(elevation),
                                horizontalSpeed * Math.Cos(heading));
        }
    }
}
