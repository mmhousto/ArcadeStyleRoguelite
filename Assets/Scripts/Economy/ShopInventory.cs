using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The shop between sectors: three upgrades priced by rarity, a shield repair, and a
    /// reroll that gets pricier each time. Pure rules; WaveDirector applies purchases.
    /// </summary>
    public class ShopInventory
    {
        public const int UpgradeOffers = 3;
        public const int RepairPrice = 12;
        public const int FirstRerollPrice = 5;
        public const int RerollPriceStep = 5;

        public List<ShopOffer> Offers { get; private set; } = new List<ShopOffer>();
        public int RerollPrice { get; private set; } = FirstRerollPrice;

        public static int PriceFor(UpgradeRarity rarity)
        {
            switch (rarity)
            {
                case UpgradeRarity.Rare: return 25;
                case UpgradeRarity.Epic: return 40;
                case UpgradeRarity.Legendary: return 60;
                default: return 15;
            }
        }

        /// <summary>Fills the shop with fresh upgrade offers plus the repair.</summary>
        public void Stock(SeededRandom random, UpgradeInventory inventory)
        {
            Offers = new List<ShopOffer>();
            foreach (UpgradeDefinition upgrade in UpgradeCatalog.RollOffer(random, inventory, UpgradeOffers))
                Offers.Add(new ShopOffer { kind = ShopOfferKind.Upgrade, upgrade = upgrade, price = PriceFor(upgrade.rarity) });
            Offers.Add(new ShopOffer { kind = ShopOfferKind.Repair, price = RepairPrice });
        }

        /// <summary>Can this be bought right now with the given Sparks?</summary>
        public static bool CanBuy(ShopOffer offer, int sparks, bool shieldsFull)
        {
            if (offer == null || offer.sold || sparks < offer.price) return false;
            if (offer.kind == ShopOfferKind.Repair && shieldsFull) return false;
            return true;
        }

        /// <summary>Restocks the upgrades (not the repair) and raises the reroll price.</summary>
        public void Reroll(SeededRandom random, UpgradeInventory inventory)
        {
            Stock(random, inventory);
            RerollPrice += RerollPriceStep;
        }
    }

}
