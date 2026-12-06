using System;
using System.Collections;
using System.Runtime.InteropServices;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet.Services
{

    /// <summary>
    /// LevelPlay (Ads Mediation package) rewarded and interstitial ads. Only compiles when the
    /// package is installed, and only takes over once MonetizationConfig has an App Key, so
    /// test ads keep working until the dashboard is set up. Asks for App Tracking
    /// Transparency on iOS before starting LevelPlay.
    /// </summary>
    public class LevelPlayAdsBackend : MonoBehaviour, IAdsBackend
    {
        #region Fields/Variables

        private const float RetrySeconds = 10f;

        private MonetizationConfig config;
        private LevelPlayRewardedAd rewardedAd;
        private LevelPlayInterstitialAd interstitialAd;
        private Action<bool> rewardedDone;
        private Action interstitialDone;
        private bool rewardEarned;

        public bool IsRewardedReady { get { return rewardedAd != null && rewardedAd.IsAdReady(); } }
        public bool IsInterstitialReady { get { return interstitialAd != null && interstitialAd.IsAdReady(); } }

        #endregion

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            // Without an App Key, leave AdsService on test ads.
            if (string.IsNullOrEmpty(MonetizationConfig.Instance.AppKey)) return;

            GameObject host = new GameObject("LevelPlay Ads");
            DontDestroyOnLoad(host);
            AdsService.Register(host.AddComponent<LevelPlayAdsBackend>());
        }

        #region Public Methods

        public void Initialize(MonetizationConfig monetizationConfig)
        {
            config = monetizationConfig;
            StartCoroutine(InitializeRoutine());
        }

        public void ShowRewarded(Action<bool> done)
        {
            if (!IsRewardedReady)
            {
                done?.Invoke(false);
                return;
            }
            rewardedDone = done;
            rewardEarned = false;
            rewardedAd.ShowAd();
        }

        public void ShowInterstitial(Action done)
        {
            if (!IsInterstitialReady)
            {
                done?.Invoke();
                return;
            }
            interstitialDone = done;
            interstitialAd.ShowAd();
        }

        #endregion

        #region Initialization

        private IEnumerator InitializeRoutine()
        {
#if UNITY_IOS && !UNITY_EDITOR
            yield return RequestTrackingAuthorization();
#else
            yield return null;
#endif
            LevelPlay.OnInitSuccess += OnInitSuccess;
            LevelPlay.OnInitFailed += OnInitFailed;
            LevelPlay.Init(config.AppKey);
        }

        private void OnDestroy()
        {
            LevelPlay.OnInitSuccess -= OnInitSuccess;
            LevelPlay.OnInitFailed -= OnInitFailed;
        }

        private void OnInitSuccess(LevelPlayConfiguration configuration)
        {
            if (!string.IsNullOrEmpty(config.RewardedAdUnit))
            {
                rewardedAd = new LevelPlayRewardedAd(config.RewardedAdUnit);
                rewardedAd.OnAdLoaded += info => { };
                rewardedAd.OnAdLoadFailed += error => RetryLoad(rewardedAd.LoadAd);
                rewardedAd.OnAdDisplayFailed += (info, error) => FinishRewarded(false);
                rewardedAd.OnAdRewarded += (info, reward) => rewardEarned = true;
                rewardedAd.OnAdClosed += info => FinishRewarded(rewardEarned);
                rewardedAd.LoadAd();
            }

            if (!string.IsNullOrEmpty(config.InterstitialAdUnit))
            {
                interstitialAd = new LevelPlayInterstitialAd(config.InterstitialAdUnit);
                interstitialAd.OnAdLoaded += info => { };
                interstitialAd.OnAdLoadFailed += error => RetryLoad(interstitialAd.LoadAd);
                interstitialAd.OnAdDisplayFailed += (info, error) => FinishInterstitial();
                interstitialAd.OnAdClosed += info => FinishInterstitial();
                interstitialAd.LoadAd();
            }
        }

        private void OnInitFailed(LevelPlayInitError error)
        {
            Debug.LogWarning("LevelPlay failed to start: " + error.ErrorMessage);
            StartCoroutine(RetryInit());
        }

        private IEnumerator RetryInit()
        {
            yield return new WaitForSecondsRealtime(RetrySeconds);
            LevelPlay.Init(config.AppKey);
        }

        #endregion

        #region Private Methods

        private void FinishRewarded(bool rewarded)
        {
            Action<bool> done = rewardedDone;
            rewardedDone = null;
            rewardedAd.LoadAd();
            done?.Invoke(rewarded);
        }

        private void FinishInterstitial()
        {
            Action done = interstitialDone;
            interstitialDone = null;
            interstitialAd.LoadAd();
            done?.Invoke();
        }

        private void RetryLoad(Action load)
        {
            StartCoroutine(RetryLoadRoutine(load));
        }

        private IEnumerator RetryLoadRoutine(Action load)
        {
            yield return new WaitForSecondsRealtime(RetrySeconds);
            load();
        }

        #endregion

        #region App Tracking Transparency

#if UNITY_IOS && !UNITY_EDITOR
        private delegate void TrackingCallback(int status);

        // Assets/Plugins/iOS/ATTRequester.mm
        [DllImport("__Internal")] private static extern int _ATT_GetStatus();
        [DllImport("__Internal")] private static extern void _ATT_RequestPermission(TrackingCallback callback);

        private const int TrackingNotDetermined = 0;
        private static bool trackingAnswered;

        [AOT.MonoPInvokeCallback(typeof(TrackingCallback))]
        private static void OnTrackingAnswered(int status)
        {
            trackingAnswered = true;
        }

        private IEnumerator RequestTrackingAuthorization()
        {
            if (_ATT_GetStatus() != TrackingNotDetermined) yield break;

            trackingAnswered = false;
            _ATT_RequestPermission(OnTrackingAnswered);
            yield return new WaitUntil(() => trackingAnswered);
        }
#endif

        #endregion
    }

}
