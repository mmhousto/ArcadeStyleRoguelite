using System;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The game's single entry point for ads. A backend registers itself (LevelPlay when
    /// installed); otherwise test ads run in the Editor and development builds. Applies the
    /// ad rules and Remove Ads, and mutes the game while an ad plays.
    /// </summary>
    public static class AdsService
    {
        private static IAdsBackend backend;
        private static bool initialized;

        public static bool IsShowing { get; private set; }

        /// <summary>Called by a backend adapter before the first scene loads.</summary>
        public static void Register(IAdsBackend adsBackend)
        {
            backend = adsBackend;
        }

        public static void Initialize()
        {
            if (initialized) return;
            initialized = true;

            MonetizationConfig config = MonetizationConfig.Instance;
            if (backend == null && config.UseTestServices)
                backend = new TestAdsBackend();
            backend?.Initialize(config);
        }

        /// <summary>Can a rewarded ad be offered right now? Always true with Remove Ads (no video).</summary>
        public static bool CanOfferRewarded(AdPlacement placement)
        {
            if (ProfileService.Current.RewardsWithoutAds) return true;
            return backend != null && backend.IsRewardedReady(placement) && !IsShowing;
        }

        /// <summary>Shows a rewarded ad (or skips it with Remove Ads) and reports whether to give the reward.</summary>
        public static void ShowRewarded(AdPlacement placement, Action<bool> done)
        {
            if (ProfileService.Current.RewardsWithoutAds)
            {
                done?.Invoke(true);
                return;
            }
            if (backend == null || !backend.IsRewardedReady(placement) || IsShowing)
            {
                done?.Invoke(false);
                return;
            }

            BeginAd();
            backend.ShowRewarded(placement, rewarded =>
            {
                EndAd();
                done?.Invoke(rewarded);
            });
        }

        /// <summary>Between runs: shows an interstitial if the rules allow it, then continues.</summary>
        public static void ShowInterstitialIfDue(Action then)
        {
            PlayerProfile profile = ProfileService.Current;
            if (backend == null || !backend.IsInterstitialReady || IsShowing || !AdRules.InterstitialAllowed(profile, DateTime.UtcNow.Ticks))
            {
                then?.Invoke();
                return;
            }

            BeginAd();
            ProfileService.RecordInterstitial(DateTime.UtcNow.Ticks);
            backend.ShowInterstitial(() =>
            {
                EndAd();
                then?.Invoke();
            });
        }

        private static void BeginAd()
        {
            IsShowing = true;
            AudioListener.pause = true;
        }

        private static void EndAd()
        {
            IsShowing = false;
            AudioListener.pause = false;
        }
    }

}
