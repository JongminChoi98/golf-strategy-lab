using System.Collections;
using System.Linq;
using GolfStrategyLab.Presentation;
using GolfStrategyLab.Simulation.Core.Terrain;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GolfStrategyLab.Presentation.Tests
{
    public partial class ShortGameSceneTests
    {
        private static readonly int[] CameraCases = { 0, 1, 2, 3, 4, 5, 6, 7, 8 };

        [UnityTest]
        public IEnumerator PresetFrameIdentifiesBothLandmarksAndActiveButton([ValueSource(nameof(CameraCases))] int index)
        {
            var preset = (CameraPreset)(index / 3);
            var size = new[] { new Vector2Int(720, 1280), new Vector2Int(1080, 2340), new Vector2Int(1280, 720) }[index % 3];
            var rig = camera.GetComponent<ShortGameCamera>();
            var view = Components<GolfLandmarksView>().Single();
            var ball = Part(view, "Ball");
            var disc = Part(view, "Hole Disc");
            var originalBall = ball.bounds;
            var originalCup = disc.bounds;
            var terrain = new FlatTestTerrain();
            Assert.That(rig.Selected, Is.EqualTo(CameraPreset.Overview));
            rig.Select(preset);

            return RenderView(size.x, size.y, $"GSL_CAMERA_{preset}_{size.x}", true, (image, target, first) =>
            {
                if (first) return;
                Assert.That(camera.orthographic, Is.EqualTo(preset != CameraPreset.Player));
                if (preset == CameraPreset.Player)
                {
                    Assert.That(camera.fieldOfView, Is.EqualTo(50));
                    Assert.That(Vector3.Distance(camera.transform.position,
                        new Vector3((float)terrain.Start.X, (float)terrain.Start.Y + 1.6f, (float)terrain.Start.Z - 3)), Is.LessThan(1e-4f));
                    Assert.That(camera.transform.forward.z, Is.GreaterThan(.9f));
                }
                if (preset == CameraPreset.Side)
                {
                    Assert.That(camera.transform.position.x, Is.GreaterThan((float)terrain.Bounds.MaxX));
                    Assert.That(Vector3.Dot(camera.transform.right, Vector3.forward), Is.GreaterThan(.99f));
                }
                Assert.That(ball.bounds, Is.EqualTo(originalBall));
                Assert.That(disc.bounds, Is.EqualTo(originalCup));
                var selected = Components<Button>().Single(b => b.name == preset.ToString());
                Assert.That(selected.transform.Find("Selected").gameObject.activeSelf, Is.True);
                var viewButtons = Components<Button>().Where(b => b.transform.parent.name == "Camera Views").ToArray();
                Assert.That(viewButtons.Length, Is.EqualTo(3));
                Assert.That(viewButtons.Count(b => b.transform.Find("Selected").gameObject.activeSelf), Is.EqualTo(1));
                float uiScale = Mathf.Min(size.x, size.y) / 720f;
                int buttonX = size.x / 2 + Mathf.RoundToInt(((int)preset - 1) * 130 * uiScale);
                Color stripe = image.GetPixel(buttonX, size.y - Mathf.RoundToInt(63 * uiScale));
                Assert.That(stripe.g, Is.GreaterThan(0.65f), "Active button underline missing");
                Assert.That(stripe.g, Is.GreaterThan(stripe.b + .1f), "Unexpected underline color");
                // Check the actual pixels supplied by the visible marker (or by the near ball itself).
                CheckLandmark(Part(view, "Ball Marker"), ball);
                CheckLandmark(Part(view, "Hole Marker"), disc);

                void CheckLandmark(MeshRenderer marker, MeshRenderer physical)
                {
                    var actual = marker.gameObject.activeSelf ? marker : physical;
                    Assert.That(camera.WorldToViewportPoint(physical.bounds.center).z, Is.GreaterThan(camera.nearClipPlane));
                    var pixel = ToPixel(image, actual.bounds.center);
                    const int half = 25;
                    var visible = image.GetPixels(pixel.x-half, pixel.y-half, half*2, half*2);
                    try
                    {
                        actual.enabled = false;
                        RenderAndRead(image, target);
                        var hidden = image.GetPixels(pixel.x-half, pixel.y-half, half*2, half*2);
                        int left = half*2, right = -1;
                        for(int i=0;i<visible.Length;i++)
                            if(((Vector4)(visible[i]-hidden[i])).sqrMagnitude > .012f)
                            {
                                left = Mathf.Min(left, i % (half*2));
                                right = Mathf.Max(right, i % (half*2));
                            }
                        int span = right - left + 1;
                        float expected = view.MarkerDiameterPixels * Mathf.Min(size.x, size.y) / 720f;
                        Debug.Log($"GSL_VIEW {preset} {size.x}x{size.y} {actual.name} visibleWidth={span}px camera={camera.transform.position:F2} euler={camera.transform.eulerAngles:F2} ortho={camera.orthographicSize:F3}");
                        if (actual == marker)
                            Assert.That(span, Is.EqualTo(expected).Within(2f));
                        else
                            Assert.That(span, Is.GreaterThanOrEqualTo(Mathf.FloorToInt(expected*.65f)-1));
                    }
                    finally
                    {
                        actual.enabled = true;
                        RenderAndRead(image, target);
                    }
                }
            });
        }

        [Test]
        public void ToolbarAnchorsInsideAnInsetSafeArea()
        {
            var safe = Rect.MinMaxRect(.08f, .06f, .93f, .90f);
            var controls = Components<CameraPresetControls>().Single();
            Rect content = controls.Layout(CameraPreset.Overview, safe, new Vector2Int(720, 1280));
            var panel = (RectTransform)controls.transform.Find("Safe Area");
            Assert.That(panel.anchorMin, Is.EqualTo(safe.min));
            Assert.That(panel.anchorMax, Is.EqualTo(safe.max));
            Assert.That(content.xMin, Is.EqualTo(safe.xMin));
            Assert.That(content.yMin, Is.EqualTo(safe.yMin + 222f / 1280).Within(1e-6));
            Assert.That(content.yMax, Is.EqualTo(safe.yMax - 80f / 1280).Within(1e-6));
        }

        [Test]
        public void RepeatedSelectionsPreserveInstancesAndOffscreenMarkersAreHidden()
        {
            var rig = camera.GetComponent<ShortGameCamera>();
            var controls = Components<Button>();
            var view = Components<GolfLandmarksView>().Single();
            for(int i=0;i<12;i++) rig.Select((CameraPreset)(i%3));
            CollectionAssert.AreEquivalent(controls, Components<Button>());
            Assert.That(Components<Camera>().Single(), Is.SameAs(camera));
            rig.Select(CameraPreset.Overview);
            var whole = new Rect(0, 0, 1, 1);
            var centre = Part(view, "Ball").bounds.center;
            foreach (bool behind in new[] { true, false })
            {
                float beyondWidth = 2 * camera.orthographicSize * camera.aspect + 10;
                camera.transform.position = centre + Vector3.up * 5 + (behind ? Vector3.zero : Vector3.right * beyondWidth);
                camera.transform.rotation = Quaternion.LookRotation(behind ? Vector3.up : Vector3.down, Vector3.forward);
                foreach (var anchor in new[] {centre, Part(view, "Hole Disc").bounds.center})
                {
                    Vector3 projected = camera.WorldToViewportPoint(anchor);
                    Assert.That(behind ? projected.z < 0 : !whole.Contains(projected), Is.True);
                }
                view.ProjectMarkers(camera, false, whole);
                Assert.That(Part(view,"Ball Marker").gameObject.activeSelf, Is.False);
                Assert.That(Part(view,"Hole Marker").gameObject.activeSelf, Is.False);
            }
        }
    }
}
