namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Game Center leaderboard and achievement IDs. Create them with these exact IDs in App
    /// Store Connect. Never rename a shipped ID; add new ones at the end.
    /// </summary>
    public static class GameCenterIds
    {
        public const string BestScore = "ricomet.leaderboard.bestscore";
        /// <summary>Recurring leaderboard that resets daily (set it up as recurring in App Store Connect).</summary>
        public const string DailyRun = "ricomet.leaderboard.daily";

        public const string BeatPrism = "ricomet.achievement.prism";
        public const string BeatSerpent = "ricomet.achievement.serpent";
        public const string ClearRun = "ricomet.achievement.clearrun";
        public const string Combo50 = "ricomet.achievement.combo50";
        public const string Combo100 = "ricomet.achievement.combo100";
        public const string UnlockComet = "ricomet.achievement.newcomet";
    }

}
