using System;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Fake ads for the Editor and development builds: a full-screen "TEST AD" card with a
    /// countdown, a Skip button on rewarded ads (no reward) and a Close button when done.
    /// </summary>
    public class TestAdsBackend : IAdsBackend
    {
        private const float AdSeconds = 2f;

        public bool IsRewardedReady(AdPlacement placement)
        {
            return true;
        }

        public bool IsInterstitialReady { get { return true; } }

        public void Initialize(MonetizationConfig config)
        {
            Debug.Log("Ads: LevelPlay not installed or configured, using test ads.");
        }

        public void ShowRewarded(AdPlacement placement, Action<bool> done)
        {
            TestAdOverlay.Show("REWARDED TEST AD", true, AdSeconds, done);
        }

        public void ShowInterstitial(Action done)
        {
            TestAdOverlay.Show("TEST AD", false, AdSeconds, watched => done?.Invoke());
        }
    }

}
