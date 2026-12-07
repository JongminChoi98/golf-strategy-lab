using System;
using System.Linq;
using GolfStrategyLab.Presentation;
using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GolfStrategyLab.Presentation.Tests
{
    public partial class ShortGameSceneTests
    {
        [Test]
        public void ViewsShareOneTerrainAndAnotherSceneOwnsADifferentTerrain()
        {
            var model = Components<ShortGameSceneContext>().Single().Terrain;
            Assert.That(Components<TerrainMeshView>().Single().Terrain, Is.SameAs(model));
            Assert.That(Components<GolfLandmarksView>().Single().Terrain, Is.SameAs(model));
            Assert.That(camera.GetComponent<ShortGameCamera>().Terrain, Is.SameAs(model));

            var other = EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                var owner = other.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ShortGameSceneContext>()).Single();
                Assert.That(owner.Terrain, Is.Not.SameAs(model));
                Assert.That(owner.GetComponent<TerrainMeshView>().Terrain, Is.SameAs(owner.Terrain));
            }
            finally { EditorSceneManager.ClosePreviewScene(other); }
        }

        [Test]
        public void MissingOrForeignContextIsRejectedWithoutAFallback()
        {
            var consumer = Components<TerrainMeshView>().Single();
            var expected = consumer.Terrain;
            // Inject an invalid reference without serializing it into either scene.
            var field = typeof(TerrainMeshView).GetField("context",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var original = field.GetValue(consumer);
            var other = EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                field.SetValue(consumer, null);
                Assert.Throws<InvalidOperationException>(() => { _ = consumer.Terrain; });
                var foreign = other.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ShortGameSceneContext>()).Single();
                field.SetValue(consumer, foreign);
                Assert.Throws<InvalidOperationException>(() => { _ = consumer.Terrain; });
            }
            finally
            {
                field.SetValue(consumer, original);
                EditorSceneManager.ClosePreviewScene(other);
            }
            Assert.That(consumer.Terrain, Is.SameAs(expected));
        }

        // Synthetic centre coordinates, independent of any future shot model.
        [TestCase(1.23456789123, 0, 4, TerrainSurface.Fairway)]
        [TestCase(1, 0, 22, TerrainSurface.Green)]
        [TestCase(2.25, 3.1256789123, 9, TerrainSurface.Fairway)]
        public void DisplaysSuppliedCentreAndMovesMarkerWithoutRefitting(double x, double clearance, double z, TerrainSurface surface)
        {
            var view = Components<GolfLandmarksView>().Single();
            var rig = camera.GetComponent<ShortGameCamera>();
            rig.Select(CameraPreset.Overview);
            var start = view.Terrain.Start;
            var sample = view.Terrain.Sample(x, z).Value;
            Assert.That(sample.Surface, Is.EqualTo(surface));
            var input = (X: x, Y: sample.Height + GolfEquipmentSpecs.BallRadius + clearance, Z: z);
            var ball = Part(view, "Ball");
            var marker = Part(view, "Ball Marker");
            var originalBall = ball.transform.position;
            var originalMarker = marker.transform.position;
            var mesh = Components<TerrainMeshView>().Single().GetComponent<MeshFilter>().sharedMesh;
            var pose = camera.transform.localToWorldMatrix;

            view.SetBallCenter(input);
            Assert.That(view.CurrentBallCenter, Is.EqualTo(input));
            Assert.That(ball.transform.position, Is.EqualTo(new Vector3((float)x, (float)input.Y, (float)z)));
            Assert.That(marker.gameObject.activeSelf, Is.True);
            Assert.That(Vector3.Distance(marker.transform.position - originalMarker, ball.transform.position - originalBall),
                Is.LessThan(GeometryTolerance));
            Assert.That(camera.transform.localToWorldMatrix, Is.EqualTo(pose));
            Assert.That(rig.Selected, Is.EqualTo(CameraPreset.Overview));
            foreach (CameraPreset preset in Enum.GetValues(typeof(CameraPreset)))
            {
                rig.Select(preset);
                Assert.That(view.CurrentBallCenter, Is.EqualTo(input));
                Assert.That(ball.bounds.size.y, Is.EqualTo(GolfEquipmentSpecs.BallDiameter).Within(GeometryTolerance));
                Assert.That(Part(view, "Hole Disc").bounds.size.x, Is.EqualTo(GolfEquipmentSpecs.HoleDiameter).Within(GeometryTolerance));
            }

            view.ResetBallCenter();
            Assert.That(rig.Selected, Is.EqualTo(CameraPreset.Side));
            Assert.That(view.CurrentBallCenter, Is.EqualTo(GolfEquipmentSpecs.BallCenter(start)));
            Assert.That(ball.transform.position, Is.EqualTo(originalBall));
            Assert.That(view.Terrain.Start, Is.EqualTo(start));
            Assert.That(Components<TerrainMeshView>().Single().GetComponent<MeshFilter>().sharedMesh, Is.SameAs(mesh));
        }

        [Test]
        public void ReactivationKeepsTheLastCentreAndReloadStartsAtTheStart()
        {
            var view = Components<GolfLandmarksView>().Single();
            var terrain = view.Terrain;
            var input = (2d, 1.25d, 9d);
            view.SetBallCenter(input);
            view.enabled = false;
            view.enabled = true;
            var rig = camera.GetComponent<ShortGameCamera>();
            rig.enabled = false;
            rig.enabled = true;
            Assert.That(view.Terrain, Is.SameAs(terrain));
            Assert.That(view.CurrentBallCenter, Is.EqualTo(input));
            Assert.That(Part(view, "Ball").transform.position, Is.EqualTo(new Vector3(2f, 1.25f, 9f)));
            CloseScene();
            OpenScene();
            view = Components<GolfLandmarksView>().Single();
            Assert.That(view.Terrain, Is.Not.SameAs(terrain));
            Assert.That(view.CurrentBallCenter, Is.EqualTo(GolfEquipmentSpecs.BallCenter(view.Terrain.Start)));
            Assert.That(Part(view, "Ball").transform.position.y, Is.EqualTo((float)GolfEquipmentSpecs.BallRadius));
        }

        [Test]
        public void InvalidCentreLeavesPreviousDisplayIntact()
        {
            var view = Components<GolfLandmarksView>().Single();
            var previous = view.CurrentBallCenter;
            var rendered = Part(view, "Ball").transform.position;
            foreach (double invalid in new[] { double.NaN, double.PositiveInfinity, double.MaxValue })
                Assert.Throws<ArgumentOutOfRangeException>(() => view.SetBallCenter((1d, invalid, 2d)));
            Assert.That(view.CurrentBallCenter, Is.EqualTo(previous));
            Assert.That(Part(view, "Ball").transform.position, Is.EqualTo(rendered));
        }
    }
}
