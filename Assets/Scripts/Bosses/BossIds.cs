namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Stable boss IDs used by sectors and saves. Never rename a shipped ID.
    /// </summary>
    public static class BossIds
    {
        public const string Prism = "boss_prism";
        public const string Serpent = "boss_serpent";
        public const string Core = "boss_core";

        /// <summary>Name shown in banners and the health bar.</summary>
        public static string DisplayName(string bossId)
        {
            switch (bossId)
            {
                case Prism: return "PRISM";
                case Serpent: return "SERPENT";
                case Core: return "THE CORE";
                default: return "BOSS";
            }
        }
    }

}
