using System;
using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GolfStrategyLab.Presentation
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class ShotPlaybackControls : MonoBehaviour
    {
        [SerializeField]
        private ShotPlaybackController playback;
        [SerializeField]
        private Button setup, play, replay, reset, close, backdrop, apply, references;
        [SerializeField]
        private GameObject sheet, options, legacy;
        [SerializeField]
        private Button[] choices, referenceShots;
        [SerializeField]
        private Text shotName, settingsText, playText, status, surfaces, sheetTitle;
        [SerializeField]
        private Text[] figures;
        [SerializeField] private RectTransform progress;
        private readonly double[] strengths =
        {
            0,
            .25,
            .5,
            .75,
            1
        };
        private readonly int[] headings =
        {
            -30,
            -15,
            0,
            15,
            30
        };
        private UnityAction[] choose, reference;
        private LieType lie;
        private ShotType type;
        private int power, aim;
        internal float DockHeight => playback && playback.Result != null ? 205 : 137;

        private Transform[] resultFields;
        private ShortGameCamera cameraRig;
        private bool? expanded;
        private ShotResult resumeOnClose;
        internal bool SetupOpen => sheet && sheet.activeSelf;
        internal ShotAnalysisPanel Analysis { get; private set; }

        private void OnEnable()
        {
            if (!sheet)
                return;
            cameraRig = GetComponentInParent<Canvas>().worldCamera.GetComponent<ShortGameCamera>();
            if (Application.isPlaying && Analysis == null)
                Analysis = new ShotAnalysisPanel(this, playback, cameraRig, setup.image.sprite, playText.font, Open);
            resultFields = new[]
            {
                transform.Find("Divider"),
                transform.Find("Carry label"),
                transform.Find("Run label"),
                transform.Find("Total label"),
                transform.Find("Time label"),
                figures[0].transform,
                figures[1].transform,
                figures[2].transform,
                figures[3].transform,
                surfaces.transform
            };
            expanded = null;
            setup.onClick.AddListener(Open);
            play.onClick.AddListener(playback.Toggle);
            replay.onClick.AddListener(playback.Replay);
            reset.onClick.AddListener(playback.ResetPlayback);
            close.onClick.AddListener(Close);
            backdrop.onClick.AddListener(Close);
            apply.onClick.AddListener(Apply);
            references.onClick.AddListener(ShowReferences);
            choose = new UnityAction[choices.Length];
            for (int i = 0; i < choices.Length; i++)
            {
                int index = i;
                choose[i] = () => Choose(index);
                choices[i].onClick.AddListener(choose[i]);
            }

            reference = new UnityAction[referenceShots.Length];
            for (int i = 0; i < referenceShots.Length; i++)
            {
                int index = i;
                reference[i] = () => UseReference(index);
                referenceShots[i].onClick.AddListener(reference[i]);
            }

            playback.Changed += Refresh;
            Close();
            Refresh();
        }

        private void OnDisable()
        {
            if (choose == null)
                return;
            setup.onClick.RemoveListener(Open);
            play.onClick.RemoveListener(playback.Toggle);
            replay.onClick.RemoveListener(playback.Replay);
            reset.onClick.RemoveListener(playback.ResetPlayback);
            close.onClick.RemoveListener(Close);
            backdrop.onClick.RemoveListener(Close);
            apply.onClick.RemoveListener(Apply);
            references.onClick.RemoveListener(ShowReferences);
            for (int i = 0; i < choose.Length; i++)
                choices[i].onClick.RemoveListener(choose[i]);
            for (int i = 0; i < reference.Length; i++)
                referenceShots[i].onClick.RemoveListener(reference[i]);
            playback.Changed -= Refresh;
            Analysis?.Disable();
            choose = null;
            Close();
        }

        internal static string LieName(LieType l) => l == LieType.BareGround ? "Bare ground" : l.ToString();
        internal static string ShotName(ShotType s) => s == ShotType.BumpAndRun ? "Bump & run" : s == ShotType.Putting ? "Putt" : s.ToString();
        private static string PresetName(ShotPreset p) => p == ShotPreset.HighArc ? "High arc" : p == ShotPreset.Putt ? "Putting" : "Baseline";
        private static string Degrees(int degrees) => degrees > 0 ? "+" + degrees + "°" : degrees + "°";
        private void Open()
        {
            if (SetupOpen) return;
            if (playback.State == PlaybackState.Playing)
            {
                resumeOnClose = playback.Result;
                playback.Toggle();
            }
            var s = playback.Selection;
            lie = s?.Lie ?? LieType.Fairway;
            type = s?.Shot ?? ShotType.Pitch;
            power = Math.Max(0, Array.IndexOf(strengths, s?.Strength ?? .75));
            aim = Math.Max(0, Array.IndexOf(headings, (int)Math.Round((s?.Heading ?? 0) * 180 / Math.PI)));
            sheet.SetActive(true);
            sheet.transform.SetAsLastSibling();
            options.SetActive(true);
            legacy.SetActive(false);
            sheetTitle.text = "Shot setup";
            Highlight();
        }

        private void Close()
        {
            sheet.SetActive(false);
            var held = resumeOnClose;
            resumeOnClose = null;
            if (held != null && playback.isActiveAndEnabled && playback.State == PlaybackState.Paused &&
                ReferenceEquals(held, playback.Result))
                playback.Toggle();
        }
        private void ShowReferences()
        {
            options.SetActive(false);
            legacy.SetActive(true);
            sheetTitle.text = "Reference shots";
        }

        private void UseReference(int i)
        {
            playback.Select((ShotPreset)i);
            Close();
        }

        private void Apply()
        {
            playback.Select(lie, type, strengths[power], headings[aim] * Math.PI / 180);
            Close();
        }

        private void Choose(int i)
        {
            if (i < 3)
                lie = (LieType)i;
            else if (i < 7)
                type = (ShotType)(i - 3);
            else if (i < 12)
                power = i - 7;
            else
                aim = i - 12;
            Highlight();
        }

        private void Highlight()
        {
            for (int i = 0; i < choices.Length; i++)
            {
                bool on = i == (int)lie || i == 3 + (int)type || i == 7 + power || i == 12 + aim;
                choices[i].image.color = on ? new Color32(18, 78, 65, 255) : new Color32(230, 236, 228, 255);
                var text = choices[i].GetComponentInChildren<Text>();
                text.color = on ? Color.white : new Color32(31, 58, 48, 255);
                text.fontStyle = on ? FontStyle.Bold : FontStyle.Normal;
                var diagram = choices[i].GetComponentInChildren<ShotDiagram>();
                if (diagram) diagram.SetSelection(on);
                var indicator = choices[i].transform.Find("Selection");
                if (indicator) indicator.gameObject.SetActive(on);
            }
        }

        private void LateUpdate()
        {
            Analysis?.Poll();
            if (playback.State == PlaybackState.Playing)
                UpdateProgress();
        }

        private void UpdateProgress()
        {
            if (!progress || playback.Result == null) return;
            double duration = playback.Result.ElapsedTime;
            float fraction = duration == 0 ? 1f : Mathf.Clamp01((float)(playback.Elapsed / duration));
            progress.anchorMax = new Vector2(fraction, 1);
        }

        internal void Refresh()
        {
            if (!sheet)
                return;
            var s = playback.Selection;
            var r = playback.Result;
            var state = playback.State;
            Analysis?.SelectionChanged();
            shotName.text = s == null ? PresetName(playback.Preset) : ShotName(s.Shot);
            settingsText.text = s == null ? "Reference preset" : $"{LieName(s.Lie)}   ·   {s.Strength * 100:0}% power   ·   {Degrees((int)Math.Round(s.Heading * 180 / Math.PI))} aim";
            playText.text = state == PlaybackState.Playing ? "Pause" : state == PlaybackState.Paused ? "Resume" :
                state == PlaybackState.Finished ? "Replay" : "Play shot";
            bool showResult = r != null;
            if (resultFields != null && expanded != showResult)
            {
                expanded = showResult;
                foreach (var field in resultFields)
                    field.gameObject.SetActive(showResult);
                if (cameraRig)
                    cameraRig.Fit();
            }

            bool canReset = state != PlaybackState.Ready;
            bool separateReplay = showResult && state != PlaybackState.Finished;
            reset.gameObject.SetActive(canReset);
            replay.gameObject.SetActive(separateReplay);
            ArrangeAction(play, 0, separateReplay ? .47f : canReset ? .70f : 1);
            if (separateReplay) ArrangeAction(replay, .47f, .74f);
            if (canReset) ArrangeAction(reset, separateReplay ? .74f : .70f, 1);

            play.interactable = setup.interactable = playback.isActiveAndEnabled;
            replay.interactable = playback.isActiveAndEnabled && r != null;
            reset.interactable = playback.isActiveAndEnabled && state != PlaybackState.Ready;
            status.text = StatusText(state, r);
            status.color = state == PlaybackState.Failed || state == PlaybackState.OutsideTerrain ? new Color32(153, 63, 29, 255) : new Color32(41, 85, 64, 255);
            surfaces.text = r == null ? "" : $"Land {SurfaceName(r.ContactSurface)}   ·   Stop {SurfaceName(r.FinalSurface)}";
            figures[0].text = r == null ? "—" : r.CarryDistance.ToString("0.00");
            figures[1].text = r == null ? "—" : r.Run.Length.ToString("0.00");
            figures[2].text = r == null ? "—" : r.TotalDisplacement.Length.ToString("0.00");
            figures[3].text = r == null ? "—" : r.ElapsedTime.ToString("0.00");
            UpdateProgress();
        }

        private static string SurfaceName(TerrainSurface? surface) =>
            surface == TerrainSurface.BareGround ? "Bare ground" : surface?.ToString() ?? "—";

        private string StatusText(PlaybackState state, ShotResult result)
        {
            if (state == PlaybackState.Failed) return "Calculation failed";
            if (state == PlaybackState.OutsideTerrain) return "Outside test terrain";
            if (result == null) return "Ready";
            int hits = result.Impacts.Count;
            return $"{playback.Phase}  ·  {hits} {(hits == 1 ? "impact" : "impacts")}";
        }

        private static void ArrangeAction(Button button, float left, float right)
        {
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(left, 0);
            rect.anchorMax = new Vector2(right, 0);
            rect.offsetMin = new Vector2(left == 0 ? 12 : 3, 10);
            rect.offsetMax = new Vector2(right == 1 ? -12 : -3, 56);
        }
    }
}
