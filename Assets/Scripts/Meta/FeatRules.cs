using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Which feats a run earns, and which upgrades are still locked. Pure, so it's tested.
    /// </summary>
    public static class FeatRules
    {
        /// <summary>Feats a run snapshot qualifies for, earned or not.</summary>
        public static List<string> Qualifies(RunStats stats)
        {
            var ids = new List<string>();
            if (stats == null) return ids;
            if (stats.bossesDefeated >= 1) ids.Add(FeatCatalog.BeatPrism);
            if (stats.bestCombo >= 25) ids.Add(FeatCatalog.Combo25);
            if (stats.bestDashKills >= 5) ids.Add(FeatCatalog.MegaKill);
            if (stats.bossesDefeated >= 2) ids.Add(FeatCatalog.BeatSerpent);
            if (stats.victory || stats.bossesDefeated >= 3) ids.Add(FeatCatalog.ClearRun);
            if (stats.daily && stats.runsFinished > 0) ids.Add(FeatCatalog.FinishDaily);
            return ids;
        }

        /// <summary>Gives the profile any new feats from a run and pays their Prisms. Returns the new ones.</summary>
        public static List<FeatDefinition> Apply(PlayerProfile profile, RunStats stats)
        {
            var earned = new List<FeatDefinition>();
            foreach (string id in Qualifies(stats))
            {
                FeatDefinition feat = FeatCatalog.Get(id);
                if (feat == null || profile.HasFeat(id)) continue;
                profile.AddFeat(id);
                profile.EarnPrisms(feat.prisms);
                earned.Add(feat);
            }
            return earned;
        }

        /// <summary>
        /// Feats a player already earned before feats existed, from their best records.
        /// Bosses come in order, so best sector 2 means the Prism and the Serpent both fell.
        /// </summary>
        public static List<string> FromRecords(int bestSector, int bestCombo)
        {
            var ids = new List<string>();
            if (bestSector >= 1) ids.Add(FeatCatalog.BeatPrism);
            if (bestSector >= 2) ids.Add(FeatCatalog.BeatSerpent);
            if (bestSector >= 3) ids.Add(FeatCatalog.ClearRun);
            if (bestCombo >= 25) ids.Add(FeatCatalog.Combo25);
            return ids;
        }

        /// <summary>Upgrades kept out of standard runs until their feat is earned.</summary>
        public static HashSet<string> LockedUpgrades(PlayerProfile profile)
        {
            var locked = new HashSet<string>();
            foreach (FeatDefinition feat in FeatCatalog.All)
            {
                if (profile == null || !profile.HasFeat(feat.id))
                    locked.Add(feat.unlocksUpgrade);
            }
            return locked;
        }

        /// <summary>The feat that unlocks an upgrade, or null if it's never locked.</summary>
        public static FeatDefinition UnlockedBy(string upgradeId)
        {
            foreach (FeatDefinition feat in FeatCatalog.All)
                if (feat.unlocksUpgrade == upgradeId) return feat;
            return null;
        }
    }

}
