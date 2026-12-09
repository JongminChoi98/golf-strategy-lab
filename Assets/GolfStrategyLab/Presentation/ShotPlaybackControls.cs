using UnityEngine;
using UnityEngine.UI;

namespace GolfStrategyLab.Presentation
{
    public sealed class ShotPlaybackControls : MonoBehaviour
    {
        [SerializeField] private ShotPlaybackController playback;
        [SerializeField] private Button preset, play, replay, reset;
        [SerializeField] private Text presetText, playText, status, metrics;

        private void OnEnable()
        {
            preset.onClick.AddListener(NextPreset);
            play.onClick.AddListener(playback.Toggle);
            replay.onClick.AddListener(playback.Replay);
            reset.onClick.AddListener(playback.ResetPlayback);
            playback.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            preset.onClick.RemoveListener(NextPreset);
            play.onClick.RemoveListener(playback.Toggle);
            replay.onClick.RemoveListener(playback.Replay);
            reset.onClick.RemoveListener(playback.ResetPlayback);
            playback.Changed -= Refresh;
        }

        private void NextPreset() => playback.Select((ShotPreset)(((int)playback.Preset + 1) % 3));

        internal void Refresh()
        {
            presetText.text = playback.Preset == ShotPreset.Baseline ? "Baseline   ›" :
                              playback.Preset == ShotPreset.HighArc ? "High arc   ›" : "Putting   ›";
            var state = playback.State;
            var shot = playback.Result;
            playText.text = state == PlaybackState.Playing ? "Pause" : state == PlaybackState.Paused ? "Resume" : "Play";
            preset.interactable = play.interactable = reset.interactable = playback.isActiveAndEnabled;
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
                metrics.text = $"Carry  {shot.CarryDistance:F2} m     Run  {shot.Run.Length:F2} m     Total  {shot.TotalDisplacement.Length:F2} m     Time  {shot.ElapsedTime:F2} s";
            }
        }
    }
}
