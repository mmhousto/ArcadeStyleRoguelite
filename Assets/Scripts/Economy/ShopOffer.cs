namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// One thing for sale in the shop. Upgrades sell once; repairs can be bought again
    /// while shields are missing.
    /// </summary>
    public class ShopOffer
    {
        public ShopOfferKind kind;
        public UpgradeDefinition upgrade;
        public int price;
        public bool sold;
    }

}
