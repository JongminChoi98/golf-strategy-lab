#if UNITY_ANDROID && DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.IO;
using GolfStrategyLab.Presentation;
using GolfStrategyLab.Simulation.Core;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.EventSystems;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

namespace GolfStrategyLab.Simulation.Tests
{
    // Passive scene observer; only a cold development launch with --ez gslVerify true attaches it.
    public sealed class AndroidDeviceCheck : MonoBehaviour
    {
        private sealed class Window
        {
            internal readonly double[] Frame = new double[300], Cpu = new double[300], Gpu = new double[300];
            internal int Count, CpuCount, GpuCount;
            internal bool Reported;
        }

        private ShortGameCamera rig;
        private ShotPlaybackController playback;
        private GolfLandmarksView landmarks;
        private MeshFilter terrain;
        private Mesh initialMesh;
        private Transform ball;
        private Selectable[] buttons;
        private bool[] visibleButtons;
        private ShotPlaybackControls board;
        private ShotAnalysisPanel analysis;
        private StreamWriter frameLog;
        private string mode, config;
        private long requestedAt;
        private int runningId;
        private readonly FrameTiming[] timing = new FrameTiming[1];
        private readonly Dictionary<(PlaybackState, string, CameraPreset, bool), Window> windows =
            new Dictionary<(PlaybackState, string, CameraPreset, bool), Window>();
        private PlaybackState state;
        private ShotPreset preset;
        private ShotInput selection;
        private string shot;
        private CameraPreset view;
        private Vector2Int size;
        private Rect safe;
        private ShotResult result;
        private int generation, frames, errors;
        private double previous, lastElapsed, stableAt, layoutAt, reportAt, inventoryAt, maxError;
        private ulong lastTiming;
        private bool transient, initialized;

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
            playback = FindAnyObjectByType<ShotPlaybackController>();
            landmarks = FindAnyObjectByType<GolfLandmarksView>();
            terrain = FindAnyObjectByType<TerrainMeshView>().GetComponent<MeshFilter>();
            initialMesh = terrain.sharedMesh;
            ball = landmarks.transform.Find("Ball");
            board = FindAnyObjectByType<ShotPlaybackControls>();
            analysis = board.Analysis;
            analysis.Measurement += Observe;
            buttons = FindObjectsByType<Selectable>(FindObjectsInactive.Include);
            visibleButtons = new bool[buttons.Length];
            AndroidCoreProbe.VerifyCore();
            var context = FindAnyObjectByType<ShortGameSceneContext>();
            Debug.Log($"GSL_DEVICE scene={SceneManager.GetActiveScene().name} shared={ReferenceEquals(context.Terrain, landmarks.Terrain) && ReferenceEquals(context.Terrain, rig.Terrain)} vertices={initialMesh.vertexCount} triangles={initialMesh.triangles.Length / 3} timing={FrameTimingManager.IsFeatureEnabled()} targetFPS={Application.targetFrameRate}");
            // A private cache file avoids Android log-buffer truncation of the event history.
            using (var cache = AndroidApplication.currentActivity.Call<AndroidJavaObject>("getCacheDir"))
            using (var writer = new StreamWriter(Path.Combine(cache.Call<string>("getAbsolutePath"), "gsl-verification.txt")))
            {
                ShotVerification.Write(context.Simulator, context.Terrain, writer.WriteLine);
                ShotVerification.VerifyGrid(context.Simulator, context.Terrain, writer.WriteLine);
            }
            Debug.Log("GSL_NUMERIC complete");
            string directory;
            using (var cache = AndroidApplication.currentActivity.Call<AndroidJavaObject>("getCacheDir"))
                directory = cache.Call<string>("getAbsolutePath");
            using var intent = AndroidApplication.currentActivity.Call<AndroidJavaObject>("getIntent");
            if (intent.Call<bool>("getBooleanExtra", "gslProbability", false))
            {
                var simulator = context.Simulator;
                var model = context.Terrain;
                var audit = System.Threading.Tasks.Task.Run(() =>
                    ProbabilityVerification.Write(Path.Combine(directory, "probability.csv"), simulator, model));
                while (!audit.IsCompleted) yield return null;
                audit.GetAwaiter().GetResult();
                Debug.Log("GSL_PROBABILITY complete");
            }
            frameLog = new StreamWriter(Path.Combine(directory, "analysis-frames.csv"));
            frameLog.WriteLine("time,mode,id,shot,config,view,width,height,focus,frameMs,cpuMs,gpuMs,completed");
            foreach (var scenario in ShotVerification.Cases(context.Simulator, context.Terrain))
            foreach (var mode in new[] {ShotRecording.Summary, ShotRecording.Trajectory})
            {
                Benchmark(scenario, mode);
                yield return null;
            }
            initialized = true;
        }

        private void OnDestroy()
        {
            if (analysis != null) analysis.Measurement -= Observe;
            frameLog?.Dispose();
        }

        private void Observe(string message)
        {
            if (message.StartsWith("start "))
            {
                requestedAt = Stopwatch.GetTimestamp();
                runningId = analysis.Generation;
            }
            Debug.Log($"GSL_JOB {message}");
            if (message.StartsWith("end ") && message.Contains("cancelled=False") && analysis.Result != null)
                StartCoroutine(AfterRender(analysis.Result, runningId, requestedAt));
        }

        private IEnumerator AfterRender(SimulationResult run, int id, long start)
        {
            yield return new WaitForEndOfFrame();
            if (analysis.Result != run || analysis.Generation != id) yield break;
            double ms = (Stopwatch.GetTimestamp() - start) * 1000d / Stopwatch.Frequency;
            var s = run.Statistics;
            var plot = analysis.Plot;
            int count = 0, max = 0, offscreen = 0;
            for (int i = 0; i < plot.CellCount; i++)
            {
                var cell = plot.Cell(i);
                count += cell.count;
                max = Math.Max(max, cell.count);
                var uv = plot.canvas.worldCamera.WorldToViewportPoint(cell.point);
                if (uv.z <= 0 || uv.x < 0 || uv.x > 1 || uv.y < 0 || uv.y > 1) offscreen++;
            }
            Debug.Log(FormattableString.Invariant($"GSL_DISPLAY id={id} ms={ms:F3} n={run.Completed} stops={s.Stopped} outside={s.Outside} failed={s.Failed} green={s.StopsOn(Simulation.Core.Terrain.TerrainSurface.Green)} mean={s.MeanRemaining:G17} median={s.MedianRemaining:G17} cells={plot.CellCount} sum={count} peak={max} offscreen={offscreen}"));
        }

        private static void Benchmark(ShotVerification.Scenario scenario, ShotRecording mode)
        {
            const int runs = 32;
            for (int i = 0; i < runs; i++) scenario.Run(mode);
            bool allocationCounter;
            try
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                var probe = new byte[2048];
                allocationCounter = GC.GetAllocatedBytesForCurrentThread() - before >= probe.Length;
                GC.KeepAlive(probe);
            }
            catch (NotSupportedException) { allocationCounter = false; }
            catch (NotImplementedException) { allocationCounter = false; }
            var times = new double[5];
            var bytes = new long[5];
            ShotResult last = null;
            for (int batch = 0; batch < times.Length; batch++)
            {
                long before = allocationCounter ? GC.GetAllocatedBytesForCurrentThread() : 0;
                long start = Stopwatch.GetTimestamp();
                for (int n = 0; n < runs; n++) last = scenario.Run(mode);
                times[batch] = (Stopwatch.GetTimestamp() - start) * 1e6 / (Stopwatch.Frequency * (double)runs);
                bytes[batch] = allocationCounter ? (GC.GetAllocatedBytesForCurrentThread() - before) / runs : -1;
            }
            Array.Sort(times);
            Array.Sort(bytes);
            Debug.Log(FormattableString.Invariant($"GSL_BENCH {scenario.Name} {mode} us={times[2]:F3} bytes={bytes[2]} eval={last.AccelerationEvaluations} samples={last.Segments.Sum(s => s.Samples.Count)}"));
        }

        private void OnApplicationPause(bool paused)
        {
            if (!initialized) return;
            Debug.Log(FormattableString.Invariant($"GSL_FOCUS paused={paused} state={playback.State} gen={generation} elapsed={playback.Elapsed:G17}"));
            previous = 0;
            stableAt = Time.realtimeSinceStartupAsDouble + 3;
            layoutAt = Time.realtimeSinceStartupAsDouble + 0.6;
        }

        private void LateUpdate()
        {
            if (!initialized) return;
            double now = Time.realtimeSinceStartupAsDouble;
            double ms = (now - previous) * 1000;
            var current = playback.Result;
            bool fresh = current != null && !ReferenceEquals(current, result);
            bool replay = current != null && ReferenceEquals(current, result) && playback.Elapsed < lastElapsed;
            bool layout = size.x != Screen.width || size.y != Screen.height || safe != Screen.safeArea || view != rig.Selected;
            string panel = board.SetupOpen ? "Setup" : !analysis.IsOpen ? "Practice" : analysis.EditingSeed ? "SeedEntry" :
                analysis.Running ? "Computing" : analysis.Result != null ? "Complete" : "Waiting";
            string input = analysis.IsOpen ? analysis.DiagnosticInput : "-";
            if ((panel == "SeedEntry") != (mode == "SeedEntry")) layout = true;
            bool screenChanged = panel != mode || input != config;
            mode = panel;
            config = input;
            for (int i = 0; i < buttons.Length; i++)
            {
                bool visible = buttons[i].isActiveAndEnabled && buttons[i].IsInteractable();
                if (visibleButtons[i] != visible) layout = true;
                visibleButtons[i] = visible;
            }
            bool inputChanged = shot == null || preset != playback.Preset || selection != playback.Selection;
            bool changed = screenChanged || layout || fresh || replay || inputChanged || state != playback.State;
            if (inputChanged)
            {
                selection = playback.Selection;
                preset = playback.Preset;
                shot = selection == null ? preset.ToString() : FormattableString.Invariant(
                    $"{selection.Lie}.{selection.Shot}.q{selection.Strength:G17}.deg{selection.Heading*180/Math.PI:F0}");
            }
            if (transient && previous > 0) Debug.Log($"GSL_AFTER_CREATE gen={generation} nextMs={ms:F3}");
            transient = fresh;
            if (fresh) generation++;
            if (fresh && previous > 0) Debug.Log($"GSL_CREATE gen={generation} frameMs={ms:F3}");
            if (layout || inputChanged || fresh || (current == null) != (result == null)) layoutAt = now + 0.6;
            result = current;
            state = playback.State;
            view = rig.Selected;
            size = new Vector2Int(Screen.width, Screen.height);
            safe = Screen.safeArea;
            lastElapsed = playback.Elapsed;
            bool valid = CheckPosition(out double error);
            frames++;
            if (!valid) errors++;
            maxError = Math.Max(maxError, error);
            if (changed || previous == 0) stableAt = now + (state == PlaybackState.Playing ? 0.4 : 3);
            if (previous > 0 && !changed && mode == "Practice" && now >= stableAt) Sample(ms);
            if (previous > 0 && mode != "Practice") RecordAnalysis(now, ms);
            previous = now;
            if (changed || now >= reportAt)
            {
                var centre = landmarks.CurrentBallCenter;
                var surface = rig.Terrain.Sample(centre.X,centre.Z)?.Surface;
                Debug.Log(FormattableString.Invariant($"GSL_OBS surface={surface} shot={shot} state={state} phase={playback.Phase} view={view} size={size.x}x{size.y} gen={generation} result={current != null} elapsed={lastElapsed:G17} replay={replay} xyz={ball.localPosition:F5} valid={valid} frames={frames} errors={errors} maxM={maxError:G9} mode={mode} config={config} id={analysis.Generation} progress={analysis.Progress}"));
                reportAt = now + 1;
            }
            if (layoutAt > 0 && now >= layoutAt)
            {
                StartCoroutine(ReportLayout());
                layoutAt = 0;
            }
            if (now >= inventoryAt)
            {
                long managed = GC.GetTotalMemory(false);
                Debug.Log($"GSL_INV gen={generation} lines={FindObjectsByType<LineRenderer>(FindObjectsInactive.Include).Length} mats={Resources.FindObjectsOfTypeAll<Material>().Length} cameras={FindObjectsByType<Camera>().Length} meshes={Resources.FindObjectsOfTypeAll<Mesh>().Length} terrainSame={terrain.sharedMesh == initialMesh} managed={managed} monoUsed={Profiler.GetMonoUsedSizeLong()} unityBytes={Profiler.GetTotalAllocatedMemoryLong()} gc0={GC.CollectionCount(0)} mode={mode} id={analysis.Generation} plots={FindObjectsByType<StopDensityPlot>(FindObjectsInactive.Include).Length} widgets={FindObjectsByType<Selectable>(FindObjectsInactive.Include).Length}");
                inventoryAt = now + 10;
            }
        }

        // A following camera can move before the screen-space canvas updates. Raycast
        // after rendering so the observer tests the foreground controls in the same pose.
        private IEnumerator ReportLayout()
        {
            yield return new WaitForEndOfFrame();
            if (!initialized || layoutAt > 0 || !EventSystem.current) yield break;
            if (analysis.EditingSeed)
            {
                Debug.Log($"GSL_LAYOUT {size.x}x{size.y} safe={safe} SeedEntry");
                yield break;
            }
            var canvas = buttons[0].GetComponentInParent<Canvas>().rootCanvas;
            var root = (RectTransform)canvas.transform;
            var pixels = canvas.pixelRect;
            var events = EventSystem.current;
            var hits = new List<RaycastResult>();
            string layoutText = string.Join(" ", buttons.Where(b => b.isActiveAndEnabled && b.IsInteractable()).Select(b => {
                var rect = (RectTransform)b.transform;
                var local = root.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
                var fraction = Rect.PointToNormalized(root.rect, local);
                var p = Rect.NormalizedToPoint(pixels, fraction);
                events.RaycastAll(new PointerEventData(events) { position = p }, hits);
                if (hits.Count == 0 || hits[0].gameObject.GetComponentInParent<Selectable>() != b) return null;
                return $"{b.name.Replace(" ", "")}={p.x:F0},{size.y - p.y:F0}";
            }).Where(label => label != null));
            Debug.Log($"GSL_LAYOUT {size.x}x{size.y} safe={safe} {layoutText}");
        }

        private void RecordAnalysis(double now, double ms)
        {
            double cpu = 0, gpu = 0;
            if (FrameTimingManager.IsFeatureEnabled())
            {
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].frameStartTimestamp != lastTiming)
                {
                    lastTiming = timing[0].frameStartTimestamp;
                    cpu = timing[0].cpuFrameTime;
                    gpu = timing[0].gpuFrameTime;
                }
            }
            frameLog.WriteLine(FormattableString.Invariant($"{now:F6},{mode},{analysis.Generation},{shot},{config},{view},{size.x},{size.y},{Application.isFocused},{ms:F5},{cpu:F5},{gpu:F5},{analysis.Progress}"));
            if (frames % 30 == 0) frameLog.Flush();
        }

        private bool CheckPosition(out double error)
        {
            Vector3d expected;
            bool hasResult = state == PlaybackState.Playing || state == PlaybackState.Paused || state == PlaybackState.Finished;
            if (hasResult != (result != null)) { error = double.PositiveInfinity; return false; }
            if (hasResult)
                expected = (state == PlaybackState.Finished ? result.FinalStop :
                    result.EvaluateForPlayback(result.Initial.Time + lastElapsed)).Position;
            else
            {
                var p = playback.StartPoint();
                var centre = GolfEquipmentSpecs.BallCenter(p);
                expected = new Vector3d(centre.X, centre.Y, centre.Z);
            }
            error = Vector3.Distance(ball.localPosition, new Vector3((float)expected.X, (float)expected.Y, (float)expected.Z));
            return error <= 1e-5 && landmarks.CurrentBallCenter == (expected.X, expected.Y, expected.Z);
        }

        private void Sample(double ms)
        {
            var key = (state, shot, view, size.x > size.y);
            if (!windows.TryGetValue(key, out var w)) windows.Add(key, w = new Window());
            if (w.Reported) return;
            w.Frame[w.Count++] = ms;
            if (FrameTimingManager.IsFeatureEnabled())
            {
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].frameStartTimestamp != lastTiming)
                {
                    lastTiming = timing[0].frameStartTimestamp;
                    if (timing[0].cpuFrameTime > 0) w.Cpu[w.CpuCount++] = timing[0].cpuFrameTime;
                    if (timing[0].gpuFrameTime > 0) w.Gpu[w.GpuCount++] = timing[0].gpuFrameTime;
                }
            }
            if (w.Count < w.Frame.Length) return;
            w.Reported = true;
            double fps = 1000 / w.Frame.Average();
            Array.Sort(w.Frame);
            Debug.Log(FormattableString.Invariant($"GSL_PERF {state} {shot} {view} {size.x}x{size.y} n={w.Count} fps={fps:F3} median={Median(w.Frame,w.Count):F3} p95={w.Frame[284]:F3} cpu={Median(w.Cpu,w.CpuCount):F3} cpuN={w.CpuCount} gpu={Median(w.Gpu,w.GpuCount):F3} gpuN={w.GpuCount}"));
        }

        private static double Median(double[] values, int n)
        {
            if (n == 0) return double.NaN;
            Array.Sort(values, 0, n);
            return (values[(n - 1) / 2] + values[n / 2]) / 2;
        }
    }
}
#endif
