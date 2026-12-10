using System;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>An ad network (LevelPlay, or the test ads in the Editor).</summary>
    public interface IAdsBackend
    {
        void Initialize(MonetizationConfig config);
        bool IsRewardedReady(AdPlacement placement);
        bool IsInterstitialReady { get; }
        /// <summary>Calls done(true) only if the player watched to the reward.</summary>
        void ShowRewarded(AdPlacement placement, Action<bool> done);
        /// <summary>Calls done when the ad closes or fails.</summary>
        void ShowInterstitial(Action done);
    }

}
