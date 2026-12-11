using System;
using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;
using UnityEngine;

namespace GolfStrategyLab.Presentation
{
    [DisallowMultipleComponent]
    public sealed class ShortGameSceneContext : MonoBehaviour
    {
        public FlatTestTerrain Terrain { get; } = new FlatTestTerrain(includeBareGround: true);
        private ShotSimulator simulator;
        public ShotSimulator Simulator => simulator ?? (simulator = new ShotSimulator(new ShotSettings(
            AerodynamicParameters.DevelopmentL0, BounceParameters.DevelopmentL0, GroundMotionParameters.DevelopmentL0, 0.01), Terrain));

        internal static FlatTestTerrain RequireTerrain(ShortGameSceneContext context, Component consumer)
        {
            if (!context || context.gameObject.scene != consumer.gameObject.scene)
                throw new InvalidOperationException($"{consumer.GetType().Name} on {consumer.name} requires a ShortGameSceneContext in the same scene.");
            return context.Terrain;
        }
    }
}
