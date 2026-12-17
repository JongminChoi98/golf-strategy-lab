using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GolfStrategyLab.Presentation
{
    /// <summary>Owned by the practice controls. The worker never reads a Unity object.</summary>
    internal sealed class ShotAnalysisPanel
    {
        private static readonly Color Ink = new Color32(21, 57, 50, 255);
        private static readonly Color Pine = new Color32(12, 81, 65, 255);
        private static readonly Color Paper = new Color32(252, 250, 241, 255);
        private static readonly Color Mist = new Color32(226, 235, 224, 255);
        private static readonly Color Lime = new Color32(227, 242, 177, 255);
        private static readonly int[] Counts = { 100, MonteCarlo.DefaultCount, 5000 };
        private readonly Font font;
        private readonly Sprite tile;
        private readonly ShotPlaybackController playback;
        private readonly ShortGameCamera rig;
        private readonly CanvasGroup practice;
        private readonly GameObject views, masthead;
        private readonly RectTransform root, card, legend;
        private readonly Button entry, run;
        private readonly Button[] variations, sizes;
        private readonly InputField seed;
        private readonly Text title, progress, green, mean, median, outcomes, peak, action;
        internal StopDensityPlot Plot { get; }
        internal SimulationResult Result { get; private set; }
        internal bool IsOpen { get; private set; }
        internal bool Running => pending != null;
        // An explicit development observer subscribes on Android. Never log on a normal launch.
        internal event Action<string> Measurement;
        internal int Generation { get; private set; }
        internal int Progress => pending == null ? 0 : Volatile.Read(ref pending.Completed);
        internal bool EditingSeed => IsOpen && seed.isFocused;
        private bool showingSeed;
        internal string DiagnosticInput => $"{(VariationProfile)profile}.{Counts[size]}.{seed.text}";
        private int profile = (int)VariationProfile.Standard, size = 1;
        private ShotInput selection;
        private CameraPreset previousView;
        private ShotResult resume;
        private Job pending;

        private sealed class Job
        {
            internal readonly CancellationTokenSource Cancellation = new CancellationTokenSource();
            internal int Completed;
            internal int Displayed = -1;
            internal int Id;
            internal long Started, Scheduled, Ended, Allocated = -1;
            internal bool Measure;
            internal void Report(int value) => Volatile.Write(ref Completed, value);

            internal SimulationResult Execute(MonteCarlo request, CancellationToken token)
            {
                if (!Measure) return request.Run(token, Report);
                long before = -1;
                try
                {
                    long bytes = GC.GetAllocatedBytesForCurrentThread();
                    var probe = new byte[2048];
                    long after = GC.GetAllocatedBytesForCurrentThread();
                    if (after - bytes >= probe.Length) before = after;
                    GC.KeepAlive(probe);
                }
                catch (NotSupportedException) { }
                catch (NotImplementedException) { }
                Started = System.Diagnostics.Stopwatch.GetTimestamp();
                try { return request.Run(token, Report); }
                finally
                {
                    Ended = System.Diagnostics.Stopwatch.GetTimestamp();
                    if (before >= 0) Allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                }
            }
        }

        internal ShotAnalysisPanel(ShotPlaybackControls controls, ShotPlaybackController playback,
                                   ShortGameCamera rig, Sprite tile, Font font, UnityAction setup)
        {
            this.playback = playback;
            this.rig = rig;
            this.tile = tile;
            this.font = font;
            var safe = controls.transform.parent;
            practice = controls.gameObject.AddComponent<CanvasGroup>();
            views = safe.Find("Camera Views").gameObject;
            masthead = safe.Find("Practice header").gameObject;
            entry = ButtonAt(safe, "Analysis", "Analysis", 1, 1, 62, 48, -133, -10, Lime, Ink, Open);
            root = Rect(safe, "Shot analysis");
            Stretch(root);
            root.gameObject.SetActive(false);
            var plot = Rect(root, "Stop distribution");
            Stretch(plot);
            Plot = plot.gameObject.AddComponent<StopDensityPlot>();
            Plot.raycastTarget = false;

            var bar = Tile(root, "Analysis header", Ink);
            Place(bar, 0, 1, 8, 62, 10, -10);
            Label(bar, "Mode", "SHOT ANALYSIS   /   L0 SYNTHETIC", 12, Lime, 0, 1, 8, 18, 14, -159, true);
            title = Label(bar, "Selection", "", 17, Paper, 0, 1, 26, 28, 14, -159, true);
            ButtonAt(bar, "Change shot", "Set up", 1, 1, 9, 44, -153, -81, Lime, Ink, setup);
            ButtonAt(bar, "Leave analysis", "Back", 1, 1, 9, 44, -75, -9, Pine, Color.white, Close);

            legend = Tile(root, "Cell density", Ink);
            Label(legend, "Cell size", "Stops per 25 cm cell", 13, Paper, 0, 0, 0, 31, 12, 149, true);
            var colours = new[] { StopDensityPlot.Sparse, StopDensityPlot.Medium, StopDensityPlot.Dense };
            for (int i = 0; i < colours.Length; i++)
                Place(Tile(legend, "Density " + i, colours[i]), 0, 0, 10 - i, 11 + 2 * i, 151 + i * 17, 162 + i * 19);
            peak = Label(legend, "Peak", "", 13, Paper, 0, 1, 0, 31, 207, -6, true, TextAnchor.MiddleCenter);

            card = Tile(root, "Analysis card", Paper);
            progress = Label(card, "Completed", "", 14, Pine, 0, 1, 8, 21, 14, -12, true);
            green = Metric("Green / all", 0);
            mean = Metric("Mean to pin", 1);
            median = Metric("Median to pin", 2);
            outcomes = Label(card, "Other outcomes", "", 13, Ink, 0, 1, 80, 22, 14, -12);
            Place(Tile(card, "Rule", new Color32(201, 215, 202, 255)), 0, 1, 107, 1, 14, -14);
            Label(card, "Player variation", "Player variation", 14, Ink, 0, 1, 112, 21, 14, -14, true);
            variations = Choices("Variation", new[] { "No variation", "Narrow", "Standard", "Wide" }, 136, 1,
                i => { profile = i; Invalidate(); });
            Label(card, "Count", "Trials", 14, Ink, 0, .63f, 184, 20, 14, 0, true);
            sizes = Choices("Count", new[] { "100", "1,000", "5,000" }, 207, .64f,
                i => { size = i; Invalidate(); });
            Label(card, "Seed label", "Seed", 14, Ink, .64f, 1, 184, 20, 4, -12, true);
            var edit = Tile(card, "Seed", Mist);
            Place(edit, .64f, 1, 207, 42, 4, -12);
            var field = Label(edit, "Seed value", "", 16, Ink, 0, 1, 0, 42, 4, -4, true, TextAnchor.MiddleCenter);
            seed = edit.gameObject.AddComponent<InputField>();
            seed.targetGraphic = edit.GetComponent<Image>();
            seed.textComponent = field;
            seed.characterLimit = 9;
            seed.keyboardType = TouchScreenKeyboardType.NumberPad;
            seed.onValidateInput = (_, __, ch) => ch >= '0' && ch <= '9' ? ch : '\0';
            seed.text = "2026";
            seed.onValueChanged.AddListener(_ => Invalidate());
            run = ButtonAt(card, "Run simulation", "", 0, 1, 260, 46, 12, -12, Pine, Color.white, RunOrCancel);
            action = run.GetComponentInChildren<Text>();
            action.fontSize = 18;

            Text Metric(string name, int index)
            {
                float l = index / 3f, r = (index + 1) / 3f;
                Label(card, name, name, 13, Ink, l, r, 31, 19, 14, -2);
                return Label(card, name + " value", "", 22, Pine, l, r, 48, 30, 14, -2, true);
            }

            Button[] Choices(string group, string[] labels, int y, float width, Action<int> pick)
            {
                var buttons = new Button[labels.Length];
                for (int i = 0; i < labels.Length; i++)
                {
                    int index = i;
                    float a = width * i / labels.Length, b = width * (i + 1) / labels.Length;
                    buttons[i] = ButtonAt(card, group + " " + i, labels[i], a, b, y, 42,
                        12 - 18 * a, 6 - 18 * b, Mist, Ink, () => pick(index));
                    buttons[i].GetComponentInChildren<Text>().fontSize = 14;
                }
                return buttons;
            }
        }

        internal void LayoutEntry(float width)
        {
            // Camera Views ends at x=274 in the safe area's logical coordinates.
            Place((RectTransform)entry.transform, 1, 1, 62, 48, Mathf.Max(-133, 280 - width), -10);
        }

        internal Rect Layout(Rect safe, Vector2Int pixels, float scale, float width, float height)
        {
            bool wide = width >= 580 && width > height * 1.26f;
            float cardWidth = wide ? Mathf.Clamp(width * .46f, 322, 386) : Mathf.Min(460, width - 20);
            float factor = Mathf.Min(1, (height - (wide ? 84 : 200)) / 318);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(wide ? 1 : .5f, 0);
            card.sizeDelta = new Vector2(cardWidth, 318);
            card.localScale = Vector3.one * factor;
            card.anchoredPosition = new Vector2(wide ? -10 : 0, 8);
            float reserved = cardWidth * factor + 20;
            legend.anchorMin = legend.anchorMax = new Vector2(.5f, 0);
            legend.sizeDelta = new Vector2(292, 31);
            legend.localScale = Vector3.one * Mathf.Min(1, (width - (wide ? reserved : 0) - 12) / 292);
            legend.anchoredPosition = new Vector2(wide ? -reserved / 2 : 0, (wide ? 0 : 318 * factor + 8) + 24);
            safe.yMax -= 76 * scale / pixels.y;
            safe.yMin += ((wide ? 0 : 318 * factor + 8) + (legend.gameObject.activeSelf ? 45 : 8)) * scale / pixels.y;
            if (wide) safe.xMax -= reserved * scale / pixels.x;
            Plot.SetVerticesDirty();
            return safe;
        }

        internal void SelectionChanged()
        {
            entry.gameObject.SetActive(!IsOpen && playback.Selection != null && playback.isActiveAndEnabled);
            if (!IsOpen) return;
            if (playback.Selection == null || !playback.isActiveAndEnabled) { Close(); return; }
            if (selection == playback.Selection) return;
            selection = playback.Selection;
            playback.ShowAnalysis(true);
            Invalidate();
        }

        private void Open()
        {
            if (IsOpen || playback.Selection == null) return;
            previousView = rig.Selected;
            if (playback.State == PlaybackState.Playing)
            {
                resume = playback.Result;
                playback.Toggle();
            }
            IsOpen = true;
            PracticeVisible(false);
            selection = playback.Selection;
            playback.ShowAnalysis(true);
            rig.Select(CameraPreset.Overview);
            Invalidate();
        }

        private void PracticeVisible(bool show)
        {
            entry.gameObject.SetActive(show && playback.Selection != null);
            practice.blocksRaycasts = practice.interactable = show;
            practice.alpha = show ? 1 : 0;
            views.SetActive(show);
            masthead.SetActive(show);
            root.gameObject.SetActive(!show);
        }

        internal void Disable()
        {
            Cancel();
            if (!root) return;
            if (IsOpen && rig && playback && playback.gameObject.scene.isLoaded) Close();
            entry.gameObject.SetActive(false);
        }

        private void Close()
        {
            Cancel();
            Result = null;
            Plot.SetStops(null);
            IsOpen = false;
            PracticeVisible(true);
            playback.ShowAnalysis(false);
            rig.Select(previousView);
            if (resume != null && playback.isActiveAndEnabled && playback.Result == resume && playback.State == PlaybackState.Paused)
                playback.Toggle();
            resume = null;
        }

        private void Cancel()
        {
            if (pending != null) Measurement?.Invoke($"cancel id={pending.Id} completed={Progress}");
            pending?.Cancellation.Cancel();
            pending = null;
        }

        private bool SeedValue(out ulong value) =>
            ulong.TryParse(seed.text, NumberStyles.None, CultureInfo.InvariantCulture, out value);

        private void Invalidate()
        {
            Cancel();
            Result = null;
            Plot.SetStops(null);
            legend.gameObject.SetActive(false);
            if (!IsOpen) return;
            RefreshTitle();
            Highlight(variations, profile);
            Highlight(sizes, size);
            run.interactable = SeedValue(out _);
            progress.text = run.interactable ? "Run a simulation to see where shots stop" : "Enter a seed of 1 to 9 digits";
            green.text = mean.text = median.text = "—";
            outcomes.text = "Rates use all trials. Distances use in-range stops.";
            action.text = $"Run {Counts[size]:N0} trials";
            rig.Fit();
        }

        private static void Highlight(Button[] buttons, int selected)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].image.color = i == selected ? Pine : Mist;
                buttons[i].GetComponentInChildren<Text>().color = i == selected ? Color.white : Ink;
            }
        }

        private void RunOrCancel()
        {
            bool cancel = Running;
            Invalidate();
            if (cancel || !SeedValue(out var value)) return;
            var request = new MonteCarlo(playback.Simulator, SurfaceProfile.DevelopmentL0, selection,
                (VariationProfile)profile, value, Counts[size]);
            action.text = "Cancel simulation";
            pending = new Job { Id = ++Generation, Measure = Measurement != null };
            Measurement?.Invoke($"start id={pending.Id} input={DiagnosticInput} shot={selection.Lie}.{selection.Shot} power={selection.Strength:G17} heading={selection.Heading:G17}");
            Poll();
            _ = Calculate(request, pending);
        }

        private async Task Calculate(MonteCarlo request, Job job)
        {
            try
            {
                var token = job.Cancellation.Token;
                if (job.Measure) job.Scheduled = System.Diagnostics.Stopwatch.GetTimestamp();
                var result = await Task.Run(() => job.Execute(request, token), token);
                // Unity synchronization context. A later input or run always wins.
                if (pending != job) return;
                Result = result;
                ShowResult();
                pending = null;
            }
            catch (OperationCanceledException) when (job.Cancellation.IsCancellationRequested) { }
            catch (Exception error)
            {
                if (pending == job)
                {
                    Invalidate();
                    progress.text = "Simulation failed. Check the shot and retry.";
                }
                Debug.LogException(error);
            }
            finally
            {
                if (job.Measure)
                {
                    double scale = 1000d / System.Diagnostics.Stopwatch.Frequency;
                    double queue = job.Started > 0 ? (job.Started - job.Scheduled) * scale : -1;
                    double core = job.Started > 0 ? (job.Ended - job.Started) * scale : -1;
                    Measurement?.Invoke(FormattableString.Invariant($"end id={job.Id} cancelled={job.Cancellation.IsCancellationRequested} completed={job.Completed} queueMs={queue:F3} coreMs={core:F3} bytes={job.Allocated}"));
                }
                job.Cancellation.Dispose();
            }
        }

        private void RefreshTitle()
        {
            // The phone number pad covers the lower field. Echo only the validated digits
            // in the existing heading while editing and restore the shot on dismissal.
            showingSeed = EditingSeed;
            title.text = showingSeed
                ? (seed.text.Length == 0 ? "Seed   ·   Enter 1–9 digits" : $"Seed   ·   {seed.text}")
                : $"{ShotPlaybackControls.LieName(selection.Lie)}  ·  {ShotPlaybackControls.ShotName(selection.Shot)}  ·  {selection.Strength * 100:0}%  ·  {selection.Heading * 180 / Math.PI:0}°";
        }

        internal void Poll()
        {
            if (IsOpen && showingSeed != EditingSeed) RefreshTitle();
            if (!Running) return;
            int completed = Volatile.Read(ref pending.Completed);
            if (pending.Displayed == completed) return;
            pending.Displayed = completed;
            progress.text = $"Simulating   {completed:N0} / {Counts[size]:N0}";
        }

        private void ShowResult()
        {
            var s = Result.Statistics;
            Plot.SetStops(Result);
            legend.gameObject.SetActive(Plot.Peak > 0);
            peak.text = $"Max {Plot.Peak:N0}";
            progress.text = $"{Result.Completed:N0} trials   ·   Pin distances for {s.Stopped:N0} stops";
            green.text = $"{s.RateOn(TerrainSurface.Green) * 100:0.##}%";
            mean.text = Distance(s.MeanRemaining);
            median.text = Distance(s.MedianRemaining);
            outcomes.text = $"Outside  {s.Outside:N0} ({s.OutsideRate * 100:0.##}%)     Failed  {s.Failed:N0} ({s.FailureRate * 100:0.##}%)";
            action.text = "Run again";
            rig.Fit();
            string Distance(double? value) => value.HasValue ? $"{value:0.00} m" : "—";
        }

        private static RectTransform Rect(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, float a, float b, float top, float height, float left, float right)
        {
            rect.anchorMin = new Vector2(a, 1);
            rect.anchorMax = new Vector2(b, 1);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(right, -top);
        }

        private RectTransform Tile(Transform parent, string name, Color colour)
        {
            var rect = Rect(parent, name);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = tile;
            image.type = Image.Type.Sliced;
            image.color = colour;
            return rect;
        }

        private Text Label(Transform parent, string name, string value, int size, Color colour,
                           float a, float b, float top, float height, float left, float right,
                           bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var rect = Rect(parent, name);
            Place(rect, a, b, top, height, left, right);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.text = value;
            text.color = colour;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.raycastTarget = false;
            return text;
        }

        private Button ButtonAt(Transform parent, string name, string value, float a, float b, float top, float height,
                                float left, float right, Color background, Color foreground, UnityAction click)
        {
            var rect = Tile(parent, name, background);
            Place(rect, a, b, top, height, left, right);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.onClick.AddListener(click);
            Label(rect, "Label", value, 16, foreground, 0, 1, 1, height - 2, 3, -3, true, TextAnchor.MiddleCenter);
            return button;
        }
    }
}
