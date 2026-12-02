using System;
using Com.MMsGamingCo.Core;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The player's profile, loaded once and saved after every change. Menus and the run
    /// use this instead of touching SaveSystem directly.
    /// </summary>
    public static class ProfileService
    {
        private static PlayerProfile current;

        /// <summary>Raised after the profile changes and is saved.</summary>
        public static event Action<PlayerProfile> profileChanged;

        public static PlayerProfile Current
        {
            get
            {
                if (current == null) current = SaveSystem.Load<PlayerProfile>(PlayerProfile.Slot);
                return current;
            }
        }

        /// <summary>Drops the cached profile so the next read loads from disk (tests, save folder changes).</summary>
        public static void Reload()
        {
            current = null;
        }

        public static void Save()
        {
            SaveSystem.Save(Current, PlayerProfile.Slot);
            profileChanged?.Invoke(Current);
        }

        public static bool UnlockComet(CometDefinition comet)
        {
            if (!MetaShop.Unlock(Current, comet)) return false;
            MetaShop.Select(Current, comet);
            Save();
            return true;
        }

        public static bool SelectComet(CometDefinition comet)
        {
            if (!MetaShop.Select(Current, comet)) return false;
            Save();
            return true;
        }

        public static bool BuyLab(LabUpgrade upgrade)
        {
            if (!MetaShop.BuyLab(Current, upgrade)) return false;
            Save();
            return true;
        }

        public static void EarnShards(int amount)
        {
            if (amount <= 0) return;
            Current.Earn(amount);
            Save();
        }
    }

}
