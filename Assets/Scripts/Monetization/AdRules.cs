using System;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// When ads may be shown, from the design doc: interstitials only between runs, none in
    /// the first 3 runs or first day, at most one every 10 runs and 3 minutes, and never after
    /// any purchase. Pure, so it's tested.
    /// </summary>
    public static class AdRules
    {
        public const int FreeRuns = 3;
        public const int RunsBetweenInterstitials = 10;
        public static readonly TimeSpan TimeBetweenInterstitials = TimeSpan.FromMinutes(3);
        public static readonly TimeSpan FirstDay = TimeSpan.FromDays(1);

        public static bool InterstitialAllowed(PlayerProfile profile, long nowTicks)
        {
            if (profile == null || profile.InterstitialsRemoved) return false;
            if (profile.runsFinished <= FreeRuns) return false;
            if (profile.firstPlayTicks > 0 && nowTicks - profile.firstPlayTicks < FirstDay.Ticks) return false;
            if (profile.runsSinceInterstitial < RunsBetweenInterstitials) return false;
            if (profile.lastInterstitialTicks > 0 && nowTicks - profile.lastInterstitialTicks < TimeBetweenInterstitials.Ticks) return false;
            return true;
        }

    }

}
