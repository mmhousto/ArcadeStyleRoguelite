namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Daily Run rules: one scored attempt per UTC day on a seed shared by everyone, flown with
    /// the starter comet, no Lab bonuses and the full upgrade pool, so the leaderboard is fair.
    /// Unlocks after a few runs or the first clear. Pure, so it's tested.
    /// </summary>
    public static class DailyRunRules
    {
        public const int RunsToUnlock = 3;

        public static bool IsUnlocked(PlayerProfile profile)
        {
            return profile != null && (profile.runsFinished >= RunsToUnlock || profile.HasFeat(FeatCatalog.ClearRun));
        }

        public static bool PlayedToday(PlayerProfile profile, int today)
        {
            return profile != null && profile.lastDailyDay == today;
        }

        public static bool CanStart(PlayerProfile profile, int today)
        {
            return IsUnlocked(profile) && !PlayedToday(profile, today);
        }

        /// <summary>Uses up today's attempt. Called when the run starts, so quitting doesn't give a retry.</summary>
        public static void Start(PlayerProfile profile, int today)
        {
            profile.lastDailyDay = today;
            profile.lastDailyScore = 0;
        }

        /// <summary>Records the attempt's score (it can rise again in endless).</summary>
        public static void RecordScore(PlayerProfile profile, int today, int score)
        {
            if (profile.lastDailyDay != today) return;
            if (score > profile.lastDailyScore) profile.lastDailyScore = score;
            if (score > profile.bestDailyScore) profile.bestDailyScore = score;
        }

        public static int Seed(int day)
        {
            return SeededRandom.DailySeed(DailyCalendar.Date(day));
        }
    }

}
