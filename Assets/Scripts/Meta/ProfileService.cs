using System;
using System.Collections.Generic;
using System.Threading.Tasks;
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

        // Every save slot that holds player data, for DeleteAllData.
        private static readonly string[] LocalSlots = { PlayerProfile.Slot, PrototypeSave.Slot, TutorialSave.Slot };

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
                    BackfillFeats(current);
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

        /// <summary>
        /// Deletes the player's data: the cloud save and cloud account first, then the saves on
        /// this device. Returns null when done, or an error message for the player. Settings
        /// (volume, haptics, ad choice) stay.
        /// </summary>
        public static async Task<string> DeleteAllData()
        {
            if (cloud != null && cloudEnabled && !await cloud.DeleteCloudData())
                return "Error: Could not reach the cloud to delete your data. Check your connection and try again.";

            foreach (string slot in LocalSlots)
                SaveSystem.Delete(slot);
            current = null;
            profileChanged?.Invoke(Current);
            return null;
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

        public static void EarnPrisms(int amount)
        {
            if (amount <= 0) return;
            Current.EarnPrisms(amount);
            Save();
        }

        public static bool BuyCosmetic(CosmeticDefinition item)
        {
            if (!MetaShop.BuyCosmetic(Current, item)) return false;
            Save();
            return true;
        }

        public static bool EquipCosmetic(CosmeticDefinition item)
        {
            if (!MetaShop.Equip(Current, item)) return false;
            Save();
            return true;
        }

        /// <summary>Starts today's missions if needed (saves only when they change).</summary>
        public static void RefreshMissions()
        {
            if (MissionBoard.EnsureDay(Current, DailyCalendar.Today())) Save();
        }

        /// <summary>Claims today's login reward. Returns it, or a reward with day 0 if already claimed.</summary>
        public static StreakReward ClaimLoginReward()
        {
            StreakReward reward = LoginStreak.Claim(Current, DailyCalendar.Today());
            if (reward.day > 0) Save();
            return reward;
        }

        /// <summary>Uses up today's Daily Run attempt.</summary>
        public static void StartDailyRun(int day)
        {
            DailyRunRules.Start(Current, day);
            Save();
        }

        /// <summary>
        /// Counts what a run did since the last snapshot toward missions and feats, and records
        /// the Daily Run score. Saves once.
        /// </summary>
        public static RunGoals ApplyRun(RunStats before, RunStats after, int dailyDay)
        {
            var goals = new RunGoals
            {
                missions = MissionBoard.Apply(Current, DailyCalendar.Today(), before, after),
                feats = FeatRules.Apply(Current, after),
            };
            if (after.daily) DailyRunRules.RecordScore(Current, dailyDay, after.score);
            Save();
            return goals;
        }

        /// <summary>
        /// Players from before 0.9 already beat bosses and cleared runs. Grant those feats once,
        /// so their upgrades aren't suddenly locked.
        /// </summary>
        private static void BackfillFeats(PlayerProfile profile)
        {
            if (profile.featsBackfilled) return;
            PrototypeSave records = SaveSystem.Load<PrototypeSave>(PrototypeSave.Slot);
            foreach (string id in FeatRules.FromRecords(records.bestSector, records.bestCombo))
                profile.AddFeat(id);
            profile.featsBackfilled = true;
            SaveSystem.Save(profile, PlayerProfile.Slot);
        }
    }

}
