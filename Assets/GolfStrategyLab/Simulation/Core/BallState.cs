using System;

namespace GolfStrategyLab.Simulation.Core
{
    /// <summary>A ball-centred motion snapshot in seconds, metres, m/s and rad/s.</summary>
    public readonly struct BallState
    {
        public BallState(double time, Vector3d position, Vector3d velocity, Vector3d angularVelocity)
        {
            if (!double.IsFinite(time) || time < 0)
                throw new ArgumentOutOfRangeException(nameof(time), "Elapsed time must be finite and nonnegative.");
            if (!position.IsFinite)
                throw new ArgumentOutOfRangeException(nameof(position), "Ball centre must be finite.");
            if (!velocity.IsFinite)
                throw new ArgumentOutOfRangeException(nameof(velocity), "Linear velocity must be finite.");
            if (!angularVelocity.IsFinite)
                throw new ArgumentOutOfRangeException(nameof(angularVelocity), "Angular velocity must be finite.");

            Time = time;
            Position = position;
            Velocity = velocity;
            AngularVelocity = angularVelocity;
        }

        public double Time { get; }
        public Vector3d Position { get; }
        public Vector3d Velocity { get; }
        public Vector3d AngularVelocity { get; }
    }
}
