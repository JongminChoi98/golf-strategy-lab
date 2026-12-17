using System;
using GolfStrategyLab.Simulation.Core;
using UnityEngine;

namespace GolfStrategyLab.Presentation
{
    public enum ShotPreset { Baseline, HighArc, Putt }
    public enum PlaybackState { Ready, Playing, Paused, Finished, OutsideTerrain, Failed }

    [DisallowMultipleComponent]
    public sealed class ShotPlaybackController : MonoBehaviour
    {
        [SerializeField] private ShortGameSceneContext context;
        [SerializeField] private GolfLandmarksView landmarks;
        [SerializeField] private Material pathMaterial;
        [SerializeField] private ShortGameCamera rig;
        private ShotTrajectoryView trajectory;
        private int segmentIndex;

        public ShotInput Selection { get; private set; }
        internal ShotSimulator Simulator => context.Simulator;
        internal void ShowAnalysis(bool visible)
        {
            trajectory?.SetVisible(!visible);
            landmarks.ShowPlaybackBall(!visible);
            if (visible) landmarks.HideAim();
            else if (Result == null) landmarks.ShowAim(StartPoint(), Selection?.Heading ?? 0);
        }
        public ShotPreset Preset { get; private set; }
        public PlaybackState State { get; private set; }
        public ShotResult Result { get; private set; }
        public double Elapsed { get; private set; }
        public ShotPhase? Phase => Result == null ? (ShotPhase?)null : Result.Segments[segmentIndex].Phase;
        public event Action Changed;

        private bool initialized;
        private void OnEnable()
        {
            if(!initialized)
            {
                initialized=true;
                Select(LieType.Fairway,ShotType.Pitch,.75,0);
            }
            else ResetPlayback();
        }

        private void OnDisable()
        {
            Clear();
            if (landmarks && gameObject.scene.isLoaded) { landmarks.HideAim(); RestoreStart(); }
            Changed?.Invoke();
        }

        private void Update()
        {
            if (State == PlaybackState.Playing) Advance(Time.deltaTime);
        }

        public void Select(ShotPreset preset)
        {
            if (!Enum.IsDefined(typeof(ShotPreset), preset)) throw new ArgumentOutOfRangeException(nameof(preset));
            Selection = null;
            Preset = preset;
            ResetPlayback();
        }

        public void Select(LieType lie, ShotType shot, double strength, double heading)
        {
            var terrain = ShortGameSceneContext.RequireTerrain(context, this);
            Selection = new ShotInput(lie, shot, terrain.RepresentativeStart(lie), heading, strength);
            ResetPlayback();
        }

        public (double X, double Y, double Z) StartPoint()
        {
            var terrain = ShortGameSceneContext.RequireTerrain(context, this);
            if (Selection != null) return Selection.GroundStart;
            return Preset == ShotPreset.Putt ? (0, terrain.GroundHeight, 15) : terrain.Start;
        }

        private void RestoreStart() => landmarks.SetBallCenter(GolfEquipmentSpecs.BallCenter(StartPoint()));

        private void Clear()
        {
            Result = null;
            Elapsed = 0;
            segmentIndex = 0;
            State = PlaybackState.Ready;
            trajectory?.Clear();
            if (rig && gameObject.scene.isLoaded) rig.SetPlaybackFraming(null);
        }

        public void ResetPlayback()
        {
            Clear();
            RestoreStart();
            rig.SetShotInput(Selection,StartPoint());
            landmarks.ShowAim(StartPoint(),Selection?.Heading ?? 0);
            Changed?.Invoke();
        }

        public void Toggle()
        {
            if (State == PlaybackState.Playing)
            {
                State = PlaybackState.Paused;
                Changed?.Invoke();
            }
            else if (State == PlaybackState.Paused)
            {
                State = PlaybackState.Playing;
                Changed?.Invoke();
            }
            else if (Result != null) Replay();
            else Prepare(Calculate);
        }

        private ShotResult Calculate()
        {
            var start = StartPoint();
            var simulator = context.Simulator;
            if (Selection != null) return simulator.Simulate(Selection, SurfaceProfile.DevelopmentL0, ShotRecording.Trajectory);
            if (Preset == ShotPreset.Putt)
                return simulator.Putt(start, Math.Sqrt(2 * GroundMotionParameters.DevelopmentL0.RollingDeceleration * 3),
                                      0, PuttingSpin.PureRolling, ShotRecording.Trajectory);
            bool high = Preset == ShotPreset.HighArc;
            var centre = GolfEquipmentSpecs.BallCenter(start);
            var initial = new BallState(0, new Vector3d(centre.X, centre.Y, centre.Z),
                LaunchVelocity.FromAngles(high ? 8 : 5, (high ? 45 : 20) * Math.PI / 180, 0),
                new Vector3d(-(high ? 2000 : 1000) * (2 * Math.PI / 60), 0, 0));
            return simulator.Simulate(initial, ShotRecording.Trajectory);
        }

        internal void Prepare(Func<ShotResult> calculate)
        {
            Clear();
            RestoreStart();
            try
            {
                var shot = calculate();
                if (shot.Status == ShotStatus.PathLeftTestTerrain)
                {
                    State = PlaybackState.OutsideTerrain;
                }
                else
                {
                    if (shot.Status != ShotStatus.RestWithinTestTerrain || shot.Recording != ShotRecording.Trajectory)
                        throw new InvalidOperationException("Playback requires an in-terrain trajectory.");
                    if (trajectory == null) trajectory = new ShotTrajectoryView(transform, pathMaterial, rig);
                    trajectory.Show(shot);
                    landmarks.HideAim();
                    Result = shot;
                    rig.SetPlaybackFraming(shot);
                    Replay();
                    return;
                }
            }
            catch (Exception error)
            {
                Clear();
                RestoreStart();
                State = PlaybackState.Failed;
                Debug.LogWarning($"Shot playback failed: {error.Message}", this);
            }
            Changed?.Invoke();
        }

        public void Replay()
        {
            if (Result == null) return;
            Elapsed = 0;
            segmentIndex = 0;
            State = PlaybackState.Playing;
            Display();
            Changed?.Invoke();
        }

        public void Advance(double deltaSeconds)
        {
            if (!double.IsFinite(deltaSeconds) || deltaSeconds < 0) throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            if (State != PlaybackState.Playing) return;
            int previous = segmentIndex;
            Elapsed = Math.Min(Result.ElapsedTime, Elapsed + deltaSeconds);
            Display();
            if (segmentIndex != previous || State == PlaybackState.Finished) Changed?.Invoke();
        }

        private void Display()
        {
            var time = Result.Initial.Time + Elapsed;
            if (Elapsed >= Result.ElapsedTime)
            {
                time = Result.FinalStop.Time;
                State = PlaybackState.Finished;
            }
            while (segmentIndex + 1 < Result.Segments.Count && time >= Result.Segments[segmentIndex].End.Time)
                segmentIndex++;
            var p = Result.EvaluateForPlayback(time).Position;
            landmarks.SetBallCenter((p.X, p.Y, p.Z));
            rig.SetPlaybackTime(time,SceneCoordinates.ToVector3((p.X,p.Y,p.Z)));
        }

        private void OnDestroy() => trajectory?.Dispose();
    }
}
