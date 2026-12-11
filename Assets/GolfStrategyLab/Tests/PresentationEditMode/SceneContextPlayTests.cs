using System.Collections;
using System.Linq;
using GolfStrategyLab.Presentation;
using GolfStrategyLab.Simulation.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GolfStrategyLab.Presentation.Tests
{
    public class SceneContextPlayTests
    {
        [UnityTest]
        public IEnumerator LoadedSceneOwnsItsTerrainAndReceivesACentreInPlayMode()
        {
            yield return new EnterPlayMode();
            const string path = "Assets/GolfStrategyLab/Scenes/ShortGameTest.unity";
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
            var owner = Object.FindObjectsByType<ShortGameSceneContext>().Single();
            var view = Object.FindObjectsByType<GolfLandmarksView>().Single();
            var camera = Camera.main.GetComponent<ShortGameCamera>();
            var terrain = owner.Terrain;
            Assert.That(view.Terrain, Is.SameAs(terrain));
            Assert.That(camera.Terrain, Is.SameAs(terrain));
            Assert.That(owner.GetComponent<TerrainMeshView>().Terrain, Is.SameAs(terrain));
            camera.Select(CameraPreset.Side);
            var marker = view.transform.Find("Ball Marker");
            var initialMarker = marker.position;
            view.SetBallCenter((2d, 1.25d, 9d));
            Assert.That(marker.position, Is.Not.EqualTo(initialMarker));
            Assert.That(camera.Selected, Is.EqualTo(CameraPreset.Side));
            view.enabled = false;
            view.enabled = true;
            Assert.That(view.CurrentBallCenter, Is.EqualTo((2d, 1.25d, 9d)));
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
            var next = Object.FindObjectsByType<GolfLandmarksView>().Single();
            Assert.That(next.Terrain, Is.Not.SameAs(terrain));
            Assert.That(next.CurrentBallCenter, Is.EqualTo(GolfEquipmentSpecs.BallCenter(next.Terrain.RepresentativeStart(LieType.Fairway))));
        }

        [UnityTearDown]
        public IEnumerator LeavePlayMode()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
