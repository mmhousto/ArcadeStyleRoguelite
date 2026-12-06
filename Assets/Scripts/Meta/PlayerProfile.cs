using System;
using System.Collections.Generic;
using Com.MMsGamingCo.Core;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Permanent progress: Shards, unlocked and selected comet, Lab upgrade levels, store
    /// purchases and the counters ad rules need. Saved with SaveSystem in the "profile" slot
    /// and synced to Cloud Save when signed in. Lab levels are stored as two parallel arrays
    /// because JsonUtility can't save dictionaries.
    /// Schema 2 (0.8): ownedProducts, processedTransactions, purchaseCount, run and ad counters.
    /// </summary>
    [Serializable]
    public class PlayerProfile : SaveDataBase
    {
        public const string Slot = "profile";

        public int shards = 0;
        public int totalShardsEarned = 0;
        public string[] unlockedComets = new string[0];
        public string selectedComet = CometCatalog.DefaultId;
        public string[] labIds = new string[0];
        public int[] labLevels = new int[0];

        [Header("Store")]
        public string[] ownedProducts = new string[0];
        /// <summary>Recent consumable transaction IDs, so a re-delivered purchase isn't granted twice.</summary>
        public string[] processedTransactions = new string[0];
        public int purchaseCount = 0;

        [Header("Ads")]
        public int runsFinished = 0;
        public int runsSinceInterstitial = 0;
        public long firstPlayTicks = 0;
        public long lastInterstitialTicks = 0;

        /// <summary>How many transaction IDs to remember. Stores re-deliver recent ones, not old ones.</summary>
        public const int TransactionMemory = 50;

        public override int CurrentSchemaVersion { get { return 2; } }

        /// <summary>Any purchase removes interstitials (rewarded ads stay, because players choose them).</summary>
        public bool InterstitialsRemoved { get { return purchaseCount > 0 || OwnsProduct(StoreCatalog.RemoveAds); } }

        /// <summary>Remove Ads also turns rewarded ads into free rewards with no video.</summary>
        public bool RewardsWithoutAds { get { return OwnsProduct(StoreCatalog.RemoveAds); } }

        public override void Normalize()
        {
            if (unlockedComets == null) unlockedComets = new string[0];
            if (labIds == null) labIds = new string[0];
            if (labLevels == null) labLevels = new int[0];
            if (ownedProducts == null) ownedProducts = new string[0];
            if (processedTransactions == null) processedTransactions = new string[0];

            // The Comet Bundle covers comets added after it was bought.
            if (OwnsProduct(StoreCatalog.CometBundle))
                foreach (CometDefinition comet in CometCatalog.All) Unlock(comet.id);

            // The starter comet is always owned, and the selection must be something owned.
            if (!IsUnlocked(CometCatalog.DefaultId)) Unlock(CometCatalog.DefaultId);
            if (!IsUnlocked(selectedComet) || CometCatalog.Get(selectedComet) == null) selectedComet = CometCatalog.DefaultId;

            // Arrays written by an interrupted save could be different lengths.
            if (labLevels.Length != labIds.Length)
            {
                int[] fixedLevels = new int[labIds.Length];
                Array.Copy(labLevels, fixedLevels, Math.Min(labLevels.Length, labIds.Length));
                labLevels = fixedLevels;
            }

            if (shards < 0) shards = 0;
            base.Normalize();
        }

        public bool IsUnlocked(string cometId)
        {
            return Array.IndexOf(unlockedComets, cometId) >= 0;
        }

        public void Unlock(string cometId)
        {
            if (IsUnlocked(cometId)) return;
            var list = new List<string>(unlockedComets) { cometId };
            unlockedComets = list.ToArray();
        }

        public int GetLabLevel(string labId)
        {
            int index = Array.IndexOf(labIds, labId);
            return index >= 0 && index < labLevels.Length ? labLevels[index] : 0;
        }

        public void SetLabLevel(string labId, int level)
        {
            int index = Array.IndexOf(labIds, labId);
            if (index < 0)
            {
                var ids = new List<string>(labIds) { labId };
                var levels = new List<int>(labLevels) { level };
                labIds = ids.ToArray();
                labLevels = levels.ToArray();
            }
            else
            {
                labLevels[index] = level;
            }
        }

        /// <summary>Spends Shards. Returns false (and spends nothing) if there aren't enough.</summary>
        public bool Spend(int amount)
        {
            if (amount < 0 || shards < amount) return false;
            shards -= amount;
            return true;
        }

        public void Earn(int amount)
        {
            if (amount <= 0) return;
            shards += amount;
            totalShardsEarned += amount;
        }

        public bool OwnsProduct(string productId)
        {
            return ownedProducts != null && Array.IndexOf(ownedProducts, productId) >= 0;
        }

        public void AddOwnedProduct(string productId)
        {
            if (OwnsProduct(productId)) return;
            ownedProducts = Add(ownedProducts, productId);
        }

        public bool HasProcessedTransaction(string transactionId)
        {
            return !string.IsNullOrEmpty(transactionId) && Array.IndexOf(processedTransactions, transactionId) >= 0;
        }

        /// <summary>Remembers a transaction ID, keeping only the most recent ones.</summary>
        public void RecordTransaction(string transactionId)
        {
            if (string.IsNullOrEmpty(transactionId) || HasProcessedTransaction(transactionId)) return;

            var list = new List<string>(processedTransactions) { transactionId };
            if (list.Count > TransactionMemory) list.RemoveRange(0, list.Count - TransactionMemory);
            processedTransactions = list.ToArray();
        }

        /// <summary>
        /// Combines a local and a cloud profile. The newer one wins for Shards and the selected
        /// comet; everything that can only be gained (comets, purchases, Lab levels, counters) is
        /// kept from both, so nothing bought or unlocked on either device is lost.
        /// </summary>
        public static PlayerProfile Merge(PlayerProfile local, PlayerProfile cloud)
        {
            if (local == null) return cloud;
            if (cloud == null) return local;

            PlayerProfile newer = Newest(local, cloud);
            PlayerProfile older = newer == local ? cloud : local;

            foreach (string id in older.unlockedComets) newer.Unlock(id);
            foreach (string id in older.ownedProducts) newer.AddOwnedProduct(id);
            foreach (string id in older.processedTransactions) newer.RecordTransaction(id);
            for (int i = 0; i < older.labIds.Length && i < older.labLevels.Length; i++)
            {
                if (older.labLevels[i] > newer.GetLabLevel(older.labIds[i]))
                    newer.SetLabLevel(older.labIds[i], older.labLevels[i]);
            }

            newer.totalShardsEarned = Math.Max(newer.totalShardsEarned, older.totalShardsEarned);
            newer.purchaseCount = Math.Max(newer.purchaseCount, older.purchaseCount);
            newer.runsFinished = Math.Max(newer.runsFinished, older.runsFinished);
            if (older.firstPlayTicks > 0 && (newer.firstPlayTicks == 0 || older.firstPlayTicks < newer.firstPlayTicks))
                newer.firstPlayTicks = older.firstPlayTicks;
            newer.lastInterstitialTicks = Math.Max(newer.lastInterstitialTicks, older.lastInterstitialTicks);

            newer.Normalize();
            return newer;
        }

        private static string[] Add(string[] array, string value)
        {
            var list = new List<string>(array) { value };
            return list.ToArray();
        }
    }

}
