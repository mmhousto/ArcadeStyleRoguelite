namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Rules for spending Shards: unlocking comets and buying Lab levels. Pure, so it's tested;
    /// ProfileService saves the result.
    /// </summary>
    public static class MetaShop
    {
        public static bool CanUnlock(PlayerProfile profile, CometDefinition comet)
        {
            return profile != null && comet != null && !profile.IsUnlocked(comet.id) && profile.shards >= comet.price;
        }

        public static bool Unlock(PlayerProfile profile, CometDefinition comet)
        {
            if (!CanUnlock(profile, comet) || !profile.Spend(comet.price)) return false;
            profile.Unlock(comet.id);
            return true;
        }

        public static bool Select(PlayerProfile profile, CometDefinition comet)
        {
            if (profile == null || comet == null || !profile.IsUnlocked(comet.id)) return false;
            profile.selectedComet = comet.id;
            return true;
        }

        public static bool CanBuyLab(PlayerProfile profile, LabUpgrade upgrade)
        {
            if (profile == null || upgrade == null) return false;
            int cost = upgrade.NextCost(profile.GetLabLevel(upgrade.id));
            return cost >= 0 && profile.shards >= cost;
        }

        public static bool BuyLab(PlayerProfile profile, LabUpgrade upgrade)
        {
            if (!CanBuyLab(profile, upgrade)) return false;
            int level = profile.GetLabLevel(upgrade.id);
            if (!profile.Spend(upgrade.NextCost(level))) return false;
            profile.SetLabLevel(upgrade.id, level + 1);
            return true;
        }
    }

}
