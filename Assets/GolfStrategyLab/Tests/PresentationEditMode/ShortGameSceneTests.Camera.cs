using System.Collections;
using System.Linq;
using GolfStrategyLab.Presentation;
using GolfStrategyLab.Simulation.Core;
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
            Assert.That(rig.Selected, Is.EqualTo(CameraPreset.Player));
            rig.Select(preset);

            return RenderView(size.x, size.y, $"GSL_CAMERA_{preset}_{size.x}", true, (image, target, first) =>
            {
                if (first) return;
                Assert.That(camera.orthographic, Is.EqualTo(preset != CameraPreset.Player));
                if (preset == CameraPreset.Player)
                {
                    Assert.That(camera.fieldOfView, Is.EqualTo(53));
                    Assert.That(camera.transform.position.y, Is.InRange(.35f,1.3f));
                    Assert.That(camera.transform.position.z, Is.LessThan((float)terrain.Start.Z));
                    var content=Components<CameraPresetControls>().Single().Layout(preset,new Rect(0,0,1,1),size);
                    Assert.That(content.Contains(camera.WorldToViewportPoint(ball.bounds.center)), Is.True);
                    Assert.That(content.Contains(camera.WorldToViewportPoint(disc.bounds.center)), Is.True);
                }
                if (preset == CameraPreset.Side)
                {
                    Assert.That(camera.transform.position.x, Is.GreaterThan(ball.bounds.center.x));
                    Assert.That(Vector3.Dot(camera.transform.right, Vector3.forward), Is.GreaterThan(.99f));
                }
                Assert.That(ball.bounds, Is.EqualTo(originalBall));
                Assert.That(disc.bounds, Is.EqualTo(originalCup));
                var selected = Components<Button>().Single(b => b.name == preset.ToString());
                Assert.That(selected.image.color.g, Is.GreaterThan(.8f));
                var viewButtons = Components<Button>().Where(b => b.transform.parent.name == "Camera Views").ToArray();
                Assert.That(viewButtons.Length, Is.EqualTo(3));
                Assert.That(viewButtons.Count(b => b.image.color.g > .8f), Is.EqualTo(1));
                var selectedRect=(RectTransform)selected.transform;
                var spot=selectedRect.TransformPoint(selectedRect.rect.center + Vector2.down*selectedRect.rect.height*.35f);
                Color fill=PixelAt(image,spot);
                Assert.That(fill.g,Is.GreaterThan(.65f),"The selected camera pill must render with its light fill.");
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
            Assert.That(content.yMin, Is.EqualTo(safe.yMin + 152f * (720f/420) / 1280).Within(1e-6));
            Assert.That(content.yMax, Is.EqualTo(safe.yMax - 110f * (720f/420) / 1280).Within(1e-6));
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

        [TestCase(720,1280)]
        [TestCase(1080,2340)]
        [TestCase(1280,720)]
        public void AddressAndFollowKeepBallVisibleThroughExtremeHeadings(int width, int height)
        {
            var target = RenderTexture.GetTemporary(width, height, 24);
            var original = camera.targetTexture;
            var rig = camera.GetComponent<ShortGameCamera>();
            var controls = Components<CameraPresetControls>().Single();
            var player = Components<ShotPlaybackController>().Single();
            var view = Components<GolfLandmarksView>().Single();
            var pin = view.transform.Find("Hole Disc");
            try
            {
                camera.targetTexture = target;
                rig.Select(CameraPreset.Player);
                foreach (LieType lie in System.Enum.GetValues(typeof(LieType)))
                foreach (int degrees in new[] {-30, 0, 30})
                {
                    player.Select(lie, ShotType.Pitch, .75, degrees * System.Math.PI / 180);
                    Rect content = controls.Layout(rig.Selected, new Rect(0,0,1,1), new Vector2Int(width,height));
                    Check(pin.position, "cup");
                    var guide = view.transform.Find("Aim guide").GetComponent<MeshFilter>();
                    foreach (var point in guide.sharedMesh.vertices)
                        Check(guide.transform.TransformPoint(point), "aim");
                    player.Toggle();
                    var shot = player.Result;
                    Assert.That(shot, Is.Not.Null);
                    for (int i = 0; i <= 32; i++)
                    {
                        double time = shot.ElapsedTime * i / 32;
                        player.Advance(time - player.Elapsed);
                        Check(view.transform.Find("Ball").position, "ball");
                        Assert.That(player.Result, Is.SameAs(shot));
                        Assert.That(player.Elapsed, Is.EqualTo(time).Within(1e-9));
                    }

                    void Check(Vector3 point, string label)
                    {
                        var uv = camera.WorldToViewportPoint(point);
                        Assert.That(uv.z > camera.nearClipPlane && content.Contains(uv), Is.True,
                            $"{lie} {degrees}° {label} at {uv} is outside {content}");
                    }
                }
            }
            finally
            {
                camera.targetTexture = original;
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}
