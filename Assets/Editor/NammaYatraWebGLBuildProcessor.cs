using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NammaYatra.Editor
{
    /// <summary>
    /// Reproducible WebGL player configuration. Applied from the menu and automatically
    /// before every WebGL build so CI and local builds use the same settings.
    /// </summary>
    public sealed class NammaYatraWebGLBuildProcessor : IPreprocessBuildWithReport
    {
        public int callbackOrder => -1000;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.WebGL) return;
            Apply();
            Debug.Log("[Namma Yatra WebGL] Built-in pipeline player settings applied before WebGL build.");
        }

        [MenuItem("Namma Yatra/Configure WebGL Build Settings")]
        public static void ConfigureFromMenu()
        {
            Apply();
            Debug.Log("[Namma Yatra WebGL] WebGL build settings configured. Reopen Build Profiles if it was already open.");
        }

        public static void Apply()
        {
            PlayerSettings.companyName = "Namma Yatra";
            PlayerSettings.productName = "Namma Yatra";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultIsNativeResolution = true;

            var target = NamedBuildTarget.WebGL;
            PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(target, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.Medium);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, true);

            // Brotli reduces download size; fallback keeps the build runnable on hosts
            // that do not return the matching Content-Encoding response header.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.maximumMemorySize = 1024;

            IncludeRuntimeShaders();
            AssetDatabase.SaveAssets();
        }

        // Scripts load these only through Shader.Find, so Unity would strip them from the player.
        private static void IncludeRuntimeShaders()
        {
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0];
            var serialized = new SerializedObject(settings);
            var list = serialized.FindProperty("m_AlwaysIncludedShaders");
            string[] names = { "Standard", "Sprites/Default", "Particles/Standard Unlit",
                "Skybox/Procedural", "Skybox/Panoramic", "Unlit/Texture", "Legacy Shaders/Diffuse" };
            foreach (var name in names)
            {
                var shader = Shader.Find(name);
                if (!shader) { Debug.LogWarning("[Namma Yatra WebGL] Shader not found: " + name); continue; }
                bool present = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) present = true;
                if (present) continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            }
            serialized.ApplyModifiedProperties();
        }
    }
}
