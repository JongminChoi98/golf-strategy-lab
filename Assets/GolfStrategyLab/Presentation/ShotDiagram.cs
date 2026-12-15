using UnityEngine;
using UnityEngine.UI;

namespace GolfStrategyLab.Presentation
{
    /// <summary>Small explanatory silhouettes for the choice buttons, independent of the simulated path.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ShotDiagram : MaskableGraphic
    {
        public enum Symbol { Fairway, Rough, Bare, Putt, Bump, Pitch, Lob }
        [SerializeField] private Symbol symbol;

        public Symbol Kind
        {
            get => symbol;
            set { symbol = value; SetVerticesDirty(); }
        }

        public void SetSelection(bool active)
        {
            color = active ? new Color32(224, 244, 174, 255) : new Color32(37, 90, 67, 255);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float scale = Mathf.Min(rect.width / 58, rect.height / 26);
            Vector2 Point(float x, float y) => rect.center + new Vector2(x - 29, y - 13) * scale;

            void Line(Vector2 a, Vector2 b, float width, Color shade)
            {
                var offset = Vector2.Perpendicular((b - a).normalized) * (width * scale * .5f);
                int i = mesh.currentVertCount;
                mesh.AddVert(a + offset, shade, Vector2.zero);
                mesh.AddVert(b + offset, shade, Vector2.zero);
                mesh.AddVert(b - offset, shade, Vector2.zero);
                mesh.AddVert(a - offset, shade, Vector2.zero);
                mesh.AddTriangle(i, i + 1, i + 2);
                mesh.AddTriangle(i, i + 2, i + 3);
            }

            void Dot(Vector2 centre, float radius, Color shade)
            {
                int i = mesh.currentVertCount;
                mesh.AddVert(centre, shade, Vector2.zero);
                for (int k = 0; k <= 20; k++)
                {
                    float angle = Mathf.PI * k / 10;
                    Vector2 delta = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * (radius * scale);
                    mesh.AddVert(centre + delta, shade, Vector2.zero);
                    if (k > 0) mesh.AddTriangle(i, i + k, i + k + 1);
                }
            }

            if ((int)symbol <= (int)Symbol.Bare)
            {
                bool bare = symbol == Symbol.Bare;
                bool rough = symbol == Symbol.Rough;
                var earth = bare ? new Color32(189, 134, 76, 255) : new Color32(116, 158, 66, 255);
                Line(Point(5, 4), Point(53, 4), 4, earth);
                Dot(Point(29, rough ? 12 : 14), 7, color);
                Dot(Point(29, rough ? 12 : 14), 5.3f, Color.white);
                for (int k = 0; k < 13; k++)
                {
                    float x = 7 + k * 3.7f;
                    if (bare)
                        Dot(Point(x, 4 + k % 2), 1, color);
                    else
                    {
                        float height = rough ? 7 + (k * 7 % 6) : 2 + k % 2;
                        Line(Point(x, 5), Point(x + (k % 2 == 0 ? 2 : -2), 5 + height), 1.7f, earth);
                    }
                }
                return;
            }

            float peak = symbol == Symbol.Lob ? 20 : symbol == Symbol.Pitch ? 13 : symbol == Symbol.Bump ? 6 : 0;
            float carry = symbol == Symbol.Lob ? 43 : symbol == Symbol.Pitch ? 33 : 19;
            var start = Point(5, 4);
            Dot(start, 2.75f, color);
            float runStart = 5;
            if (peak > 0)
            {
                for (int i = 1; i <= 20; i++)
                {
                    float u = i / 20f;
                    var end = Point(5 + u * carry, 4 + 4 * peak * u * (1 - u));
                    Line(start, end, 2, color);
                    start = end;
                }
                runStart += carry;
            }
            for (float x = runStart + 4; x < 53; x += 5)
                Dot(Point(x, 4), 1.2f, color);
            Dot(Point(54, 4), 2.2f, color);
        }
    }
}
