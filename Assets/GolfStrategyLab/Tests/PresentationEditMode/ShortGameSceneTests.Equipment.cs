using System.Collections;
using System.Linq;
using GolfStrategyLab.Presentation;
using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GolfStrategyLab.Presentation.Tests
{
    public partial class ShortGameSceneTests
    {
        private const float GeometryTolerance = 0.00001f;

        private static MeshRenderer Part(GolfLandmarksView view, string name)
        {
            var part = view.transform.Find(name);
            Assert.That(part, Is.Not.Null, $"{name} must be present on the scene equipment.");
            return part.GetComponent<MeshRenderer>();
        }

        [UnityTest]
        public IEnumerator ObliqueViewFromStartShowsThePhysicalBall()
        {
            var ball = Part(Components<GolfLandmarksView>().Single(), "Ball");
            Vector3 centre = ball.bounds.center;
            camera.GetComponent<ShortGameCamera>().enabled = false;
            camera.orthographic = false;
            camera.fieldOfView = 42f;
            camera.transform.position = centre + new Vector3(-0.28f, 0.32f, -1.12f);
            camera.transform.LookAt(centre + new Vector3(0f, 0.05f, 1.8f));
            return RenderView(1280, 720, "GSL_EQUIPMENT_BALL_CAPTURE", false, (image, target, firstFrame) =>
            {
                if (firstFrame) return;
                Color visible = PixelAt(image, centre);
                try
                {
                    ball.enabled = false;
                    RenderAndRead(image, target);
                    Color ground = PixelAt(image, centre);
                    Assert.That(((Vector4)(visible - ground)).magnitude, Is.GreaterThan(0.10f),
                        "The ball itself must cover the projected centre while the outline stays visible.");
                }
                finally
                {
                    ball.enabled = true;
                }
            });
        }

        [Test]
        public void BallRestsOnTheStartAtItsActualDiameter()
        {
            var view = Components<GolfLandmarksView>().Single();
            var terrain = new FlatTestTerrain();
            var renderer = Part(view, "Ball");
            var bounds = renderer.bounds;
            var diameter = GolfEquipmentSpecs.BallDiameter;
            Assert.That(bounds.size.x, Is.EqualTo(diameter).Within(GeometryTolerance));
            Assert.That(bounds.size.y, Is.EqualTo(diameter).Within(GeometryTolerance));
            Assert.That(bounds.size.z, Is.EqualTo(diameter).Within(GeometryTolerance));
            Assert.That(bounds.extents.y, Is.EqualTo(GolfEquipmentSpecs.BallRadius).Within(GeometryTolerance));
            Assert.That(bounds.center.x, Is.EqualTo(terrain.Start.X).Within(GeometryTolerance));
            Assert.That(bounds.center.z, Is.EqualTo(terrain.Start.Z).Within(GeometryTolerance));
            Assert.That(bounds.center.y, Is.EqualTo(0.021335).Within(GeometryTolerance));
            Assert.That(bounds.min.y, Is.EqualTo(terrain.Sample(terrain.Start.X, terrain.Start.Z).Value.Height)
                .Within(GeometryTolerance));
            var color = renderer.sharedMaterial.GetColor("_BaseColor");
            Assert.That(Mathf.Min(color.r, color.g, color.b), Is.GreaterThan(0.85f));
        }

        [Test]
        public void CupDiscAndFlagstickShareTheTerrainHoleAndHaveNoPhysics()
        {
            var view = Components<GolfLandmarksView>().Single();
            var terrain = new FlatTestTerrain();
            var cup = Part(view, "Hole Disc").bounds;
            var stick = Part(view, "Flagstick").bounds;
            var flag = Part(view, "Flag").bounds;
            Assert.That(cup.center.x, Is.EqualTo(terrain.Hole.X).Within(GeometryTolerance));
            Assert.That(cup.center.z, Is.EqualTo(terrain.Hole.Z).Within(GeometryTolerance));
            Assert.That(cup.size.x, Is.EqualTo(GolfEquipmentSpecs.HoleDiameter).Within(GeometryTolerance));
            Assert.That(cup.size.z, Is.EqualTo(GolfEquipmentSpecs.HoleDiameter).Within(GeometryTolerance));
            var ground = terrain.Sample(cup.center.x, cup.center.z).Value;
            Assert.That(ground.Surface, Is.EqualTo(TerrainSurface.Green));
            Assert.That(cup.min.y, Is.GreaterThan(ground.Height));
            Assert.That(stick.center.x, Is.EqualTo(cup.center.x).Within(GeometryTolerance));
            Assert.That(stick.center.z, Is.EqualTo(cup.center.z).Within(GeometryTolerance));
            Assert.That(stick.min.y, Is.EqualTo(ground.Height).Within(GeometryTolerance));
            Assert.That(stick.size.x, Is.EqualTo(0.018f).Within(GeometryTolerance));
            Assert.That(stick.size.y, Is.EqualTo(1.8f).Within(GeometryTolerance));
            Assert.That(stick.size.z, Is.EqualTo(0.018f).Within(GeometryTolerance));
            Assert.That(flag.max.y, Is.EqualTo(stick.max.y).Within(GeometryTolerance));

            var ball = Part(view, "Ball").bounds.center;
            Assert.That(Vector2.Distance(new Vector2(ball.x, ball.z), new Vector2(cup.center.x, cup.center.z)),
                Is.EqualTo(20f).Within(GeometryTolerance));
            Assert.That(view.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(view.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
        }

        [Test]
        public void ResizingDistinctMarkerOutlinesLeavesRealEquipmentUnchanged()
        {
            var view = Components<GolfLandmarksView>().Single();
            var ball = Part(view, "Ball");
            var cup = Part(view, "Hole Disc");
            var ballMarker = Part(view, "Ball Marker");
            var holeMarker = Part(view, "Hole Marker");
            camera.GetComponent<ShortGameCamera>().Select(CameraPreset.Overview);
            var ballBounds = ball.bounds;
            var cupBounds = cup.bounds;
            Assert.That(ballMarker.bounds.center.x, Is.EqualTo(ballBounds.center.x).Within(GeometryTolerance));
            Assert.That(ballMarker.bounds.center.z, Is.EqualTo(ballBounds.center.z).Within(GeometryTolerance));
            Assert.That(holeMarker.bounds.center.x, Is.EqualTo(cupBounds.center.x).Within(GeometryTolerance));
            Assert.That(holeMarker.bounds.center.z, Is.EqualTo(cupBounds.center.z).Within(GeometryTolerance));
            Assert.That(ballMarker.transform.position.y, Is.GreaterThan(ballBounds.center.y));
            Assert.That(holeMarker.transform.position.y, Is.GreaterThan(cupBounds.max.y));
            var rig = camera.GetComponent<ShortGameCamera>();
            rig.Fit();
            float originalWidth = ballMarker.bounds.size.x;
            float original = view.MarkerDiameterPixels;
            try
            {
                view.MarkerDiameterPixels = original * 1.5f;
                rig.Fit();
                Assert.That(ballMarker.bounds.size.x, Is.EqualTo(originalWidth * 1.5f).Within(GeometryTolerance));
                Assert.That(holeMarker.transform.localScale.x, Is.EqualTo(ballMarker.transform.localScale.x).Within(GeometryTolerance));
                Assert.That(ball.bounds, Is.EqualTo(ballBounds));
                Assert.That(cup.bounds, Is.EqualTo(cupBounds));
                Assert.That(ball.bounds.size.y, Is.EqualTo(GolfEquipmentSpecs.BallDiameter).Within(GeometryTolerance));
                Assert.That(cup.bounds.size.x, Is.EqualTo(GolfEquipmentSpecs.HoleDiameter).Within(GeometryTolerance));
            }
            finally
            {
                view.MarkerDiameterPixels = original;
                rig.Fit();
            }

            // A circular ring crosses the diamond's diagonal edge even with identical materials.
            float DiagonalExtent(MeshRenderer renderer)
            {
                var vertices = renderer.GetComponent<MeshFilter>().sharedMesh.vertices;
                return vertices.Max(v => Mathf.Abs(v.x) + Mathf.Abs(v.z)) / vertices.Max(v => Mathf.Abs(v.x));
            }
            Assert.That(DiagonalExtent(ballMarker), Is.EqualTo(Mathf.Sqrt(2f)).Within(0.02f));
            Assert.That(DiagonalExtent(holeMarker), Is.EqualTo(1f).Within(GeometryTolerance));
        }
    }
}
