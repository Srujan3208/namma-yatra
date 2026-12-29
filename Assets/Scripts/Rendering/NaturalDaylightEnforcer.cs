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
        private Light sun;
        private float nextRefresh;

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
            RenderSettings.ambientIntensity = 1.45f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.72f, .79f, .75f);
            RenderSettings.fogStartDistance = 240f;
            RenderSettings.fogEndDistance = 1250f;
            RenderSettings.fogDensity = .001f;
        }

        private void LateUpdate()
        {
            if (!sun || Time.unscaledTime >= nextRefresh)
            {
                sun = GameObject.Find("Prototype daylight")?.GetComponent<Light>();
                if (!sun)
                {
                    var go = new GameObject("Namma Yatra natural daylight sun");
                    sun = go.AddComponent<Light>();
                    sun.type = LightType.Directional;
                    go.transform.rotation = Quaternion.Euler(42f, -28f, 0f);
                }
                nextRefresh = Time.unscaledTime + 2f;
            }

            if (sun)
            {
                sun.enabled = true;
                sun.type = LightType.Directional;
                sun.color = new Color(1f, .965f, .89f);
                // Keep rain/cloud ambience, but never allow the world to become night-dark.
                sun.intensity = Mathf.Max(sun.intensity, 1.65f);
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = .48f;
                sun.shadowBias = .045f;
                sun.shadowNormalBias = .3f;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.69f, .78f, .88f);
            RenderSettings.ambientEquatorColor = new Color(.58f, .66f, .59f);
            RenderSettings.ambientGroundColor = new Color(.40f, .43f, .34f);
            RenderSettings.ambientIntensity = 1.35f;
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(.72f, .79f, .75f), .08f);
            RenderSettings.fogStartDistance = 240f;
            RenderSettings.fogEndDistance = 1250f;
        }
    }
}