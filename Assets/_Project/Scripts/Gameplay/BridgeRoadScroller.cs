using System.Collections.Generic;
using CockpitRacer.Core;
using CockpitRacer.Data;
using CockpitRacer.Visuals;
using UnityEngine;

namespace CockpitRacer.Gameplay
{
    /// <summary>
    /// Endless tile-recycling 4-lane suspension bridge & atmosphere controller.
    /// Player stays at Z=0 (zero float precision drift); road tiles & monumental suspension towers scroll -Z.
    /// </summary>
    public class BridgeRoadScroller : MonoBehaviour
    {
        [SerializeField] private int tileCount = 9;
        [SerializeField] private float tileLength = 50f;
        [SerializeField] private int towerSpanCount = 3;
        [SerializeField] private float towerSpacing = 165f;

        public float DistanceKm { get; private set; }
        public EnvironmentConfig CurrentEnv { get; private set; }

        private PlayerCarController _player;
        private Light _sunLight;
        private Camera _mainCam;

        private readonly List<Transform> _tiles = new List<Transform>();
        private readonly List<Transform> _towerSpans = new List<Transform>();
        private readonly List<Renderer> _towerRenderers = new List<Renderer>();
        private readonly List<Renderer> _lampBulbs = new List<Renderer>();

        private Material _roadMat;
        private Material _waterMat;
        private Material _towerMat;
        private Material _lampBulbMat;
        private GameObject _sunOrb;

        public void Initialize(PlayerCarController player, Camera mainCam, Light sunLight)
        {
            _player = player;
            _mainCam = mainCam;
            _sunLight = sunLight;

            if (_tiles.Count > 0) return;

            _roadMat = MaterialLibrary.CreateUniqueLit("HighwayAsphalt", Color.white, 0.28f, 0.02f);
            MaterialLibrary.SetTexture(_roadMat, MaterialLibrary.GetRoadTexture());
            MaterialLibrary.SetTextureScaleOffset(_roadMat, new Vector2(1f, 3.0f), Vector2.zero);

            _waterMat = MaterialLibrary.CreateUniqueLit("BayWater", new Color(0.10f, 0.38f, 0.62f), 0.82f, 0.15f);
            _towerMat = MaterialLibrary.CreateUniqueLit("BridgeRedSteel", new Color(0.80f, 0.22f, 0.17f), 0.45f, 0.35f);
            _lampBulbMat = MaterialLibrary.CreateEmissiveUnlit("StreetLampBulb", new Color(1.0f, 0.92f, 0.72f));

            var concreteMat = MaterialLibrary.GetLit("BridgeConcrete", new Color(0.62f, 0.64f, 0.67f), 0.2f, 0.0f);
            var steelMat = MaterialLibrary.GetLit("BridgeSteel", new Color(0.36f, 0.39f, 0.44f), 0.55f, 0.5f);
            var cableMat = MaterialLibrary.GetLit("SuspensionCable", new Color(0.26f, 0.28f, 0.31f), 0.5f, 0.6f);
            var jointMat = MaterialLibrary.GetLit("ExpansionJoint", new Color(0.12f, 0.12f, 0.14f), 0.3f, 0.4f);

            // Bay water plane beneath bridge
            MakeBlock(PrimitiveType.Cube, "BayWaterPlane", transform,
                new Vector3(0f, -16f, 140f), Vector3.zero, new Vector3(900f, 1f, 700f), _waterMat);

            // Sun / Moon Orb in the sky
            var sunMat = MaterialLibrary.CreateEmissiveUnlit("SkySunOrb", new Color(1f, 0.96f, 0.82f));
            _sunOrb = MakeBlock(PrimitiveType.Sphere, "SunOrb", transform,
                new Vector3(-95f, 110f, 340f), Vector3.zero, new Vector3(26f, 26f, 26f), sunMat);

            // Build 9 recycled 50m highway deck tiles (z = -100 .. +300)
            for (int i = 0; i < tileCount; i++)
            {
                var tile = new GameObject("BridgeTile_" + i).transform;
                tile.SetParent(transform, false);
                tile.localPosition = new Vector3(0f, 0f, (i - 2) * tileLength);

                // Road surface (12.4m wide 4-lane highway; top at y = 0)
                MakeBlock(PrimitiveType.Cube, "RoadSurface", tile,
                    new Vector3(0f, -0.15f, 0f), Vector3.zero, new Vector3(12.4f, 0.30f, tileLength), _roadMat);

                // Under-deck steel box girder
                MakeBlock(PrimitiveType.Cube, "DeckGirder", tile,
                    new Vector3(0f, -0.85f, 0f), Vector3.zero, new Vector3(14.2f, 1.1f, tileLength), steelMat);

                // Expansion joint strip
                MakeBlock(PrimitiveType.Cube, "ExpansionJoint", tile,
                    new Vector3(0f, 0.006f, -tileLength * 0.5f + 0.3f), Vector3.zero, new Vector3(12.4f, 0.012f, 0.25f), jointMat);

                // Left & Right Concrete Jersey Barriers + Steel Guardrails
                float[] sides = { -1f, 1f };
                for (int s = 0; s < 2; s++)
                {
                    float sx = sides[s];
                    MakeBlock(PrimitiveType.Cube, "Barrier_" + s, tile,
                        new Vector3(sx * 6.45f, 0.42f, 0f), Vector3.zero, new Vector3(0.55f, 0.85f, tileLength), concreteMat);
                    MakeBlock(PrimitiveType.Cube, "TopRail_" + s, tile,
                        new Vector3(sx * 6.45f, 1.04f, 0f), Vector3.zero, new Vector3(0.14f, 0.14f, tileLength), steelMat);

                    // Streetlight pole + overhanging arm + glowing fixture
                    float poleZ = -tileLength * 0.25f;
                    MakeBlock(PrimitiveType.Cylinder, "LampPole_" + s, tile,
                        new Vector3(sx * 6.75f, 3.8f, poleZ), Vector3.zero, new Vector3(0.14f, 3.4f, 0.14f), steelMat);
                    MakeBlock(PrimitiveType.Cube, "LampArm_" + s, tile,
                        new Vector3(sx * 5.85f, 7.15f, poleZ), new Vector3(0f, 0f, -sx * 8f), new Vector3(1.9f, 0.10f, 0.12f), steelMat);
                    var bulb = MakeBlock(PrimitiveType.Cube, "LampFixture_" + s, tile,
                        new Vector3(sx * 5.05f, 7.02f, poleZ), Vector3.zero, new Vector3(0.45f, 0.08f, 0.22f), _lampBulbMat);
                    _lampBulbs.Add(bulb.GetComponent<Renderer>());
                }

                _tiles.Add(tile);
            }

            // Build 3 monumental Suspension Bridge Tower + Catenary Cable spans (165m each = 495m loop)
            for (int i = 0; i < towerSpanCount; i++)
            {
                var span = new GameObject("SuspensionSpan_" + i).transform;
                span.SetParent(transform, false);
                span.localPosition = new Vector3(0f, 0f, i * towerSpacing + 40f);
                BuildSuspensionTowerSpan(span, _towerMat, concreteMat, cableMat);
                _towerSpans.Add(span);
            }
        }

        private void BuildSuspensionTowerSpan(Transform span, Material towerMat, Material pierMat, Material cableMat)
        {
            // Concrete water pier foundation
            MakeBlock(PrimitiveType.Cube, "ConcretePier", span,
                new Vector3(0f, -9.5f, 0f), Vector3.zero, new Vector3(22f, 15f, 6.5f), pierMat);

            // Twin soaring red bridge tower legs (46m tall!)
            float[] legX = { -7.8f, 7.8f };
            for (int i = 0; i < 2; i++)
            {
                var leg = MakeBlock(PrimitiveType.Cube, "TowerLeg_" + i, span,
                    new Vector3(legX[i], 20f, 0f), Vector3.zero, new Vector3(2.3f, 46f, 2.8f), towerMat);
                _towerRenderers.Add(leg.GetComponent<Renderer>());
            }

            // 3 Horizontal Cross-Struts forming iconic H-Frame Suspension Pylon
            float[] beamY = { 13.5f, 27.5f, 40.5f };
            for (int b = 0; b < beamY.Length; b++)
            {
                var beam = MakeBlock(PrimitiveType.Cube, "TowerCrossBeam_" + b, span,
                    new Vector3(0f, beamY[b], 0f), Vector3.zero, new Vector3(17.8f, 2.4f, 2.2f), towerMat);
                _towerRenderers.Add(beam.GetComponent<Renderer>());
            }

            // Sweeping Catenary Main Cables + Vertical Suspender Cables along the 165m span
            const int segments = 10;
            float halfSpan = towerSpacing * 0.5f;
            float segStep = towerSpacing / segments;

            for (int side = 0; side < 2; side++)
            {
                float cx = legX[side];
                for (int s = 0; s < segments; s++)
                {
                    float z0 = -halfSpan + s * segStep;
                    float z1 = z0 + segStep;
                    // Parabolic catenary curve: highest (42.5m) at z=0 tower, dipping to 7.5m at mid-span (+/- halfSpan)
                    float n0 = z0 / halfSpan; // -1..1
                    float n1 = z1 / halfSpan;
                    // Peak at tower (z=0): y = 7.5 + 35 * (1 - |n|)^1.65
                    float y0 = 6.5f + 36f * Mathf.Pow(1f - Mathf.Min(1f, Mathf.Abs(n0)), 1.55f);
                    float y1 = 6.5f + 36f * Mathf.Pow(1f - Mathf.Min(1f, Mathf.Abs(n1)), 1.55f);

                    Vector3 p0 = new Vector3(cx, y0, z0);
                    Vector3 p1 = new Vector3(cx, y1, z1);
                    Vector3 mid = (p0 + p1) * 0.5f;
                    Vector3 dir = p1 - p0;
                    float len = dir.magnitude;

                    var mainCable = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    mainCable.name = $"MainCable_{side}_{s}";
                    DestroyColliderSafe(mainCable);
                    mainCable.transform.SetParent(span, false);
                    mainCable.transform.localPosition = mid;
                    mainCable.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
                    mainCable.transform.localScale = new Vector3(0.36f, len * 0.5f, 0.36f);
                    mainCable.GetComponent<Renderer>().sharedMaterial = cableMat;

                    // Vertical suspender hanger cable dropping to bridge deck
                    float suspH = mid.y - 1.0f;
                    if (suspH > 1.5f && Mathf.Abs(mid.z) > 4f)
                    {
                        MakeBlock(PrimitiveType.Cylinder, $"Suspender_{side}_{s}", span,
                            new Vector3(cx, 1.0f + suspH * 0.5f, mid.z), Vector3.zero,
                            new Vector3(0.08f, suspH * 0.5f, 0.08f), cableMat);
                    }
                }
            }
        }

        public void ApplyEnvironment(EnvironmentConfig env)
        {
            if (env == null) return;
            CurrentEnv = env;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = env.fogColor;
            RenderSettings.fogStartDistance = env.fogStart;
            RenderSettings.fogEndDistance = env.fogEnd;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = env.ambientColor;

            if (_mainCam != null)
            {
                _mainCam.clearFlags = CameraClearFlags.SolidColor;
                _mainCam.backgroundColor = env.skyColor;
            }

            if (_player != null)
            {
                _player.SetMirrorSkyColor(env.skyColor);
                _player.SetHeadlights(env.isNight);
            }

            if (_sunLight != null)
            {
                _sunLight.color = env.sunColor;
                _sunLight.intensity = env.sunIntensity;
                _sunLight.transform.rotation = Quaternion.Euler(env.sunEuler);
            }

            MaterialLibrary.SetColor(_waterMat, env.waterColor);
            MaterialLibrary.SetColor(_towerMat, env.bridgeTowerColor);
            MaterialLibrary.SetColor(_roadMat, Color.Lerp(Color.white, env.roadColor * 4.2f, 0.55f));
            MaterialLibrary.SetColor(_lampBulbMat, env.isNight
                ? new Color(1.0f, 0.90f, 0.62f)
                : new Color(0.55f, 0.58f, 0.62f));

            if (_sunOrb != null)
                _sunOrb.SetActive(!env.isNight);
        }

        public void ResetDistance()
        {
            DistanceKm = 0f;
            GameEvents.RaiseDistance(0f);
        }

        private void Update()
        {
            if (_player == null) return;

            GameState st = GameManager.State;
            if (st == GameState.Paused || st == GameState.Result) return;

            float dz = _player.SpeedMs * Time.deltaTime;
            if (st == GameState.Playing)
            {
                DistanceKm += dz * 0.001f;
                GameEvents.RaiseDistance(DistanceKm);
            }

            // Recycle road tiles seamlessly
            float recycleThreshold = -tileLength * 2.0f;
            float maxTileZ = float.MinValue;
            for (int i = 0; i < _tiles.Count; i++)
            {
                Vector3 p = _tiles[i].localPosition;
                p.z -= dz;
                _tiles[i].localPosition = p;
                if (p.z > maxTileZ) maxTileZ = p.z;
            }
            for (int i = 0; i < _tiles.Count; i++)
            {
                Vector3 p = _tiles[i].localPosition;
                if (p.z < recycleThreshold)
                {
                    maxTileZ += tileLength;
                    p.z = maxTileZ;
                    _tiles[i].localPosition = p;
                }
            }

            // Recycle suspension tower spans
            float maxSpanZ = float.MinValue;
            for (int i = 0; i < _towerSpans.Count; i++)
            {
                Vector3 p = _towerSpans[i].localPosition;
                p.z -= dz;
                _towerSpans[i].localPosition = p;
                if (p.z > maxSpanZ) maxSpanZ = p.z;
            }
            for (int i = 0; i < _towerSpans.Count; i++)
            {
                Vector3 p = _towerSpans[i].localPosition;
                if (p.z < -towerSpacing * 0.75f)
                {
                    maxSpanZ += towerSpacing;
                    p.z = maxSpanZ;
                    _towerSpans[i].localPosition = p;
                }
            }
        }

        private static GameObject MakeBlock(PrimitiveType type, string name, Transform parent,
            Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            DestroyColliderSafe(go);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static void DestroyColliderSafe(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (c == null) return;
            if (Application.isPlaying) Destroy(c);
            else DestroyImmediate(c);
        }
    }
}

