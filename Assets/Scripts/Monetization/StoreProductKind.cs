namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>How a store product behaves after it's bought.</summary>
    public enum StoreProductKind
    {
        /// <summary>Can be bought again and again (Shard packs).</summary>
        Consumable,
        /// <summary>Bought once and kept forever; restorable (Remove Ads, bundles).</summary>
        NonConsumable
    }

}
