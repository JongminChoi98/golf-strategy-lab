using System;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using GolfStrategyLab.Presentation;
using GolfStrategyLab.Simulation.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GolfStrategyLab.Presentation.Tests
{
    public partial class ShortGameSceneTests
    {
        [TestCase(ShotPreset.Baseline, 9.403988)]
        [TestCase(ShotPreset.HighArc, 13.963578)]
        [TestCase(ShotPreset.Putt, 18)]
        public void PlaybackUsesOneResultAcrossFramesViewsAndReplay(ShotPreset preset, double stopZ)
        {
            var context = Components<ShortGameSceneContext>().Single();
            var model = typeof(ShotSimulator).GetField("terrain", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(model.GetValue(context.Simulator), Is.SameAs(context.Terrain));
            var player = Components<ShotPlaybackController>().Single();
            var view = Components<GolfLandmarksView>().Single();
            var rig = camera.GetComponent<ShortGameCamera>();
            var ball = Part(view, "Ball");
            player.Select(preset);
            player.Toggle();
            var result = player.Result;
            Assert.That(result.Status, Is.EqualTo(ShotStatus.RestWithinTestTerrain));
            Assert.That(result.FinalStop.Position.Z, Is.EqualTo(stopZ).Within(1e-6));
            Assert.That(result.Recording, Is.EqualTo(ShotRecording.Trajectory));
            AssertPosition(result.Initial);
            var lines = Components<LineRenderer>();
            foreach (var segment in result.Segments)
            {
                player.Replay();
                player.Advance(segment.Start.Time - result.Initial.Time);
                Assert.That(player.Phase, Is.EqualTo(segment.Phase));
                AssertPosition(result.EvaluateForPlayback(segment.Start.Time));
                double mid = (segment.End.Time - segment.Start.Time) / 2;
                player.Advance(mid);
                AssertPosition(result.EvaluateForPlayback(result.Initial.Time + player.Elapsed));
            }
            player.Replay();
            player.Advance(0.125);
            player.Toggle();
            var pos = view.CurrentBallCenter;
            player.Advance(3);
            rig.Select(CameraPreset.Side);
            Assert.That(player.State, Is.EqualTo(PlaybackState.Paused));
            Assert.That(player.Elapsed, Is.EqualTo(0.125));
            Assert.That(view.CurrentBallCenter, Is.EqualTo(pos));
            player.Toggle();
            player.Advance(0.125);
            pos = view.CurrentBallCenter;
            rig.Select(CameraPreset.Player);
            var resized = RenderTexture.GetTemporary(1280, 720, 24);
            var originalTarget = camera.targetTexture;
            try
            {
                camera.targetTexture = resized;
                rig.Fit();
                Assert.That(player.Result, Is.SameAs(result));
                Assert.That(player.State, Is.EqualTo(PlaybackState.Playing));
                Assert.That(player.Elapsed, Is.EqualTo(0.25));
                Assert.That(view.CurrentBallCenter, Is.EqualTo(pos));
            }
            finally
            {
                camera.targetTexture = originalTarget;
                rig.Fit();
                RenderTexture.ReleaseTemporary(resized);
            }
            player.Replay();
            for (int i = 0; i < 16; i++) player.Advance(1d / 64);
            Assert.That(view.CurrentBallCenter, Is.EqualTo(pos));
            Assert.That(player.Result, Is.SameAs(result));
            player.Advance(result.ElapsedTime);
            Assert.That(player.State, Is.EqualTo(PlaybackState.Finished));
            AssertPosition(result.FinalStop);
            CollectionAssert.AreEquivalent(lines, Components<LineRenderer>());
            player.ResetPlayback();
            Assert.That(Components<LineRenderer>().All(l => !l.enabled), Is.True);
            Assert.That(view.CurrentBallCenter.Z, Is.EqualTo(preset == ShotPreset.Putt ? 15 : 0));
            player.Toggle();
            CollectionAssert.AreEquivalent(lines, Components<LineRenderer>());
            player.Select(ShotPreset.Putt);
            Assert.That(player.Result, Is.Null);
            Assert.That(view.CurrentBallCenter.Z, Is.EqualTo(15));

            void AssertPosition(BallState s)
            {
                Assert.That(view.CurrentBallCenter, Is.EqualTo((s.Position.X, s.Position.Y, s.Position.Z)));
                Assert.That(Vector3.Distance(ball.transform.position,
                    new Vector3((float)s.Position.X, (float)s.Position.Y, (float)s.Position.Z)), Is.LessThan(1e-5));
                Assert.That(ball.bounds.size.y, Is.EqualTo(GolfEquipmentSpecs.BallDiameter).Within(1e-5));
                if (rig.Selected == CameraPreset.Overview)
                {
                    var marker = Part(view, "Ball Marker");
                    Assert.That(marker.transform.position.z, Is.EqualTo(ball.transform.position.z).Within(1e-5));
                }
            }
        }

        [Test]
        public void CumulativeTimeReversalZeroTimeAndRejectedResults()
        {
            var context = Components<ShortGameSceneContext>().Single();
            var player = Components<ShotPlaybackController>().Single();
            var view = Components<GolfLandmarksView>().Single();
            var ui = Components<ShotPlaybackControls>().Single();
            var start = new Vector3d(0, GolfEquipmentSpecs.BallRadius, 0);
            var moving = new BallState(7, start, new Vector3d(0, 0, 1), new Vector3d(-10 / GolfEquipmentSpecs.BallRadius, 0, 0));
            player.Prepare(() => context.Simulator.Simulate(moving, ShotRecording.Trajectory));
            var slide = Components<LineRenderer>().Single(l => l.name == "Sliding");
            Assert.That(slide.positionCount, Is.GreaterThan(2));
            Assert.That(Enumerable.Range(0, slide.positionCount).Max(i => slide.GetPosition(i).z), Is.GreaterThan(0.19));
            Assert.That(slide.GetPosition(slide.positionCount - 1).z, Is.LessThan(0));
            player.Advance(0.25);
            Assert.That(view.CurrentBallCenter.Z, Is.EqualTo(player.Result.EvaluateForPlayback(7.25).Position.Z));
            var oblique = new BallState(7, start, new Vector3d(1, 0, 2), new Vector3d(-120, 0, 70));
            player.Prepare(() => context.Simulator.Simulate(oblique, ShotRecording.Trajectory));
            slide = Components<LineRenderer>().Single(l => l.name == "Sliding" && l.enabled);
            Vector3 chord = slide.GetPosition(slide.positionCount - 1) - slide.GetPosition(0);
            float departure = Enumerable.Range(1, slide.positionCount - 2)
                .Max(i => Vector3.Cross(slide.GetPosition(i) - slide.GetPosition(0), chord.normalized).magnitude);
            Assert.That(departure, Is.GreaterThan(0.001f), "Slide must follow the curved ground solution.");
            var rest = new BallState(9, start, Vector3d.Zero, Vector3d.Zero);
            player.Prepare(() => context.Simulator.Simulate(rest, ShotRecording.Trajectory));
            Assert.That(player.State, Is.EqualTo(PlaybackState.Finished));
            Assert.That(player.Phase, Is.EqualTo(ShotPhase.Rest));
            player.Prepare(() => context.Simulator.Putt((0, 0, 0), 9, 0, PuttingSpin.PureRolling, ShotRecording.Trajectory));
            Assert.That(player.State, Is.EqualTo(PlaybackState.OutsideTerrain));
            CheckCleared("Outside test terrain");
            player.Toggle();
            LogAssert.Expect(LogType.Warning, new Regex("Shot playback failed:"));
            player.Prepare(() => throw new ArithmeticException("synthetic test failure"));
            Assert.That(player.State, Is.EqualTo(PlaybackState.Failed));
            CheckCleared("Calculation failed");

            void CheckCleared(string message)
            {
                ui.Refresh();
                Assert.That(player.Result, Is.Null);
                Assert.That(Components<LineRenderer>().All(l => !l.enabled), Is.True);
                StringAssert.Contains(message, ui.transform.Find("Shot Status").GetComponent<UnityEngine.UI.Text>().text);
                Assert.That(view.CurrentBallCenter, Is.EqualTo(GolfEquipmentSpecs.BallCenter(context.Terrain.Start)));
            }
        }
    }
}
