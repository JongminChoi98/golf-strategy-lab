using System;

namespace GolfStrategyLab.Simulation.Core
{
    public readonly struct Vector3d
    {
        public Vector3d(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public double X { get; }
        public double Y { get; }
        public double Z { get; }
        public static Vector3d Zero => default;
        public bool IsFinite => double.IsFinite(X) && double.IsFinite(Y) && double.IsFinite(Z);
        public double LengthSquared => X * X + Y * Y + Z * Z;

        public double Length
        {
            get
            {
                // Scale first so squaring cannot overflow or underflow for a representable length.
                double scale = Math.Max(Math.Abs(X), Math.Max(Math.Abs(Y), Math.Abs(Z)));
                if (scale == 0 || !double.IsFinite(scale))
                    return scale;

                double x = X / scale;
                double y = Y / scale;
                double z = Z / scale;
                return scale * Math.Sqrt(x * x + y * y + z * z);
            }
        }

        public static Vector3d Cross(Vector3d a, Vector3d b)
        {
            return new Vector3d(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        }

        public static Vector3d operator +(Vector3d a, Vector3d b)
        {
            return new Vector3d(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        }

        public static Vector3d operator -(Vector3d a, Vector3d b)
        {
            return new Vector3d(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        }

        public static Vector3d operator *(Vector3d vector, double scalar)
        {
            return new Vector3d(vector.X * scalar, vector.Y * scalar, vector.Z * scalar);
        }

        public static Vector3d operator *(double scalar, Vector3d vector) => vector * scalar;
    }
}
