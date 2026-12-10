using CockpitRacer.Core;
using UnityEngine;

namespace CockpitRacer.Gameplay
{
    /// <summary>
    /// Fast zero-GC AABB collision check, Near-Miss & Combo system, Wrong-Way multiplier,
    /// and Time-Attack countdown + 1.00 KM Checkpoints ("LAST KM" split tracker).
    /// </summary>
    public class ScoringAndRaceRules : MonoBehaviour
    {
        [Header("Player Hitbox & Near Miss")]
        [SerializeField] private float playerHalfWidth = 0.84f;
        [SerializeField] private float playerHalfLength = 2.02f;
        [SerializeField] private float nearMissClearanceX = 1.18f;
        [SerializeField] private int baseNearMissPoints = 15;

        [Header("Time Attack Rules")]
        [SerializeField] private float initialTimeSec = 50f;
        [SerializeField] private float checkpointBonusSec = 22f;

        public int Score { get; private set; }
        public int NearMissCount { get; private set; }
        public int CurrentCombo { get; private set; }
        public float TimeLeftSec { get; private set; }
        public float LastKmSplitSec { get; private set; }
        public float CurrentKmProgress01 { get; private set; }
        public bool IsWrongWayLane { get; private set; }

        private PlayerCarController _player;
        private BridgeRoadScroller _road;
        private TrafficSpawner _traffic;

        private float _scoreAccumulator;
        private float _comboWindowTimer;
        private int _nextKmCheckpoint = 1;
        private float _kmStartElapsed;
        private float _runElapsed;

        public void Initialize(PlayerCarController player, BridgeRoadScroller road, TrafficSpawner traffic)
        {
            _player = player;
            _road = road;
            _traffic = traffic;
        }

        public void ResetRun()
        {
            Score = 0;
            NearMissCount = 0;
            CurrentCombo = 0;
            _scoreAccumulator = 0f;
            _comboWindowTimer = 0f;
            _nextKmCheckpoint = 1;
            _runElapsed = 0f;
            _kmStartElapsed = 0f;
            LastKmSplitSec = 0f;
            CurrentKmProgress01 = 0f;
            IsWrongWayLane = false;

            TimeLeftSec = initialTimeSec;
            GameEvents.RaiseScore(0);
            GameEvents.RaiseTime(TimeLeftSec);
        }

        private void Update()
        {
            if (GameManager.State != GameState.Playing || _player == null || _traffic == null)
                return;

            float dt = Time.deltaTime;
            _runElapsed += dt;

            // ---- 1. Combo Decay ----
            if (_comboWindowTimer > 0f)
            {
                _comboWindowTimer -= dt;
                if (_comboWindowTimer <= 0f) CurrentCombo = 0;
            }

            // ---- 2. Speed-Weighted Score (+ Wrong-Way 2x Bonus in TwoWay Mode) ----
            IsWrongWayLane = (GameManager.CurrentMode == GameMode.TwoWay) && (_player.LateralX > 0.35f);
            if (_player.SpeedKmh > 45f)
            {
                float mult = IsWrongWayLane ? 2.0f : 1.0f;
                if (_player.NitroActive) mult *= 1.35f;
                _scoreAccumulator += (_player.SpeedKmh * 0.032f * mult) * dt;
                if (_scoreAccumulator >= 1f)
                {
                    int add = (int)_scoreAccumulator;
                    _scoreAccumulator -= add;
                    Score += add;
                    GameEvents.RaiseScore(Score);
                }
            }

            // ---- 3. KM Checkpoint Progress & Time-Attack Timer ----
            float distKm = _road != null ? _road.DistanceKm : 0f;
            CurrentKmProgress01 = distKm - Mathf.Floor(distKm);

            if (distKm >= _nextKmCheckpoint)
            {
                LastKmSplitSec = Mathf.Max(1f, _runElapsed - _kmStartElapsed);
                _kmStartElapsed = _runElapsed;
                float bonus = (GameManager.CurrentMode == GameMode.TimeAttack) ? checkpointBonusSec : 0f;
                TimeLeftSec += bonus;
                Score += 50;
                GameEvents.RaiseScore(Score);
                GameEvents.RaiseCheckpoint(_nextKmCheckpoint, LastKmSplitSec, bonus);
                _nextKmCheckpoint++;
            }

            if (GameManager.CurrentMode == GameMode.TimeAttack)
            {
                TimeLeftSec -= dt;
                GameEvents.RaiseTime(Mathf.Max(0f, TimeLeftSec));
                if (TimeLeftSec <= 0f)
                {
                    GameManager.Instance.TriggerTimeUp();
                    return;
                }
            }

            // ---- 4. Zero-GC AABB Collision & Near-Miss Check ----
            float px = _player.LateralX;
            var cars = _traffic.ActiveCars;
            for (int i = 0; i < cars.Count; i++)
            {
                TrafficCar c = cars[i];
                Vector3 cp = c.CachedTransform.localPosition;
                float dz = Mathf.Abs(cp.z);
                float combinedHalfZ = playerHalfLength + c.HalfLength;

                if (dz >= combinedHalfZ) continue;

                float dx = Mathf.Abs(cp.x - px);
                float combinedHalfX = playerHalfWidth + c.HalfWidth;

                if (dx < combinedHalfX)
                {
                    // Collision!
                    GameManager.Instance.TriggerCrash();
                    return;
                }

                // Near-Miss check when passing alongside at >= 55 km/h
                if (!c.NearMissAwarded && _player.SpeedKmh >= 55f)
                {
                    float lateralGap = dx - combinedHalfX;
                    if (lateralGap > 0f && lateralGap <= nearMissClearanceX)
                    {
                        c.NearMissAwarded = true;
                        NearMissCount++;
                        CurrentCombo = Mathf.Min(5, CurrentCombo + 1);
                        _comboWindowTimer = 3.8f;

                        int pts = baseNearMissPoints * CurrentCombo * (c.IsOncoming ? 2 : 1);
                        Score += pts;
                        _player.AddNitro(5.5f);
                        _player.AddCameraTrauma(0.16f);

                        GameEvents.RaiseScore(Score);
                        GameEvents.RaiseNearMiss(pts, CurrentCombo);
                    }
                }
            }
        }
    }
}

