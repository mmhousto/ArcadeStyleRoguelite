using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The shop between sectors: three upgrades priced by rarity, a shield repair, and a
    /// reroll that gets pricier each time. Prices are set so a good sector (~200 Sparks)
    /// buys about two things, never everything. Pure rules; WaveDirector applies purchases.
    /// </summary>
    public class ShopInventory
    {
        public const int UpgradeOffers = 3;
        public const int RepairPrice = 50;
        public const int FirstRerollPrice = 30;
        public const int RerollPriceStep = 20;

        public List<ShopOffer> Offers { get; private set; } = new List<ShopOffer>();

        /// <summary>Fraction off upgrade and repair prices (the Lab's Haggler).</summary>
        public float Discount { get; set; }
        public int RerollPrice { get; private set; } = FirstRerollPrice;

        public static int PriceFor(UpgradeRarity rarity)
        {
            switch (rarity)
            {
                case UpgradeRarity.Rare: return 95;
                case UpgradeRarity.Epic: return 140;
                case UpgradeRarity.Legendary: return 190;
                default: return 60;
            }
        }

        /// <summary>Fills the shop with fresh upgrade offers plus the repair.</summary>
        public void Stock(SeededRandom random, UpgradeInventory inventory)
        {
            Offers = new List<ShopOffer>();
            foreach (UpgradeDefinition upgrade in UpgradeCatalog.RollOffer(random, inventory, UpgradeOffers))
                Offers.Add(new ShopOffer { kind = ShopOfferKind.Upgrade, upgrade = upgrade, price = Discounted(PriceFor(upgrade.rarity)) });
            Offers.Add(new ShopOffer { kind = ShopOfferKind.Repair, price = Discounted(RepairPrice) });
        }

        /// <summary>A price after the discount, never below 1.</summary>
        public int Discounted(int price)
        {
            float off = Discount < 0f ? 0f : Discount > 0.9f ? 0.9f : Discount;
            int result = (int)System.Math.Round(price * (1f - off));
            return result < 1 ? 1 : result;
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
