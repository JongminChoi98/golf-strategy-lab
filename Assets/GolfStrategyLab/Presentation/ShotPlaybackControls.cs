using System;
using GolfStrategyLab.Simulation.Core;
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
        internal float DockHeight => playback && playback.Result != null ? 193 : 134;

        private Transform[] resultFields;
        private ShortGameCamera cameraRig;
        private bool? expanded;
        internal bool SetupOpen => sheet && sheet.activeSelf;

        private void OnEnable()
        {
            if (!sheet)
                return;
            cameraRig = GetComponentInParent<Canvas>().worldCamera.GetComponent<ShortGameCamera>();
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
            choose = null;
            sheet.SetActive(false);
        }

        private static string LieName(LieType l) => l == LieType.BareGround ? "Bare ground" : l.ToString();
        private static string ShotName(ShotType s) => s == ShotType.BumpAndRun ? "Bump & run" : s == ShotType.Putting ? "Putt" : s.ToString();
        private static string PresetName(ShotPreset p) => p == ShotPreset.HighArc ? "High arc" : p == ShotPreset.Putt ? "Putting" : "Baseline";
        private static string Degrees(int degrees) => degrees > 0 ? "+" + degrees + "°" : degrees + "°";
        private void Open()
        {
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

        private void Close() => sheet.SetActive(false);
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
                choices[i].image.color = on ? new Color32(29, 77, 62, 255) : new Color32(230, 235, 225, 255);
                choices[i].GetComponentInChildren<Text>().color = on ? Color.white : new Color32(39, 59, 46, 255);
            }
        }

        internal void Refresh()
        {
            if (!sheet)
                return;
            var s = playback.Selection;
            var r = playback.Result;
            var state = playback.State;
            shotName.text = s == null ? PresetName(playback.Preset) : ShotName(s.Shot);
            settingsText.text = s == null ? "Reference preset" : $"{LieName(s.Lie)}   ·   {s.Strength * 100:0}% power   ·   {Degrees((int)Math.Round(s.Heading * 180 / Math.PI))} aim";
            playText.text = state == PlaybackState.Playing ? "Pause" : state == PlaybackState.Paused ? "Resume" : state == PlaybackState.Finished ? "Play again" : "Play shot";
            bool showResult = r != null;
            if (resultFields != null && expanded != showResult)
            {
                expanded = showResult;
                foreach (var field in resultFields)
                    field.gameObject.SetActive(showResult);
                replay.gameObject.SetActive(showResult);
                reset.gameObject.SetActive(showResult);
                var button = (RectTransform)play.transform;
                button.anchorMax = new Vector2(showResult ? .54f : 1, 1);
                button.offsetMin = new Vector2(10, showResult ? -186 : -125);
                button.offsetMax = new Vector2(showResult ? -3 : -10, showResult ? -142 : -81);
                if (cameraRig)
                    cameraRig.Fit();
            }

            reset.gameObject.SetActive(showResult || state == PlaybackState.OutsideTerrain || state == PlaybackState.Failed);
            if (!showResult)
            {
                bool canReset = state != PlaybackState.Ready;
                var primary = (RectTransform)play.transform;
                primary.anchorMax = new Vector2(canReset ? .76f : 1, 1);
                var resetRect = (RectTransform)reset.transform;
                resetRect.offsetMin = new Vector2(2, -125);
                resetRect.offsetMax = new Vector2(-10, -81);
            }
            else
            {
                var resetRect = (RectTransform)reset.transform;
                resetRect.offsetMin = new Vector2(2, -186);
                resetRect.offsetMax = new Vector2(-10, -142);
            }

            play.interactable = setup.interactable = playback.isActiveAndEnabled;
            replay.interactable = playback.isActiveAndEnabled && r != null;
            reset.interactable = playback.isActiveAndEnabled && state != PlaybackState.Ready;
            status.text = state == PlaybackState.Failed ? "Calculation failed" : state == PlaybackState.OutsideTerrain ? "Outside test terrain" : r == null ? "Ready" : $"{playback.Phase}  ·  {r.Impacts.Count} impacts";
            status.color = state == PlaybackState.Failed || state == PlaybackState.OutsideTerrain ? new Color32(153, 63, 29, 255) : new Color32(41, 85, 64, 255);
            surfaces.text = r == null ? "" : $"Land {r.ContactSurface?.ToString() ?? "—"}   ·   Stop {r.FinalSurface}";
            figures[0].text = r == null ? "—" : r.CarryDistance.ToString("0.00");
            figures[1].text = r == null ? "—" : r.Run.Length.ToString("0.00");
            figures[2].text = r == null ? "—" : r.TotalDisplacement.Length.ToString("0.00");
            figures[3].text = r == null ? "—" : r.ElapsedTime.ToString("0.00");
        }
    }
}
