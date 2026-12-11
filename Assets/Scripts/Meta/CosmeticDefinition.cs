namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// A purely visual item. Colors are hex strings so this stays free of Unity types;
    /// PlayerLook turns them into colors. A skin with two colors pulses between them;
    /// a trail blends through all of its colors.
    /// </summary>
    public class CosmeticDefinition
    {
        /// <summary>Stable ID. Saved in the profile; never rename after release.</summary>
        public string id;
        public CosmeticSlot slot;
        public string displayName;
        public string[] colors;
        /// <summary>Price in Shards, or 0.</summary>
        public int shards;
        /// <summary>Price in Prisms, or 0. Items cost Shards or Prisms, never both.</summary>
        public int prisms;

        public CosmeticDefinition(string id, CosmeticSlot slot, string displayName, string[] colors, int shards, int prisms)
        {
            this.id = id;
            this.slot = slot;
            this.displayName = displayName;
            this.colors = colors;
            this.shards = shards;
            this.prisms = prisms;
        }

        public bool IsFree { get { return shards <= 0 && prisms <= 0; } }
    }

}
