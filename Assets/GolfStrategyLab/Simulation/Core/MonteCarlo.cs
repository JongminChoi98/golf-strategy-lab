using System;
using System.Collections.Generic;
using System.Threading;
using GolfStrategyLab.Simulation.Core.Terrain;

namespace GolfStrategyLab.Simulation.Core
{
    public enum TrialStatus { Stopped, OutsideTerrain, Failed }

    /// <summary>Compact record. An outside path may have a mathematical endpoint on the extended plane.</summary>
    public readonly struct ShotTrial
    {
        public LaunchConditions? Launch { get; }
        public TrialStatus Status { get; }
        public string Failure { get; }
        public Vector3d? Stop { get; }
        public TerrainSurface? ContactSurface { get; }
        public TerrainSurface? FinalSurface { get; }
        public double? Carry { get; }
        public double? Run { get; }
        public double? Total { get; }

        internal ShotTrial(LaunchConditions? launch, ShotResult shot, string failure)
        {
            Launch = launch;
            Failure = failure;
            Status = shot == null ? TrialStatus.Failed :
                shot.Status == ShotStatus.RestWithinTestTerrain ? TrialStatus.Stopped : TrialStatus.OutsideTerrain;
            Stop = shot?.FinalStop.Position;
            ContactSurface = shot?.ContactSurface;
            FinalSurface = shot?.FinalSurface;
            Carry = shot?.CarryDistance;
            Run = shot?.Run.Length;
            Total = shot?.TotalDisplacement.Length;
        }
    }

    /// <summary>Immutable execution inputs. Each call starts a fresh random stream.</summary>
    public sealed class MonteCarlo
    {
        public const int DefaultCount = 1000;
        private readonly ShotSimulator simulator;
        private readonly PlayerModel player;
        public string ModelVersion => "v0.4-l0-1";
        public string SamplerVersion => RandomSampler.Version;
        public string EvidenceLevel => "L0";
        public ShotSettings Settings => simulator.Settings;
        public FlatTestTerrain Terrain => simulator.Terrain;
        public SurfaceProfile Surfaces { get; }
        public ShotInput Input { get; }
        public VariationProfile Variation { get; }
        public ulong Seed { get; }
        public int Requested { get; }
        public LaunchConditions Reference => player.Reference;

        public MonteCarlo(ShotSimulator simulator, SurfaceProfile surfaces, ShotInput input,
                          VariationProfile variation, ulong seed, int count = DefaultCount)
        {
            this.simulator = simulator ?? throw new ArgumentNullException(nameof(simulator));
            simulator.ValidateSelection(input, surfaces);
            if (count < 1 || count > 5000) throw new ArgumentOutOfRangeException(nameof(count));
            player = new PlayerModel(input, variation);
            Surfaces = surfaces;
            Input = input;
            Variation = variation;
            Seed = seed;
            Requested = count;
        }

        public SimulationResult Run(CancellationToken cancellation = default, Action<int> progress = null)
        {
            cancellation.ThrowIfCancellationRequested();
            var random = new RandomSampler(Seed);
            var trials = new ShotTrial[Requested];
            for (int i = 0; i < trials.Length; i++)
            {
                cancellation.ThrowIfCancellationRequested();
                LaunchConditions? launch = null;
                try
                {
                    launch = player.Sample(random);
                    var shot = simulator.SimulateOnSurfaces(launch.Value.Initial, Surfaces, ShotRecording.Summary);
                    trials[i] = new ShotTrial(launch, shot, null);
                }
                catch (Exception error) when (error is ArithmeticException || error is InvalidOperationException ||
                                              error is ArgumentException)
                {
                    trials[i] = new ShotTrial(launch, null, error.GetType().Name + ": " + error.Message);
                }
                progress?.Invoke(i + 1);
            }
            cancellation.ThrowIfCancellationRequested();
            var result = new SimulationResult(this, trials);
            cancellation.ThrowIfCancellationRequested();
            return result;
        }
    }

    public sealed class SimulationResult
    {
        public MonteCarlo Request { get; }
        public IReadOnlyList<ShotTrial> Trials { get; }
        public int Completed => Trials.Count;
        public ShotStatistics Statistics { get; }

        internal SimulationResult(MonteCarlo request, ShotTrial[] trials)
        {
            Request = request;
            Trials = Array.AsReadOnly(trials);
            Statistics = new ShotStatistics(trials, request.Terrain.Hole);
        }
    }
}
