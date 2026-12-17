using System.Collections;
using System.Linq;
using GolfStrategyLab.Presentation;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace GolfStrategyLab.Presentation.Tests
{
    public class CameraInputTests
    {
        [UnityTest]
        public IEnumerator MouseAndTouchSelectSceneButtons()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/GolfStrategyLab/Scenes/ShortGameTest.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var camera = Camera.main;
            var rig = camera.GetComponent<ShortGameCamera>();
            var events = EventSystem.current;
            Assert.That(events.currentInputModule, Is.TypeOf<InputSystemUIInputModule>());
            Assert.That(rig.Selected, Is.EqualTo(CameraPreset.Player));
            rig.Select(CameraPreset.Overview);
            yield return null;
            var buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include);
            Assert.That(buttons.Count(b => b.transform.parent.name == "Camera Views"), Is.EqualTo(3));
            Assert.That(buttons.Count(b => b.name.StartsWith("Starting lie ")), Is.EqualTo(3));
            // Route the virtual devices to the batch Game View and pump one real UI event per input state.
            var settings = InputSystem.settings;
            var oldFocus = settings.backgroundBehavior;
            var oldUpdate = settings.updateMode;
            var oldRouting = settings.editorInputBehaviorInPlayMode;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;

            Canvas.ForceUpdateCanvases();
            var mouse = InputSystem.AddDevice<Mouse>();
            var touch = InputSystem.AddDevice<Touchscreen>();
            try
            {
                Vector2 player = Position("Player");
                InputSystem.QueueStateEvent(mouse, new MouseState { position = player });
                Pump();
                InputSystem.QueueStateEvent(mouse, new MouseState { position = player }.WithButton(MouseButton.Left));
                Pump();
                InputSystem.QueueStateEvent(mouse, new MouseState { position = player });
                Pump();
                Assert.That(rig.Selected, Is.EqualTo(CameraPreset.Player), "Mouse press and release");
                yield return null;
                Canvas.ForceUpdateCanvases();
                Vector2 side = Position("Side");
                InputSystem.QueueStateEvent(touch, new TouchState { touchId = 1, position = side, phase = TouchPhase.Began });
                Pump();
                InputSystem.QueueStateEvent(touch, new TouchState { touchId = 1, position = side, phase = TouchPhase.Ended });
                Pump();
                Assert.That(rig.Selected, Is.EqualTo(CameraPreset.Side), "Touch press and release");
                yield return null;
                Canvas.ForceUpdateCanvases();
                Vector2 overview = Position("Overview");
                InputSystem.QueueStateEvent(mouse, new MouseState { position = overview }.WithButton(MouseButton.Left));
                Pump();
                InputSystem.QueueStateEvent(mouse, new MouseState { position = overview });
                Pump();
                Assert.That(rig.Selected, Is.EqualTo(CameraPreset.Overview), "Return to overview");
                yield return null;
                Canvas.ForceUpdateCanvases();
                var playback = Object.FindAnyObjectByType<ShotPlaybackController>();
                var playbackPanel = Object.FindAnyObjectByType<ShotPlaybackControls>();
                playbackPanel.enabled = false;
                playbackPanel.enabled = true;
                Tap("Shot setup");
                yield return null;
                Tap("Reference shots");
                yield return null;
                Tap("Reference 1");
                yield return null;
                Assert.That(playback.Preset, Is.EqualTo(ShotPreset.HighArc));
                Click("Play Pause");
                Assert.That(playback.State, Is.EqualTo(PlaybackState.Playing));
                var shot = playback.Result;
                yield return null;
                Tap("Shot setup");
                var held = playback.Elapsed;
                Assert.That(playback.State, Is.EqualTo(PlaybackState.Paused));
                yield return null;
                Tap("Close setup");
                Assert.That(playback.State, Is.EqualTo(PlaybackState.Playing));
                Assert.That(playback.Result, Is.SameAs(shot));
                Assert.That(playback.Elapsed, Is.EqualTo(held));
                yield return null;
                Tap("Play Pause");
                Assert.That(playback.State, Is.EqualTo(PlaybackState.Paused));
                Tap("Shot setup");
                yield return null;
                Tap("Close setup");
                Assert.That(playback.State, Is.EqualTo(PlaybackState.Paused));
                yield return null;
                Click("Play Pause");
                Assert.That(playback.State, Is.EqualTo(PlaybackState.Playing));
                Tap("Replay");
                Assert.That(playback.Result, Is.SameAs(shot));
                Assert.That(playback.Elapsed, Is.Zero);
                yield return null;
                Click("Reset Shot");
                Assert.That(playback.State, Is.EqualTo(PlaybackState.Ready));
                Assert.That(playback.Result, Is.Null);
                yield return null;
                Tap("Shot setup");
                yield return null;
                Click("Starting lie 1");
                Tap("Shot type 2");
                Click("Power 3");
                Tap("Aim direction 3");
                Tap("Apply setup");
                yield return null;
                Assert.That(playback.Selection.Lie.ToString(), Is.EqualTo("Rough"));
                Assert.That(playback.Selection.Shot.ToString(), Is.EqualTo("Pitch"));
                Assert.That(playback.Selection.Strength, Is.EqualTo(0.75));
                Assert.That(playback.Selection.Heading, Is.EqualTo(System.Math.PI / 12).Within(1e-12));
                Tap("Play Pause");
                Assert.That(playback.Result.Input, Is.SameAs(playback.Selection));
                yield return null;
                Click("Player");
                yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.That(playback.State, Is.EqualTo(PlaybackState.Playing));
                Click("Reset Shot");
                Assert.That(playback.StartPoint().X, Is.EqualTo(7));
                yield return null;
                Tap("Shot setup");
                yield return null;
                Click("Starting lie 2");
                Tap("Close setup");
                Assert.That(playback.Selection.Lie.ToString(), Is.EqualTo("Rough"), "Cancel must keep the committed setup");
                yield return null;
                Tap("Analysis");
                yield return null;
                var analysis = playbackPanel.Analysis;
                Assert.That(analysis.IsOpen, Is.True);
                Click("Variation 1");
                Tap("Count 2");
                Tap("Run simulation");
                Assert.That(analysis.Running, Is.True);
                yield return null;
                Tap("Run simulation");
                Assert.That(analysis.Running, Is.False);
                Assert.That(analysis.Result, Is.Null);
                Tap("Count 0");
                Click("Run simulation");
                double deadline = Time.realtimeSinceStartupAsDouble + 30;
                while (analysis.Running && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
                Assert.That(analysis.Result.Completed, Is.EqualTo(100));
                Assert.That(analysis.Result.Request.Variation.ToString(), Is.EqualTo("Narrow"));
                Assert.That(analysis.Result.Request.Input, Is.SameAs(playback.Selection));
                Tap("Leave analysis");
                Assert.That(analysis.IsOpen, Is.False);
                foreach(int index in new[]{0,2})
                {
                    yield return null;
                    Tap("Shot setup");
                    yield return null;
                    Tap("Reference shots");
                    yield return null;
                    Tap("Reference "+index);
                    Assert.That(playback.Selection,Is.Null);
                    Assert.That((int)playback.Preset,Is.EqualTo(index));
                }
            }
            finally
            {
                InputSystem.RemoveDevice(touch);
                InputSystem.RemoveDevice(mouse);
                settings.backgroundBehavior = oldFocus;
                settings.updateMode = oldUpdate;
                settings.editorInputBehaviorInPlayMode = oldRouting;
            }

            void Pump()
            {
                InputSystem.Update();
                events.currentInputModule.Process();
            }

            void Click(string label)
            {
                Vector2 p = Position(label);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = p });
                Pump();
                InputSystem.QueueStateEvent(mouse, new MouseState { position = p }.WithButton(MouseButton.Left));
                Pump();
                InputSystem.QueueStateEvent(mouse, new MouseState { position = p });
                Pump();
            }

            void Tap(string label)
            {
                Vector2 p = Position(label);
                InputSystem.QueueStateEvent(touch, new TouchState { touchId = 2, position = p, phase = TouchPhase.Began });
                Pump();
                InputSystem.QueueStateEvent(touch, new TouchState { touchId = 2, position = p, phase = TouchPhase.Ended });
                Pump();
            }

            Vector2 Position(string label)
            {
                Canvas.ForceUpdateCanvases();
                var button = buttons.Single(b => b.name == label);
                var rect = (RectTransform)button.transform;
                var p = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
                var hits = new System.Collections.Generic.List<RaycastResult>();
                events.RaycastAll(new PointerEventData(events) { position = p }, hits);
                Assert.That(hits.Any(h => h.gameObject == button.gameObject), Is.True,
                    $"No raycast over {label} at {p} in {Screen.width}x{Screen.height}, hit {string.Join(",", hits.Select(h => h.gameObject.name))}");
                return p;
            }
        }

        [UnityTearDown]
        public IEnumerator ReturnToEditor()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
