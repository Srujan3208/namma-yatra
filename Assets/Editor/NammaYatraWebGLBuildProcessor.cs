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

            AssetDatabase.SaveAssets();
        }
    }
}
