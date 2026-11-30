using System.Collections.Generic;
using NUnit.Framework;
using Com.MMsGamingCo.Ricomet;

// Checks shop stock, prices, what can be bought, rerolls, and how the bot shops.
public class ShopTests
{
    private static ShopInventory StockedShop(int seed = 1)
    {
        var shop = new ShopInventory();
        shop.Stock(new SeededRandom(seed), new UpgradeInventory());
        return shop;
    }

    [Test]
    public void ShopHasThreeUpgradesAndARepair()
    {
        ShopInventory shop = StockedShop();
        Assert.AreEqual(ShopInventory.UpgradeOffers + 1, shop.Offers.Count);
        Assert.AreEqual(1, shop.Offers.FindAll(o => o.kind == ShopOfferKind.Repair).Count);
    }

    [Test]
    public void RarerUpgradesCostMore()
    {
        Assert.Less(ShopInventory.PriceFor(UpgradeRarity.Common), ShopInventory.PriceFor(UpgradeRarity.Rare));
        Assert.Less(ShopInventory.PriceFor(UpgradeRarity.Rare), ShopInventory.PriceFor(UpgradeRarity.Epic));
        Assert.Less(ShopInventory.PriceFor(UpgradeRarity.Epic), ShopInventory.PriceFor(UpgradeRarity.Legendary));
    }

    [Test]
    public void OffersArePricedByRarity()
    {
        foreach (ShopOffer offer in StockedShop(7).Offers)
        {
            if (offer.kind == ShopOfferKind.Upgrade)
                Assert.AreEqual(ShopInventory.PriceFor(offer.upgrade.rarity), offer.price);
            else
                Assert.AreEqual(ShopInventory.RepairPrice, offer.price);
        }
    }

    [Test]
    public void CantBuyWithoutEnoughSparks()
    {
        var offer = new ShopOffer { kind = ShopOfferKind.Upgrade, price = 25 };
        Assert.IsFalse(ShopInventory.CanBuy(offer, 24, true));
        Assert.IsTrue(ShopInventory.CanBuy(offer, 25, true));
    }

    [Test]
    public void SoldOffersCantBeBoughtAgain()
    {
        var offer = new ShopOffer { kind = ShopOfferKind.Upgrade, price = 15, sold = true };
        Assert.IsFalse(ShopInventory.CanBuy(offer, 100, true));
    }

    [Test]
    public void RepairNeedsAMissingShield()
    {
        var repair = new ShopOffer { kind = ShopOfferKind.Repair, price = ShopInventory.RepairPrice };
        Assert.IsFalse(ShopInventory.CanBuy(repair, 100, true));
        Assert.IsTrue(ShopInventory.CanBuy(repair, 100, false));
    }

    [Test]
    public void RerollGetsPricier()
    {
        ShopInventory shop = StockedShop();
        int first = shop.RerollPrice;
        shop.Reroll(new SeededRandom(2), new UpgradeInventory());
        Assert.AreEqual(first + ShopInventory.RerollPriceStep, shop.RerollPrice);
        Assert.AreEqual(ShopInventory.UpgradeOffers + 1, shop.Offers.Count);
    }

    [Test]
    public void BotRepairsFirstWhenHurt()
    {
        ShopInventory shop = StockedShop();
        ShopOffer choice = BotShopper.ChooseNext(shop.Offers, 100, false);
        Assert.AreEqual(ShopOfferKind.Repair, choice.kind);
    }

    [Test]
    public void BotBuysRarestAffordableUpgrade()
    {
        var offers = new List<ShopOffer>
        {
            new ShopOffer { kind = ShopOfferKind.Upgrade, upgrade = UpgradeCatalog.Get("energy_capacity"), price = 15 },
            new ShopOffer { kind = ShopOfferKind.Upgrade, upgrade = UpgradeCatalog.Get("chain_lightning"), price = 25 },
            new ShopOffer { kind = ShopOfferKind.Repair, price = ShopInventory.RepairPrice },
        };

        Assert.AreEqual("chain_lightning", BotShopper.ChooseNext(offers, 30, true).upgrade.id);
        // Can't afford the Rare: settles for the Common.
        Assert.AreEqual("energy_capacity", BotShopper.ChooseNext(offers, 20, true).upgrade.id);
        Assert.IsNull(BotShopper.ChooseNext(offers, 5, true));
    }

    [Test]
    public void AGoodSectorCantBuyTheWholeShop()
    {
        // A strong Sector 1 earns about 200 Sparks. Even the cheapest possible shop
        // (three Commons plus a repair) must cost more, so every visit is a choice.
        int cheapestFullShop = ShopInventory.UpgradeOffers * ShopInventory.PriceFor(UpgradeRarity.Common) + ShopInventory.RepairPrice;
        Assert.Greater(cheapestFullShop, 200);
    }

    [Test]
    public void AGoodSectorBuysAboutTwoThings()
    {
        int rarePlusCommon = ShopInventory.PriceFor(UpgradeRarity.Rare) + ShopInventory.PriceFor(UpgradeRarity.Common);
        Assert.LessOrEqual(rarePlusCommon, 200);
    }
}
