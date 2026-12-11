namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The 7-day login streak: one reward a day, Prisms on day 7, then the cycle repeats.
    /// Missing a day starts over at day 1. Pure, so it's tested.
    /// </summary>
    public static class LoginStreak
    {
        public const int CycleLength = 7;

        private static readonly int[] DayShards = { 50, 75, 100, 125, 150, 200, 250 };
        private static readonly int[] DayPrisms = { 0, 0, 0, 0, 0, 0, 15 };

        public static StreakReward RewardFor(int streakDay)
        {
            int index = (streakDay - 1) % CycleLength;
            if (index < 0) index = 0;
            return new StreakReward { day = index + 1, shards = DayShards[index], prisms = DayPrisms[index] };
        }

        public static bool CanClaim(PlayerProfile profile, int today)
        {
            return profile != null && today > profile.lastLoginDay;
        }

        /// <summary>The streak day today's claim would be (1-7).</summary>
        public static int NextDay(PlayerProfile profile, int today)
        {
            bool continues = profile.lastLoginDay > 0 && profile.lastLoginDay == today - 1;
            return continues ? profile.streakDay % CycleLength + 1 : 1;
        }

        /// <summary>Pays today's reward. Returns it, or a reward with day 0 if already claimed.</summary>
        public static StreakReward Claim(PlayerProfile profile, int today)
        {
            if (!CanClaim(profile, today)) return new StreakReward();

            profile.streakDay = NextDay(profile, today);
            profile.lastLoginDay = today;
            StreakReward reward = RewardFor(profile.streakDay);
            profile.Earn(reward.shards);
            profile.EarnPrisms(reward.prisms);
            return reward;
        }
    }

}
