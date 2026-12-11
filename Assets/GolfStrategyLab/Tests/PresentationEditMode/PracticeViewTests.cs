using System;
using System.Collections;
using System.IO;
using System.Linq;
using GolfStrategyLab.Presentation;
using GolfStrategyLab.Simulation.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GolfStrategyLab.Presentation.Tests
{
    public class PracticeViewTests
    {
        [UnityTest]
        public IEnumerator PracticeSessionCapturesAndFollowsRecordedEvents()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/GolfStrategyLab/Scenes/ShortGameTest.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var camera = Camera.main;
            var rig = camera.GetComponent<ShortGameCamera>();
            var player = Object.FindAnyObjectByType<ShotPlaybackController>();
            var board = Object.FindAnyObjectByType<ShotPlaybackControls>();
            var ball = Object.FindAnyObjectByType<GolfLandmarksView>().transform.Find("Ball");
            var scenery = Object.FindAnyObjectByType<PracticeLandscape>();
            Assert.That(scenery.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.GreaterThan(3000));
            Assert.That(scenery.GetComponentsInChildren<Collider>(), Is.Empty);
            Assert.That(rig.Selected, Is.EqualTo(CameraPreset.Player));
            Assert.That(player.Selection.Shot, Is.EqualTo(ShotType.Pitch));
            var old = camera.targetTexture;
            var portrait = RenderTexture.GetTemporary(720, 1280, 24, RenderTextureFormat.ARGB32);
            var wide = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
            var dir = Environment.GetEnvironmentVariable("GSL_PRACTICE_CAPTURES");
            try
            {
                camera.targetTexture = portrait;
                rig.Fit();
                yield return null;
                Capture("01-player-ready");
                board.transform.Find("Shot setup").GetComponent<Button>().onClick.Invoke();
                Assert.That(board.SetupOpen, Is.True);
                yield return null;
                Capture("02-shot-setup");
                Object.FindObjectsByType<Button>().Single(b => b.name == "Shot type 3").onClick.Invoke();
                Object.FindObjectsByType<Button>().Single(b => b.name == "Apply setup").onClick.Invoke();
                Assert.That(player.Selection.Shot, Is.EqualTo(ShotType.Lob));
                player.Toggle();
                var result = player.Result;
                var eye = camera.transform.position;
                CheckAt(result.FirstContact.Value.Time * .5);
                Assert.That(Vector3.Distance(camera.transform.position, eye), Is.GreaterThan(.25f));
                yield return null;
                Capture("03-player-flight");
                var flightEye = camera.transform.position;
                var flightAim = camera.transform.rotation;
                double halfFlight = player.Elapsed;
                player.Replay();
                for(int i=0;i<8;i++) player.Advance(halfFlight/8);
                rig.Select(CameraPreset.Side);
                rig.Select(CameraPreset.Player);
                Assert.That(Vector3.Distance(camera.transform.position,flightEye), Is.LessThan(1e-5f));
                Assert.That(Quaternion.Angle(camera.transform.rotation,flightAim), Is.LessThan(.01f));
                Assert.That(player.Result,Is.SameAs(result));
                CheckAt(result.FirstContact.Value.Time);
                yield return null;
                Capture("04-first-contact");
                CheckAt((result.RollingEntry.Time + result.TranslationStop.Time) * .5);
                yield return null;
                Capture("05-rolling");
                var t = player.Elapsed;
                rig.Select(CameraPreset.Overview);
                yield return null;
                Capture("06-overview");
                camera.targetTexture = wide;
                rig.Select(CameraPreset.Side);
                yield return null;
                Capture("07-side-landscape");
                Assert.That(player.Elapsed, Is.EqualTo(t));
                Assert.That(player.Result, Is.SameAs(result));
                camera.targetTexture = portrait;
                rig.Select(CameraPreset.Player);
                CheckAt(result.FinalStop.Time);
                yield return null;
                Capture("08-final-result");
                Assert.That(player.State, Is.EqualTo(PlaybackState.Finished));
                Assert.That(ball.GetComponent<Renderer>().bounds.size.x, Is.EqualTo(GolfEquipmentSpecs.BallDiameter).Within(1e-5));
                // Apply the actual setup controls at both ends of the input contract.
                Click("Shot setup");Click("Starting lie 2");Click("Shot type 2");Click("Power 4");Click("Aim direction 4");Click("Apply setup");
                player.Toggle();
                Assert.That(player.State, Is.EqualTo(PlaybackState.OutsideTerrain));
                Assert.That(player.Result, Is.Null);
                Assert.That(board.transform.Find("Shot Status").GetComponent<Text>().text, Does.Contain("Outside"));
                Click("Shot setup");Click("Power 0");Click("Apply setup");player.Toggle();
                Assert.That(player.State, Is.EqualTo(PlaybackState.Finished));
                Assert.That(player.Elapsed, Is.Zero);

                void Click(string name) => Object.FindObjectsByType<Button>().Single(b=>b.name==name).onClick.Invoke();
                void CheckAt(double time)
                {
                    player.Replay();
                    player.Advance(time - result.Initial.Time);
                    if (player.State == PlaybackState.Playing)
                        player.Toggle();
                    var p = result.EvaluateForPlayback(time).Position;
                    Assert.That(Vector3.Distance(ball.position, new Vector3((float)p.X, (float)p.Y, (float)p.Z)), Is.LessThan(1e-5));
                }

                void Capture(string name)
                {
                    Canvas.ForceUpdateCanvases();
                    var image = new Texture2D(camera.pixelWidth, camera.pixelHeight, TextureFormat.RGB24, false);
                    var previous = RenderTexture.active;
                    try
                    {
                        RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = camera.targetTexture });
                        RenderTexture.active = camera.targetTexture;
                        image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
                        image.Apply();
                        if (!string.IsNullOrEmpty(dir))
                        {
                            Directory.CreateDirectory(dir);
                            File.WriteAllBytes(Path.Combine(dir, name + ".png"), image.EncodeToPNG());
                        }
                    }
                    finally
                    {
                        RenderTexture.active = previous;
                        Object.Destroy(image);
                    }
                }
            }
            finally
            {
                camera.targetTexture = old;
                RenderTexture.ReleaseTemporary(portrait);
                RenderTexture.ReleaseTemporary(wide);
            }
        }

        [UnityTearDown]
        public IEnumerator ExitScene()
        {
            if (Application.isPlaying)
                yield return new ExitPlayMode();
        }
    }
}
