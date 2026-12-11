using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Every real-money product. Create products with these exact IDs in App Store Connect
    /// (and Google Play later). Never rename or remove a shipped ID; add new ones at the end.
    /// </summary>
    public static class StoreCatalog
    {
        public const string RemoveAds = "com.mmsgamingco.ricomet.removeads";
        public const string StarterPack = "com.mmsgamingco.ricomet.starterpack";
        public const string CometBundle = "com.mmsgamingco.ricomet.cometbundle";
        public const string ShardsSmall = "com.mmsgamingco.ricomet.shards500";
        public const string ShardsMedium = "com.mmsgamingco.ricomet.shards3000";
        public const string ShardsLarge = "com.mmsgamingco.ricomet.shards6500";
        public const string ShardsHuge = "com.mmsgamingco.ricomet.shards14000";
        public const string PrismsSmall = "com.mmsgamingco.ricomet.prisms100";
        public const string PrismsMedium = "com.mmsgamingco.ricomet.prisms300";
        public const string PrismsLarge = "com.mmsgamingco.ricomet.prisms650";

        public const int StarterPackShards = 600;

        public static readonly StoreProduct[] All =
        {
            new StoreProduct(StarterPack, StoreProductKind.NonConsumable, "Starter Pack",
                "Volt comet and 600 Shards. One time only.", "$1.99", profile =>
                {
                    profile.Unlock("comet_volt");
                    profile.Earn(StarterPackShards);
                }),

            new StoreProduct(RemoveAds, StoreProductKind.NonConsumable, "Remove Ads",
                "No more ads between runs. Ad rewards become free.", "$3.99", profile => { }),

            new StoreProduct(CometBundle, StoreProductKind.NonConsumable, "Comet Bundle",
                "Unlock every comet, including future ones.", "$7.99", profile =>
                {
                    foreach (CometDefinition comet in CometCatalog.All) profile.Unlock(comet.id);
                }),

            new StoreProduct(ShardsSmall, StoreProductKind.Consumable, "500 Shards",
                "A handful of Shards.", "$0.99", profile => profile.Earn(500)),

            new StoreProduct(ShardsMedium, StoreProductKind.Consumable, "3,000 Shards",
                "+20% bonus.", "$4.99", profile => profile.Earn(3000)),

            new StoreProduct(ShardsLarge, StoreProductKind.Consumable, "6,500 Shards",
                "+30% bonus.", "$9.99", profile => profile.Earn(6500)),

            new StoreProduct(ShardsHuge, StoreProductKind.Consumable, "14,000 Shards",
                "+40% bonus. Best value.", "$19.99", profile => profile.Earn(14000)),

            new StoreProduct(PrismsSmall, StoreProductKind.Consumable, "100 Prisms",
                "For premium skins and trails.", "$1.99", profile => profile.EarnPrisms(100)),

            new StoreProduct(PrismsMedium, StoreProductKind.Consumable, "300 Prisms",
                "+20% bonus.", "$4.99", profile => profile.EarnPrisms(300)),

            new StoreProduct(PrismsLarge, StoreProductKind.Consumable, "650 Prisms",
                "+30% bonus. Best value.", "$9.99", profile => profile.EarnPrisms(650)),
        };

        private static Dictionary<string, StoreProduct> byId;

        /// <summary>True for Prism packs (shown on their own row in the store).</summary>
        public static bool IsPrismPack(string id)
        {
            return id == PrismsSmall || id == PrismsMedium || id == PrismsLarge;
        }

        public static StoreProduct Get(string id)
        {
            if (byId == null)
            {
                byId = new Dictionary<string, StoreProduct>();
                foreach (StoreProduct product in All) byId[product.id] = product;
            }
            return id != null && byId.TryGetValue(id, out StoreProduct found) ? found : null;
        }
    }

}
