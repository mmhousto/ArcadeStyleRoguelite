namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// A one-time goal. Earning it adds an upgrade to the run pool and pays Prisms.
    /// </summary>
    public class FeatDefinition
    {
        /// <summary>Stable ID. Saved in the profile; never rename after release.</summary>
        public string id;
        public string displayName;
        public string description;
        /// <summary>Upgrade that stays out of standard runs until this feat is earned.</summary>
        public string unlocksUpgrade;
        public int prisms;

        public FeatDefinition(string id, string displayName, string description, string unlocksUpgrade, int prisms)
        {
            this.id = id;
            this.displayName = displayName;
            this.description = description;
            this.unlocksUpgrade = unlocksUpgrade;
            this.prisms = prisms;
        }
    }

}
