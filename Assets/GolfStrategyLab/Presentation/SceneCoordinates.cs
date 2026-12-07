using System;
using UnityEngine;

namespace GolfStrategyLab.Presentation
{
    internal static class SceneCoordinates
    {
        // Core and scene share axes and metres. Narrow to float only at the display boundary.
        public static Vector3 ToVector3((double X, double Y, double Z) point)
        {
            if (!(Math.Abs(point.X) <= float.MaxValue && Math.Abs(point.Y) <= float.MaxValue &&
                  Math.Abs(point.Z) <= float.MaxValue))
                throw new ArgumentOutOfRangeException(nameof(point), "A displayed position must have finite float coordinates.");
            return new Vector3((float)point.X, (float)point.Y, (float)point.Z);
        }
    }
}
