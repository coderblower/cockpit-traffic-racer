using CockpitRacer.Core;
using CockpitRacer.Data;
using CockpitRacer.Visuals;
using UnityEngine;

namespace CockpitRacer.Gameplay
{
    /// <summary>
    /// Arcade cockpit car controller with automatic S1..S5 transmission, torque-cut shifts,
    /// speedometer & RPM needles, 3D wheel + hands rotation, multi-camera rig, FOV kick, and live mirrors.
    /// </summary>
    public class PlayerCarController : MonoBehaviour
    {
        [Header("Road Limits")]
        [SerializeField] private float roadHalfWidth = 4.95f;

        [Header("Camera Feel")]
        [SerializeField] private float baseFov = 63f;
        [SerializeField] private float maxSpeedFovAdd = 11f;
        [SerializeField] private float nitroFovAdd = 8.5f;
        [SerializeField] private float speedVibration = 0.0045f;

        public CarConfig Config { get; private set; }
        public float SpeedMs { get; private set; }
        public float SpeedKmh => SpeedMs * 3.6f;
        public float EffectiveMaxSpeedKmh { get; private set; } = 165f;
        public int Gear { get; private set; } = 1;
        public float Rpm01 { get; private set; }
        public bool NitroActive { get; private set; }
        public float Nitro01 => _maxNitro > 0f ? Mathf.Clamp01(_nitro / _maxNitro) : 0f;
        public float LateralX => transform.position.x;
        public CameraViewMode CameraMode { get; private set; } = CameraViewMode.Cockpit;
        public bool HeadlightsOn { get; private set; }

        private ISteerInput _input;
        private CockpitVisualRefs _visuals;
        private Camera _mainCam;
        private Transform _camRig;
        private MirrorCamera _rearMirror;
        private MirrorCamera _sideMirror;

        private float _effAccel;
        private float _effSteerSpeed;
        private float _effSteerSmooth;
        private float _maxNitro = 100f;
        private float _effNitroBoost = 1.65f;

        private float _nitro;
        private float _steerVel;
        private float _visualWheelInput;
        private float _shiftCutTimer;
        private float _currentFov;
        private float _traumaShake;

        // Camera anchor presets
        private static readonly Vector3 CockpitCamPos = new Vector3(-0.34f, 1.135f, -0.11f);
        private static readonly Vector3 CockpitCamEuler = new Vector3(2.5f, 0f, 0f);
        private static readonly Vector3 HoodCamPos = new Vector3(0f, 1.06f, 0.72f);
        private static readonly Vector3 HoodCamEuler = new Vector3(3.0f, 0f, 0f);
        private static readonly Vector3 ChaseCamPos = new Vector3(0f, 2.35f, -4.65f);
        private static readonly Vector3 ChaseCamEuler = new Vector3(11.5f, 0f, 0f);

        public void Initialize(ISteerInput input, Camera mainCam)
        {
            _input = input;
            _mainCam = mainCam;

            if (_visuals == null)
            {
                _visuals = ProceduralCockpitBuilder.BuildPlayerCarVisuals(transform);

                // Setup Camera Rig
                var rigGo = new GameObject("PlayerCameraRig");
                _camRig = rigGo.transform;
                _camRig.SetParent(transform, false);

                if (_mainCam != null)
                {
                    _mainCam.transform.SetParent(_camRig, false);
                    _mainCam.transform.localPosition = Vector3.zero;
                    _mainCam.transform.localRotation = Quaternion.identity;
                    _mainCam.nearClipPlane = 0.04f;
                    _mainCam.farClipPlane = 380f;
                    _currentFov = baseFov;
                    _mainCam.fieldOfView = baseFov;
                }

                // Rear Mirror Camera
                var rearGo = new GameObject("RearMirrorCamera");
                rearGo.transform.SetParent(transform, false);
                rearGo.transform.localPosition = new Vector3(0f, 1.28f, -1.55f);
                rearGo.transform.localRotation = Quaternion.Euler(2f, 180f, 0f);
                var rearCam = rearGo.AddComponent<Camera>();
                rearCam.fieldOfView = 46f;
                _rearMirror = rearGo.AddComponent<MirrorCamera>();
                _rearMirror.Setup(rearCam, _visuals.RearMirrorSurface, 256, 128, 2, 0);

                // Left Side Mirror Camera
                var sideGo = new GameObject("SideMirrorCamera");
                sideGo.transform.SetParent(transform, false);
                sideGo.transform.localPosition = new Vector3(-0.95f, 0.95f, 0.20f);
                sideGo.transform.localRotation = Quaternion.Euler(2f, 194f, 0f);
                var sideCam = sideGo.AddComponent<Camera>();
                sideCam.fieldOfView = 42f;
                _sideMirror = sideGo.AddComponent<MirrorCamera>();
                _sideMirror.Setup(sideCam, _visuals.SideMirrorSurface, 192, 128, 2, 1);
            }

            ApplyCameraMode(CameraViewMode.Cockpit);
        }

        public void ApplyCarConfig(CarConfig cfg)
        {
            Config = cfg;
            int eng = SaveService.GetUpgradeLevel(cfg.carId, UpgradeType.Engine);
            int hnd = SaveService.GetUpgradeLevel(cfg.carId, UpgradeType.Handling);
            int nit = SaveService.GetUpgradeLevel(cfg.carId, UpgradeType.Nitro);

            EffectiveMaxSpeedKmh = cfg.GetEffectiveMaxSpeed(eng);
            _effAccel = cfg.GetEffectiveAccel(eng);
            _effSteerSpeed = cfg.GetEffectiveSteerSpeed(hnd);
            _effSteerSmooth = cfg.GetEffectiveSteerSmooth(hnd);
            _maxNitro = cfg.GetEffectiveNitroMax(nit);
            _effNitroBoost = cfg.GetEffectiveNitroBoost(nit);

            ProceduralCockpitBuilder.ApplyCarTheme(_visuals, cfg);
            ResetForRace(idlePreview: GameManager.State == GameState.Menu);
        }

        public void SetMirrorSkyColor(Color skyColor)
        {
            if (_rearMirror != null) _rearMirror.SetSkyColor(skyColor);
            if (_sideMirror != null) _sideMirror.SetSkyColor(skyColor);
        }

        public void RefreshMirrorSetting()
        {
            bool on = SaveService.Data.mirrorsEnabled && CameraMode == CameraViewMode.Cockpit;
            if (_rearMirror != null) _rearMirror.SetMirrorsEnabled(on);
            if (_sideMirror != null) _sideMirror.SetMirrorsEnabled(on);
        }

        public void CycleCameraMode()
        {
            int next = ((int)CameraMode + 1) % 3;
            ApplyCameraMode((CameraViewMode)next);
        }

        public void ApplyCameraMode(CameraViewMode mode)
        {
            CameraMode = mode;
            if (_visuals != null)
            {
                bool cockpit = mode == CameraViewMode.Cockpit;
                _visuals.InteriorRoot.SetActive(cockpit);
                _visuals.ExteriorRoot.SetActive(!cockpit);
            }
            RefreshMirrorSetting();
            UpdateCameraAnchor(0f);
            GameEvents.RaiseCameraMode(mode);
        }

        public void SetHeadlights(bool on)
        {
            HeadlightsOn = on;
            if (_visuals != null && _visuals.Headlights != null)
            {
                for (int i = 0; i < _visuals.Headlights.Length; i++)
                    if (_visuals.Headlights[i] != null) _visuals.Headlights[i].enabled = on;
            }
            GameEvents.RaiseHeadlights(on);
        }

        public void ToggleHeadlights() => SetHeadlights(!HeadlightsOn);

        public void AddCameraTrauma(float amount)
        {
            _traumaShake = Mathf.Clamp01(_traumaShake + amount);
        }

        public void ShowCrashDamage(bool cracked)
        {
            if (_visuals != null && _visuals.GlassCrackOverlay != null)
                _visuals.GlassCrackOverlay.SetActive(cracked && CameraMode == CameraViewMode.Cockpit);
        }

        public void AddNitro(float amount)
        {
            _nitro = Mathf.Clamp(_nitro + amount, 0f, _maxNitro);
            GameEvents.RaiseNitro(Nitro01, NitroActive);
        }

        public void RefillFullNitro() => AddNitro(_maxNitro);

        public void ResetForRace(bool idlePreview)
        {
            transform.position = Vector3.zero;
            transform.rotation = Quaternion.identity;
            _steerVel = 0f;
            _visualWheelInput = 0f;
            _shiftCutTimer = 0f;
            _traumaShake = 0f;
            Gear = 1;
            NitroActive = false;
            _nitro = _maxNitro * 0.65f;
            SpeedMs = idlePreview ? (52f / 3.6f) : (22f / 3.6f);
            ShowCrashDamage(false);
            UpdateGaugesAndWheel(0f);
            GameEvents.RaiseSpeed(Gear, SpeedKmh);
            GameEvents.RaiseNitro(Nitro01, false);
        }

        private void Update()
        {
            if (Config == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0.00001f) return;

            GameState state = GameManager.State;

            // Menu background cruise preview
            if (state == GameState.Menu || state == GameState.Countdown)
            {
                float targetCruiseMs = (state == GameState.Menu ? 56f : 26f) / 3.6f;
                SpeedMs = Mathf.Lerp(SpeedMs, targetCruiseMs, dt * 3f);
                NitroActive = false;
                float gentleSway = state == GameState.Menu ? Mathf.Sin(Time.time * 0.7f) * 0.08f : 0f;
                UpdateTransmission(dt);
                UpdateGaugesAndWheel(gentleSway);
                UpdateCameraFeel(dt);
                return;
            }

            if (state != GameState.Playing)
            {
                // Bleed speed & shake during crash slow-mo
                if (state == GameState.Crashed || state == GameState.TimeUp)
                {
                    SpeedMs = Mathf.MoveTowards(SpeedMs, 0f, 38f * dt);
                    NitroActive = false;
                    UpdateCameraFeel(dt);
                }
                return;
            }

            // ---- 1. Speed, Automatic Gears & Nitro ----
            float normSpeed = Mathf.Clamp01(SpeedKmh / EffectiveMaxSpeedKmh);
            float accel = _effAccel * Config.accelByNormSpeed.Evaluate(normSpeed);

            UpdateTransmission(dt);
            if (_shiftCutTimer > 0f)
            {
                _shiftCutTimer -= dt;
                accel *= 0.22f;
            }

            bool wantNitro = _input != null && _input.Nitro && !(_input.Brake);
            NitroActive = wantNitro && _nitro > 0.5f;
            if (NitroActive)
            {
                accel *= _effNitroBoost;
                _nitro = Mathf.Max(0f, _nitro - Config.nitroDrainPerSec * dt);
            }

            if (_input != null && _input.Brake)
                SpeedMs -= Config.brakeDecel * dt;
            else
                SpeedMs += accel * dt;

            float topSpeedMs = (EffectiveMaxSpeedKmh / 3.6f) * (NitroActive ? Config.nitroTopSpeedMultiplier : 1f);
            SpeedMs = Mathf.Clamp(SpeedMs, 12f / 3.6f, topSpeedMs);

            // ---- 2. Speed-Scaled Lateral Steering ----
            float rawSteer = _input != null ? _input.Steer : 0f;
            float steerSensitivity = Mathf.Lerp(1.0f, 0.54f, normSpeed);
            float desiredLateralVel = rawSteer * _effSteerSpeed * steerSensitivity;
            _steerVel = Mathf.Lerp(_steerVel, desiredLateralVel, dt * _effSteerSmooth);

            Vector3 pos = transform.position;
            pos.x = Mathf.Clamp(pos.x + _steerVel * dt, -roadHalfWidth, roadHalfWidth);
            // Soft boundary bounce neutralization
            if (Mathf.Abs(pos.x) >= roadHalfWidth - 0.01f && Mathf.Sign(_steerVel) == Mathf.Sign(pos.x))
                _steerVel = 0f;
            transform.position = pos;

            // ---- 3. Chassis Roll, Wheel, Needles & Camera ----
            float yawFactor = Mathf.Clamp(_steerVel / Mathf.Max(1f, _effSteerSpeed), -1f, 1f);
            transform.rotation = Quaternion.Euler(NitroActive ? -0.8f : 0f, yawFactor * 4.2f, -yawFactor * 1.8f);

            _visualWheelInput = Mathf.Lerp(_visualWheelInput, rawSteer, dt * 13f);
            UpdateGaugesAndWheel(_visualWheelInput);
            UpdateCameraFeel(dt);

            GameEvents.RaiseSpeed(Gear, SpeedKmh);
            GameEvents.RaiseNitro(Nitro01, NitroActive);
        }

        private void UpdateTransmission(float dt)
        {
            float kmh = SpeedKmh;
            float[] thresholds = Config.gearUpshiftKmh;
            int targetGear = 1;
            for (int i = 1; i < thresholds.Length; i++)
            {
                if (kmh >= thresholds[i]) targetGear = i + 1;
            }
            if (targetGear > Gear)
            {
                Gear = targetGear;
                _shiftCutTimer = 0.16f;
            }
            else if (targetGear < Gear && kmh < thresholds[Gear - 1] - 5f)
            {
                Gear = targetGear;
            }

            float low = thresholds[Mathf.Clamp(Gear - 1, 0, thresholds.Length - 1)];
            float high = (Gear < thresholds.Length) ? thresholds[Gear] : EffectiveMaxSpeedKmh;
            float gearProgress = Mathf.InverseLerp(low * 0.7f, Mathf.Max(low + 15f, high), kmh);
            float shiftDip = _shiftCutTimer > 0f ? 0.22f : 0f;
            Rpm01 = Mathf.Clamp01(0.22f + gearProgress * 0.75f - shiftDip + (NitroActive ? 0.1f : 0f));
        }

        private void UpdateGaugesAndWheel(float wheelSteer)
        {
            if (_visuals == null) return;

            if (_visuals.SteeringWheelPivot != null)
            {
                float wheelDeg = -wheelSteer * Config.maxWheelAngle;
                _visuals.SteeringWheelPivot.localRotation = Quaternion.Euler(-20f, 0f, wheelDeg);
            }

            if (_visuals.SpeedoNeedlePivot != null)
            {
                // Dial sweeps from +135 deg (0 km/h) to -135 deg (220 km/h)
                float speedNorm = Mathf.Clamp01(SpeedKmh / 210f);
                float angleZ = Mathf.Lerp(135f, -135f, speedNorm);
                _visuals.SpeedoNeedlePivot.localRotation = Quaternion.Euler(-12f, 0f, angleZ);
            }

            if (_visuals.RpmNeedlePivot != null)
            {
                float rpmAngleZ = Mathf.Lerp(135f, -135f, Rpm01);
                _visuals.RpmNeedlePivot.localRotation = Quaternion.Euler(-12f, 0f, rpmAngleZ);
            }
        }

        private void UpdateCameraFeel(float dt)
        {
            if (_mainCam == null || _camRig == null) return;

            float speedNorm = Mathf.Clamp01(SpeedKmh / Mathf.Max(1f, EffectiveMaxSpeedKmh));
            float targetFov = baseFov + maxSpeedFovAdd * speedNorm + (NitroActive ? nitroFovAdd : 0f);
            _currentFov = Mathf.Lerp(_currentFov, targetFov, dt * 6.5f);
            _mainCam.fieldOfView = _currentFov;

            _traumaShake = Mathf.MoveTowards(_traumaShake, 0f, dt * 1.8f);
            float vibAmp = speedVibration * speedNorm * (NitroActive ? 2.1f : 1f) + (_traumaShake * _traumaShake * 0.085f);
            UpdateCameraAnchor(vibAmp);
        }

        private void UpdateCameraAnchor(float shakeAmp)
        {
            if (_camRig == null) return;

            Vector3 basePos;
            Vector3 baseEuler;
            switch (CameraMode)
            {
                case CameraViewMode.Hood:
                    basePos = HoodCamPos; baseEuler = HoodCamEuler; break;
                case CameraViewMode.Chase:
                    basePos = ChaseCamPos; baseEuler = ChaseCamEuler; break;
                default:
                    basePos = CockpitCamPos; baseEuler = CockpitCamEuler; break;
            }

            float nx = (Mathf.PerlinNoise(Time.unscaledTime * 21f, 0.3f) - 0.5f) * 2f;
            float ny = (Mathf.PerlinNoise(0.7f, Time.unscaledTime * 25f) - 0.5f) * 2f;
            _camRig.localPosition = basePos + new Vector3(nx, ny, 0f) * shakeAmp;
            _camRig.localRotation = Quaternion.Euler(baseEuler);
        }
    }
}

