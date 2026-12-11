using System;

namespace GolfStrategyLab.Simulation.Core
{
    public enum PuttingSpin
    {
        PureRolling,
        NoSpin
    }

    public static class PuttingModel
    {
        /// <summary>Starts a level-ground putt at time zero. Speed is in m/s and heading in radians from +Z toward +X.</summary>
        public static GroundMotionResult ToRest((double X, double Y, double Z) groundStart, double speed,
                                                double heading, PuttingSpin spin, GroundMotionParameters parameters)
        {
            return GroundMotionModel.ToRest(CreateInitial(groundStart, speed, heading, spin), groundStart.Y, parameters);
        }

        public static BallState CreateInitial((double X, double Y, double Z) groundStart, double speed,
                                              double heading, PuttingSpin spin)
        {
            var centre = GolfEquipmentSpecs.BallCenter(groundStart);
            var velocity = LaunchVelocity.FromAngles(speed, 0, heading);
            Vector3d angularVelocity;
            switch (spin)
            {
                case PuttingSpin.PureRolling:
                    angularVelocity = GroundMotionModel.RollingSpin(velocity, 0);
                    break;
                case PuttingSpin.NoSpin:
                    angularVelocity = Vector3d.Zero;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(spin));
            }

            return new BallState(0, new Vector3d(centre.X, centre.Y, centre.Z), velocity, angularVelocity);
        }
    }
}
