using System.Collections;
using UnityEngine;

namespace NammaYatra.Rendering
{
    /// <summary>Applies hardware-aware quality tiers without crushing daylight or mobile visibility.</summary>
    public sealed class WebGLQualityConfigurator : MonoBehaviour
    {
        private enum Tier { Low, Medium, High }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => new GameObject("Namma Yatra - WebGL quality configuration")
            .AddComponent<WebGLQualityConfigurator>();

        private IEnumerator Start()
        {
            float timeout=60f;
            while(timeout>0f && (!Camera.main || !Terrain.activeTerrain ||
                  !GameObject.Find("OSM source-tagged roadside features")))
            {
                timeout-=Time.unscaledDeltaTime;
                yield return null;
            }
            if(timeout<=0f)
                Debug.LogWarning("[Namma Yatra WebGL] Quality tier applied after startup timeout.");
            else
                yield return new WaitForSecondsRealtime(.5f);
            Tier tier=ChooseTier();
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=60;
            QualitySettings.shadows=ShadowQuality.All;
            QualitySettings.shadowResolution=tier==Tier.High?ShadowResolution.VeryHigh:
                tier==Tier.Medium?ShadowResolution.Medium:ShadowResolution.Low;
            QualitySettings.shadowDistance=tier==Tier.High?90f:tier==Tier.Medium?55f:28f;
            QualitySettings.shadowCascades=tier==Tier.Low?0:2;
            QualitySettings.antiAliasing=tier==Tier.High?2:0;
            QualitySettings.softParticles=tier!=Tier.Low;
            QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
            RenderSettings.reflectionIntensity=tier==Tier.High?.72f:tier==Tier.Medium?.5f:.25f;

            float blur=tier==Tier.High?.18f:tier==Tier.Medium?.10f:0f;
            foreach(WebGlCameraEffects effect in FindObjectsOfType<WebGlCameraEffects>())
            {
                effect.SetMotionBlur(blur);
                effect.SetAmbientOcclusion(0f);
            }
            foreach(PlanarReflectionSurface reflection in FindObjectsOfType<PlanarReflectionSurface>())
            {
                reflection.ConfigureQuality(tier==Tier.High?.22f:tier==Tier.Medium?.15f:.1f,
                    tier==Tier.High?.15f:tier==Tier.Medium?.28f:.5f);
                reflection.enabled=true;
            }
            Debug.Log($"[Namma Yatra WebGL] Daylight-friendly quality tier: {tier}; ambient occlusion disabled.");
            Destroy(gameObject);
        }

        private static Tier ChooseTier()
        {
            int ram=SystemInfo.systemMemorySize, gpu=SystemInfo.graphicsMemorySize, cores=SystemInfo.processorCount;
            if((ram>0&&ram<=4096)||(gpu>0&&gpu<=1024)||cores<=4) return Tier.Low;
            if(ram>=8192&&(gpu<=0||gpu>=2048)&&cores>=8) return Tier.High;
            return Tier.Medium;
        }
    }
}