using System.Collections.Generic;
using CockpitRacer.Core;
using UnityEngine;

namespace CockpitRacer.Gameplay
{
    /// <summary>
    /// Object-pooled 4-lane highway traffic spawner & AI controller.
    /// Features progressive difficulty ramp, fairness guarantee (never blocks all 4 lanes),
    /// Two-Way oncoming mode, rear overtakers for live mirrors, and telegraphed lane changes.
    /// </summary>
    public class TrafficSpawner : MonoBehaviour
    {
        public static readonly float[] LaneX = { -4.45f, -1.48f, 1.48f, 4.45f };

        [SerializeField] private float spawnZ = 245f;
        [SerializeField] private float despawnBehindZ = -48f;
        [SerializeField] private int poolSize = 28;

        public IReadOnlyList<TrafficCar> ActiveCars => _active;

        private readonly List<TrafficCar> _active = new List<TrafficCar>(32);
        private readonly Queue<TrafficCar> _pool = new Queue<TrafficCar>(32);
        private float[] _laneCooldownDist = new float[4];

        private PlayerCarController _player;
        private BridgeRoadScroller _road;

        private static readonly Color[] PaintPalette =
        {
            new Color(0.16f, 0.72f, 0.34f), // Emerald Green (just like the video!)
            new Color(0.92f, 0.75f, 0.12f), // Taxi Yellow
            new Color(0.86f, 0.20f, 0.18f), // Sport Red
            new Color(0.20f, 0.50f, 0.88f), // Ocean Blue
            new Color(0.88f, 0.90f, 0.93f), // Pearl White
            new Color(0.32f, 0.35f, 0.40f), // Gunmetal Gray
            new Color(0.92f, 0.45f, 0.14f)  // Sunset Orange
        };

        public void Initialize(PlayerCarController player, BridgeRoadScroller road)
        {
            _player = player;
            _road = road;

            if (_pool.Count + _active.Count > 0) return;

            for (int i = 0; i < poolSize; i++)
            {
                TrafficArchetype arch = (TrafficArchetype)(i % 4);
                // Slightly fewer heavy trucks than cars
                if (arch == TrafficArchetype.BoxTruck && (i % 8 != 3))
                    arch = TrafficArchetype.Sedan;
                Color col = PaintPalette[i % PaintPalette.Length];
                var car = TrafficCar.CreatePooledVehicle(transform, arch, col, i);
                _pool.Enqueue(car);
            }

            SeedInitialTraffic();
        }

        public void ResetAndSeed()
        {
            DespawnAll();
            for (int l = 0; l < 4; l++)
                _laneCooldownDist[l] = Random.Range(8f, 28f);
            SeedInitialTraffic();
        }

        private void SeedInitialTraffic()
        {
            // Place a few visible ahead cars so the bridge immediately looks alive
            float[] startZs = { 65f, 115f, 165f, 215f };
            for (int i = 0; i < startZs.Length; i++)
            {
                int lane = (i * 2 + 1) % 4;
                TrySpawnAt(lane, startZs[i]);
            }
        }

        public void DespawnAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                DespawnAt(i);
        }

        private void Update()
        {
            if (_player == null) return;
            GameState st = GameManager.State;
            if (st == GameState.Paused || st == GameState.Result) return;

            float dt = Time.deltaTime;
            float distKm = _road != null ? _road.DistanceKm : 0f;
            float difficulty = Mathf.Clamp01(distKm / 4.5f);

            // ---- 1. Move & AI-update active traffic ----
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                TrafficCar c = _active[i];
                // Oncoming cars travel -Z toward player -> relative speed is player.SpeedMs + c.SpeedMs
                float signedCarSpeed = c.IsOncoming ? -c.SpeedMs : c.SpeedMs;
                float relBackSpeed = _player.SpeedMs - signedCarSpeed;

                Vector3 pos = c.CachedTransform.localPosition;
                pos.z -= relBackSpeed * dt;

                // Optional telegraphed lane-change AI (for forward-moving cars between 45m and 165m ahead)
                if (st == GameState.Playing && !c.IsOncoming)
                {
                    UpdateLaneChangeAi(c, ref pos, dt, difficulty);
                }

                c.CachedTransform.localPosition = pos;
                c.TickVisuals(dt);

                if (pos.z < despawnBehindZ || pos.z > spawnZ + 70f)
                {
                    DespawnAt(i);
                }
            }

            // ---- 2. Spawn new traffic ahead ----
            float minGap = Mathf.Lerp(28f, 17f, difficulty);
            float maxGap = Mathf.Lerp(58f, 34f, difficulty);

            for (int lane = 0; lane < 4; lane++)
            {
                _laneCooldownDist[lane] -= _player.SpeedMs * dt;
                if (_laneCooldownDist[lane] <= 0f && _pool.Count > 0)
                {
                    TrySpawnAt(lane, spawnZ);
                    _laneCooldownDist[lane] = Random.Range(minGap, maxGap);
                }
            }
        }

        private void UpdateLaneChangeAi(TrafficCar c, ref Vector3 pos, float dt, float difficulty)
        {
            if (c.CurrentLane != c.TargetLane)
            {
                if (c.IndicatorLeadTime > 0f)
                {
                    c.IndicatorLeadTime -= dt;
                    return;
                }

                float targetX = LaneX[c.TargetLane];
                pos.x = Mathf.MoveTowards(pos.x, targetX, 2.8f * dt);
                if (Mathf.Abs(pos.x - targetX) < 0.02f)
                {
                    pos.x = targetX;
                    c.CurrentLane = c.TargetLane;
                    c.ResetIndicators();
                }
                return;
            }

            c.LaneChangeTimer -= dt;
            if (c.LaneChangeTimer > 0f || pos.z < 52f || pos.z > 165f) return;

            c.LaneChangeTimer = Random.Range(4.5f, 9.0f);
            if (Random.value > (0.20f + difficulty * 0.25f)) return;

            int dir = Random.value < 0.5f ? -1 : 1;
            int candidate = c.CurrentLane + dir;
            bool twoWay = GameManager.CurrentMode == GameMode.TwoWay;
            // Don't cross centerline into oncoming lanes!
            if (candidate < 0 || candidate > 3) return;
            if (twoWay && candidate >= 2) return;

            if (IsLaneClear(candidate, pos.z, 22f))
            {
                c.TargetLane = candidate;
                c.BlinkDirection = dir;
                c.IndicatorLeadTime = 1.05f;
            }
        }

        private void TrySpawnAt(int lane, float zPos)
        {
            if (_pool.Count == 0) return;
            if (!IsLaneClear(lane, zPos, 20f)) return;

            // Fairness guarantee: count how many OTHER lanes already have a car near zPos (+/- 15m).
            // Never block all 4 lanes simultaneously!
            int occupiedOtherLanes = 0;
            for (int l = 0; l < 4; l++)
            {
                if (l == lane) continue;
                if (!IsLaneClear(l, zPos, 15f)) occupiedOtherLanes++;
            }
            if (occupiedOtherLanes >= 3) return;

            TrafficCar c = _pool.Dequeue();
            bool oncoming = (GameManager.CurrentMode == GameMode.TwoWay) && (lane >= 2);

            c.CurrentLane = lane;
            c.TargetLane = lane;
            c.IsOncoming = oncoming;
            c.NearMissAwarded = false;
            c.LaneChangeTimer = Random.Range(2.2f, 6.5f);
            c.ResetIndicators();

            float speedKmh = oncoming
                ? Random.Range(48f, 76f)
                : Random.Range(46f, 88f);
            c.SpeedMs = speedKmh / 3.6f;

            c.SetColor(PaintPalette[Random.Range(0, PaintPalette.Length)]);
            c.CachedTransform.localPosition = new Vector3(LaneX[lane], 0f, zPos);
            c.CachedTransform.localRotation = oncoming ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            c.gameObject.SetActive(true);
            _active.Add(c);
        }

        private bool IsLaneClear(int lane, float zCenter, float minClearanceZ)
        {
            for (int i = 0; i < _active.Count; i++)
            {
                var other = _active[i];
                if (other.CurrentLane != lane && other.TargetLane != lane) continue;
                if (Mathf.Abs(other.CachedTransform.localPosition.z - zCenter) < minClearanceZ)
                    return false;
            }
            return true;
        }

        private void DespawnAt(int index)
        {
            TrafficCar c = _active[index];
            c.ResetIndicators();
            c.gameObject.SetActive(false);
            _pool.Enqueue(c);
            int last = _active.Count - 1;
            _active[index] = _active[last];
            _active.RemoveAt(last);
        }
    }
}

