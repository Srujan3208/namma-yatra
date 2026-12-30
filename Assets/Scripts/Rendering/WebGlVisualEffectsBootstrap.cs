using System.Collections;
using UnityEngine;

namespace NammaYatra.Rendering
{
    /// <summary>Initializes lightweight Built-in Render Pipeline effects after the runtime camera exists.</summary>
    public sealed class WebGlVisualEffectsBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => new GameObject("Namma Yatra - WebGL visual effects")
            .AddComponent<WebGlVisualEffectsBootstrap>();

        private IEnumerator Start()
        {
            float timeout = 12f;
            Camera target = null;
            while (timeout > 0f && !target)
            {
                target = Camera.main;
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            if (!target)
            {
                Debug.LogWarning("[Namma Yatra Rendering] Main camera not found; camera effects remain disabled.");
                yield break;
            }

            if (!target.GetComponent<WebGlCameraEffects>())
                target.gameObject.AddComponent<WebGlCameraEffects>();

            // Prefer the licensed 1K rainforest HDRI; retain the project's procedural sky when unavailable.
            Texture2D hdri = Resources.Load<Texture2D>("Rendering/rainforest_trail_1k");
            Shader panoramic = Resources.Load<Shader>("Shaders/HDRIPanoramic");
            if (!panoramic) panoramic = Shader.Find("Skybox/Panoramic");
            if (hdri && panoramic && panoramic.isSupported)
            {
                var hdrSky = new Material(panoramic) { name = "NammaYatra CC0 Rainforest HDRI" };
                hdrSky.SetTexture("_MainTex", hdri);
                hdrSky.SetColor("_Tint", Color.white);
                hdrSky.SetFloat("_Exposure", 0.36f);
                hdrSky.SetFloat("_Rotation", 0f);
                RenderSettings.skybox = hdrSky;
                RenderSettings.ambientIntensity = .58f;
                RenderSettings.reflectionIntensity = .48f;
                DynamicGI.UpdateEnvironment();
                Debug.Log("[Namma Yatra Rendering] Loaded Poly Haven Rainforest Trail 1K CC0 HDRI.");
            }
            else
            {
                Debug.LogWarning("[Namma Yatra Rendering] HDRI asset/shader unavailable; procedural skybox fallback retained.");
            }

            // WebGL uses Unity's skybox reflection mode: RenderToCubemap is intentionally
            // skipped to avoid a costly/unsupported runtime cube capture in browser builds.
            if (Application.platform == RuntimePlatform.WebGLPlayer)
            {
                RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Skybox;
                Debug.Log("[Namma Yatra Rendering] WebGL uses the loaded HDRI/procedural sky for environment reflections.");
                yield break;
            }

            // Desktop builds can capture a compact environment cubemap from the configured skybox.
            var previousMask = target.cullingMask;
            var previousClear = target.clearFlags;
            var previousPosition = target.transform.position;
            var previousRotation = target.transform.rotation;
            var previousTarget = target.targetTexture;
            var cube = new Cubemap(128, TextureFormat.RGBA32, false);
            bool captured = false;
            try
            {
                target.cullingMask = 0;
                target.clearFlags = CameraClearFlags.Skybox;
                target.targetTexture = null;
                target.transform.position = Vector3.zero;
                target.transform.rotation = Quaternion.identity;
                captured = target.RenderToCubemap(cube, 63);
            }
            finally
            {
                target.cullingMask = previousMask;
                target.clearFlags = previousClear;
                target.targetTexture = previousTarget;
                target.transform.position = previousPosition;
                target.transform.rotation = previousRotation;
            }
            if (captured)
            {
                RenderSettings.customReflection = cube;
                RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
                RenderSettings.reflectionIntensity = .65f;
                DynamicGI.UpdateEnvironment();
                Debug.Log("[Namma Yatra Rendering] Procedural sky cubemap captured for environment reflections.");
            }
            else
            {
                Destroy(cube);
                Debug.LogWarning("[Namma Yatra Rendering] Cubemap capture unsupported; skybox ambient fallback retained.");
            }
        }
    }
}
