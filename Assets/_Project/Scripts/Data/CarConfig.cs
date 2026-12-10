using UnityEngine;

namespace CockpitRacer.Data
{
    [CreateAssetMenu(menuName = "CockpitRacer/Car Config", fileName = "CarConfig_New")]
    public class CarConfig : ScriptableObject
    {
        [Header("Identity & Economy")]
        public string carId = "car_urban_s";
        public string displayName = "URBAN S-TURBO";
        public int unlockCost = 0;

        [Header("Visual Colors")]
        public Color bodyColor = new Color(0.15f, 0.48f, 0.88f);
        public Color accentColor = new Color(0.96f, 0.78f, 0.12f);
        public Color dashboardColor = new Color(0.14f, 0.15f, 0.17f);
        public Color sideMirrorColor = new Color(0.95f, 0.78f, 0.10f); // Iconic yellow mirror cover

        [Header("Speed & Automatic Transmission")]
        public float maxSpeedKmh = 165f;
        public float[] gearUpshiftKmh = new float[] { 0f, 48f, 82f, 118f, 146f };
        public AnimationCurve accelByNormSpeed = new AnimationCurve(
            new Keyframe(0.0f, 1.00f),
            new Keyframe(0.5f, 0.72f),
            new Keyframe(0.85f, 0.38f),
            new Keyframe(1.0f, 0.14f)
        );
        public float baseAccel = 11.5f;
        public float brakeDecel = 30f;

        [Header("Steering & Cockpit Visuals")]
        public float steerSpeed = 8.2f;
        public float steerSmooth = 10f;
        public float maxWheelAngle = 115f;

        [Header("Nitro (N2O)")]
        public float nitroMax = 100f;
        public float nitroDrainPerSec = 24f;
        public float nitroBoostMultiplier = 1.65f;
        public float nitroTopSpeedMultiplier = 1.18f;

        public float GetEffectiveMaxSpeed(int engineLevel) => maxSpeedKmh + engineLevel * 7.5f;
        public float GetEffectiveAccel(int engineLevel) => baseAccel * (1f + engineLevel * 0.07f);
        public float GetEffectiveSteerSpeed(int handlingLevel) => steerSpeed * (1f + handlingLevel * 0.07f);
        public float GetEffectiveSteerSmooth(int handlingLevel) => steerSmooth + handlingLevel * 0.8f;
        public float GetEffectiveNitroMax(int nitroLevel) => nitroMax + nitroLevel * 18f;
        public float GetEffectiveNitroBoost(int nitroLevel) => nitroBoostMultiplier + nitroLevel * 0.08f;

        public static CarConfig CreateRuntimePreset(int index)
        {
            var cfg = CreateInstance<CarConfig>();
            if (index == 0)
            {
                cfg.carId = "car_urban_s";
                cfg.displayName = "URBAN S-TURBO";
                cfg.unlockCost = 0;
                cfg.bodyColor = new Color(0.14f, 0.48f, 0.88f);
                cfg.accentColor = new Color(0.95f, 0.78f, 0.10f);
                cfg.dashboardColor = new Color(0.14f, 0.15f, 0.17f);
                cfg.sideMirrorColor = new Color(0.96f, 0.79f, 0.08f);
                cfg.maxSpeedKmh = 165f;
                cfg.gearUpshiftKmh = new float[] { 0f, 48f, 82f, 118f, 146f };
                cfg.baseAccel = 11.5f;
                cfg.steerSpeed = 8.2f;
                cfg.nitroMax = 100f;
            }
            else if (index == 1)
            {
                cfg.carId = "car_apex_rs";
                cfg.displayName = "APEX RS-200";
                cfg.unlockCost = 450;
                cfg.bodyColor = new Color(0.88f, 0.18f, 0.20f);
                cfg.accentColor = new Color(0.98f, 0.98f, 0.98f);
                cfg.dashboardColor = new Color(0.11f, 0.11f, 0.13f);
                cfg.sideMirrorColor = new Color(0.88f, 0.18f, 0.20f);
                cfg.maxSpeedKmh = 198f;
                cfg.gearUpshiftKmh = new float[] { 0f, 54f, 94f, 136f, 172f };
                cfg.baseAccel = 13.8f;
                cfg.steerSpeed = 9.4f;
                cfg.nitroMax = 120f;
            }
            else
            {
                cfg.carId = "car_phantom_gt";
                cfg.displayName = "PHANTOM GT-R";
                cfg.unlockCost = 1100;
                cfg.bodyColor = new Color(0.10f, 0.78f, 0.52f);
                cfg.accentColor = new Color(0.12f, 0.12f, 0.14f);
                cfg.dashboardColor = new Color(0.09f, 0.10f, 0.12f);
                cfg.sideMirrorColor = new Color(0.10f, 0.78f, 0.52f);
                cfg.maxSpeedKmh = 235f;
                cfg.gearUpshiftKmh = new float[] { 0f, 62f, 108f, 156f, 198f };
                cfg.baseAccel = 16.5f;
                cfg.steerSpeed = 10.6f;
                cfg.nitroMax = 145f;
            }
            return cfg;
        }
    }
}

