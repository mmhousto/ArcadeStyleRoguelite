using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet.Services
{

    /// <summary>
    /// LevelPlay (Ads Mediation package) rewarded and interstitial ads. Only compiles when the
    /// package is installed, and only takes over once MonetizationConfig has an App Key, so
    /// test ads keep working until the dashboard is set up. Waits for the player's ad consent
    /// (AdConsent, asked in the EEA and UK), passes it to LevelPlay, then asks for App Tracking
    /// Transparency on iOS (only if personalized ads are allowed) before starting LevelPlay.
    /// </summary>
    public class LevelPlayAdsBackend : MonoBehaviour, IAdsBackend
    {
        #region Fields/Variables

        private const float RetrySeconds = 10f;

        private MonetizationConfig config;
        // One rewarded ad unit per placement (Revive, Double Shards, Reroll), each loaded separately.
        private readonly Dictionary<AdPlacement, LevelPlayRewardedAd> rewardedAds = new Dictionary<AdPlacement, LevelPlayRewardedAd>();
        private LevelPlayInterstitialAd interstitialAd;
        private LevelPlayRewardedAd showingRewarded;
        private Action<bool> rewardedDone;
        private Action interstitialDone;
        private bool rewardEarned;

        public bool IsInterstitialReady { get { return interstitialAd != null && interstitialAd.IsAdReady(); } }

        #endregion

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            // Without an App Key, leave AdsService on test ads.
            if (string.IsNullOrEmpty(MonetizationConfig.Instance.AppKey)) return;
#if UNITY_EDITOR && !(UNITY_IOS || UNITY_ANDROID)
            // LevelPlay only runs (even its Editor mock ads) with an iOS or Android build target.
            return;
#endif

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

        public bool IsRewardedReady(AdPlacement placement)
        {
            return rewardedAds.TryGetValue(placement, out LevelPlayRewardedAd ad) && ad.IsAdReady()
                && !LevelPlayRewardedAd.IsPlacementCapped(config.rewardedPlacement);
        }

        public void ShowRewarded(AdPlacement placement, Action<bool> done)
        {
            if (!IsRewardedReady(placement))
            {
                done?.Invoke(false);
                return;
            }
            showingRewarded = rewardedAds[placement];
            rewardedDone = done;
            rewardEarned = false;
            showingRewarded.ShowAd(placementName: config.rewardedPlacement);
        }

        public void ShowInterstitial(Action done)
        {
            if (!IsInterstitialReady)
            {
                done?.Invoke();
                return;
            }
            interstitialDone = done;
            interstitialAd.ShowAd(placementName: config.interstitialPlacement);
        }

        #endregion

        #region Initialization

        private IEnumerator InitializeRoutine()
        {
            // Privacy settings must be set before LevelPlay starts; the main menu asks first.
            yield return new WaitUntil(() => !AdConsent.NeedsPrompt);
            ApplyPrivacy();
#if UNITY_IOS && !UNITY_EDITOR
            // Declining personalized ads means there's no reason to ask to track.
            if (AdConsent.PersonalizedAds) yield return RequestTrackingAuthorization();
#endif
            LevelPlay.OnInitSuccess += OnInitSuccess;
            LevelPlay.OnInitFailed += OnInitFailed;
            LevelPlay.Init(config.AppKey);
        }

        private void OnEnable()
        {
            AdConsent.consentChanged += OnConsentChanged;
        }

        private void OnDisable()
        {
            AdConsent.consentChanged -= OnConsentChanged;
        }

        private void OnDestroy()
        {
            LevelPlay.OnInitSuccess -= OnInitSuccess;
            LevelPlay.OnInitFailed -= OnInitFailed;
        }

        private void OnInitSuccess(LevelPlayConfiguration configuration)
        {
            foreach (AdPlacement placement in new[] { AdPlacement.Revive, AdPlacement.DoubleShards, AdPlacement.Reroll })
                CreateRewarded(placement, config.RewardedAdUnit(placement));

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

        private void CreateRewarded(AdPlacement placement, string adUnit)
        {
            if (string.IsNullOrEmpty(adUnit)) return;

            var ad = new LevelPlayRewardedAd(adUnit);
            ad.OnAdLoaded += info => { };
            ad.OnAdLoadFailed += error => RetryLoad(ad.LoadAd);
            ad.OnAdDisplayFailed += (info, error) => FinishRewarded(ad, false);
            ad.OnAdRewarded += (info, reward) => rewardEarned = true;
            ad.OnAdClosed += info => FinishRewarded(ad, rewardEarned);
            rewardedAds[placement] = ad;
            ad.LoadAd();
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

        #region Privacy

        /// <summary>GDPR consent for players in the consent regions; "do not sell or share" for anyone who declined.</summary>
        private static void ApplyPrivacy()
        {
            bool personalized = AdConsent.PersonalizedAds;
            if (AdConsent.IsRequired) LevelPlayPrivacySettings.SetGDPRConsent(personalized);
            LevelPlayPrivacySettings.SetCCPA(!personalized);
        }

        private void OnConsentChanged(bool personalized)
        {
            // Changes after start apply to the ads loaded from now on.
            ApplyPrivacy();
#if UNITY_IOS && !UNITY_EDITOR
            if (personalized) StartCoroutine(RequestTrackingAuthorization());
#endif
        }

        #endregion

        #region Private Methods

        private void FinishRewarded(LevelPlayRewardedAd ad, bool rewarded)
        {
            if (ad != showingRewarded) return;

            Action<bool> done = rewardedDone;
            rewardedDone = null;
            showingRewarded = null;
            ad.LoadAd();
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
