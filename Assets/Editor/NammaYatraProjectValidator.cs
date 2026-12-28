#if UNITY_EDITOR
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace NammaYatra.EditorTools
{
    /// <summary>Editor-side preflight for the pinned Built-in/WebGL project configuration.</summary>
    public static class NammaYatraProjectValidator
    {
        [MenuItem("Namma Yatra/Run Project & WebGL Preflight")]
        public static void Run()
        {
            NammaYatra.Editor.NammaYatraWebGLBuildProcessor.Apply();
            int errors=0,warnings=0;
            void Error(string message){errors++;Debug.LogError("[Namma Yatra Preflight] "+message);}
            void Warn(string message){warnings++;Debug.LogWarning("[Namma Yatra Preflight] "+message);}
            void Pass(string message){Debug.Log("[Namma Yatra Preflight] PASS: "+message);}

            if(Application.unityVersion!="6000.6.12f1")Warn("Editor version differs from pinned 6000.6.12f1: "+Application.unityVersion);
            else Pass("Unity editor version is pinned.");
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL,BuildTarget.WebGL))Error("WebGL Build Support is not installed.");
            else Pass("WebGL Build Support is installed.");
            if(GraphicsSettings.currentRenderPipeline!=null)Warn("SRP is active; camera effects target Built-in Render Pipeline.");
            else Pass("Built-in Render Pipeline is active.");
            if(PlayerSettings.colorSpace!=ColorSpace.Linear)Warn("Linear color space is recommended for the PBR road and HDRI.");
            else Pass("Linear color space is active.");
            if(PlayerSettings.WebGL.compressionFormat!=WebGLCompressionFormat.Brotli)Warn("WebGL compression is not Brotli.");
            else Pass("WebGL Brotli compression is configured.");
            if(!PlayerSettings.WebGL.dataCaching)Warn("WebGL data caching is disabled.");
            else Pass("WebGL data caching is enabled.");
            if(PlayerSettings.WebGL.threadsSupport)Warn("WebGL threads are enabled and require cross-origin isolation headers.");
            else Pass("WebGL threads are disabled for broad hosting compatibility.");

            string scene="Assets/Scenes/NammaYatraPrototype.unity";
            if(!File.Exists(scene))Error("Missing scene: "+scene);
            else if(!EditorBuildSettings.scenes.Any(s=>s.enabled&&s.path==scene))Warn("Scene is not enabled in Build Settings.");
            else Pass("Build scene is present and enabled.");

            if(!Resources.Load<TextAsset>("RouteData/someshwara_agumbe_sringeri"))Error("Route GeoJSON is missing.");
            else Pass("Route GeoJSON is loadable.");
            if(!Resources.Load<TextAsset>("RouteData/route_osm_features"))Warn("OSM roadside extract has not been generated.");
            else Pass("OSM roadside extract is loadable.");
            if(!Resources.Load<TextAsset>("RouteData/copernicus_route_terrain_1025")||!Resources.Load<TextAsset>("RouteData/copernicus_route_terrain"))
                Warn("Copernicus terrain assets have not been generated.");
            else Pass("Copernicus terrain heightmap and metadata are loadable.");
            if(!Resources.Load<Texture2D>("Rendering/rainforest_trail_1k"))
                Warn("Poly Haven HDRI is missing; procedural sky fallback will be used.");
            else Pass("Poly Haven 1K HDRI is loadable.");

            string[] shaders={"Hidden/NammaYatra/WebGLGradeMotion","NammaYatra/FoliageTransmission","NammaYatra/PlanarWater","NammaYatra/LightShaftVolume","Skybox/Procedural","Skybox/Panoramic","NammaYatra/HDRIPanoramic","Standard"};
            foreach(string name in shaders)
            {
                Shader shader=name=="Hidden/NammaYatra/WebGLGradeMotion"?Resources.Load<Shader>("Shaders/WebGLGradeMotion"):
                    name=="NammaYatra/FoliageTransmission"?Resources.Load<Shader>("Shaders/FoliageTransmission"):
                    name=="NammaYatra/PlanarWater"?Resources.Load<Shader>("Shaders/PlanarWater"):
                    name=="NammaYatra/LightShaftVolume"?Resources.Load<Shader>("Shaders/LightShaftVolume"):
                    name=="NammaYatra/HDRIPanoramic"?Resources.Load<Shader>("Shaders/HDRIPanoramic"):null;
                if(!shader)shader=Shader.Find(name);
                if(!shader)Error("Shader.Find failed: "+name);
                else if(!shader.isSupported)Warn("Shader unsupported on this graphics device: "+name);
                else Pass("Shader found: "+name);
            }
            if(!File.Exists("Assets/Plugins/WebGL/CrazyGamesBridge.jslib"))Warn("CrazyGames WebGL bridge is missing.");
            else Pass("CrazyGames WebGL bridge is present.");
            if(errors==0)Debug.Log($"[Namma Yatra Preflight] Completed with {warnings} warning(s), 0 errors. This is not a Play Mode or WebGL build test.");
            else Debug.LogError($"[Namma Yatra Preflight] FAILED: {errors} error(s), {warnings} warning(s).");
        }
    }
}
#endif
