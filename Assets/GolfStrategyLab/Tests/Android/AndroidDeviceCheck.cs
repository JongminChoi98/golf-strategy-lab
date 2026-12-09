#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using GolfStrategyLab.Presentation;
using GolfStrategyLab.Simulation.Core;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GolfStrategyLab.Simulation.Tests
{
    // Opt in on a cold launch of the development APK with the boolean intent extra gslVerify.
    public sealed class AndroidDeviceCheck : MonoBehaviour
    {
        private const int SampleCount = 300;
        private readonly double[] intervals = new double[SampleCount];
        private readonly double[] cpu = new double[SampleCount];
        private readonly double[] gpu = new double[SampleCount];
        private readonly FrameTiming[] timing = new FrameTiming[1];
        private ShortGameCamera rig;
        private GolfLandmarksView landmarks;
        private MeshFilter ground;
        private Mesh initialMesh;
        private Button[] buttons;
        private Vector3 initialBallSize, initialHoleSize;
        private CameraPreset preset;
        private Vector2Int size;
        private Rect safe;
        private int count, cpuCount, gpuCount;
        private ulong lastTiming;
        private double readyAt, previous;
        private bool reportLayout;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Attach()
        {
            if (!Debug.isDebugBuild || SceneManager.GetActiveScene().name != "ShortGameTest") return;
            using var intent = AndroidApplication.currentActivity.Call<AndroidJavaObject>("getIntent");
            if (intent.Call<bool>("getBooleanExtra", "gslVerify", false))
                Camera.main.gameObject.AddComponent<AndroidDeviceCheck>();
        }

        private IEnumerator Start()
        {
            yield return null;
            yield return null;
            rig = GetComponent<ShortGameCamera>();
            landmarks = FindAnyObjectByType<GolfLandmarksView>();
            var view = FindAnyObjectByType<TerrainMeshView>();
            ground = view.GetComponent<MeshFilter>();
            initialMesh = ground.sharedMesh;
            buttons = FindObjectsByType<Button>().Where(b => b.transform.parent.name == "Camera Views").ToArray();
            initialBallSize = Part("Ball").bounds.size;
            initialHoleSize = Part("Hole Disc").bounds.size;
            var expected = GolfEquipmentSpecs.BallCenter(view.Terrain.Start);
            var probe = (X: 2d, Y: 1.25d, Z: 9d);
            bool shared = ReferenceEquals(view.Terrain, landmarks.Terrain) && ReferenceEquals(view.Terrain, rig.Terrain);
            var marker = Part("Ball Marker").transform;
            Vector3 initialMarker = marker.position;
            bool moved;
            try
            {
                landmarks.SetBallCenter(probe);
                moved = landmarks.CurrentBallCenter == probe && marker.position != initialMarker &&
                    Part("Ball").transform.localPosition == new Vector3((float)probe.X, (float)probe.Y, (float)probe.Z);
            }
            finally { landmarks.ResetBallCenter(); }
            bool ok = moved && shared && landmarks.CurrentBallCenter == expected && ground.sharedMesh == initialMesh &&
                marker.position == initialMarker && rig.Selected == CameraPreset.Overview && SceneManager.GetActiveScene().buildIndex == 0;
            Debug.Log($"GSL_DEVICE core={(ok ? "PASS" : "FAIL")} scene={SceneManager.GetActiveScene().name} shared={shared} synthetic={moved} restored={landmarks.CurrentBallCenter == expected} vertices={initialMesh.vertexCount} triangles={initialMesh.triangles.Length/3} timing={FrameTimingManager.IsFeatureEnabled()} targetFPS={Application.targetFrameRate}");
            RestartWindow();
        }

        private MeshRenderer Part(string name) => landmarks.transform.Find(name).GetComponent<MeshRenderer>();

        private void RestartWindow()
        {
            preset = rig.Selected;
            size = new Vector2Int(Screen.width, Screen.height);
            safe = Screen.safeArea;
            previous = 0;
            count = cpuCount = gpuCount = 0;
            readyAt = Time.realtimeSinceStartupAsDouble + 3;
            reportLayout = true;
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused && rig != null) RestartWindow();
        }

        private void LateUpdate()
        {
            if (rig == null) return;
            if (rig.Selected != preset || size.x != Screen.width || size.y != Screen.height || safe != Screen.safeArea)
            {
                RestartWindow();
                return; // Allow the Canvas to lay itself out for the new orientation/pose.
            }
            double now = Time.realtimeSinceStartupAsDouble;
            // The Android surface and the screen-space Canvas can resize on different frames.
            if (reportLayout && now >= readyAt - 2.5)
            {
                reportLayout = false;
                Canvas.ForceUpdateCanvases();
                var cam = rig.GetComponent<Camera>();
                string layout = string.Join(" ", buttons.Select(b => {
                    var rect = (RectTransform)b.transform;
                    var point = RectTransformUtility.WorldToScreenPoint(cam, rect.TransformPoint(rect.rect.center));
                    return $"{b.name}={point.x:F0},{size.y-point.y:F0}";
                }));
                bool selected = buttons.All(b => b.transform.Find("Selected").gameObject.activeSelf == (b.name == preset.ToString()));
                bool intact = selected && ground.sharedMesh == initialMesh &&
                    landmarks.CurrentBallCenter == GolfEquipmentSpecs.BallCenter(rig.Terrain.Start) &&
                    Part("Ball").bounds.size == initialBallSize && Part("Hole Disc").bounds.size == initialHoleSize;
                Debug.Log($"GSL_VIEW preset={preset} ortho={cam.orthographic} size={size.x}x{size.y} safe={safe} intact={intact} cameras={FindObjectsByType<Camera>().Length} buttons={FindObjectsByType<Button>().Length} views={FindObjectsByType<TerrainMeshView>().Length} meshes={Resources.FindObjectsOfTypeAll<Mesh>().Length} {layout}");
            }
            if (count == SampleCount || now < readyAt) return;
            if (previous == 0) { previous = now; return; }
            intervals[count++] = (now - previous) * 1000;
            previous = now;
            if (FrameTimingManager.IsFeatureEnabled())
            {
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) == 1 && timing[0].frameStartTimestamp != lastTiming)
                {
                    lastTiming = timing[0].frameStartTimestamp;
                    if (timing[0].cpuFrameTime > 0) cpu[cpuCount++] = timing[0].cpuFrameTime;
                    if (timing[0].gpuFrameTime > 0) gpu[gpuCount++] = timing[0].gpuFrameTime;
                }
            }
            if (count < SampleCount) return;
            Array.Sort(intervals);
            double ms = intervals.Sum();
            string stats = FormattableString.Invariant($"n={count} seconds={ms/1000:F3} fps={1000*count/ms:F2} median={(intervals[(count-1)/2]+intervals[count/2])/2:F3} p95={intervals[(int)Math.Ceiling(0.95 * count)-1]:F3}");
            Debug.Log($"GSL_PERF preset={preset} size={size.x}x{size.y} {stats} cpuMedianMs={Median(cpu,cpuCount)} cpuN={cpuCount} gpuMedianMs={Median(gpu,gpuCount)} gpuN={gpuCount} unityAllocatedBytes={Profiler.GetTotalAllocatedMemoryLong()}");
        }

        private static string Median(double[] data, int n)
        {
            if (n == 0) return "NA";
            Array.Sort(data, 0, n);
            return ((data[(n-1)/2] + data[n/2])/2).ToString("F3", CultureInfo.InvariantCulture);
        }
    }
}
#endif
