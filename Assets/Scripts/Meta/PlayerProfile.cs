using System;
using System.Collections.Generic;
using Com.MMsGamingCo.Core;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Permanent progress: Shards, unlocked and selected comet, and Lab upgrade levels.
    /// Saved with SaveSystem in the "profile" slot. Lab levels are stored as two parallel
    /// arrays because JsonUtility can't save dictionaries.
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

        public override void Normalize()
        {
            if (unlockedComets == null) unlockedComets = new string[0];
            if (labIds == null) labIds = new string[0];
            if (labLevels == null) labLevels = new int[0];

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
    }

}
