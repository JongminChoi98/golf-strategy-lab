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
                yield return new WaitForSecondsRealtime(.2f);
                Capture("01-player-ready");
                board.transform.Find("Shot setup").GetComponent<Button>().onClick.Invoke();
                Assert.That(board.SetupOpen, Is.True);
                yield return null;
                Capture("02-shot-setup");
                camera.targetTexture = wide;
                rig.Fit();
                yield return null;
                Capture("09-landscape-setup");
                camera.targetTexture = portrait;
                rig.Fit();
                yield return null;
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
                CheckEvent("First landing", result.FirstContact.Value);
                CheckEvent("Final stop", result.FinalStop);
                Assert.That(player.Elapsed, Is.EqualTo(t));
                Assert.That(player.Result, Is.SameAs(result));
                camera.targetTexture = portrait;
                rig.Select(CameraPreset.Player);
                CheckAt(result.FinalStop.Time);
                yield return null;
                Capture("08-final-result");
                Assert.That(player.State, Is.EqualTo(PlaybackState.Finished));
                Assert.That(board.transform.Find("Replay").gameObject.activeSelf, Is.False);
                Assert.That(board.transform.Find("Play Pause/Label").GetComponent<Text>().text, Is.EqualTo("Replay"));
                Click("Play Pause");
                Assert.That(player.Result, Is.SameAs(result));
                Assert.That(player.Elapsed, Is.Zero);
                Assert.That(player.State, Is.EqualTo(PlaybackState.Playing));
                Assert.That(ball.GetComponent<Renderer>().bounds.size.x, Is.EqualTo(GolfEquipmentSpecs.BallDiameter).Within(1e-5));
                // Apply the actual setup controls at both ends of the input contract.
                Click("Shot setup");Click("Starting lie 2");Click("Shot type 2");Click("Power 4");Click("Aim direction 4");Click("Apply setup");
                player.Toggle();
                Assert.That(player.State, Is.EqualTo(PlaybackState.OutsideTerrain));
                Assert.That(player.Result, Is.Null);
                Assert.That(board.transform.Find("Shot Status").GetComponent<Text>().text, Does.Contain("Outside"));
                camera.targetTexture = wide;
                rig.Fit();
                yield return null;
                Capture("10-landscape-outside");
                var status = board.transform.Find("Shot Status").GetComponent<Text>();
                Assert.That(status.cachedTextGenerator.characterCountVisible, Is.GreaterThanOrEqualTo(status.text.Length));
                var bounds = (RectTransform)board.transform.Find("Shot setup");
                var visual = status.rectTransform;
                Assert.That(visual.localPosition.x + visual.rect.xMax, Is.LessThan(bounds.localPosition.x + bounds.rect.xMin));
                Click("Shot setup");Click("Power 0");Click("Apply setup");player.Toggle();
                Assert.That(player.State, Is.EqualTo(PlaybackState.Finished));
                Assert.That(player.Elapsed, Is.Zero);

                void CheckEvent(string markerName, BallState expected)
                {
                    var marker = player.GetComponentsInChildren<LineRenderer>().Single(line => line.name == markerName && line.enabled);
                    var p = expected.Position;
                    var screen = camera.WorldToScreenPoint(new Vector3((float)p.X, (float)p.Y, (float)p.Z));
                    var projected = camera.WorldToScreenPoint(marker.transform.position);
                    Assert.That(Vector2.Distance(screen, projected), Is.LessThan(.1f), markerName);
                    // Count changed pixels with this marker alone disabled, retaining the trajectory.
                    int x = Mathf.RoundToInt(screen.x) - 18, y = Mathf.RoundToInt(screen.y) - 18;
                    var patch = new Texture2D(36, 36, TextureFormat.RGB24, false);
                    var previous = RenderTexture.active;
                    try
                    {
                        Color32[] ReadPixels()
                        {
                            RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = wide });
                            RenderTexture.active = wide;
                            patch.ReadPixels(new Rect(x, y, 36, 36), 0, 0);
                            patch.Apply();
                            return patch.GetPixels32();
                        }
                        var visible = ReadPixels();
                        marker.enabled = false;
                        var hidden = ReadPixels();
                        int changed = visible.Zip(hidden, (a, b) => Math.Abs(a.r - b.r) + Math.Abs(a.b - b.b))
                            .Count(difference => difference > 32);
                        Assert.That(changed, Is.GreaterThan(30), markerName);
                        Debug.Log($"GSL_EVENT_PIXELS {markerName} changed={changed}");
                    }
                    finally
                    {
                        marker.enabled = true;
                        RenderTexture.active = previous;
                        Object.Destroy(patch);
                    }
                }

                void Click(string name) => Object.FindObjectsByType<Button>().Single(b=>b.name==name).onClick.Invoke();
                void CheckAt(double time)
                {
                    player.Replay();
                    player.Advance(time - result.Initial.Time);
                    if (player.State == PlaybackState.Playing)
                        player.Toggle();
                    var p = result.EvaluateForPlayback(time).Position;
                    Assert.That(Vector3.Distance(ball.position, new Vector3((float)p.X, (float)p.Y, (float)p.Z)), Is.LessThan(1e-5));
                    var pin = ball.parent.Find("Flag");
                    var content = Object.FindAnyObjectByType<CameraPresetControls>().Layout(rig.Selected,
                        new Rect(0, 0, 1, 1), new Vector2Int(camera.pixelWidth, camera.pixelHeight));
                    Assert.That(content.Contains(camera.WorldToViewportPoint(pin.position)), Is.True, $"Pin hidden at {time}");
                }

                void Capture(string name)
                {
                    Canvas.ForceUpdateCanvases();
                    if (board.SetupOpen)
                    {
                        var choices = board.GetComponentInParent<Canvas>().transform.Find("Safe Area/Setup overlay/Settings card/Shot options");
                        var visible = choices.GetComponentsInChildren<Button>();
                        Assert.That(visible.Length, Is.EqualTo(19));
                        var rects = new System.Collections.Generic.List<Rect>();
                        foreach (var button in visible)
                        {
                            var corners = new Vector3[4];
                            ((RectTransform)button.transform).GetWorldCorners(corners);
                            var a = camera.WorldToViewportPoint(corners[0]);
                            var b = camera.WorldToViewportPoint(corners[2]);
                            var hit = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
                            Assert.That(a.x >= 0 && a.y >= 0 && b.x <= 1 && b.y <= 1, Is.True, button.name);
                            Assert.That(rects.Any(other => other.Overlaps(hit)), Is.False, button.name);
                            rects.Add(hit);
                        }
                    }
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

        [UnityTest]
        public IEnumerator SideViewKeepsSceneryBehindTheResultCard()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/GolfStrategyLab/Scenes/ShortGameTest.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var camera = Camera.main;
            var original = camera.targetTexture;
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(1080, 2340, 24, RenderTextureFormat.ARGB32);
            var scenery = Object.FindAnyObjectByType<PracticeLandscape>().GetComponent<MeshRenderer>();
            var board = Object.FindAnyObjectByType<ShotPlaybackControls>();
            var player = Object.FindAnyObjectByType<ShotPlaybackController>();
            var patch = new Texture2D(900, 420, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.GetComponent<ShortGameCamera>().Select(CameraPreset.Side);
                player.Select(LieType.Rough, ShotType.Lob, 0, 0);
                player.Toggle();
                yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.That(player.State, Is.EqualTo(PlaybackState.Finished));
                var labels = board.transform.Find("Carry label");
                var centre = camera.WorldToScreenPoint(labels.position);
                Assert.That(centre.y, Is.InRange(55, 475));
                var shown = ReadCard();
                scenery.enabled = false;
                var hidden = ReadCard();
                int changed = shown.Zip(hidden, (a, b) => Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b))
                    .Count(delta => delta > 20);
                Assert.That(changed, Is.Zero, "Scenery must not obscure any pixels inside the opaque result panel.");

                Color32[] ReadCard()
                {
                    RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
                    RenderTexture.active = target;
                    patch.ReadPixels(new Rect(90, 55, patch.width, patch.height), 0, 0);
                    patch.Apply();
                    return patch.GetPixels32();
                }
            }
            finally
            {
                scenery.enabled = true;
                camera.targetTexture = original;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(patch);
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
