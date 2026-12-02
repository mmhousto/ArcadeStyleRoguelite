using System;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// A permanent Lab upgrade bought with Shards. Each level costs more. Effects are kept
    /// small on purpose: skill should matter more than grinding.
    /// </summary>
    public class LabUpgrade
    {
        /// <summary>Stable ID. Saved in the profile; never rename after release.</summary>
        public string id;
        public string displayName;
        /// <summary>What one level does.</summary>
        public string description;
        /// <summary>Shard cost of each level, in order. Length = max level.</summary>
        public int[] costs;
        public string icon;
        public Action<MetaStats, int> apply;

        public int MaxLevel { get { return costs.Length; } }

        public LabUpgrade(string id, string displayName, string description, string icon, int[] costs, Action<MetaStats, int> apply)
        {
            this.id = id;
            this.displayName = displayName;
            this.description = description;
            this.icon = icon;
            this.costs = costs;
            this.apply = apply;
        }

        /// <summary>Cost of the next level, or -1 when maxed.</summary>
        public int NextCost(int currentLevel)
        {
            return currentLevel >= 0 && currentLevel < costs.Length ? costs[currentLevel] : -1;
        }
    }

}
