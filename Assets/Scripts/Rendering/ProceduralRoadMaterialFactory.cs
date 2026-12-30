using UnityEngine;

namespace NammaYatra.Rendering
{
    /// <summary>Creates a deterministic, lightweight PBR asphalt material at runtime.</summary>
    public static class ProceduralRoadMaterialFactory
    {
        public static Material Create(int resolution = 256, int seed = 271828)
        {
            resolution = Mathf.Clamp(resolution, 64, 512);
            var albedo = new Texture2D(resolution, resolution, TextureFormat.RGBA32, true, false);
            var normal = new Texture2D(resolution, resolution, TextureFormat.RGBA32, true, true);
            var roughness = new Texture2D(resolution, resolution, TextureFormat.RGBA32, true, true);
            var occlusion = new Texture2D(resolution, resolution, TextureFormat.RGBA32, true, true);
            ConfigureTexture(albedo); ConfigureTexture(normal);
            ConfigureTexture(roughness); ConfigureTexture(occlusion);

            var basePixels = new Color[resolution * resolution];
            var normalPixels = new Color[basePixels.Length];
            var roughPixels = new Color[basePixels.Length];
            var aoPixels = new Color[basePixels.Length];
            float offsetX = seed * .0173f;
            float offsetY = seed * .0317f;
            float[,] height = new float[resolution, resolution];

            for (int y = 0; y < resolution; y++)
            for (int x = 0; x < resolution; x++)
            {
                float u = x / (float)resolution;
                float v = y / (float)resolution;
                float broad = Mathf.PerlinNoise(u * 13f + offsetX, v * 13f + offsetY);
                float grain = Mathf.PerlinNoise(u * 91f + offsetY, v * 91f + offsetX);
                float fine = Mathf.PerlinNoise(u * 217f + offsetX * .3f, v * 217f + offsetY * .3f);
                float noise = broad * .48f + grain * .36f + fine * .16f;
                height[x, y] = noise;
                float tone = Mathf.Clamp01(.38f + (noise - .5f) * .30f);
                float speckle = (fine - .5f) * .075f;
                basePixels[y * resolution + x] = new Color(tone + speckle, tone + speckle, tone * 1.025f + speckle, 1f);
                float rough = Mathf.Clamp01(.78f + (grain - .5f) * .14f + (broad - .5f) * .08f);
                float smoothness = 1f - rough;
                // Monsoon wetness: low-frequency noise pools water into glossy puddles.
                float puddle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.50f, .68f,
                    Mathf.PerlinNoise(u * 5f + offsetY, v * 5f + offsetX)));
                smoothness = Mathf.Lerp(smoothness + .25f, .92f, puddle);
                basePixels[y * resolution + x] *= Mathf.Lerp(.72f, .5f, puddle);
                basePixels[y * resolution + x].a = 1f;
                // Water fills the grain, so flatten the surface inside puddles.
                height[x, y] = Mathf.Lerp(noise, .5f, puddle);
                roughPixels[y * resolution + x] = new Color(.04f, .04f, .04f, smoothness);
                float ao = Mathf.Clamp01(.84f + (broad - .5f) * .12f + (fine - .5f) * .05f);
                aoPixels[y * resolution + x] = new Color(ao, ao, ao, 1f);
            }

            for (int y = 0; y < resolution; y++)
            for (int x = 0; x < resolution; x++)
            {
                int left = (x - 1 + resolution) % resolution;
                int right = (x + 1) % resolution;
                int down = (y - 1 + resolution) % resolution;
                int up = (y + 1) % resolution;
                float dx = (height[right, y] - height[left, y]) * 2.2f;
                float dy = (height[x, up] - height[x, down]) * 2.2f;
                Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                normalPixels[y * resolution + x] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1f);
            }

            albedo.SetPixels(basePixels); normal.SetPixels(normalPixels);
            roughness.SetPixels(roughPixels); occlusion.SetPixels(aoPixels);
            albedo.Apply(true, false); normal.Apply(true, false);
            roughness.Apply(true, false); occlusion.Apply(true, false);

            Shader shader = Shader.Find("Standard");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Unlit/Texture");
            if (!shader) { Debug.LogError("[Namma Yatra] No supported asphalt shader found."); return null; }

            var material = new Material(shader) { name = "Namma Yatra - Procedural asphalt" };
            if (material.HasProperty("_Color")) material.SetColor("_Color", new Color(.72f, .74f, .76f));
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", new Color(.72f, .74f, .76f));
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", albedo);
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", albedo);
            if (material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", .32f);
                material.EnableKeyword("_NORMALMAP");
            }
            if (material.HasProperty("_MetallicGlossMap"))
            {
                material.SetTexture("_MetallicGlossMap", roughness);
                material.SetFloat("_GlossMapScale", 1f);
                material.SetFloat("_Metallic", .04f);
                material.EnableKeyword("_METALLICGLOSSMAP");
            }
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .22f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", .22f);
            if (material.HasProperty("_OcclusionMap"))
            {
                material.SetTexture("_OcclusionMap", occlusion);
                material.SetFloat("_OcclusionStrength", .45f);
                material.EnableKeyword("_OCCLUSIONMAP");
            }
            material.mainTexture = albedo;
            return material;
        }

        private static void ConfigureTexture(Texture2D texture)
        {
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 4;
        }
    }
}