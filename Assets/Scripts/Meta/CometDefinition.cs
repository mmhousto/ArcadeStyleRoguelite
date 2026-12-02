using System;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// A playable comet: a passive that changes its stats, and upgrades it starts every run with.
    /// </summary>
    public class CometDefinition
    {
        /// <summary>Stable ID. Saved in the profile; never rename after release.</summary>
        public string id;
        public string displayName;
        public string description;
        /// <summary>Shards to unlock. 0 = free.</summary>
        public int price;
        public string[] startingUpgrades = new string[0];
        public Action<CometStats> passive;

        public CometDefinition(string id, string displayName, string description, int price, string[] startingUpgrades, Action<CometStats> passive)
        {
            this.id = id;
            this.displayName = displayName;
            this.description = description;
            this.price = price;
            this.startingUpgrades = startingUpgrades ?? new string[0];
            this.passive = passive;
        }
    }

}
