namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// What the Lab adds to every run, built from the profile's Lab levels.
    /// </summary>
    public class MetaStats
    {
        public int extraShields;
        public int freeRerolls;
        public int startSparks;
        public float shardMultiplier = 1f;
        public int extraUpgradeChoices;
        /// <summary>Fraction off shop prices (0.1 = 10% off).</summary>
        public float shopDiscount;
        public float focusMultiplier = 1f;
        public float killRefundBonus;

        public static MetaStats Build(PlayerProfile profile)
        {
            var stats = new MetaStats();
            if (profile == null) return stats;

            foreach (LabUpgrade upgrade in LabCatalog.All)
            {
                int level = profile.GetLabLevel(upgrade.id);
                if (level > 0) upgrade.apply(stats, level);
            }
            return stats;
        }

        /// <summary>Applies the stat parts to the comet (the rest is used by the run itself).</summary>
        public void ApplyTo(CometStats stats)
        {
            stats.maxShields += extraShields;
            stats.focusSeconds *= focusMultiplier;
            stats.killRefund += killRefundBonus;
        }
    }

}
