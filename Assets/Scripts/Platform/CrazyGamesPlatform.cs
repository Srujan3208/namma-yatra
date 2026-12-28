using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Events;

namespace NammaYatra.Platform
{
    /// <summary>
    /// CrazyGames WebGL SDK bridge. Safe no-op in the Unity Editor and native builds.
    /// Ads are requested only at deliberate game break/reward points.
    /// </summary>
    public sealed class CrazyGamesPlatform : MonoBehaviour
    {
        public static CrazyGamesPlatform Instance { get; private set; }

        [SerializeField] private bool initializeOnAwake = true;
        [SerializeField] private UnityEvent onSdkReady;
        [SerializeField] private UnityEvent onSdkUnavailable;
        [SerializeField] private UnityEvent onAdFinished;
        [SerializeField] private UnityEvent<string> onAdError;

        private bool sdkReady;
        private bool adInProgress;
        private float previousTimeScale = 1f;
        private bool previousAudioPause;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void CG_Initialize(string gameObjectName);
        [DllImport("__Internal")] private static extern void CG_GameplayStart();
        [DllImport("__Internal")] private static extern void CG_GameplayStop();
        [DllImport("__Internal")] private static extern void CG_RequestAd(string type);
#endif

        public bool IsReady => sdkReady;
        public bool IsAdInProgress => adInProgress;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (initializeOnAwake) Initialize();
        }

        public void Initialize()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            CG_Initialize(gameObject.name);
#else
            Debug.Log("[Namma Yatra] CrazyGames bridge is active only in a WebGL player.");
#endif
        }

        // Called by the JavaScript bridge through Unity SendMessage.
        public void OnCrazyGamesReady(string status)
        {
            sdkReady = status == "ready";
            if (sdkReady) onSdkReady?.Invoke();
            else onSdkUnavailable?.Invoke();
            Debug.Log("[Namma Yatra] CrazyGames SDK status: " + status);
        }

        public void GameplayStart()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (sdkReady) CG_GameplayStart();
#endif
        }

        public void GameplayStop()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (sdkReady) CG_GameplayStop();
#endif
        }

        public void RequestMidgameAd() => RequestAd("midgame");
        public void RequestRewardedAd() => RequestAd("rewarded");

        private void RequestAd(string type)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!sdkReady || adInProgress) { onAdError?.Invoke("SDK_NOT_READY_OR_AD_BUSY"); return; }
            CG_RequestAd(type);
#else
            Debug.Log("[Namma Yatra] Ad request ignored outside CrazyGames WebGL.");
            onAdError?.Invoke("NOT_RUNNING_ON_CRAZYGAMES_WEBGL");
#endif
        }

        public void OnCrazyAdStarted(string type)
        {
            if (adInProgress) return;
            adInProgress = true;
            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        public void OnCrazyAdFinished(string type)
        {
            RestoreAfterAd();
            onAdFinished?.Invoke();
        }

        public void OnCrazyAdError(string error)
        {
            RestoreAfterAd();
            onAdError?.Invoke(error);
            Debug.LogWarning("[Namma Yatra] CrazyGames ad error: " + error);
        }

        private void RestoreAfterAd()
        {
            if (!adInProgress) return;
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
            adInProgress = false;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            RestoreAfterAd();
        }
    }
}
