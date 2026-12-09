using UnityEngine;
using UnityEngine.UI;

namespace GolfStrategyLab.Presentation
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class CameraPresetControls : MonoBehaviour
    {
        [SerializeField] private ShortGameCamera controller;
        [SerializeField] private RectTransform safePanel;
        [SerializeField] private Button overview;
        [SerializeField] private Button player;
        [SerializeField] private Button side;
        [SerializeField] private RectTransform shotPanel;
        private void OnEnable()
        {
            overview.onClick.AddListener(Overview);
            player.onClick.AddListener(Player);
            side.onClick.AddListener(Side);
            controller.Fit();
        }
        private void OnDisable()
        {
            overview.onClick.RemoveListener(Overview);
            player.onClick.RemoveListener(Player);
            side.onClick.RemoveListener(Side);
        }
        private void Overview() => controller.Select(CameraPreset.Overview);
        private void Player() => controller.Select(CameraPreset.Player);
        private void Side() => controller.Select(CameraPreset.Side);

        public Rect Layout(CameraPreset selected, Rect safe, Vector2Int pixels)
        {
            float scale = Mathf.Min(pixels.x, pixels.y) / 720f;
            GetComponent<Canvas>().scaleFactor = scale;
            safePanel.anchorMin = safe.min;
            safePanel.anchorMax = safe.max;
            Highlight(overview, selected == CameraPreset.Overview);
            Highlight(player, selected == CameraPreset.Player);
            Highlight(side, selected == CameraPreset.Side);
            // Leave room for the 56-unit toolbar and its top and bottom margins.
            safe.yMax -= 80 * scale / pixels.y;
            if (shotPanel != null)
            {
                float width = Mathf.Min(700, safe.width * pixels.x / scale - 24);
                shotPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(1, width));
                safe.yMin += (shotPanel.sizeDelta.y + 24) * scale / pixels.y;
            }
            return safe;
        }

        private static void Highlight(Button button, bool active)
        {
            button.image.color = active ? new Color32(39, 104, 78, 255) : new Color32(33, 47, 51, 255);
            button.transform.Find("Selected").gameObject.SetActive(active);
        }
    }
}
