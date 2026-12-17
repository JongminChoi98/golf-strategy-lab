using System;

namespace GolfStrategyLab.Simulation.Core
{
    public enum VariationProfile { NoVariation, Narrow, Standard, Wide }

    /// <summary>Synthetic launch dispersion. No player ranking or calibration is implied.</summary>
    public sealed class PlayerModel
    {
        private readonly ShotInput input;
        private readonly double scale;
        public LaunchConditions Reference { get; }

        public PlayerModel(ShotInput input, VariationProfile profile)
        {
            this.input = input ?? throw new ArgumentNullException(nameof(input));
            switch (profile)
            {
                case VariationProfile.NoVariation: scale = 0; break;
                case VariationProfile.Narrow: scale = 0.5; break;
                case VariationProfile.Standard: scale = 1; break;
                case VariationProfile.Wide: scale = 2; break;
                default: throw new ArgumentOutOfRangeException(nameof(profile));
            }
            Reference = input.Launch();
        }

        public LaunchConditions Sample(RandomSampler random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (scale == 0 || input.Strength == 0) return Reference;

            const double degree = Math.PI / 180;
            double speed = Reference.BallSpeed * (1 + 0.10 * scale * random.TruncatedNormal());
            double heading = Reference.Heading + 3 * degree * scale * random.TruncatedNormal();
            double elevation = 0, backspin = 0;
            if (input.Shot != ShotType.Putting)
            {
                elevation = Reference.Elevation + 2 * degree * scale * random.TruncatedNormal();
                backspin = Reference.Initial.AngularVelocity.Length * (1 + 0.15 * scale * random.TruncatedNormal());
                if (!(elevation > 0 && elevation <= Math.PI / 2) || !(backspin >= 0 && double.IsFinite(backspin)))
                    throw new ArithmeticException("Invalid aerial sample.");
            }
            if (!(speed >= 0 && double.IsFinite(speed)) || !double.IsFinite(heading))
                throw new ArithmeticException("Invalid launch sample.");
            return input.LaunchAt(speed, elevation, heading, backspin);
        }
    }
}
