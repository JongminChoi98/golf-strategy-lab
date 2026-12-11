using System;
using GolfStrategyLab.Simulation.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GolfStrategyLab.Presentation
{
    public sealed class ShotPlaybackControls : MonoBehaviour
    {
        [SerializeField] private ShotPlaybackController playback;
        [SerializeField] private Button preset, play, replay, reset;
        [SerializeField] private Text presetText, playText, status, metrics;

        [SerializeField] private Button lieButton, shotButton, strengthButton, headingButton;
        private static readonly double[] Strengths = { 0.5, 0.75, 1, 0, 0.25 };
        private static readonly int[] Headings = { 0, 15, 30, -30, -15 };

        private void OnEnable()
        {
            lieButton.onClick.AddListener(NextLie);
            shotButton.onClick.AddListener(NextShot);
            strengthButton.onClick.AddListener(NextStrength);
            headingButton.onClick.AddListener(NextHeading);
            preset.onClick.AddListener(NextPreset);
            play.onClick.AddListener(playback.Toggle);
            replay.onClick.AddListener(playback.Replay);
            reset.onClick.AddListener(playback.ResetPlayback);
            playback.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            lieButton.onClick.RemoveListener(NextLie);
            shotButton.onClick.RemoveListener(NextShot);
            strengthButton.onClick.RemoveListener(NextStrength);
            headingButton.onClick.RemoveListener(NextHeading);
            preset.onClick.RemoveListener(NextPreset);
            play.onClick.RemoveListener(playback.Toggle);
            replay.onClick.RemoveListener(playback.Replay);
            reset.onClick.RemoveListener(playback.ResetPlayback);
            playback.Changed -= Refresh;
        }

        private LieType Lie => playback.Selection?.Lie ?? LieType.Fairway;
        private ShotType Shot => playback.Selection?.Shot ?? ShotType.BumpAndRun;
        private double Strength => playback.Selection?.Strength ?? Strengths[0];
        private double Heading => playback.Selection?.Heading ?? 0;
        private void NextLie() => playback.Select(playback.Selection == null ? Lie : (LieType)(((int)Lie + 1) % 3), Shot, Strength, Heading);
        private void NextShot() => playback.Select(Lie, playback.Selection == null ? Shot : (ShotType)(((int)Shot + 1) % 4), Strength, Heading);
        private void NextStrength() => playback.Select(Lie, Shot, Strengths[(Array.IndexOf(Strengths, Strength) + 1) % Strengths.Length], Heading);
        private void NextHeading()
        {
            int degrees = (int)Math.Round(Heading * 180 / Math.PI);
            playback.Select(Lie, Shot, Strength, Headings[(Array.IndexOf(Headings, degrees) + 1) % Headings.Length] * Math.PI / 180);
        }

        private void NextPreset() => playback.Select(playback.Selection == null ? (ShotPreset)(((int)playback.Preset + 1) % 3) : ShotPreset.Baseline);

        private static void Label(Button button, string value) => button.GetComponentInChildren<Text>().text = value;

        internal void Refresh()
        {
            presetText.text = playback.Preset == ShotPreset.Baseline ? "Baseline   ›" :
                              playback.Preset == ShotPreset.HighArc ? "High arc   ›" : "Putting   ›";
            var custom = playback.Selection != null;
            presetText.text = custom ? "v0.2 presets" : "v0.2 " + presetText.text;
            Label(lieButton, custom ? Lie == LieType.BareGround ? "Bare ground" : Lie.ToString() : "Choose lie");
            Label(shotButton, custom ? Shot == ShotType.BumpAndRun ? "Bump & run" : Shot.ToString() : "Choose shot");
            Label(strengthButton, $"Power {Strength:P0}");
            Label(headingButton, $"Aim {Heading * 180 / Math.PI:0}°");
            var state = playback.State;
            var shot = playback.Result;
            playText.text = state == PlaybackState.Playing ? "Pause" : state == PlaybackState.Paused ? "Resume" : "Play";
            preset.interactable = play.interactable = reset.interactable = playback.isActiveAndEnabled;
            lieButton.interactable = shotButton.interactable = strengthButton.interactable =
                headingButton.interactable = playback.isActiveAndEnabled;
            replay.interactable = playback.isActiveAndEnabled && shot != null;
            status.color = state == PlaybackState.Failed || state == PlaybackState.OutsideTerrain ?
                           new Color32(255, 185, 114, 255) : new Color32(174, 231, 211, 255);
            if (shot == null)
            {
                status.text = state == PlaybackState.OutsideTerrain ? "L0 synthetic   /   Outside test terrain" :
                              state == PlaybackState.Failed ? "L0 synthetic   /   Calculation failed" : "L0 synthetic   /   Ready";
                metrics.text = "Carry  —      Run  —      Total  —      Time  —";
            }
            else
            {
                status.text = $"L0 synthetic   /   In bounds   /   {playback.Phase}   /   {shot.Impacts.Count} impacts";
                if (custom)
                    status.text = $"L0  /  {playback.Phase}  /  {shot.Impacts.Count} impacts  /  Land {shot.ContactSurface?.ToString() ?? "—"}  /  Stop {shot.FinalSurface}";
                metrics.text = $"Carry  {shot.CarryDistance:F2} m     Run  {shot.Run.Length:F2} m     Total  {shot.TotalDisplacement.Length:F2} m     Time  {shot.ElapsedTime:F2} s";
            }
        }
    }
}
