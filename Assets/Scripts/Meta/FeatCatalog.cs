using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Feats that unlock upgrades. Early runs have a smaller, simpler pool, and the rest is
    /// earned by playing. Never rename or remove a shipped ID; add new feats at the end.
    /// No comet's starting upgrade may be locked here.
    /// </summary>
    public static class FeatCatalog
    {
        public const string BeatPrism = "feat_prism";
        public const string Combo25 = "feat_combo25";
        public const string MegaKill = "feat_megakill";
        public const string BeatSerpent = "feat_serpent";
        public const string ClearRun = "feat_clear";
        public const string FinishDaily = "feat_daily";

        public static readonly FeatDefinition[] All =
        {
            new FeatDefinition(BeatPrism, "Prism Breaker", "Defeat the Prism.", "impact_heavy", 10),
            new FeatDefinition(Combo25, "Chain Reaction", "Reach a 25 combo.", "chain_overload", 10),
            new FeatDefinition(MegaKill, "Mega Kill", "Destroy 5 enemies in one dash.", "energy_rush", 10),
            new FeatDefinition(BeatSerpent, "Serpent Slayer", "Defeat the Serpent.", "trail_mine", 15),
            new FeatDefinition(ClearRun, "Core Breach", "Clear a full run.", "def_phase", 20),
            new FeatDefinition(FinishDaily, "Daily Driver", "Finish a Daily Run.", "eco_magnet", 10),
        };

        private static Dictionary<string, FeatDefinition> byId;

        public static FeatDefinition Get(string id)
        {
            if (byId == null)
            {
                byId = new Dictionary<string, FeatDefinition>();
                foreach (FeatDefinition feat in All) byId[feat.id] = feat;
            }
            if (string.IsNullOrEmpty(id)) return null;
            byId.TryGetValue(id, out FeatDefinition found);
            return found;
        }
    }

}
