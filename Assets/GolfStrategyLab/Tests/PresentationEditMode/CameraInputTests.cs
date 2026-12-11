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
            Assert.That(rig.Selected, Is.EqualTo(CameraPreset.Overview));
            var buttons = Object.FindObjectsByType<Button>();
            Assert.That(buttons.Count(b => b.transform.parent.name == "Camera Views"), Is.EqualTo(3));
            Assert.That(buttons.Length, Is.EqualTo(11));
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
                Tap("Shot Preset");
                Assert.That(playback.Preset, Is.EqualTo(ShotPreset.HighArc));
                Click("Play Pause");
                Assert.That(playback.State, Is.EqualTo(PlaybackState.Playing));
                var shot = playback.Result;
                Tap("Play Pause");
                Assert.That(playback.State, Is.EqualTo(PlaybackState.Paused));
                Click("Play Pause");
                Assert.That(playback.State, Is.EqualTo(PlaybackState.Playing));
                Tap("Replay");
                Assert.That(playback.Result, Is.SameAs(shot));
                Assert.That(playback.Elapsed, Is.Zero);
                Click("Reset Shot");
                Assert.That(playback.State, Is.EqualTo(PlaybackState.Ready));
                Assert.That(playback.Result, Is.Null);
                Tap("Lie Selection");
                Click("Lie Selection");
                Tap("Shot Selection");
                Click("Shot Strength");
                Tap("Aim Direction");
                Assert.That(playback.Selection.Lie.ToString(), Is.EqualTo("Rough"));
                Assert.That(playback.Selection.Shot.ToString(), Is.EqualTo("Pitch"));
                Assert.That(playback.Selection.Strength, Is.EqualTo(0.75));
                Assert.That(playback.Selection.Heading, Is.EqualTo(System.Math.PI / 12).Within(1e-12));
                Tap("Play Pause");
                Assert.That(playback.Result.Input, Is.SameAs(playback.Selection));
                Click("Player");
                yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.That(playback.State, Is.EqualTo(PlaybackState.Playing));
                Click("Reset Shot");
                Assert.That(playback.StartPoint().X, Is.EqualTo(7));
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
