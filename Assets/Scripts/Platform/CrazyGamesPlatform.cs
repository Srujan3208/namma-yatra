using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Events;

namespace NammaYatra.Platform
{
    /// <summary>CrazyGames WebGL SDK bridge. Safe no-op in Editor and native builds.</summary>
    public sealed class CrazyGamesPlatform : MonoBehaviour
    {
        public static CrazyGamesPlatform Instance { get; private set; }
        [SerializeField] private bool initializeOnAwake = true;
        [SerializeField] private UnityEvent onSdkReady;
        [SerializeField] private UnityEvent onSdkUnavailable;
        [SerializeField] private UnityEvent onAdFinished;
        [SerializeField] private UnityEvent<string> onAdError;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void CG_Initialize();
        [DllImport("__Internal")] private static extern int CG_GetSdkState();
        [DllImport("__Internal")] private static extern int CG_GetAdState();
        [DllImport("__Internal")] private static extern int CG_GetMuted();
        [DllImport("__Internal")] private static extern void CG_GameplayStart();
        [DllImport("__Internal")] private static extern void CG_GameplayStop();
        [DllImport("__Internal")] private static extern void CG_RequestAd(string type);
#endif

        private bool sdkReady;
        private bool sdkResolved;
        private bool adInProgress;
        private bool gameplayActive;
        private bool gameplayReported;
        private bool sdkMuted;
        private float previousTimeScale = 1f;
        private bool previousAudioPause;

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
            CG_Initialize();
#else
            Debug.Log("[Namma Yatra] CrazyGames bridge is active only in a WebGL player.");
#endif
        }

        private void Update()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!sdkResolved)
            {
                int state = CG_GetSdkState();
                if (state != 0)
                {
                    sdkResolved = true;
                    sdkReady = state == 1;
                    if (sdkReady)
                    {
                        onSdkReady?.Invoke();
                        if (gameplayActive) ReportGameplayStart();
                    }
                    else onSdkUnavailable?.Invoke();
                    Debug.Log("[Namma Yatra] CrazyGames SDK status: " + (sdkReady ? "ready" : "unavailable"));
                }
            }

            bool muted = CG_GetMuted() != 0;
            if (muted != sdkMuted)
            {
                sdkMuted = muted;
                AudioListener.volume = sdkMuted ? 0f : 1f;
            }

            int adState = CG_GetAdState();
            if (adState == 1) OnAdStarted();
            else if (adState == 2) OnAdFinished();
            else if (adState == 3) OnAdError("AD_ERROR_OR_SDK_UNAVAILABLE");
#endif
        }

        public void SetGameplayActive(bool active)
        {
            gameplayActive = active;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!sdkReady) return;
            if (active) ReportGameplayStart();
            else if (gameplayReported)
            {
                CG_GameplayStop();
                gameplayReported = false;
            }
#endif
        }

        public void GameplayStart() => SetGameplayActive(true);
        public void GameplayStop() => SetGameplayActive(false);

        private void ReportGameplayStart()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (sdkReady && gameplayActive && !gameplayReported)
            {
                CG_GameplayStart();
                gameplayReported = true;
            }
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

        private void OnAdStarted()
        {
            if (adInProgress) return;
            adInProgress = true;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (gameplayReported) { CG_GameplayStop(); gameplayReported = false; }
#endif
            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        private void OnAdFinished()
        {
            RestoreAfterAd();
            onAdFinished?.Invoke();
        }

        private void OnAdError(string error)
        {
            RestoreAfterAd();
            onAdError?.Invoke(error);
        }

        private void RestoreAfterAd()
        {
            if (!adInProgress) return;
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
            adInProgress = false;
            ReportGameplayStart();
        }

        private void OnDestroy()
        {
            gameplayActive = false;
            if (Instance == this) Instance = null;
            RestoreAfterAd();
            if (sdkMuted) AudioListener.volume = 1f;
        }
    }
}