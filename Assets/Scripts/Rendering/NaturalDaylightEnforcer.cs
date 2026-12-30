using UnityEngine;

namespace NammaYatra.Rendering
{
    /// <summary>
    /// Keeps the Western Ghats drive in readable natural daylight on WebGL/mobile.
    /// Weather may change cloud, rain and fog, but must never collapse scene exposure.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public sealed class NaturalDaylightEnforcer : MonoBehaviour
    {
        private const float MinimumAmbientIntensity = 1.5f;
        private const float MinimumSunIntensity = 1.8f;
        private const float MaximumSunIntensity = 2.0f;
        private Light sun;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindFirstObjectByType<NaturalDaylightEnforcer>()) return;
            new GameObject("Namma Yatra - natural daylight and exposure").AddComponent<NaturalDaylightEnforcer>();
        }

        private void OnEnable()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.73f, .82f, .92f);
            RenderSettings.ambientEquatorColor = new Color(.62f, .70f, .62f);
            RenderSettings.ambientGroundColor = new Color(.44f, .47f, .37f);
            RenderSettings.ambientIntensity = MinimumAmbientIntensity;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.72f, .79f, .75f);
            RenderSettings.fogStartDistance = 170f;
            RenderSettings.fogEndDistance = 900f;
            RenderSettings.fogDensity = .001f;
        }

        private void LateUpdate()
        {
            // Weather systems may create or replace their directional light after this
            // component starts. Re-acquire the canonical scene sun every frame so a stale
            // cached light can never leave the actual outdoor scene underexposed.
            Light sceneSun = GameObject.Find("Prototype daylight")?.GetComponent<Light>();
            if (sceneSun) sun = sceneSun;

            if (!sun)
            {
                var go = new GameObject("Namma Yatra natural daylight sun");
                sun = go.AddComponent<Light>();
                sun.type = LightType.Directional;
                go.transform.rotation = Quaternion.Euler(42f, -28f, 0f);
            }

            if (sun)
            {
                sun.enabled = true;
                sun.type = LightType.Directional;
                sun.color = new Color(1f, .965f, .89f);
                // Keep rain/cloud ambience, but never allow the world to become night-dark.
                sun.intensity = Mathf.Clamp(sun.intensity, MinimumSunIntensity, MaximumSunIntensity);
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = .28f;
                sun.shadowBias = .045f;
                sun.shadowNormalBias = .3f;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.78f, .86f, .94f);
            RenderSettings.ambientEquatorColor = new Color(.69f, .76f, .68f);
            RenderSettings.ambientGroundColor = new Color(.50f, .53f, .43f);
            RenderSettings.ambientIntensity = MinimumAmbientIntensity;
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(.78f, .84f, .82f), .12f);
            RenderSettings.fogStartDistance = 240f;
            RenderSettings.fogEndDistance = 1250f;
        }
    }
}