using System;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// One real-money product. The id is the App Store / Play product ID and is saved in
    /// profiles, so it never changes once shipped.
    /// </summary>
    public class StoreProduct
    {
        public readonly string id;
        public readonly StoreProductKind kind;
        public readonly string displayName;
        public readonly string description;
        /// <summary>Shown until the store returns the real localized price.</summary>
        public readonly string fallbackPrice;
        /// <summary>What buying it gives the player.</summary>
        public readonly Action<PlayerProfile> grant;

        public StoreProduct(string id, StoreProductKind kind, string displayName, string description, string fallbackPrice, Action<PlayerProfile> grant)
        {
            this.id = id;
            this.kind = kind;
            this.displayName = displayName;
            this.description = description;
            this.fallbackPrice = fallbackPrice;
            this.grant = grant;
        }
    }

}
