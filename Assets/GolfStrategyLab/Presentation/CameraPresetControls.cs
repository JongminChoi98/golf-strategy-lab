using UnityEngine;
using UnityEngine.UI;

namespace GolfStrategyLab.Presentation
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class CameraPresetControls : MonoBehaviour
    {
        [SerializeField]
        private ShortGameCamera controller;
        [SerializeField]
        private RectTransform safePanel, shotPanel, setupCard;
        [SerializeField]
        private Button overview, player, side;
        [SerializeField]
        private Text distanceText;
        private void OnEnable()
        {
            if (!overview)
                return;
            overview.onClick.AddListener(Overview);
            player.onClick.AddListener(Player);
            side.onClick.AddListener(Side);
            controller.Fit();
        }

        private void OnDisable()
        {
            if (!overview)
                return;
            overview.onClick.RemoveListener(Overview);
            player.onClick.RemoveListener(Player);
            side.onClick.RemoveListener(Side);
        }

        private void Overview() => controller.Select(CameraPreset.Overview);
        private void Player() => controller.Select(CameraPreset.Player);
        private void Side() => controller.Select(CameraPreset.Side);
        private int lastDecimetres = -1;
        internal void SetDistance(double metres)
        {
            int decimetres = Mathf.RoundToInt((float)metres * 10);
            if (!distanceText || decimetres == lastDecimetres)
                return;
            lastDecimetres = decimetres;
            distanceText.text = $"{decimetres * .1:0.0} m";
        }

        public Rect Layout(CameraPreset selected, Rect safe, Vector2Int pixels)
        {
            if (!setupCard)
                return safe;
            float scale = Mathf.Min(pixels.x, pixels.y) / 420f;
            GetComponent<Canvas>().scaleFactor = scale;
            safePanel.anchorMin = safe.min;
            safePanel.anchorMax = safe.max;
            Highlight(overview, selected == CameraPreset.Overview);
            Highlight(player, selected == CameraPreset.Player);
            Highlight(side, selected == CameraPreset.Side);
            float usableWidth = safe.width * pixels.x / scale, usableHeight = safe.height * pixels.y / scale;
            bool wide = usableWidth > usableHeight * 1.26f;
            float width = wide ? Mathf.Clamp(usableWidth * .37f, 243, 315) : Mathf.Min(usableWidth - 16, 466);
            shotPanel.anchorMin = shotPanel.anchorMax = wide ? new Vector2(1, 0) : new Vector2(.5f, 0);
            shotPanel.pivot = wide ? new Vector2(1, 0) : new Vector2(.5f, 0);
            shotPanel.anchoredPosition = new Vector2(wide ? -10 : 0, 8);
            float height = shotPanel.GetComponent<ShotPlaybackControls>().DockHeight;
            shotPanel.sizeDelta = new Vector2(width, height);
            setupCard.localScale = Vector3.one * Mathf.Min(1, (usableHeight - 12) / 382);
            setupCard.sizeDelta = new Vector2(Mathf.Min(usableWidth - 16, 452), 382);
            safe.yMax -= 110 * scale / pixels.y;
            if (wide)
                safe.xMax -= (width + 22) * scale / pixels.x;
            else
                safe.yMin += ((selected == CameraPreset.Player ? 193 : height) + 15) * scale / pixels.y;
            return safe;
        }

        private static void Highlight(Button b, bool active)
        {
            b.image.color = active ? new Color32(242, 244, 222, 255) : new Color32(33, 58, 51, 246);
            b.GetComponentInChildren<Text>().color = active ? new Color32(30, 64, 49, 255) : Color.white;
        }
    }
}
