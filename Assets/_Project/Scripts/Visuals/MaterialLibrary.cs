using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CockpitRacer.Visuals
{
    /// <summary>
    /// URP-first material and procedural texture factory (100% free, zero external texture files needed).
    /// </summary>
    public static class MaterialLibrary
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static Texture2D _roadTex;
        private static Texture2D _speedoTex;
        private static Texture2D _rpmTex;
        private static Texture2D _crackTex;

        private static Shader FindLitShader()
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (s == null) s = Shader.Find("Standard");
            return s;
        }

        private static Shader FindUnlitShader()
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Unlit/Texture");
            if (s == null) s = Shader.Find("Unlit/Color");
            return s;
        }

        private static Material CreateFromTemplateOrShader(string resourcePath, Shader fallbackShader)
        {
            Material tpl = Resources.Load<Material>(resourcePath);
            if (tpl != null) return new Material(tpl);
            return new Material(fallbackShader);
        }

        public static Material GetLit(string key, Color color, float smoothness = 0.45f, float metallic = 0.05f)
        {
            if (Cache.TryGetValue(key, out Material existing) && existing != null)
            {
                SetColor(existing, color);
                return existing;
            }

            var mat = CreateFromTemplateOrShader("BaseMaterials/BaseLit", FindLitShader());
            mat.name = "Mat_" + key;
            mat.enableInstancing = true;
            SetTexture(mat, Texture2D.whiteTexture);
            SetColor(mat, color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            Cache[key] = mat;
            return mat;
        }

        public static Material CreateUniqueLit(string name, Color color, float smoothness = 0.5f, float metallic = 0.1f)
        {
            var mat = CreateFromTemplateOrShader("BaseMaterials/BaseLit", FindLitShader());
            mat.name = name;
            mat.enableInstancing = true;
            SetTexture(mat, Texture2D.whiteTexture);
            SetColor(mat, color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            return mat;
        }

        public static Material CreateEmissiveUnlit(string name, Color color, Texture tex = null)
        {
            var mat = CreateFromTemplateOrShader("BaseMaterials/BaseUnlit", FindUnlitShader());
            mat.name = name;
            mat.enableInstancing = true;
            SetTexture(mat, tex != null ? tex : Texture2D.whiteTexture);
            SetColor(mat, color);
            return mat;
        }

        public static Material CreateTransparentUnlit(string name, Color color, Texture tex = null)
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s == null) s = FindUnlitShader();
            var mat = CreateFromTemplateOrShader("BaseMaterials/BaseTransparent", s);
            mat.name = name;
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            Texture useTex = tex != null ? tex : Texture2D.whiteTexture;
            mat.mainTexture = useTex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", useTex);
            mat.renderQueue = (int)RenderQueue.Transparent;
            return mat;
        }

        public static void SetColor(Material mat, Color c)
        {
            if (mat == null) return;
            mat.color = c;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        }

        public static void SetTexture(Material mat, Texture tex)
        {
            if (mat == null) return;
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        }

        public static void SetTextureScaleOffset(Material mat, Vector2 scale, Vector2 offset)
        {
            if (mat == null) return;
            mat.mainTextureScale = scale;
            mat.mainTextureOffset = offset;
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTextureScale("_BaseMap", scale);
                mat.SetTextureOffset("_BaseMap", offset);
            }
        }

        public static Texture2D GetRoadTexture()
        {
            if (_roadTex != null) return _roadTex;
            const int w = 512;
            const int h = 512;
            _roadTex = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = "ProcRoadTex",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };

            var pixels = new Color32[w * h];
            uint seed = 1337u;
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)h;
                bool dashOn = (v % 0.25f) < 0.13f;

                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    seed = seed * 1664525u + 1013904223u;
                    float grain = ((seed >> 24) & 0xFF) / 255f * 0.045f;

                    // Subtle tire wear darkening near lane centers
                    float laneMod = Mathf.Sin(u * 4f * Mathf.PI);
                    float wear = 1f - 0.07f * (laneMod * laneMod);
                    float baseVal = (0.23f + grain) * wear;
                    Color c = new Color(baseVal, baseVal * 1.01f, baseVal * 1.05f, 1f);

                    // Outer solid shoulder lines (yellow left, white right)
                    if (u > 0.025f && u < 0.042f)
                        c = new Color(0.95f, 0.78f, 0.15f, 1f);
                    else if (u > 0.958f && u < 0.975f)
                        c = new Color(0.92f, 0.93f, 0.95f, 1f);
                    // 3 interior lane dividers at u = 0.25, 0.50, 0.75
                    else if (dashOn && (Mathf.Abs(u - 0.25f) < 0.008f || Mathf.Abs(u - 0.75f) < 0.008f))
                        c = new Color(0.93f, 0.94f, 0.96f, 1f);
                    else if (dashOn && Mathf.Abs(u - 0.50f) < 0.009f)
                        c = new Color(0.95f, 0.95f, 0.96f, 1f);

                    pixels[y * w + x] = c;
                }
            }

            _roadTex.SetPixels32(pixels);
            _roadTex.Apply(true, false);
            return _roadTex;
        }

        public static Texture2D GetSpeedoTexture()
        {
            if (_speedoTex != null) return _speedoTex;
            _speedoTex = BuildDialTexture(256, 12, new Color(0.15f, 0.90f, 0.78f));
            return _speedoTex;
        }

        public static Texture2D GetRpmTexture()
        {
            if (_rpmTex != null) return _rpmTex;
            _rpmTex = BuildDialTexture(192, 8, new Color(0.96f, 0.65f, 0.16f));
            return _rpmTex;
        }

        private static Texture2D BuildDialTexture(int size, int majorTicks, Color accent)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ProcDialTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    if (r > 0.98f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Dark metallic dial background
                    Color col = new Color(0.06f, 0.07f, 0.09f, 1f);
                    if (r > 0.91f) col = new Color(0.24f, 0.27f, 0.32f, 1f);
                    else if (r > 0.87f) col = accent * 0.65f;
                    else if (r < 0.12f) col = new Color(0.20f, 0.22f, 0.26f, 1f);

                    // Angle from top clockwise: -135 deg .. +135 deg
                    float angleDeg = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
                    if (angleDeg >= -136f && angleDeg <= 136f)
                    {
                        float norm = (angleDeg + 135f) / 270f;
                        float tickPos = norm * majorTicks;
                        float distMajor = Mathf.Abs(tickPos - Mathf.Round(tickPos));
                        float distMinor = Mathf.Abs(tickPos * 2f - Mathf.Round(tickPos * 2f));

                        Color tickCol = norm > 0.78f ? new Color(0.95f, 0.22f, 0.20f, 1f) : Color.white;
                        if (r > 0.68f && r < 0.85f && distMajor < 0.045f)
                            col = tickCol;
                        else if (r > 0.75f && r < 0.85f && distMinor < 0.04f)
                            col = tickCol * 0.7f;
                    }

                    col.a = 1f;
                    px[y * size + x] = col;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        public static Texture2D GetGlassCrackTexture()
        {
            if (_crackTex != null) return _crackTex;
            const int s = 512;
            _crackTex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                name = "ProcCrackTex",
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[s * s];
            Vector2 center = new Vector2(0.42f, 0.54f);
            float[] rayAngles = { 12f, 38f, 69f, 104f, 137f, 165f, 198f, 229f, 261f, 294f, 326f, 351f };

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 uv = new Vector2(x / (float)s, y / (float)s);
                    Vector2 d = uv - center;
                    float dist = d.magnitude;
                    float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    if (ang < 0f) ang += 360f;

                    float alpha = 0f;
                    for (int i = 0; i < rayAngles.Length; i++)
                    {
                        float wobble = Mathf.Sin(dist * 38f + i * 2.1f) * 3.2f;
                        float diff = Mathf.Abs(Mathf.DeltaAngle(ang, rayAngles[i] + wobble));
                        if (diff < 1.15f && dist < 0.55f)
                            alpha = Mathf.Max(alpha, (1f - diff / 1.15f) * (1f - dist * 1.1f));
                    }

                    // Concentric fracture rings
                    for (int rIdx = 1; rIdx <= 4; rIdx++)
                    {
                        float ringR = rIdx * 0.085f + Mathf.Sin(ang * 0.12f + rIdx) * 0.012f;
                        if (Mathf.Abs(dist - ringR) < 0.0035f)
                            alpha = Mathf.Max(alpha, 0.72f);
                    }

                    byte aByte = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 225f), 0, 235);
                    px[y * s + x] = new Color32(240, 248, 255, aByte);
                }
            }
            _crackTex.SetPixels32(px);
            _crackTex.Apply(false, false);
            return _crackTex;
        }
    }
}
