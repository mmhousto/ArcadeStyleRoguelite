using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// How the playtest bot shops: repair first if hurt, then the rarest upgrade it can
    /// afford (Rare or better always beats Common), then nothing.
    /// </summary>
    public static class BotShopper
    {
        /// <summary>The next thing to buy, or null to leave the shop.</summary>
        public static ShopOffer ChooseNext(IReadOnlyList<ShopOffer> offers, int sparks, bool shieldsFull)
        {
            if (offers == null) return null;

            foreach (ShopOffer offer in offers)
            {
                if (offer.kind == ShopOfferKind.Repair && ShopInventory.CanBuy(offer, sparks, shieldsFull))
                    return offer;
            }

            var upgrades = new List<UpgradeDefinition>();
            var byUpgrade = new Dictionary<UpgradeDefinition, ShopOffer>();
            foreach (ShopOffer offer in offers)
            {
                if (offer.kind != ShopOfferKind.Upgrade || !ShopInventory.CanBuy(offer, sparks, shieldsFull)) continue;
                upgrades.Add(offer.upgrade);
                byUpgrade[offer.upgrade] = offer;
            }

            UpgradeDefinition best = BotUpgradePicker.Choose(upgrades);
            return best != null ? byUpgrade[best] : null;
        }
    }

}
