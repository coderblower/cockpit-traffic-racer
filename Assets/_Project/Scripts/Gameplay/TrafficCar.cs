using CockpitRacer.Visuals;
using UnityEngine;

namespace CockpitRacer.Gameplay
{
    public enum TrafficArchetype
    {
        Hatchback = 0,
        Sedan = 1,
        Suv = 2,
        BoxTruck = 3
    }

    /// <summary>
    /// Pooled AI traffic vehicle with stylized 3D mesh, wheels, headlights, taillights,
    /// and blinking amber lane-change indicators.
    /// </summary>
    public class TrafficCar : MonoBehaviour
    {
        public Transform CachedTransform { get; private set; }
        public int CurrentLane;
        public int TargetLane;
        public float SpeedMs;
        public bool IsOncoming;
        public bool NearMissAwarded;
        public float HalfWidth = 0.88f;
        public float HalfLength = 2.05f;

        public float LaneChangeTimer;
        public float IndicatorLeadTime;
        public int BlinkDirection; // -1 left, 0 none, +1 right

        private Renderer _bodyRenderer;
        private GameObject _leftIndicator;
        private GameObject _rightIndicator;
        private GameObject _headlightsGroup;
        private float _blinkClock;

        public static TrafficCar CreatePooledVehicle(Transform parent, TrafficArchetype archetype, Color paintColor, int index)
        {
            var root = new GameObject($"Traffic_{archetype}_{index}");
            root.transform.SetParent(parent, false);
            var tc = root.AddComponent<TrafficCar>();
            tc.CachedTransform = root.transform;
            tc.BuildVisuals(archetype, paintColor);
            root.SetActive(false);
            return tc;
        }

        private void BuildVisuals(TrafficArchetype archetype, Color paintColor)
        {
            var bodyMat = MaterialLibrary.CreateUniqueLit("TrafficBody", paintColor, 0.72f, 0.2f);
            var glassMat = MaterialLibrary.GetLit("TrafficGlass", new Color(0.10f, 0.13f, 0.17f), 0.85f, 0.1f);
            var trimMat = MaterialLibrary.GetLit("TrafficTrim", new Color(0.12f, 0.12f, 0.14f), 0.3f, 0.1f);
            var tireMat = MaterialLibrary.GetLit("TrafficTire", new Color(0.07f, 0.07f, 0.08f), 0.15f, 0.0f);
            var tailMat = MaterialLibrary.CreateEmissiveUnlit("TrafficTail", new Color(1.0f, 0.12f, 0.10f));
            var headMat = MaterialLibrary.CreateEmissiveUnlit("TrafficHead", new Color(1.0f, 0.97f, 0.85f));
            var amberMat = MaterialLibrary.CreateEmissiveUnlit("TrafficAmber", new Color(1.0f, 0.65f, 0.05f));

            float length = 4.1f;
            float width = 1.76f;
            float bodyH = 0.56f;
            float cabinH = 0.50f;
            float cabinL = 2.0f;
            float cabinZ = -0.15f;

            switch (archetype)
            {
                case TrafficArchetype.Hatchback:
                    length = 3.65f; width = 1.70f; bodyH = 0.54f; cabinH = 0.52f; cabinL = 2.05f; cabinZ = -0.28f;
                    break;
                case TrafficArchetype.Suv:
                    length = 4.45f; width = 1.88f; bodyH = 0.68f; cabinH = 0.58f; cabinL = 2.65f; cabinZ = -0.22f;
                    break;
                case TrafficArchetype.BoxTruck:
                    length = 5.60f; width = 2.05f; bodyH = 0.72f; cabinH = 1.45f; cabinL = 3.85f; cabinZ = -0.65f;
                    break;
            }

            HalfWidth = width * 0.48f;
            HalfLength = length * 0.48f;

            var lower = MakePart(PrimitiveType.Cube, "LowerChassis", transform,
                new Vector3(0f, 0.30f + bodyH * 0.5f, 0f), new Vector3(width, bodyH, length), bodyMat);
            _bodyRenderer = lower.GetComponent<Renderer>();

            if (archetype == TrafficArchetype.BoxTruck)
            {
                var cargoMat = MaterialLibrary.GetLit("TruckCargo", new Color(0.88f, 0.90f, 0.92f), 0.35f, 0.05f);
                MakePart(PrimitiveType.Cube, "CargoBox", transform,
                    new Vector3(0f, 0.65f + cabinH * 0.5f, cabinZ), new Vector3(width * 0.98f, cabinH, cabinL), cargoMat);
                MakePart(PrimitiveType.Cube, "TruckCab", transform,
                    new Vector3(0f, 1.05f, length * 0.33f), new Vector3(width * 0.92f, 0.95f, 1.35f), bodyMat);
                MakePart(PrimitiveType.Cube, "CabWindshield", transform,
                    new Vector3(0f, 1.18f, length * 0.35f), new Vector3(width * 0.84f, 0.52f, 1.38f), glassMat);
            }
            else
            {
                MakePart(PrimitiveType.Cube, "CabinTop", transform,
                    new Vector3(0f, 0.30f + bodyH + cabinH * 0.45f, cabinZ), new Vector3(width * 0.84f, cabinH, cabinL), bodyMat);
                MakePart(PrimitiveType.Cube, "CabinWindows", transform,
                    new Vector3(0f, 0.30f + bodyH + cabinH * 0.44f, cabinZ), new Vector3(width * 0.86f, cabinH * 0.76f, cabinL * 0.92f), glassMat);
            }

            // Bumpers
            MakePart(PrimitiveType.Cube, "RearBumper", transform,
                new Vector3(0f, 0.34f, -length * 0.50f), new Vector3(width * 0.96f, 0.18f, 0.08f), trimMat);
            MakePart(PrimitiveType.Cube, "FrontBumper", transform,
                new Vector3(0f, 0.34f, length * 0.50f), new Vector3(width * 0.96f, 0.18f, 0.08f), trimMat);

            // Red Taillights
            float lightX = width * 0.35f;
            float rearZ = -length * 0.505f;
            MakePart(PrimitiveType.Cube, "TaillightL", transform,
                new Vector3(-lightX, 0.62f, rearZ), new Vector3(0.32f, 0.13f, 0.04f), tailMat);
            MakePart(PrimitiveType.Cube, "TaillightR", transform,
                new Vector3(lightX, 0.62f, rearZ), new Vector3(0.32f, 0.13f, 0.04f), tailMat);

            // Amber Turn Indicators (rear + front)
            _leftIndicator = new GameObject("LeftIndicator");
            _leftIndicator.transform.SetParent(transform, false);
            MakePart(PrimitiveType.Cube, "IndRL", _leftIndicator.transform,
                new Vector3(-width * 0.45f, 0.62f, rearZ - 0.005f), new Vector3(0.11f, 0.12f, 0.05f), amberMat);
            MakePart(PrimitiveType.Cube, "IndFL", _leftIndicator.transform,
                new Vector3(-width * 0.45f, 0.58f, length * 0.505f), new Vector3(0.11f, 0.12f, 0.05f), amberMat);
            _leftIndicator.SetActive(false);

            _rightIndicator = new GameObject("RightIndicator");
            _rightIndicator.transform.SetParent(transform, false);
            MakePart(PrimitiveType.Cube, "IndRR", _rightIndicator.transform,
                new Vector3(width * 0.45f, 0.62f, rearZ - 0.005f), new Vector3(0.11f, 0.12f, 0.05f), amberMat);
            MakePart(PrimitiveType.Cube, "IndFR", _rightIndicator.transform,
                new Vector3(width * 0.45f, 0.58f, length * 0.505f), new Vector3(0.11f, 0.12f, 0.05f), amberMat);
            _rightIndicator.SetActive(false);

            // Front Headlights
            _headlightsGroup = new GameObject("Headlights");
            _headlightsGroup.transform.SetParent(transform, false);
            MakePart(PrimitiveType.Cube, "HeadL", _headlightsGroup.transform,
                new Vector3(-lightX, 0.58f, length * 0.505f), new Vector3(0.30f, 0.12f, 0.04f), headMat);
            MakePart(PrimitiveType.Cube, "HeadR", _headlightsGroup.transform,
                new Vector3(lightX, 0.58f, length * 0.505f), new Vector3(0.30f, 0.12f, 0.04f), headMat);

            // 4 Wheels
            float wx = width * 0.48f;
            float wz = length * 0.32f;
            Vector3[] wPos =
            {
                new Vector3(-wx, 0.31f, wz), new Vector3(wx, 0.31f, wz),
                new Vector3(-wx, 0.31f, -wz), new Vector3(wx, 0.31f, -wz)
            };
            for (int i = 0; i < 4; i++)
            {
                var w = MakePart(PrimitiveType.Cylinder, "Wheel_" + i, transform, wPos[i], new Vector3(0.60f, 0.11f, 0.60f), tireMat);
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
        }

        public void SetColor(Color c)
        {
            if (_bodyRenderer != null) MaterialLibrary.SetColor(_bodyRenderer.sharedMaterial, c);
        }

        public void ResetIndicators()
        {
            BlinkDirection = 0;
            IndicatorLeadTime = 0f;
            if (_leftIndicator != null) _leftIndicator.SetActive(false);
            if (_rightIndicator != null) _rightIndicator.SetActive(false);
        }

        public void TickVisuals(float dt)
        {
            if (BlinkDirection == 0)
            {
                if (_leftIndicator.activeSelf) _leftIndicator.SetActive(false);
                if (_rightIndicator.activeSelf) _rightIndicator.SetActive(false);
                return;
            }

            _blinkClock += dt;
            bool blinkOn = ((int)(_blinkClock * 5.5f) % 2) == 0;
            if (BlinkDirection < 0)
            {
                _leftIndicator.SetActive(blinkOn);
                _rightIndicator.SetActive(false);
            }
            else
            {
                _rightIndicator.SetActive(blinkOn);
                _leftIndicator.SetActive(false);
            }
        }

        private static GameObject MakePart(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }
    }
}

