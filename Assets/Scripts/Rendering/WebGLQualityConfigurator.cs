using System.Collections;
using UnityEngine;

namespace NammaYatra.Rendering
{
    /// <summary>Applies conservative, hardware-aware quality tiers for browser and desktop builds.</summary>
    public sealed class WebGLQualityConfigurator : MonoBehaviour
    {
        private enum Tier { Low, Medium, High }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => new GameObject("Namma Yatra - WebGL quality configuration")
            .AddComponent<WebGLQualityConfigurator>();

        private IEnumerator Start()
        {
            // Wait for the expensive DEM terrain and OSM roadside objects instead of assuming
            // a fixed startup duration on slower browser/mobile devices.
            float timeout=60f;
            while(timeout>0f && (!Camera.main || !Terrain.activeTerrain ||
                  !GameObject.Find("OSM source-tagged roadside features")))
            {
                timeout-=Time.unscaledDeltaTime;
                yield return null;
            }
            if(timeout<=0f)
                Debug.LogWarning("[Namma Yatra WebGL] Quality tier applied after startup timeout; some late-created effects may keep their default settings.");
            else
                yield return new WaitForSecondsRealtime(.5f);
            Tier tier=ChooseTier();
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=60;
            QualitySettings.shadows= tier==Tier.Low ? ShadowQuality.HardOnly : ShadowQuality.SoftOnly;
            QualitySettings.shadowResolution= tier==Tier.High ? ShadowResolution.VeryHigh :
                tier==Tier.Medium ? ShadowResolution.Medium : ShadowResolution.Low;
            QualitySettings.shadowDistance= tier==Tier.High ? 90f : tier==Tier.Medium ? 55f : 28f;
            QualitySettings.shadowCascades=tier==Tier.Low?0:2;
            QualitySettings.antiAliasing=tier==Tier.High?2:0;
            QualitySettings.softParticles=tier!=Tier.Low;
            QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
            RenderSettings.reflectionIntensity=tier==Tier.High ? .72f : tier==Tier.Medium ? .5f : .25f;

            float blur=tier==Tier.High ? .38f : tier==Tier.Medium ? .18f : 0f;
            float ao=tier==Tier.High ? .42f : tier==Tier.Medium ? .28f : .16f;
            foreach(WebGlCameraEffects effect in FindObjectsOfType<WebGlCameraEffects>())
            {
                effect.SetMotionBlur(blur);
                effect.SetAmbientOcclusion(ao);
            }

            float reflectionScale=tier==Tier.High ? .22f : tier==Tier.Medium ? .15f : .1f;
            float reflectionInterval=tier==Tier.High ? .15f : tier==Tier.Medium ? .28f : .5f;
            foreach(PlanarReflectionSurface reflection in FindObjectsOfType<PlanarReflectionSurface>())
            {
                reflection.ConfigureQuality(reflectionScale,reflectionInterval);
                reflection.enabled=tier!=Tier.Low;
            }

            foreach(MeshRenderer renderer in FindObjectsOfType<MeshRenderer>())
                if(renderer.gameObject.name.StartsWith("Atmospheric forest light shaft"))
                    renderer.enabled=tier!=Tier.Low;

            Debug.Log($"[Namma Yatra WebGL] Adaptive quality tier: {tier}; target frame rate 60; shadow distance {QualitySettings.shadowDistance:0}m.");
            Destroy(gameObject);
        }

        private static Tier ChooseTier()
        {
            int ram=SystemInfo.systemMemorySize;
            int gpu=SystemInfo.graphicsMemorySize;
            int cores=SystemInfo.processorCount;
            if((ram>0 && ram<=4096) || (gpu>0 && gpu<=1024) || cores<=4) return Tier.Low;
            // Browsers may not expose dedicated GPU memory; in that case use RAM and CPU as the fallback signal.
            if(ram>=8192 && (gpu<=0 || gpu>=2048) && cores>=8) return Tier.High;
            return Tier.Medium;
        }
    }
}
