using System;
using System.Collections.Generic;
using System.Linq;
using GolfStrategyLab.Simulation.Core.Terrain;
using NUnit.Framework;

namespace GolfStrategyLab.Simulation.Core.Tests
{
    public class SurfaceShotTests
    {
        private static readonly FlatTestTerrain Terrain = new FlatTestTerrain(true);
        private static readonly ShotSettings Settings = new ShotSettings(AerodynamicParameters.DevelopmentL0,
            BounceParameters.DevelopmentL0, GroundMotionParameters.DevelopmentL0, 0.01);
        private static readonly ShotSimulator Sim = new ShotSimulator(Settings, Terrain);
        private static readonly SurfaceProfile Profile = SurfaceProfile.DevelopmentL0;
        private const double R = GolfEquipmentSpecs.BallRadius;

        public static IEnumerable<TestCaseData> Combinations()
        {
            foreach (LieType lie in Enum.GetValues(typeof(LieType)))
            foreach (ShotType shot in Enum.GetValues(typeof(ShotType)))
                yield return new TestCaseData(lie, shot);
        }

        [TestCaseSource(nameof(Combinations))]
        public void SelectedShotRetainsInputsAndReplaysTheSamePhysics(LieType lie, ShotType shot)
        {
            var start = Terrain.RepresentativeStart(lie);
            var input = new ShotInput(lie, shot, start, 0, 0.75);
            var summary = Sim.Simulate(input, Profile);
            var replay = Sim.Simulate(input, Profile, ShotRecording.Trajectory);
            Assert.That(replay.Status, Is.EqualTo(ShotStatus.RestWithinTestTerrain));
            Assert.That(replay.Input, Is.SameAs(input));
            Assert.That(replay.Profile.Id, Is.EqualTo("surface-l0-v1"));
            Assert.That(replay.Launch.Value.Initial, Is.EqualTo(summary.Initial));
            Assert.That(replay.FinalStop, Is.EqualTo(summary.FinalStop));
            Assert.That(replay.Impacts, Is.EqualTo(summary.Impacts));
            Assert.That(replay.CarryDistance, Is.EqualTo(summary.CarryDistance));
            Assert.That(summary.Segments.Count, Is.Zero);
            Assert.That(replay.EvaluateForPlayback(replay.FinalStop.Time), Is.EqualTo(replay.FinalStop));
            Assert.That(summary.GroundMotion.Sections.Select(s => s.Surface),
                        Is.EqualTo(replay.GroundMotion.Sections.Select(s => s.Surface)));
            Assert.That(Sim.Simulate(input, Profile).FinalStop, Is.EqualTo(summary.FinalStop));
            Assert.That(replay.FirstContact.HasValue, Is.EqualTo(shot != ShotType.Putting));
            if (shot == ShotType.Putting)
            {
                Assert.That(replay.CarryDistance, Is.Zero);
                Assert.That(replay.Impacts, Is.Empty);
                Assert.That(replay.GroundMotion.SlideDuration, Is.Zero);
            }
            foreach (var impact in replay.Impacts)
            {
                var point = impact.Before.Position;
                Assert.That(impact.Surface, Is.EqualTo(Terrain.Sample(point.X, point.Z).Value.Surface));
                Assert.That(impact.AppliedProperties, Is.SameAs(Profile[impact.Surface.Value]));
            }
            VerifyGround(replay);
            var zero = Sim.Simulate(new ShotInput(lie, shot, start, 0, 0), Profile);
            Assert.That(zero.FinalStop.Position, Is.EqualTo(zero.Initial.Position));
            Assert.That(zero.ElapsedTime, Is.Zero);
        }

        [Test]
        public void AllSelectableDirectionsAndStrengthsFinishOrExplicitlyLeaveTheScene()
        {
            int inside = 0, outside = 0;
            foreach (LieType lie in Enum.GetValues(typeof(LieType)))
            foreach (ShotType type in Enum.GetValues(typeof(ShotType)))
            foreach (double q in new[] {0d, 0.25, 0.5, 0.75, 1})
            foreach (int heading in new[] {-30, -15, 0, 15, 30})
            {
                var input = new ShotInput(lie,type,Terrain.RepresentativeStart(lie),heading * Math.PI / 180,q);
                var summary = Sim.Simulate(input,Profile);
                var recorded = Sim.Simulate(input,Profile,ShotRecording.Trajectory);
                Assert.That(recorded.FinalStop, Is.EqualTo(summary.FinalStop));
                Assert.That(recorded.Status, Is.EqualTo(summary.Status));
                if (summary.Status == ShotStatus.RestWithinTestTerrain) inside++;
                if (summary.Status == ShotStatus.PathLeftTestTerrain) outside++;
            }
            Assert.That(inside, Is.EqualTo(297));
            Assert.That(outside, Is.EqualTo(3));
        }

        [Test]
        public void BoundarySpinAtRestUsesClosedSurfaceUntilAllRotationStops()
        {
            var start = new BallState(3, new Vector3d(8,R,4), Vector3d.Zero,new Vector3d(0,28,0));
            var result = Sim.SimulateOnSurfaces(start,Profile,ShotRecording.Trajectory);
            Assert.That(result.TranslationStop, Is.EqualTo(start));
            Assert.That(result.GroundMotion.Sections[0].Phase, Is.EqualTo(ShotPhase.SpinOnly));
            Assert.That(result.ElapsedTime, Is.EqualTo(2).Within(1e-12));
            Assert.That(result.FinalStop.Position, Is.EqualTo(start.Position));
            VerifyGround(result);
        }

        private static void VerifyGround(ShotResult shot)
        {
            var previous = shot.GroundEntry;
            foreach (var piece in shot.GroundMotion.Sections)
            {
                Assert.That(piece.Start, Is.EqualTo(previous));
                if (piece.Phase == ShotPhase.Rest) Assert.That(piece.End.Time, Is.EqualTo(previous.Time));
                else Assert.That(piece.End.Time, Is.GreaterThan(previous.Time));
                double t = piece.Start.Time + (piece.End.Time - piece.Start.Time) / 2;
                var mid = shot.EvaluateForPlayback(t);
                var direct = shot.GroundMotion.Evaluate(t - shot.GroundEntry.Time);
                Assert.That((mid.Position - direct.Position).Length, Is.LessThan(1e-10));
                Assert.That(Terrain.Sample(mid.Position.X, mid.Position.Z)?.Surface, Is.EqualTo(piece.Surface));
                if (piece.Surface.HasValue) Assert.That(piece.Properties, Is.SameAs(shot.Profile[piece.Surface.Value]));
                Assert.That(Energy(piece.End), Is.LessThanOrEqualTo(Energy(piece.Start) + 1e-11));
                previous = piece.End;
            }
            Assert.That(previous, Is.EqualTo(shot.FinalStop));
        }

        private static double Energy(BallState s) => (GolfEquipmentSpecs.BallMass * s.Velocity.LengthSquared +
            ImpactModel.MomentOfInertia * s.AngularVelocity.LengthSquared) * 0.5;

        [Test]
        public void BareGroundIsClosedAndLegacyLayoutKeepsRough()
        {
            var legacy = new FlatTestTerrain();
            foreach (double x in new[] {8d, 10, 12})
            foreach (double z in new[] {0d, 2, 4})
            {
                Assert.That(Terrain.Sample(x,z).Value.Surface, Is.EqualTo(TerrainSurface.BareGround));
                Assert.That(legacy.Sample(x,z).Value.Surface, Is.EqualTo(TerrainSurface.Rough));
            }
            Assert.That(Terrain.Sample(12.00001,4).Value.Surface, Is.EqualTo(TerrainSurface.Rough));
            Assert.That(Terrain.Sample(0,12).Value.Surface, Is.EqualTo(TerrainSurface.Green));
        }

        [Test]
        public void StraightRollChangesDecelerationAtGreenBoundary()
        {
            var a = new SurfaceProperties(0.4,0.3,new GroundMotionParameters(0.25,1,20));
            var b = new SurfaceProperties(0.4,0.3,new GroundMotionParameters(0.25,0.5,20));
            var shot = Sim.SimulateOnSurfaces(Roll(0,11,0,2), new SurfaceProfile("analytic", b,a,a,a), ShotRecording.Trajectory);
            var pieces = shot.GroundMotion.Sections;
            Assert.That(pieces.Count, Is.EqualTo(3));
            Assert.That(pieces[0].End.Position.Z, Is.EqualTo(12).Within(1e-10));
            Assert.That(pieces[1].Start.Velocity.Z, Is.EqualTo(Math.Sqrt(2)).Within(1e-10));
            Assert.That(shot.FinalStop.Position.Z, Is.EqualTo(14).Within(1e-10));
            VerifyGround(shot);
        }

        [Test]
        public void UniformProfileReproducesUniformPlaneAcrossBoundaries()
        {
            var p = new SurfaceProperties(0.4,0.3,Settings.Ground);
            var profile = new SurfaceProfile("neutral",p,p,p,p);
            foreach (var initial in new[] { Roll(0,10,0,4), new BallState(1, new Vector3d(10,R,2),
                new Vector3d(-1,3,5),new Vector3d(-50,40,30)) })
            {
                var baseline = Sim.Simulate(initial,ShotRecording.Trajectory);
                var surface = Sim.SimulateOnSurfaces(initial,profile,ShotRecording.Trajectory);
                Assert.That(surface.Impacts.Count, Is.EqualTo(baseline.Impacts.Count));
                Assert.That((surface.FinalStop.Position-baseline.FinalStop.Position).Length, Is.LessThan(1e-9));
                Assert.That(surface.ElapsedTime, Is.EqualTo(baseline.ElapsedTime).Within(1e-9));
                for (int i=0; i<=100; i++)
                {
                    double t = initial.Time + baseline.ElapsedTime*i/100;
                    var a = surface.EvaluateForPlayback(t);
                    var b = baseline.EvaluateForPlayback(t);
                    Assert.That((a.Position-b.Position).Length, Is.LessThan(1e-9));
                    Assert.That((a.Velocity-b.Velocity).Length, Is.LessThan(1e-9));
                    Assert.That((a.AngularVelocity-b.AngularVelocity).Length, Is.LessThan(1e-7));
                }
            }
        }

        private static BallState Roll(double x,double z,double vx,double vz) =>
            new BallState(0,new Vector3d(x,R,z),new Vector3d(vx,0,vz),new Vector3d(vz/R,0,-vx/R));

        [Test]
        public void TangencyCornerAndBoundaryDepartureUsePositiveDurationSurface()
        {
            // At x=10 the line touches the ellipse at z=20 without entering.
            var tangent = Sim.SimulateOnSurfaces(Roll(10,18,0,3),Profile);
            Assert.That(tangent.GroundMotion.Sections.All(s=>s.Surface==TerrainSurface.Rough), Is.True);
            Assert.That(Sim.SimulateOnSurfaces(Roll(8,4,1,-1),Profile).GroundMotion.Sections[0].Surface,
                Is.EqualTo(TerrainSurface.BareGround));
            Assert.That(Sim.SimulateOnSurfaces(Roll(8,4,-1,1),Profile).GroundMotion.Sections[0].Surface,
                Is.EqualTo(TerrainSurface.Rough));
            Assert.That(Sim.SimulateOnSurfaces(Roll(8,2,0,1),Profile).GroundMotion.Sections[0].Surface,
                Is.EqualTo(TerrainSurface.BareGround));
        }

        [TestCase(0d)]
        [TestCase(0.6)]
        public void SlideCanEnterAndLeaveEllipseBeforeRolling(double lateralSpeed)
        {
            var initial = new BallState(0,new Vector3d(0,R,11.9),new Vector3d(lateralSpeed,0,1),
                new Vector3d(-10/R,0,-lateralSpeed/R));
            var shot = Sim.SimulateOnSurfaces(initial,Profile,ShotRecording.Trajectory);
            var slides = shot.GroundMotion.Sections.Where(s=>s.Phase==ShotPhase.Sliding).ToArray();
            Assert.That(slides.Select(s=>s.Surface), Is.EqualTo(new[] { TerrainSurface.Fairway,TerrainSurface.Green,TerrainSurface.Fairway }));
            Assert.That(slides[0].End.Velocity.Z, Is.Positive);
            Assert.That(slides[2].Start.Velocity.Z, Is.Negative);
            VerifyGround(shot);
        }

        [Test]
        public void RepeatedImpactReselectsClosedContactSurface()
        {
            var initial = new BallState(0,new Vector3d(0,R,12),new Vector3d(0,-4,-4), Vector3d.Zero);
            var shot = Sim.SimulateOnSurfaces(initial,Profile);
            Assert.That(shot.Impacts[0].Surface, Is.EqualTo(TerrainSurface.Green));
            Assert.That(shot.Impacts[1].Surface, Is.EqualTo(TerrainSurface.Fairway));
            foreach (var i in shot.Impacts)
            {
                var p = Profile[i.Surface.Value];
                Assert.That(i.After.Velocity.Y, Is.EqualTo(-p.Restitution*i.Before.Velocity.Y).Within(1e-12));
                Assert.That(i.TangentialImpulse.Length, Is.LessThanOrEqualTo(p.ImpactFriction*i.NormalImpulse+1e-12));
            }
        }

        [Test]
        public void IsolateLaunchFromPositionAndContactProperties()
        {
            var start = (0d,0d,2d);
            var plane = new ShotSimulator(Settings);
            var fair = new ShotInput(LieType.Fairway,ShotType.Pitch,start,0,1).Launch();
            var rough = new ShotInput(LieType.Rough,ShotType.Pitch,start,0,1).Launch();
            Assert.That(fair.Initial.Position, Is.EqualTo(rough.Initial.Position));
            Assert.That(rough.BallSpeed/fair.BallSpeed, Is.EqualTo(0.85).Within(1e-12));
            Assert.That(plane.Simulate(rough.Initial).CarryDistance, Is.LessThan(plane.Simulate(fair.Initial).CarryDistance));
            var same = PuttingModel.CreateInitial((0,0,15), 2, 0, PuttingSpin.PureRolling);
            Assert.That(Sim.SimulateOnSurfaces(same,Profile).Run.Length, Is.EqualTo(4/(2*0.48)).Within(1e-10));
            Assert.That(Sim.Simulate(same).Run.Length, Is.EqualTo(4/(2*0.60)).Within(1e-10));
            var left = new ShotInput(LieType.Rough,ShotType.Lob,start,-0.3,1).Launch().Initial;
            var right = new ShotInput(LieType.Rough,ShotType.Lob,start,0.3,1).Launch().Initial;
            Assert.That(left.Velocity.X, Is.EqualTo(-right.Velocity.X));
            Assert.That(left.AngularVelocity.Z, Is.EqualTo(-right.AngularVelocity.Z));
            Assert.That(right.AngularVelocity.X, Is.Negative);
        }

        [Test]
        public void OutsidePlaneRetainsFallbackAndInvalidInputFails()
        {
            var result = Sim.SimulateOnSurfaces(Roll(0,34,0,3),Profile,ShotRecording.Trajectory);
            Assert.That(result.Status, Is.EqualTo(ShotStatus.PathLeftTestTerrain));
            Assert.That(result.FinalSurface, Is.Null);
            Assert.That(result.GroundMotion.Sections.Last().Properties.Ground, Is.SameAs(Settings.Ground));
            VerifyGround(result);
            var airborne = new BallState(0,new Vector3d(0,R,34),new Vector3d(0,3,6),Vector3d.Zero);
            var airSummary = Sim.SimulateOnSurfaces(airborne,Profile);
            var airReplay = Sim.SimulateOnSurfaces(airborne,Profile,ShotRecording.Trajectory);
            Assert.That(airSummary.ContactSurface, Is.Null);
            Assert.That(airSummary.Impacts.Count, Is.Positive);
            Assert.That(airSummary.Impacts, Is.EqualTo(airReplay.Impacts));
            Assert.That(airSummary.Impacts[0].AppliedProperties.Restitution, Is.EqualTo(Settings.Bounce.Restitution));
            var p = (0d,0d,2d);
            Assert.Throws<ArgumentException>(()=>Sim.Simulate(new ShotInput(LieType.BareGround,ShotType.Pitch,p,0,1),Profile));
            Assert.Throws<ArgumentException>(()=>Sim.Simulate(new ShotInput(LieType.Fairway,ShotType.Pitch,(0,1,2),0,1),Profile));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new ShotInput((LieType)99,ShotType.Pitch,p,0,1));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new ShotInput(LieType.Fairway,(ShotType)99,p,0,1));
            foreach (double q in new[] { -0.1, 1.1, double.NaN, double.PositiveInfinity })
                Assert.Throws<ArgumentOutOfRangeException>(()=>new ShotInput(LieType.Fairway,ShotType.Pitch,p,0,q));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new ShotInput(LieType.Fairway,ShotType.Pitch,p,double.NaN,1));
            Assert.Throws<ArgumentException>(()=>new SurfaceProfile("missing",null,null,null,null));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new SurfaceProperties(-1,0,Settings.Ground));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new SurfaceProperties(0,double.NaN,Settings.Ground));
            Assert.That(typeof(ShotInput).Assembly.GetReferencedAssemblies().Any(a=>a.Name.StartsWith("Unity")), Is.False);
        }
    }
}
