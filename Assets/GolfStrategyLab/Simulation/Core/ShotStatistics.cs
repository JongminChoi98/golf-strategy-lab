using System;
using GolfStrategyLab.Simulation.Core.Terrain;

namespace GolfStrategyLab.Simulation.Core
{
    /// <summary>Rates use all attempts. Distances and population SD describe the in-terrain stops only.</summary>
    public sealed class ShotStatistics
    {
        private readonly int[] surfaces = new int[4];
        public int Stopped { get; }
        public int Outside { get; }
        public int Failed { get; }
        private int Count => Stopped + Outside + Failed;
        public int StopsOn(TerrainSurface surface) => surfaces[(int)surface];
        public double RateOn(TerrainSurface surface) => (double)StopsOn(surface) / Count;
        public double OutsideRate => (double)Outside / Count;
        public double FailureRate => (double)Failed / Count;
        public double? MeanRemaining { get; }
        public double? MedianRemaining { get; }
        public double? MeanCarry { get; }
        public double? CarryDeviation { get; }
        public double? MeanTotal { get; }
        public double? TotalDeviation { get; }

        internal ShotStatistics(ShotTrial[] trials, (double X, double Y, double Z) hole)
        {
            var distances = new double[trials.Length];
            double sum = 0, carry = 0, total = 0, carryM2 = 0, totalM2 = 0;
            foreach (var trial in trials)
            {
                if (trial.Status == TrialStatus.Failed) { Failed++; continue; }
                if (trial.Status == TrialStatus.OutsideTerrain) { Outside++; continue; }

                surfaces[(int)trial.FinalSurface.Value]++;
                var p = trial.Stop.Value;
                double x = p.X - hole.X, z = p.Z - hole.Z;
                distances[Stopped] = Math.Sqrt(x * x + z * z);
                sum += distances[Stopped];
                Stopped++;
                Accumulate(trial.Carry.Value, Stopped, ref carry, ref carryM2);
                Accumulate(trial.Total.Value, Stopped, ref total, ref totalM2);
            }
            if (Stopped == 0) return;
            Array.Sort(distances, 0, Stopped);
            MeanRemaining = sum / Stopped;
            MedianRemaining = (distances[(Stopped - 1) / 2] + distances[Stopped / 2]) * 0.5;
            MeanCarry = carry;
            MeanTotal = total;
            CarryDeviation = Math.Sqrt(carryM2 / Stopped);
            TotalDeviation = Math.Sqrt(totalM2 / Stopped);
        }

        private static void Accumulate(double value, int count, ref double mean, ref double m2)
        {
            double delta = value - mean;
            mean += delta / count;
            m2 += delta * (value - mean);
        }
    }
}
