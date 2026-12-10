using CockpitRacer.Data;
using UnityEngine;

namespace CockpitRacer.Visuals
{
    public class CockpitVisualRefs
    {
        public GameObject InteriorRoot;
        public GameObject ExteriorRoot;
        public Transform SteeringWheelPivot;
        public Transform SpeedoNeedlePivot;
        public Transform RpmNeedlePivot;
        public Renderer RearMirrorSurface;
        public Renderer SideMirrorSurface;
        public Renderer SideMirrorHousing;
        public Renderer ExteriorBodyRenderer;
        public Renderer HoodRenderer;
        public Renderer DashboardMainRenderer;
        public GameObject GlassCrackOverlay;
        public Light[] Headlights;
        public Renderer[] HeadlightLenses;
    }

    /// <summary>
    /// Constructs a detailed, clean 3D cockpit interior + exterior vehicle from procedural primitives.
    /// Includes dashboard gauges, live speedometer/RPM needles, 3D sport wheel + driver hands,
    /// rear-view & left sport side mirror, A-pillars, windshield, and headlights.
    /// </summary>
    public static class ProceduralCockpitBuilder
    {
        public static CockpitVisualRefs BuildPlayerCarVisuals(Transform root)
        {
            var refs = new CockpitVisualRefs();

            var darkDashMat = MaterialLibrary.CreateUniqueLit("DashMain", new Color(0.13f, 0.14f, 0.16f), 0.35f, 0.05f);
            var darkTrimMat = MaterialLibrary.GetLit("CockpitDarkTrim", new Color(0.08f, 0.085f, 0.10f), 0.45f, 0.15f);
            var pillarMat = MaterialLibrary.GetLit("CockpitPillar", new Color(0.16f, 0.17f, 0.19f), 0.25f, 0.02f);
            var chromeMat = MaterialLibrary.GetLit("CockpitChrome", new Color(0.75f, 0.78f, 0.82f), 0.85f, 0.85f);
            var wheelLeatherMat = MaterialLibrary.GetLit("WheelLeather", new Color(0.10f, 0.10f, 0.12f), 0.40f, 0.05f);
            var redAccentMat = MaterialLibrary.CreateEmissiveUnlit("RedNeedle", new Color(0.98f, 0.20f, 0.18f));
            var orangeNeedleMat = MaterialLibrary.CreateEmissiveUnlit("OrangeNeedle", new Color(1.0f, 0.62f, 0.12f));
            var cyanGlowMat = MaterialLibrary.CreateEmissiveUnlit("ConsoleScreen", new Color(0.09f, 0.52f, 0.68f));
            var skinMat = MaterialLibrary.GetLit("DriverSkin", new Color(0.82f, 0.63f, 0.49f), 0.25f, 0.0f);
            var sleeveMat = MaterialLibrary.GetLit("DriverSleeve", new Color(0.13f, 0.15f, 0.20f), 0.2f, 0.0f);
            var bodyMat = MaterialLibrary.CreateUniqueLit("PlayerBody", new Color(0.15f, 0.48f, 0.88f), 0.78f, 0.25f);
            var sideMirrorCoverMat = MaterialLibrary.CreateUniqueLit("SideMirrorCover", new Color(0.96f, 0.79f, 0.08f), 0.75f, 0.15f);

            // ==================== 1. COCKPIT INTERIOR ====================
            var interior = new GameObject("CockpitInterior");
            interior.transform.SetParent(root, false);
            refs.InteriorRoot = interior;
            refs.DashboardMainRenderer = null;

            // Visible front hood outside windshield (adds strong depth & car-nose reference!)
            var hood = MakePart(PrimitiveType.Cube, "FrontHood", interior.transform,
                new Vector3(0f, 0.77f, 1.32f), new Vector3(3.5f, 0f, 0f), new Vector3(1.56f, 0.08f, 1.45f), bodyMat);
            refs.HoodRenderer = hood.GetComponent<Renderer>();

            // Hood sport creases
            MakePart(PrimitiveType.Cube, "HoodCreaseL", interior.transform,
                new Vector3(-0.42f, 0.80f, 1.28f), new Vector3(3.5f, 2f, 0f), new Vector3(0.06f, 0.04f, 1.30f), bodyMat);
            MakePart(PrimitiveType.Cube, "HoodCreaseR", interior.transform,
                new Vector3(0.42f, 0.80f, 1.28f), new Vector3(3.5f, -2f, 0f), new Vector3(0.06f, 0.04f, 1.30f), bodyMat);

            // Windshield wiper blades at base of windshield
            MakePart(PrimitiveType.Cube, "WiperL", interior.transform,
                new Vector3(-0.26f, 0.84f, 0.66f), new Vector3(0f, -6f, 4f), new Vector3(0.56f, 0.018f, 0.022f), darkTrimMat);
            MakePart(PrimitiveType.Cube, "WiperR", interior.transform,
                new Vector3(0.32f, 0.84f, 0.66f), new Vector3(0f, -6f, 4f), new Vector3(0.54f, 0.018f, 0.022f), darkTrimMat);

            // Main Dashboard Deck
            var dashMain = MakePart(PrimitiveType.Cube, "DashboardDeck", interior.transform,
                new Vector3(0f, 0.72f, 0.46f), new Vector3(-6f, 0f, 0f), new Vector3(1.66f, 0.34f, 0.52f), darkDashMat);
            refs.DashboardMainRenderer = dashMain.GetComponent<Renderer>();

            // Instrument Binnacle Hood above driver gauges (driver seat at x = -0.34)
            MakePart(PrimitiveType.Cylinder, "GaugeHood", interior.transform,
                new Vector3(-0.34f, 0.89f, 0.43f), new Vector3(84f, 0f, 0f), new Vector3(0.44f, 0.14f, 0.24f), darkTrimMat);
            MakePart(PrimitiveType.Cube, "GaugeClusterBack", interior.transform,
                new Vector3(-0.34f, 0.88f, 0.47f), new Vector3(-12f, 0f, 0f), new Vector3(0.40f, 0.19f, 0.03f), darkTrimMat);

            // Analog Speedometer Dial (Left-Center of cluster)
            var speedoMat = MaterialLibrary.CreateEmissiveUnlit("SpeedoFace", Color.white, MaterialLibrary.GetSpeedoTexture());
            MakePart(PrimitiveType.Quad, "SpeedometerDial", interior.transform,
                new Vector3(-0.40f, 0.885f, 0.448f), new Vector3(-12f, 0f, 0f), new Vector3(0.155f, 0.155f, 1f), speedoMat);

            var speedoPivot = new GameObject("SpeedoNeedlePivot").transform;
            speedoPivot.SetParent(interior.transform, false);
            speedoPivot.localPosition = new Vector3(-0.40f, 0.885f, 0.444f);
            speedoPivot.localRotation = Quaternion.Euler(-12f, 0f, 135f);
            MakePart(PrimitiveType.Cube, "Needle", speedoPivot,
                new Vector3(0f, 0.030f, 0f), Vector3.zero, new Vector3(0.006f, 0.062f, 0.004f), redAccentMat);
            MakePart(PrimitiveType.Cylinder, "NeedleCap", speedoPivot,
                Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.018f, 0.004f, 0.018f), chromeMat);
            refs.SpeedoNeedlePivot = speedoPivot;

            // Analog RPM Tachometer Dial (Right of cluster)
            var rpmMat = MaterialLibrary.CreateEmissiveUnlit("RpmFace", Color.white, MaterialLibrary.GetRpmTexture());
            MakePart(PrimitiveType.Quad, "RpmDial", interior.transform,
                new Vector3(-0.245f, 0.882f, 0.448f), new Vector3(-12f, 0f, 0f), new Vector3(0.125f, 0.125f, 1f), rpmMat);

            var rpmPivot = new GameObject("RpmNeedlePivot").transform;
            rpmPivot.SetParent(interior.transform, false);
            rpmPivot.localPosition = new Vector3(-0.245f, 0.882f, 0.444f);
            rpmPivot.localRotation = Quaternion.Euler(-12f, 0f, 135f);
            MakePart(PrimitiveType.Cube, "RpmNeedle", rpmPivot,
                new Vector3(0f, 0.024f, 0f), Vector3.zero, new Vector3(0.005f, 0.050f, 0.004f), orangeNeedleMat);
            refs.RpmNeedlePivot = rpmPivot;

            // Center Console & Infotainment Screen
            MakePart(PrimitiveType.Cube, "CenterConsole", interior.transform,
                new Vector3(0.08f, 0.72f, 0.40f), new Vector3(-14f, -7f, 0f), new Vector3(0.32f, 0.36f, 0.12f), darkTrimMat);
            MakePart(PrimitiveType.Quad, "NavScreen", interior.transform,
                new Vector3(0.08f, 0.86f, 0.34f), new Vector3(-10f, -8f, 0f), new Vector3(0.24f, 0.13f, 1f), cyanGlowMat);
            MakePart(PrimitiveType.Cube, "VentL", interior.transform,
                new Vector3(-0.64f, 0.87f, 0.42f), new Vector3(0f, 12f, 0f), new Vector3(0.11f, 0.06f, 0.05f), darkTrimMat);
            MakePart(PrimitiveType.Cube, "VentCenter", interior.transform,
                new Vector3(0.08f, 0.76f, 0.34f), new Vector3(-12f, -7f, 0f), new Vector3(0.22f, 0.045f, 0.03f), chromeMat);

            // Cabin Door Tops, A-Pillars & Roof Frame
            MakePart(PrimitiveType.Cube, "LeftDoorTop", interior.transform,
                new Vector3(-0.82f, 0.82f, 0.12f), Vector3.zero, new Vector3(0.10f, 0.18f, 1.05f), darkDashMat);
            MakePart(PrimitiveType.Cube, "RightDoorTop", interior.transform,
                new Vector3(0.82f, 0.82f, 0.12f), Vector3.zero, new Vector3(0.10f, 0.18f, 1.05f), darkDashMat);

            MakePart(PrimitiveType.Cube, "LeftAPillar", interior.transform,
                new Vector3(-0.79f, 1.15f, 0.40f), new Vector3(-34f, 0f, -9f), new Vector3(0.085f, 0.68f, 0.09f), pillarMat);
            MakePart(PrimitiveType.Cube, "RightAPillar", interior.transform,
                new Vector3(0.79f, 1.15f, 0.40f), new Vector3(-34f, 0f, 9f), new Vector3(0.085f, 0.68f, 0.09f), pillarMat);
            MakePart(PrimitiveType.Cube, "RoofHeader", interior.transform,
                new Vector3(0f, 1.44f, 0.22f), new Vector3(8f, 0f, 0f), new Vector3(1.62f, 0.08f, 0.34f), pillarMat);
            MakePart(PrimitiveType.Cube, "SunVisorL", interior.transform,
                new Vector3(-0.36f, 1.40f, 0.28f), new Vector3(12f, 0f, 0f), new Vector3(0.42f, 0.02f, 0.14f), darkTrimMat);

            // ==================== 2. 3D STEERING WHEEL + HANDS ====================
            MakePart(PrimitiveType.Cylinder, "SteeringColumn", interior.transform,
                new Vector3(-0.34f, 0.78f, 0.32f), new Vector3(68f, 0f, 0f), new Vector3(0.09f, 0.12f, 0.09f), darkTrimMat);

            var wheelPivot = new GameObject("SteeringWheelPivot").transform;
            wheelPivot.SetParent(interior.transform, false);
            wheelPivot.localPosition = new Vector3(-0.34f, 0.805f, 0.215f);
            wheelPivot.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            refs.SteeringWheelPivot = wheelPivot;

            // Build smooth 18-segment circular wheel rim
            const int rimSegments = 18;
            const float wheelRadius = 0.165f;
            float segLen = 2f * Mathf.PI * wheelRadius / rimSegments * 1.12f;
            for (int i = 0; i < rimSegments; i++)
            {
                float ang = i * (360f / rimSegments);
                float rad = ang * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Sin(rad) * wheelRadius, Mathf.Cos(rad) * wheelRadius, 0f);
                Material segMat = (i == 0) ? redAccentMat : wheelLeatherMat; // Red 12-o'clock center stripe!
                MakePart(PrimitiveType.Cylinder, "Rim_" + i, wheelPivot,
                    pos, new Vector3(0f, 0f, -ang + 90f), new Vector3(0.028f, segLen * 0.5f, 0.028f), segMat);
            }

            // Center hub & 3 sport spokes
            MakePart(PrimitiveType.Cylinder, "WheelHub", wheelPivot,
                Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.095f, 0.018f, 0.095f), darkTrimMat);
            MakePart(PrimitiveType.Cylinder, "WheelBadge", wheelPivot,
                new Vector3(0f, 0f, -0.019f), new Vector3(90f, 0f, 0f), new Vector3(0.036f, 0.004f, 0.036f), chromeMat);
            MakePart(PrimitiveType.Cube, "SpokeLeft", wheelPivot,
                new Vector3(-0.085f, -0.012f, 0.004f), new Vector3(0f, 0f, 8f), new Vector3(0.13f, 0.028f, 0.016f), chromeMat);
            MakePart(PrimitiveType.Cube, "SpokeRight", wheelPivot,
                new Vector3(0.085f, -0.012f, 0.004f), new Vector3(0f, 0f, -8f), new Vector3(0.13f, 0.028f, 0.016f), chromeMat);
            MakePart(PrimitiveType.Cube, "SpokeBottom", wheelPivot,
                new Vector3(0f, -0.088f, 0.004f), Vector3.zero, new Vector3(0.034f, 0.12f, 0.016f), darkTrimMat);

            // Driver Hands & Forearms gripping 9-o'clock and 3-o'clock (rotate cleanly with wheel)
            BuildDriverHand(wheelPivot, isLeft: true, wheelRadius, skinMat, sleeveMat);
            BuildDriverHand(wheelPivot, isLeft: false, wheelRadius, skinMat, sleeveMat);

            // ==================== 3. LIVE REAR & SIDE MIRRORS ====================
            // Top-Right Interior Rear-View Mirror (just like the reference video!)
            MakePart(PrimitiveType.Cylinder, "RearMirrorStem", interior.transform,
                new Vector3(0.13f, 1.39f, 0.33f), new Vector3(-25f, 0f, 0f), new Vector3(0.018f, 0.045f, 0.018f), darkTrimMat);
            MakePart(PrimitiveType.Cube, "RearMirrorFrame", interior.transform,
                new Vector3(0.13f, 1.335f, 0.32f), new Vector3(3f, 10f, 0f), new Vector3(0.27f, 0.078f, 0.022f), darkTrimMat);
            var rearSurface = MakePart(PrimitiveType.Quad, "RearMirrorSurface", interior.transform,
                new Vector3(0.128f, 1.335f, 0.308f), new Vector3(3f, 10f, 0f), new Vector3(0.252f, 0.064f, 1f), darkTrimMat);
            refs.RearMirrorSurface = rearSurface.GetComponent<Renderer>();

            // Left Exterior Sport Side Mirror (yellow housing visible outside left window!)
            MakePart(PrimitiveType.Cube, "SideMirrorArm", interior.transform,
                new Vector3(-0.85f, 0.90f, 0.42f), new Vector3(0f, 15f, 10f), new Vector3(0.12f, 0.032f, 0.04f), darkTrimMat);
            var sideHousing = MakePart(PrimitiveType.Cube, "SideMirrorHousing", interior.transform,
                new Vector3(-0.935f, 0.945f, 0.43f), new Vector3(2f, -18f, 0f), new Vector3(0.165f, 0.105f, 0.065f), sideMirrorCoverMat);
            refs.SideMirrorHousing = sideHousing.GetComponent<Renderer>();
            var sideSurface = MakePart(PrimitiveType.Quad, "SideMirrorSurface", interior.transform,
                new Vector3(-0.925f, 0.945f, 0.395f), new Vector3(2f, -18f, 0f), new Vector3(0.145f, 0.086f, 1f), darkTrimMat);
            refs.SideMirrorSurface = sideSurface.GetComponent<Renderer>();

            // Cracked Windshield Overlay (hidden until crash)
            var crackMat = MaterialLibrary.CreateTransparentUnlit("WindshieldCrack", Color.white, MaterialLibrary.GetGlassCrackTexture());
            var crackObj = MakePart(PrimitiveType.Quad, "GlassCrackOverlay", interior.transform,
                new Vector3(-0.22f, 1.13f, 0.36f), Vector3.zero, new Vector3(1.15f, 0.65f, 1f), crackMat);
            crackObj.SetActive(false);
            refs.GlassCrackOverlay = crackObj;

            // ==================== 4. EXTERIOR BODY (FOR HOOD / CHASE CAMERA) ====================
            var exterior = new GameObject("ExteriorChassis");
            exterior.transform.SetParent(root, false);
            refs.ExteriorRoot = exterior;

            var chassis = MakePart(PrimitiveType.Cube, "BodyLower", exterior.transform,
                new Vector3(0f, 0.46f, 0.1f), Vector3.zero, new Vector3(1.78f, 0.50f, 4.15f), bodyMat);
            refs.ExteriorBodyRenderer = chassis.GetComponent<Renderer>();
            MakePart(PrimitiveType.Cube, "BodyCabin", exterior.transform,
                new Vector3(0f, 0.92f, -0.15f), Vector3.zero, new Vector3(1.52f, 0.48f, 2.05f), darkTrimMat);
            MakePart(PrimitiveType.Cube, "RearSpoiler", exterior.transform,
                new Vector3(0f, 0.82f, -1.90f), new Vector3(8f, 0f, 0f), new Vector3(1.62f, 0.05f, 0.24f), darkTrimMat);

            var tailRed = MaterialLibrary.CreateEmissiveUnlit("PlayerTaillight", new Color(1.0f, 0.12f, 0.12f));
            MakePart(PrimitiveType.Cube, "TailL", exterior.transform,
                new Vector3(-0.62f, 0.56f, -1.98f), Vector3.zero, new Vector3(0.38f, 0.12f, 0.05f), tailRed);
            MakePart(PrimitiveType.Cube, "TailR", exterior.transform,
                new Vector3(0.62f, 0.56f, -1.98f), Vector3.zero, new Vector3(0.38f, 0.12f, 0.05f), tailRed);

            var wheelMat = MaterialLibrary.GetLit("TireRubber", new Color(0.08f, 0.08f, 0.09f), 0.2f, 0.0f);
            Vector3[] wheelOffsets =
            {
                new Vector3(-0.88f, 0.33f, 1.32f),
                new Vector3(0.88f, 0.33f, 1.32f),
                new Vector3(-0.88f, 0.33f, -1.25f),
                new Vector3(0.88f, 0.33f, -1.25f)
            };
            for (int i = 0; i < wheelOffsets.Length; i++)
            {
                MakePart(PrimitiveType.Cylinder, "Wheel_" + i, exterior.transform,
                    wheelOffsets[i], new Vector3(0f, 0f, 90f), new Vector3(0.64f, 0.12f, 0.64f), wheelMat);
            }
            exterior.SetActive(false);

            // ==================== 5. DUAL HEADLIGHTS ====================
            var hlMat = MaterialLibrary.CreateEmissiveUnlit("HeadlightLens", new Color(1.0f, 0.98f, 0.88f));
            refs.Headlights = new Light[2];
            refs.HeadlightLenses = new Renderer[2];
            float[] hlX = { -0.62f, 0.62f };
            for (int i = 0; i < 2; i++)
            {
                var hlGo = new GameObject("Headlight_" + i);
                hlGo.transform.SetParent(root, false);
                hlGo.transform.localPosition = new Vector3(hlX[i], 0.64f, 2.15f);
                hlGo.transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
                var light = hlGo.AddComponent<Light>();
                light.type = LightType.Spot;
                light.range = 85f;
                light.spotAngle = 54f;
                light.intensity = 3.2f;
                light.color = new Color(1.0f, 0.97f, 0.88f);
                light.shadows = LightShadows.None;
                refs.Headlights[i] = light;

                var lens = MakePart(PrimitiveType.Cube, "HeadlightLens_" + i, exterior.transform,
                    new Vector3(hlX[i], 0.58f, 2.18f), Vector3.zero, new Vector3(0.30f, 0.10f, 0.05f), hlMat);
                refs.HeadlightLenses[i] = lens.GetComponent<Renderer>();
            }

            return refs;
        }

        public static void ApplyCarTheme(CockpitVisualRefs refs, CarConfig cfg)
        {
            if (refs == null || cfg == null) return;
            if (refs.HoodRenderer != null) MaterialLibrary.SetColor(refs.HoodRenderer.sharedMaterial, cfg.bodyColor);
            if (refs.ExteriorBodyRenderer != null) MaterialLibrary.SetColor(refs.ExteriorBodyRenderer.sharedMaterial, cfg.bodyColor);
            if (refs.SideMirrorHousing != null) MaterialLibrary.SetColor(refs.SideMirrorHousing.sharedMaterial, cfg.sideMirrorColor);
            if (refs.DashboardMainRenderer != null) MaterialLibrary.SetColor(refs.DashboardMainRenderer.sharedMaterial, cfg.dashboardColor);
        }

        private static void BuildDriverHand(Transform wheelPivot, bool isLeft, float radius, Material skinMat, Material sleeveMat)
        {
            float sign = isLeft ? -1f : 1f;
            var grip = new GameObject(isLeft ? "LeftHandGrip" : "RightHandGrip").transform;
            grip.SetParent(wheelPivot, false);
            grip.localPosition = new Vector3(sign * radius, 0.01f, -0.012f);

            // Palm & fingers wrapped around rim
            MakePart(PrimitiveType.Sphere, "HandPalm", grip,
                Vector3.zero, Vector3.zero, new Vector3(0.055f, 0.068f, 0.048f), skinMat);
            MakePart(PrimitiveType.Capsule, "Thumb", grip,
                new Vector3(-sign * 0.024f, 0.022f, -0.010f), new Vector3(0f, 0f, -sign * 32f), new Vector3(0.020f, 0.022f, 0.020f), skinMat);

            // Forearm extending down-back toward driver shoulders
            MakePart(PrimitiveType.Capsule, "ForearmSleeve", grip,
                new Vector3(sign * 0.032f, -0.105f, -0.135f), new Vector3(52f, 0f, sign * 12f), new Vector3(0.062f, 0.13f, 0.062f), sleeveMat);
        }

        private static GameObject MakePart(PrimitiveType type, string name, Transform parent,
            Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return go;
        }
    }
}

