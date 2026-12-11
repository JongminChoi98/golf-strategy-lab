using System;
using System.Collections;
using System.IO;
using GolfStrategyLab.Presentation;
using GolfStrategyLab.Simulation.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GolfStrategyLab.Presentation.Tests
{
    public class ShotPlaybackRenderTests
    {
        private const string ScenePath = "Assets/GolfStrategyLab/Scenes/ShortGameTest.unity";

        [UnityTest]
        public IEnumerator RenderThreeViewsAtPhoneResolutions()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var camera = Camera.main;
            var rig = camera.GetComponent<ShortGameCamera>();
            var controls = Object.FindAnyObjectByType<CameraPresetControls>();
            var board = Object.FindAnyObjectByType<ShotPlaybackControls>();
            var player = Object.FindAnyObjectByType<ShotPlaybackController>();
            var sizes = new[] {new Vector2Int(720,1280), new Vector2Int(1080,2340), new Vector2Int(1280,720)};
            var output = Environment.GetEnvironmentVariable("GSL_PLAYBACK_CAPTURES");
            bool oldAsync = ShaderUtil.allowAsyncCompilation;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                foreach (var size in sizes)
                {
                    var target = RenderTexture.GetTemporary(size.x, size.y, 24, RenderTextureFormat.ARGB32);
                    var image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
                    var oldTarget = RenderTexture.active;
                    try
                    {
                        camera.targetTexture = target;
                        foreach (CameraPreset view in Enum.GetValues(typeof(CameraPreset)))
                        {
                            rig.Select(view);
                            rig.Fit();
                            Canvas.ForceUpdateCanvases();
                            Rect area = controls.Layout(view, new Rect(0, 0, 1, 1), size);
                            foreach (ShotPreset preset in Enum.GetValues(typeof(ShotPreset)))
                            {
                                player.Select(preset);
                                player.Toggle();
                                area = controls.Layout(view, new Rect(0,0,1,1), size);
                                foreach (var segment in player.Result.Segments)
                                foreach (var sample in segment.Samples)
                                {
                                    if(view==CameraPreset.Player) player.Advance(Math.Max(0,sample.Time-player.Result.Initial.Time-player.Elapsed));
                                    var p = sample.Position;
                                    var uv = camera.WorldToViewportPoint(new Vector3((float)p.X, (float)p.Y, (float)p.Z));
                                    Assert.That(uv.z > camera.nearClipPlane && area.Contains(uv), Is.True,
                                        $"{view} {size} {preset} {segment.Phase} at {uv} outside {area}");
                                }
                            }

                            bool putt = view == CameraPreset.Overview && size.x == 1080;
                            bool sliding = view == CameraPreset.Player && size.x == 720;
                            player.Select(putt ? ShotPreset.Putt : view == CameraPreset.Overview || sliding ?
                                          ShotPreset.Baseline : ShotPreset.HighArc);
                            player.Toggle();
                            var shot = player.Result;
                            double t;
                            if (putt) t = shot.ElapsedTime / 2;
                            else if (sliding) t = shot.GroundEntry.Time + shot.GroundMotion.SlideDuration / 2;
                            else if (view == CameraPreset.Side && size.x == 1280) t = shot.FirstContact.Value.Time;
                            else if (view == CameraPreset.Side && size.x == 1080) t = shot.Impacts[1].Before.Time;
                            else if (view == CameraPreset.Player && size.x == 1080) t = shot.RollingEntry.Time + 0.05;
                            else if (view == CameraPreset.Overview && size.x == 1280) t = shot.ElapsedTime;
                            else t = shot.FirstContact.Value.Time * 0.48;
                            player.Advance(t);
                            if (player.State == PlaybackState.Playing) player.Toggle();
                            Canvas.ForceUpdateCanvases();
                            yield return null;
                            Canvas.ForceUpdateCanvases();
                            // Screen-space camera Canvas updates its world pose after the render-target change.
                            area = controls.Layout(view,new Rect(0,0,1,1),size);
                            var corners = new Vector3[4];
                            ((RectTransform)board.transform).GetWorldCorners(corners);
                            foreach (var corner in corners)
                            {
                                Vector3 uv = camera.WorldToViewportPoint(corner);
                                Assert.That(uv.x, Is.InRange(0f, 1f), $"{view} {size} panel X");
                                Assert.That(uv.y <= area.yMin+.0001f || uv.x >= area.xMax-.0001f, Is.True, $"Dock {uv} must leave {view} content {area} clear at {size}");
                                Assert.That(uv.y, Is.InRange(0f, 1f), $"{view} {size} panel Y");
                            }
                            RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
                            RenderTexture.active = target;
                            image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
                            image.Apply();
                            StringAssert.Contains(player.Phase.ToString(), board.transform.Find("Shot Status").GetComponent<Text>().text);
                            if (putt)
                            {
                                Assert.That(board.transform.Find("Carry value").GetComponent<Text>().text, Is.EqualTo("0.00"));
                                StringAssert.Contains("0 impacts", board.transform.Find("Shot Status").GetComponent<Text>().text);
                            }
                            if (!string.IsNullOrEmpty(output))
                            {
                                Directory.CreateDirectory(output);
                                File.WriteAllBytes(Path.Combine(output, $"{view}-{size.x}x{size.y}-{player.Phase}.png"), image.EncodeToPNG());
                            }
                            // Render the same frame with only the path disabled, verifying actual visible pixels.
                            var marked = image.GetPixels32();
                            var lines = player.GetComponentsInChildren<LineRenderer>();
                            foreach (var line in lines) line.enabled = false;
                            RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
                            RenderTexture.active = target;
                            image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
                            image.Apply();
                            var bare = image.GetPixels32();
                            int changed = 0;
                            for (int i = size.x * Mathf.CeilToInt(area.yMin * size.y);
                                 i < size.x * Mathf.FloorToInt(area.yMax * size.y); i++)
                            {
                                if (Math.Abs(marked[i].r - bare[i].r) + Math.Abs(marked[i].b - bare[i].b) > 32) changed++;
                            }
                            Assert.That(changed, Is.GreaterThan(35), $"Visible path evidence: {view} {size} {player.Phase}");
                            Debug.Log($"GSL_SHOT_PIXELS {view} {size.x}x{size.y} {player.Phase} visible={changed}");
                        }
                    }
                    finally
                    {
                        camera.targetTexture = null;
                        RenderTexture.active = oldTarget;
                        RenderTexture.ReleaseTemporary(target);
                        Object.Destroy(image);
                    }
                }
                player.enabled = false;
                player.enabled = true;
                Assert.That(player.State, Is.EqualTo(PlaybackState.Ready));
                player.Toggle();
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
                var fresh = Object.FindAnyObjectByType<ShotPlaybackController>();
                Assert.That(fresh.Result, Is.Null);
                Assert.That(fresh.Selection.Shot, Is.EqualTo(ShotType.Pitch));
                Assert.That(Object.FindObjectsByType<Camera>().Length, Is.EqualTo(1));
            }
            finally { ShaderUtil.allowAsyncCompilation = oldAsync; }
        }

        [UnityTest]
        public IEnumerator CustomSelectionRendersAcrossSurfaceBoundariesAndLayouts()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var camera = Camera.main;
            var rig = camera.GetComponent<ShortGameCamera>();
            var player = Object.FindAnyObjectByType<ShotPlaybackController>();
            var controls = Object.FindAnyObjectByType<CameraPresetControls>();
            var board = Object.FindAnyObjectByType<ShotPlaybackControls>();
            var landmarks = Object.FindAnyObjectByType<GolfLandmarksView>();
            var output = Environment.GetEnvironmentVariable("GSL_SURFACE_CAPTURES");
            foreach (var size in new[] {new Vector2Int(720,1280), new Vector2Int(1280,720), new Vector2Int(1080,2340)})
            {
                var target = RenderTexture.GetTemporary(size.x,size.y,24,RenderTextureFormat.ARGB32);
                var image = new Texture2D(size.x,size.y,TextureFormat.RGB24,false);
                var previous = RenderTexture.active;
                try
                {
                    camera.targetTexture = target;
                    var lie = size.x == 720 ? LieType.BareGround : size.x == 1280 ? LieType.Fairway : LieType.Rough;
                    var type = size.x == 720 ? ShotType.BumpAndRun : size.x == 1280 ? ShotType.Lob : ShotType.Pitch;
                    player.Select(lie,type,0.75,0);
                    player.Toggle();
                    var shot = player.Result;
                    Assert.That(shot.Input.Lie, Is.EqualTo(lie));
                    foreach (var piece in shot.GroundMotion.Sections)
                    {
                        player.Replay();
                        double t = (piece.Start.Time + piece.End.Time) / 2;
                        player.Advance(t);
                        var p = shot.EvaluateForPlayback(t).Position;
                        Assert.That(landmarks.CurrentBallCenter, Is.EqualTo((p.X,p.Y,p.Z)));
                    }
                    var view = size.x == 720 ? CameraPreset.Overview : size.x == 1280 ? CameraPreset.Side : CameraPreset.Player;
                    rig.Select(view);
                    player.Replay();
                    player.Advance(view == CameraPreset.Side ? shot.FirstContact.Value.Time * 0.5 : shot.RollingEntry.Time + 0.2);
                    player.Toggle();
                    rig.Fit();
                    var content = controls.Layout(view,new Rect(0,0,1,1),size);
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    Assert.That(player.State, Is.EqualTo(PlaybackState.Paused));
                    Assert.That(player.Result, Is.SameAs(shot));
                    foreach (var segment in shot.Segments)
                    foreach (var sample in segment.Samples)
                    {
                        var p = sample.Position;
                        var uv = camera.WorldToViewportPoint(new Vector3((float)p.X,(float)p.Y,(float)p.Z));
                        if(view==CameraPreset.Player)
                        {
                            player.Replay();
                            player.Advance(sample.Time-shot.Initial.Time);
                            uv=camera.WorldToViewportPoint(new Vector3((float)p.X,(float)p.Y,(float)p.Z));
                        }
                        Assert.That(uv.z > 0 && content.Contains(uv), Is.True, $"{view} {size} {uv} outside {content}");
                    }
                    player.Replay();
                    player.Advance(view==CameraPreset.Side ? shot.FirstContact.Value.Time*.5 : shot.RollingEntry.Time+.2);
                    player.Toggle();
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    var buttons = board.GetComponentsInChildren<Button>();
                    Assert.That(buttons.Length, Is.EqualTo(4));
                    var occupied = new System.Collections.Generic.List<Rect>();
                    foreach (var button in buttons)
                    {
                        var corners = new Vector3[4];
                        ((RectTransform)button.transform).GetWorldCorners(corners);
                        var a = camera.WorldToViewportPoint(corners[0]);
                        var b = camera.WorldToViewportPoint(corners[2]);
                        var rect = Rect.MinMaxRect(a.x,a.y,b.x,b.y);
                        Assert.That(a.x >= 0 && b.x <= 1 && a.y >= 0 && b.y <= 1 && !content.Overlaps(rect), Is.True);
                        Assert.That(occupied.Exists(r => r.Overlaps(rect)), Is.False);
                        occupied.Add(rect);
                    }
                    RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest {destination=target});
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0,0,size.x,size.y),0,0);
                    image.Apply();
                    StringAssert.Contains($"Stop {shot.FinalSurface}",board.transform.Find("Surface result").GetComponent<Text>().text);
                    if (!string.IsNullOrEmpty(output))
                    {
                        Directory.CreateDirectory(output);
                        File.WriteAllBytes(Path.Combine(output,$"{view}-{size.x}x{size.y}.png"),image.EncodeToPNG());
                    }
                }
                finally
                {
                    camera.targetTexture = null;
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(target);
                    Object.Destroy(image);
                }
            }
        }

        [UnityTearDown]
        public IEnumerator ExitScene()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
