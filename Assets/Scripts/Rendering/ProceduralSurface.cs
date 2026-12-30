using UnityEngine;

namespace NammaYatra.Rendering
{
    /// <summary>Effects 1-4: tileable noise driving albedo, normal, roughness and occlusion maps.</summary>
    public static class ProceduralSurface
    {
        private const int Size = 256;
        public static readonly System.Collections.Generic.List<Material> Created = new System.Collections.Generic.List<Material>();
        public static readonly System.Collections.Generic.Dictionary<Material, Texture> Albedo = new System.Collections.Generic.Dictionary<Material, Texture>();

        /// <summary>Switches effects 1-4 on the generated surfaces.</summary>
        public static void ShowLevel(int level)
        {
            foreach (var m in Created)
            {
                if (!m) continue;
                m.mainTexture = level >= 1 ? Albedo[m] : null;
                m.color = level >= 1 ? Color.white : Color.gray;
                Toggle(m, "_NORMALMAP", level >= 2);
                Toggle(m, "_METALLICGLOSSMAP", level >= 3);
                Toggle(m, "_OCCLUSIONMAP", level >= 4);
            }
        }

        private static void Toggle(Material m, string keyword, bool on) { if (on) m.EnableKeyword(keyword); else m.DisableKeyword(keyword); }

        private static float Hash(int x, int y) { unchecked { int n = x * 374761393 + y * 668265263; n = (n ^ (n >> 13)) * 1274126177; return (n & 0xffff) / 65535f; } }

        private static float Noise(float u, float v, int cells)
        {
            float x = u * cells, y = v * cells;
            int xi = (int)x, yi = (int)y;
            float fx = Mathf.SmoothStep(0, 1, x - xi), fy = Mathf.SmoothStep(0, 1, y - yi);
            int xa = xi % cells, ya = yi % cells, xb = (xi + 1) % cells, yb = (yi + 1) % cells;
            return Mathf.Lerp(Mathf.Lerp(Hash(xa, ya), Hash(xb, ya), fx), Mathf.Lerp(Hash(xa, yb), Hash(xb, yb), fx), fy);
        }

        private static float Height(float u, float v, int sx, int sy)
        {
            float sum = 0, amp = .5f;
            for (int o = 0; o < 4; o++, amp *= .5f)
                sum += amp * Noise(Mathf.Repeat(u * sx, 1f), Mathf.Repeat(v * sy, 1f), 4 << o);
            return sum / .9375f;
        }

        private static Texture2D Map(Color[] pixels, bool linear)
        {
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, true, linear) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            t.SetPixels(pixels);
            t.Apply(true, true);
            return t;
        }

        /// <param name="sx">Horizontal stretch of the pattern (bark uses a high value).</param>
        public static Material Create(Color low, Color high, int sx, int sy, float gloss, float bump)
        {
            var h = new float[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    h[y * Size + x] = Height(x / (float)Size, y / (float)Size, sx, sy);
            var albedo = new Color[h.Length]; var normal = new Color[h.Length]; var rough = new Color[h.Length]; var ao = new Color[h.Length];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int i = y * Size + x;
                    float dx = h[y * Size + (x + 1) % Size] - h[y * Size + (x + Size - 1) % Size];
                    float dy = h[(y + 1) % Size * Size + x] - h[(y + Size - 1) % Size * Size + x];
                    Vector3 n = new Vector3(-dx * bump, -dy * bump, 1f).normalized;
                    albedo[i] = Color.Lerp(low, high, Mathf.InverseLerp(.25f, .75f, h[i]));
                    normal[i] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1f);
                    rough[i] = new Color(0, 0, 0, Mathf.Clamp01(gloss + (.5f - h[i]) * .6f));
                    float o = Mathf.Lerp(.45f, 1f, Mathf.InverseLerp(.2f, .65f, h[i]));
                    ao[i] = new Color(o, o, o, 1f);
                }
            var m = new Material(Shader.Find("Standard"));
            m.mainTexture = Map(albedo, false);
            m.SetTexture("_BumpMap", Map(normal, true)); m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", Map(rough, true)); m.EnableKeyword("_METALLICGLOSSMAP");
            m.SetFloat("_GlossMapScale", 1f);
            m.SetTexture("_OcclusionMap", Map(ao, true)); m.EnableKeyword("_OCCLUSIONMAP");
            Created.Add(m); Albedo[m] = m.mainTexture;
            return m;
        }
    }
}
