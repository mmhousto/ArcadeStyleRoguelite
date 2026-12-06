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
        private static ICloudProfileBackend cloud;

        /// <summary>Off in tests (the bot playtest) so they never touch the player's cloud profile.</summary>
        public static bool cloudEnabled = true;

        /// <summary>Raised after the profile changes and is saved.</summary>
        public static event Action<PlayerProfile> profileChanged;

        public static PlayerProfile Current
        {
            get
            {
                if (current == null)
                {
                    current = SaveSystem.Load<PlayerProfile>(PlayerProfile.Slot);
                    if (current.firstPlayTicks == 0) current.firstPlayTicks = DateTime.UtcNow.Ticks;
                }
                return current;
            }
        }

        /// <summary>Drops the cached profile so the next read loads from disk (tests, save folder changes).</summary>
        public static void Reload()
        {
            current = null;
        }

        /// <summary>Called by the Cloud Save adapter before the first scene loads.</summary>
        public static void RegisterCloud(ICloudProfileBackend backend)
        {
            cloud = backend;
        }

        public static void Save()
        {
            SaveSystem.Save(Current, PlayerProfile.Slot);
            if (cloudEnabled) cloud?.QueueUpload(Current);
            profileChanged?.Invoke(Current);
        }

        /// <summary>Merges the cloud copy into the local profile (after sign-in) and saves the result.</summary>
        public static void ApplyCloud(PlayerProfile cloudProfile)
        {
            if (!cloudEnabled) return;
            if (cloudProfile == null)
            {
                // Nothing in the cloud yet: upload what this device has.
                cloud?.QueueUpload(Current);
                return;
            }
            current = PlayerProfile.Merge(Current, cloudProfile);
            Save();
        }

        /// <summary>Counts a finished run (for the ad rules).</summary>
        public static void RecordRunFinished()
        {
            Current.runsFinished++;
            Current.runsSinceInterstitial++;
            Save();
        }

        public static void RecordInterstitial(long nowTicks)
        {
            Current.lastInterstitialTicks = nowTicks;
            Current.runsSinceInterstitial = 0;
            Save();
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
