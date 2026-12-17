using System;
using System.Collections.Generic;
using GolfStrategyLab.Simulation.Core.Terrain;

namespace GolfStrategyLab.Simulation.Core
{
    public sealed class GroundSection
    {
        public TerrainSurface? Surface { get; }
        public SurfaceProperties Properties { get; }
        public ShotPhase Phase { get; }
        public BallState Start { get; }
        public BallState End { get; }
        internal GroundMotionResult Solution { get; }

        internal GroundSection(TerrainSurface? surface, SurfaceProperties properties, ShotPhase phase,
                               BallState start, BallState end, GroundMotionResult solution)
        {
            Surface = surface;
            Properties = properties;
            Phase = phase;
            Start = start;
            End = end;
            Solution = solution;
        }
    }

    internal static class SurfaceGroundMotion
    {
        internal static GroundMotionResult ToRest(BallState initial, FlatTestTerrain terrain,
                                                  SurfaceProfile profile, SurfaceProperties outside, bool stickingEntry)
        {
            var sections = new List<GroundSection>();
            var state = initial;
            var surface = Label(state);
            bool restartedOnGreenEdge = false;
            for (int attempt = 0; attempt < 128; attempt++)
            {
                var properties = surface.HasValue ? profile[surface.Value] : outside;
                var solution = GroundMotionModel.ToRest(state, terrain.GroundHeight, properties.Ground,
                    stickingEntry && sections.Count == 0);
                if (Cross(ShotPhase.Sliding, solution.Initial, solution.RollingEntry, solution.SlideDuration) ||
                    Cross(ShotPhase.Rolling, solution.SlideDuration == 0 ? state : solution.RollingEntry,
                          solution.TranslationStop, solution.RollDuration))
                    continue;

                // At a stationary point the closed point label owns any remaining vertical spin.
                var stopSurface = Label(solution.TranslationStop);
                if (solution.SpinOnlyDuration > 0 && stopSurface != surface)
                {
                    state = solution.TranslationStop;
                    surface = stopSurface;
                    continue;
                }
                if (solution.SpinOnlyDuration > 0)
                    Add(ShotPhase.SpinOnly, solution.TranslationStop, solution.FinalStop);
                sections.Add(new GroundSection(stopSurface, stopSurface.HasValue ? profile[stopSurface.Value] : outside,
                    ShotPhase.Rest, solution.FinalStop, solution.FinalStop, solution));
                return new GroundMotionResult(initial, sections);

                void Add(ShotPhase phase, BallState start, BallState end) =>
                    sections.Add(new GroundSection(surface, properties, phase, start, end, solution));

                bool Cross(ShotPhase phase, BallState start, BallState end, double duration)
                {
                    if (duration == 0) return false;
                    bool onGreenEdge = restartedOnGreenEdge && start.Time == solution.Initial.Time;
                    if (!GroundSurfaceCrossing.FirstChange(terrain, start, end, duration, surface, out var f, out var next, onGreenEdge))
                    {
                        Add(phase, start, end);
                        return false;
                    }
                    state = start;
                    if (f > 0)
                    {
                        double elapsed = (phase == ShotPhase.Rolling ? solution.SlideDuration : 0) + f*duration;
                        state = solution.Evaluate(elapsed);
                        if (state.Time <= start.Time || state.Time >= end.Time)
                            throw new ArithmeticException("Surface crossing time is not representable inside this phase.");
                        Add(phase, start, state);
                    }
                    restartedOnGreenEdge = f > 0 && (surface == TerrainSurface.Green || next == TerrainSurface.Green);
                    surface = next;
                    return true;
                }
            }
            throw new InvalidOperationException("Surface transition limit reached before rest.");

            TerrainSurface? Label(BallState s) => terrain.Sample(s.Position.X, s.Position.Z)?.Surface;
        }
    }
}
