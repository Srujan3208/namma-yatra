using UnityEngine;

namespace NammaYatra.Platform
{
    /// <summary>Requests landscape as the native mobile default without asking for Android permissions.</summary>
    public static class MobileLandscapeOrientation
    {
        public static bool IsLandscapeConfigured { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ConfigureBeforeScene()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
#else
            // Browser orientation lock is requested only from the player's Drive button gesture.
#endif
            IsLandscapeConfigured = true;
        }

        public static void RequestLandscapeFromUserGesture()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            Screen.orientation = ScreenOrientation.LandscapeLeft;
#elif UNITY_WEBGL && !UNITY_EDITOR
            WebGlLandscapeRequest.Request();
#endif
        }
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    internal static class WebGlLandscapeRequest
    {
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void CG_RequestLandscape();
        public static void Request()
        {
            try { CG_RequestLandscape(); }
            catch (System.SystemException ex) { Debug.LogWarning("[Namma Yatra] Browser landscape lock unavailable: " + ex.Message); }
        }
    }
#endif
}