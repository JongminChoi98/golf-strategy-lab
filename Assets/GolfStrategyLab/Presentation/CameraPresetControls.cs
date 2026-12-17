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
        internal ShotAnalysisPanel Analysis => shotPanel ? shotPanel.GetComponent<ShotPlaybackControls>().Analysis : null;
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
            float width = wide ? Mathf.Clamp(usableWidth * .40f, 270, 340) : Mathf.Min(usableWidth - 20, 466);
            shotPanel.anchorMin = shotPanel.anchorMax = wide ? new Vector2(1, 0) : new Vector2(.5f, 0);
            shotPanel.pivot = wide ? new Vector2(1, 0) : new Vector2(.5f, 0);
            shotPanel.anchoredPosition = new Vector2(wide ? -10 : 0, 8);
            float height = shotPanel.GetComponent<ShotPlaybackControls>().DockHeight;
            shotPanel.sizeDelta = new Vector2(width, height);
            LayoutSetup(usableWidth, usableHeight, wide);
            var analysis = Analysis;
            if (analysis != null)
            {
                if (analysis.IsOpen) return analysis.Layout(safe, pixels, scale, usableWidth, usableHeight);
                analysis.LayoutEntry(usableWidth);
            }
            safe.yMax -= 110 * scale / pixels.y;
            if (wide)
                safe.xMax -= (width + 22) * scale / pixels.x;
            else
                safe.yMin += ((selected == CameraPreset.Player ? 205 : height) + 15) * scale / pixels.y;
            return safe;
        }

        // Give all five steps room on short displays by putting the two pairs of rows side by side.
        private void LayoutSetup(float width, float height, bool wide)
        {
            bool split = wide && width >= 540;
            float panelHeight = split ? 308 : 481;
            float panelWidth = Mathf.Min(width - 20, split ? 680 : 452);
            setupCard.sizeDelta = new Vector2(panelWidth, panelHeight);
            setupCard.localScale = Vector3.one * Mathf.Min(1, (height - 12) / panelHeight);
            var options = setupCard.Find("Shot options");
            Row("Starting lie", 3, 58, 58, 64, false);
            Row("Shot type", 4, 157, 153, 64, false);
            Row("Power", 5, 256, 58, 46, true);
            Row("Aim direction", 5, 334, 153, 46, true);
            Box(options.Find("Reference shots"), 0, .46f, panelHeight - 60, 46, 12, -4);
            Box(options.Find("Apply setup"), .46f, 1, panelHeight - 60, 46, 4, -12);
            var presets = setupCard.Find("Reference options");
            for (int i = 0; i < 3; i++)
                Box(presets.Find("Reference " + i), 0, 1, 65 + i * 62, 51, 15, -15);

            void Row(string name, int count, float top, float landscapeTop, float cellHeight, bool right)
            {
                float start = split && right ? .5f : 0;
                float end = split && !right ? .5f : 1;
                float y = split ? landscapeTop : top;
                Box(options.Find(name), start, end, y, 20, 14, -14);
                for (int i = 0; i < count; i++)
                {
                    float a = (float)i / count, b = (float)(i + 1) / count;
                    Box(options.Find(name + " " + i), Mathf.Lerp(start, end, a), Mathf.Lerp(start, end, b),
                        y + 24, cellHeight, 12 - 18 * a, 6 - 18 * b);
                }
            }
        }

        private static void Box(Transform target, float left, float right, float top, float height, float x0, float x1)
        {
            var rect = (RectTransform)target;
            rect.anchorMin = new Vector2(left, 1);
            rect.anchorMax = new Vector2(right, 1);
            rect.offsetMin = new Vector2(x0, -top - height);
            rect.offsetMax = new Vector2(x1, -top);
        }

        private static void Highlight(Button b, bool active)
        {
            b.image.color = active ? new Color32(242, 244, 222, 255) : new Color32(33, 58, 51, 246);
            b.GetComponentInChildren<Text>().color = active ? new Color32(30, 64, 49, 255) : Color.white;
        }
    }
}
