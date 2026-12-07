using System;
using GolfStrategyLab.Simulation.Core.Terrain;
using UnityEngine;

namespace GolfStrategyLab.Presentation
{
    [DisallowMultipleComponent]
    public sealed class ShortGameSceneContext : MonoBehaviour
    {
        public FlatTestTerrain Terrain { get; } = new FlatTestTerrain();

        internal static FlatTestTerrain RequireTerrain(ShortGameSceneContext context, Component consumer)
        {
            if (!context || context.gameObject.scene != consumer.gameObject.scene)
                throw new InvalidOperationException($"{consumer.GetType().Name} on {consumer.name} requires a ShortGameSceneContext in the same scene.");
            return context.Terrain;
        }
    }
}
