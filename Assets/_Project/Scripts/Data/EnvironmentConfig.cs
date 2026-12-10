using UnityEngine;

namespace CockpitRacer.Data
{
    [CreateAssetMenu(menuName = "CockpitRacer/Environment Config", fileName = "EnvConfig_New")]
    public class EnvironmentConfig : ScriptableObject
    {
        public string envId = "bridge_day";
        public string displayName = "GOLDEN BRIDGE (DAY)";
        public int unlockCost = 0;

        [Header("Atmosphere & Lighting")]
        public Color skyColor = new Color(0.36f, 0.63f, 0.92f);
        public Color fogColor = new Color(0.62f, 0.78f, 0.94f);
        public float fogStart = 110f;
        public float fogEnd = 340f;
        public Color sunColor = new Color(1.0f, 0.96f, 0.88f);
        public float sunIntensity = 1.35f;
        public Vector3 sunEuler = new Vector3(36f, -28f, 0f);
        public Color ambientColor = new Color(0.46f, 0.52f, 0.60f);

        [Header("Bridge & Road Colors")]
        public Color waterColor = new Color(0.11f, 0.36f, 0.58f);
        public Color bridgeTowerColor = new Color(0.80f, 0.22f, 0.18f);
        public Color roadColor = new Color(0.19f, 0.20f, 0.22f);
        public bool isNight = false;

        public static EnvironmentConfig CreateRuntimePreset(int index)
        {
            var env = CreateInstance<EnvironmentConfig>();
            if (index == 0)
            {
                env.envId = "bridge_day";
                env.displayName = "SUSPENSION BRIDGE (DAY)";
                env.unlockCost = 0;
                env.skyColor = new Color(0.35f, 0.63f, 0.93f);
                env.fogColor = new Color(0.64f, 0.80f, 0.96f);
                env.fogStart = 115f;
                env.fogEnd = 350f;
                env.sunColor = new Color(1.0f, 0.96f, 0.88f);
                env.sunIntensity = 1.4f;
                env.sunEuler = new Vector3(36f, -25f, 0f);
                env.ambientColor = new Color(0.48f, 0.54f, 0.62f);
                env.waterColor = new Color(0.10f, 0.38f, 0.62f);
                env.bridgeTowerColor = new Color(0.80f, 0.22f, 0.17f);
                env.roadColor = new Color(0.20f, 0.21f, 0.23f);
                env.isNight = false;
            }
            else if (index == 1)
            {
                env.envId = "bridge_sunset";
                env.displayName = "SUNSET BAY BRIDGE";
                env.unlockCost = 0;
                env.skyColor = new Color(0.92f, 0.48f, 0.28f);
                env.fogColor = new Color(0.95f, 0.62f, 0.38f);
                env.fogStart = 100f;
                env.fogEnd = 330f;
                env.sunColor = new Color(1.0f, 0.72f, 0.42f);
                env.sunIntensity = 1.25f;
                env.sunEuler = new Vector3(16f, -18f, 0f);
                env.ambientColor = new Color(0.55f, 0.38f, 0.34f);
                env.waterColor = new Color(0.22f, 0.28f, 0.44f);
                env.bridgeTowerColor = new Color(0.72f, 0.18f, 0.15f);
                env.roadColor = new Color(0.18f, 0.17f, 0.20f);
                env.isNight = false;
            }
            else
            {
                env.envId = "bridge_night";
                env.displayName = "MIDNIGHT NEON BRIDGE";
                env.unlockCost = 300;
                env.skyColor = new Color(0.04f, 0.06f, 0.13f);
                env.fogColor = new Color(0.06f, 0.09f, 0.18f);
                env.fogStart = 85f;
                env.fogEnd = 290f;
                env.sunColor = new Color(0.42f, 0.52f, 0.78f);
                env.sunIntensity = 0.32f;
                env.sunEuler = new Vector3(48f, 25f, 0f);
                env.ambientColor = new Color(0.14f, 0.17f, 0.26f);
                env.waterColor = new Color(0.03f, 0.06f, 0.12f);
                env.bridgeTowerColor = new Color(0.58f, 0.15f, 0.14f);
                env.roadColor = new Color(0.12f, 0.13f, 0.16f);
                env.isNight = true;
            }
            return env;
        }
    }
}

