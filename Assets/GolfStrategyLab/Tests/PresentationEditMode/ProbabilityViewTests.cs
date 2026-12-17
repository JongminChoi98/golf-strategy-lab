using System;
using System.Collections;
using System.IO;
using System.Linq;
using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;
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
    public class ProbabilityViewTests
    {
        [UnityTest]
        public IEnumerator DistributionTracksTheActiveRequestInBothOrientations()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/GolfStrategyLab/Scenes/ShortGameTest.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var camera = Camera.main;
            var rig = camera.GetComponent<ShortGameCamera>();
            var controls = Object.FindAnyObjectByType<ShotPlaybackControls>();
            var player = Object.FindAnyObjectByType<ShotPlaybackController>();
            var panel = controls.Analysis;
            var old = camera.targetTexture;
            var portrait = RenderTexture.GetTemporary(720, 1280, 24, RenderTextureFormat.ARGB32);
            var landscape = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
            var tall = RenderTexture.GetTemporary(1080, 2340, 24, RenderTextureFormat.ARGB32);
            try
            {
                camera.targetTexture = portrait;
                rig.Fit();
                yield return null;
                Capture("entry");
                player.Toggle();
                player.Advance(.25);
                var oldShot = player.Result;
                double time = player.Elapsed;
                Click("Analysis");
                Assert.That(panel.IsOpen, Is.True);
                Assert.That(player.State, Is.EqualTo(PlaybackState.Paused));
                Assert.That(rig.Selected, Is.EqualTo(CameraPreset.Overview));
                yield return null;
                Capture("setup");
                Click("Run simulation");
                yield return WaitForResult();
                var r = panel.Result;
                Assert.That(r.Request.Terrain, Is.SameAs(rig.Terrain));
                Assert.That(r.Request.Input, Is.SameAs(player.Selection));
                Assert.That(r.Request.Seed, Is.EqualTo(2026UL));
                Assert.That(r.Request.Variation, Is.EqualTo(VariationProfile.Standard));
                Assert.That(r.Completed, Is.EqualTo(1000));
                Assert.That(r.Statistics.Failed, Is.Zero);
                Assert.That(r.Statistics.StopsOn(TerrainSurface.Green), Is.GreaterThan(0));
                Assert.That(panel.Plot.Plotted, Is.EqualTo(r.Statistics.Stopped));
                Assert.That(panel.Plot.Peak, Is.GreaterThan(1));
                Capture("pitch", true);
                camera.targetTexture = landscape;
                rig.Fit();
                yield return null;
                Capture("pitch-wide", true);
                Assert.That(panel.Result, Is.SameAs(r));
                Assert.That(player.Elapsed, Is.EqualTo(time));
                Click("Leave analysis");
                Assert.That(player.State, Is.EqualTo(PlaybackState.Playing));
                Assert.That(player.Result, Is.SameAs(oldShot));
                Assert.That(player.Elapsed, Is.EqualTo(time));
                Assert.That(rig.Selected, Is.EqualTo(CameraPreset.Player));
                player.Toggle();
                Click("Analysis");
                Click("Count 2");
                Click("Run simulation");
                Assert.That(panel.Running, Is.True);
                Click("Run simulation");
                Assert.That(panel.Running, Is.False);
                Assert.That(panel.Result, Is.Null);
                Click("Run simulation");
                Click("Variation 3");
                Assert.That(panel.Running, Is.False);
                var seed = Object.FindAnyObjectByType<InputField>();
                var heading = panel.Plot.transform.parent.Find("Analysis header/Selection").GetComponent<Text>();
                string selectionTitle = heading.text;
                seed.ActivateInputField();
                yield return null;
                seed.text = "";
                Assert.That(ButtonNamed("Run simulation").interactable, Is.False);
                Assert.That(panel.EditingSeed, Is.True);
                Assert.That(heading.text, Does.Contain("1–9"));
                seed.text = "71";
                Assert.That(heading.text, Does.Contain("71"));
                seed.DeactivateInputField();
                yield return null;
                Assert.That(heading.text, Is.EqualTo(selectionTitle));
                Click("Run simulation");
                yield return WaitForResult();
                Assert.That(panel.Result.Completed, Is.EqualTo(5000));
                Assert.That(panel.Result.Request.Seed, Is.EqualTo(71UL));
                Assert.That(panel.Result.Request.Variation, Is.EqualTo(VariationProfile.Wide));
                Capture("wide-5000", true);

                Click("Change shot");
                yield return null;
                Click("Starting lie 2");
                Click("Aim direction 4");
                Click("Power 4");
                Click("Apply setup");
                Assert.That(panel.Result, Is.Null);
                Assert.That(panel.Plot.Plotted, Is.Zero);
                Click("Variation 0");
                Click("Count 0");
                Click("Run simulation");
                yield return WaitForResult();
                Assert.That(panel.Result.Statistics.Outside, Is.EqualTo(100));
                Assert.That(panel.Plot.Plotted, Is.Zero);
                Assert.That(panel.Result.Statistics.MeanRemaining, Is.Null);
                Capture("outside");

                camera.targetTexture = tall;
                rig.Fit();
                Click("Variation 2");
                Click("Count 1");
                Click("Run simulation");
                yield return WaitForResult();
                Assert.That(panel.Result.Statistics.Outside, Is.InRange(1, 999));
                Assert.That(panel.Plot.Plotted, Is.EqualTo(panel.Result.Statistics.Stopped));
                Capture("bare-ground", true);
                Click("Change shot");
                Click("Shot type 0");
                Click("Power 0");
                Click("Apply setup");
                Click("Run simulation");
                yield return WaitForResult();
                Assert.That(panel.Plot.Peak, Is.EqualTo(1000));
                Assert.That(panel.Plot.CellCount, Is.EqualTo(1));
                Capture("fixed", true);
                Click("Change shot");
                Click("Power 3");
                Click("Aim direction 1");
                Click("Apply setup");
                Click("Run simulation");
                yield return WaitForResult();
                Assert.That(panel.Result.Request.Input.Shot, Is.EqualTo(ShotType.Putting));
                Assert.That(panel.Result.Statistics.MeanCarry, Is.Zero);
                Capture("putt", true);
                Click("Count 2");
                Click("Run simulation");
                player.Select(ShotPreset.HighArc);
                yield return null;
                Assert.That(panel.IsOpen || panel.Running, Is.False);
                Assert.That(panel.Result, Is.Null);
                Assert.That(player.Selection, Is.Null);
                Assert.That(player.State, Is.EqualTo(PlaybackState.Ready));
            }
            finally
            {
                camera.targetTexture = old;
                RenderTexture.ReleaseTemporary(portrait);
                RenderTexture.ReleaseTemporary(landscape);
                RenderTexture.ReleaseTemporary(tall);
            }

            Button ButtonNamed(string name) => Object.FindObjectsByType<Button>().Single(b => b.name == name);
            void Click(string name)
            {
                var button = ButtonNamed(name);
                Assert.That(button.IsInteractable(), Is.True, name);
                button.onClick.Invoke();
            }

            IEnumerator WaitForResult()
            {
                double start = Time.realtimeSinceStartupAsDouble;
                int frames = 0;
                while (panel.Running && Time.realtimeSinceStartupAsDouble - start < 60)
                {
                    frames++;
                    yield return null;
                }
                Assert.That(panel.Result, Is.Not.Null);
                Debug.Log($"GSL_ANALYSIS {panel.Result.Completed} trials, {frames} frames, {Time.realtimeSinceStartupAsDouble - start:F3}s");
                yield return null;
            }

            void Capture(string name, bool checkPlot = false)
            {
                Canvas.ForceUpdateCanvases();
                var image = new Texture2D(camera.pixelWidth, camera.pixelHeight, TextureFormat.RGB24, false);
                var previous = RenderTexture.active;
                try
                {
                    Color32[] Read()
                    {
                        Canvas.ForceUpdateCanvases();
                        RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = camera.targetTexture });
                        RenderTexture.active = camera.targetTexture;
                        image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
                        image.Apply();
                        return image.GetPixels32();
                    }
                    var visible = Read();
                    string dir = Environment.GetEnvironmentVariable("GSL_PROBABILITY_CAPTURES");
                    if (!string.IsNullOrEmpty(dir))
                    {
                        Directory.CreateDirectory(dir);
                        File.WriteAllBytes(Path.Combine(dir, name + ".png"), image.EncodeToPNG());
                    }
                    if (!checkPlot) return;
                    var expected = panel.Result.Trials.Where(t => t.Status == TrialStatus.Stopped)
                        .Select(t => t.Stop.Value)
                        .GroupBy(p => (Math.Floor(p.X * 4), Math.Floor(p.Z * 4)))
                        .ToDictionary(g => g.Key, g => g.ToArray());
                    Assert.That(panel.Plot.CellCount, Is.EqualTo(expected.Count));
                    int sum = 0, max = 0;
                    for (int i = 0; i < panel.Plot.CellCount; i++)
                    {
                        var cell = panel.Plot.Cell(i);
                        var key = (Math.Floor(cell.point.x * 4), Math.Floor(cell.point.z * 4));
                        var points = expected[key];
                        expected.Remove(key);
                        Assert.That(cell.count, Is.EqualTo(points.Length));
                        var centre = new Vector3((float)points.Average(p => p.X), (float)points.Average(p => p.Y),
                            (float)points.Average(p => p.Z));
                        Assert.That(Vector3.Distance(centre, cell.point), Is.LessThan(1e-5f));
                        sum += cell.count;
                        max = Math.Max(max, cell.count);
                    }
                    Assert.That(expected, Is.Empty);
                    Assert.That(sum, Is.EqualTo(panel.Result.Statistics.Stopped));
                    Assert.That(max, Is.EqualTo(panel.Plot.Peak));
                    panel.Plot.enabled = false;
                    var hidden = Read();
                    panel.Plot.enabled = true;
                    int hits = 0;
                    foreach (var t in panel.Result.Trials)
                    {
                        if (t.Status != TrialStatus.Stopped) continue;
                        var p = t.Stop.Value;
                        var screen = camera.WorldToScreenPoint(SceneCoordinates.ToVector3((p.X, p.Y, p.Z)));
                        int x = Mathf.RoundToInt(screen.x), y = Mathf.RoundToInt(screen.y);
                        Assert.That(x > 0 && y > 0 && x < image.width && y < image.height, Is.True, name);
                        int j = y * image.width + x;
                        if (Math.Abs(visible[j].r - hidden[j].r) + Math.Abs(visible[j].b - hidden[j].b) > 25) hits++;
                    }
                    Debug.Log($"GSL_ANALYSIS_PIXELS {name} {hits}/{panel.Plot.Plotted}");
                    Assert.That(hits, Is.GreaterThan(panel.Plot.Plotted / 2), name);
                }
                finally
                {
                    RenderTexture.active = previous;
                    Object.Destroy(image);
                }
            }
        }

        [UnityTearDown]
        public IEnumerator LeaveScene()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
