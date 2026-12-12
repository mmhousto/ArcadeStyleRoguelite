using NUnit.Framework;
using Com.MMsGamingCo.Ricomet;

// Checks Prisms, cosmetic pricing rules, buying and equipping cosmetics, and the Prism packs in the store.
public class CosmeticsTests
{
    private static PlayerProfile NewProfile(int shards = 0, int prisms = 0)
    {
        var profile = new PlayerProfile { shards = shards, prisms = prisms };
        profile.Normalize();
        return profile;
    }

    [Test]
    public void DefaultsAreFreeOwnedAndEquipped()
    {
        PlayerProfile profile = NewProfile();
        Assert.IsTrue(CosmeticCatalog.Get(CosmeticCatalog.DefaultSkin).IsFree);
        Assert.IsTrue(CosmeticCatalog.Get(CosmeticCatalog.DefaultTrail).IsFree);
        Assert.AreEqual(CosmeticCatalog.DefaultSkin, profile.selectedSkin);
        Assert.AreEqual(CosmeticCatalog.DefaultTrail, profile.selectedTrail);
    }

    [Test]
    public void EveryItemCostsShardsOrPrismsButNotBoth()
    {
        foreach (CosmeticDefinition item in CosmeticCatalog.All)
        {
            Assert.IsFalse(item.shards > 0 && item.prisms > 0, item.id);
            Assert.Greater(item.colors.Length, 0, item.id);
            if (item.id != CosmeticCatalog.DefaultSkin && item.id != CosmeticCatalog.DefaultTrail)
                Assert.IsFalse(item.IsFree, item.id);
        }
    }

    [Test]
    public void BuyingWithShardsSpendsAndEquips()
    {
        CosmeticDefinition red = CosmeticCatalog.Get("skin_red");
        PlayerProfile profile = NewProfile(red.shards + 10);
        Assert.IsTrue(MetaShop.BuyCosmetic(profile, red));
        Assert.AreEqual(10, profile.shards);
        Assert.AreEqual("skin_red", profile.selectedSkin);
        Assert.IsFalse(MetaShop.BuyCosmetic(profile, red), "Can't buy twice.");
    }

    [Test]
    public void ShardItemsAreOneColorAndMultiColorItemsCostPrisms()
    {
        foreach (CosmeticDefinition item in CosmeticCatalog.All)
        {
            if (item.shards > 0) Assert.AreEqual(1, item.colors.Length, item.id);
            if (item.colors.Length > 1) Assert.Greater(item.prisms, 0, item.id);
            if (item.prisms > 0)
            {
                Assert.GreaterOrEqual(item.prisms, CosmeticCatalog.MinPrisms, item.id);
                Assert.LessOrEqual(item.prisms, CosmeticCatalog.MaxPrisms, item.id);
            }
        }
    }

    [Test]
    public void StyleRowsListFreeThenShardsThenPrismsByPrice()
    {
        foreach (CosmeticSlot slot in new[] { CosmeticSlot.Skin, CosmeticSlot.Trail })
        {
            var items = CosmeticCatalog.InSlot(slot);
            Assert.IsTrue(items[0].IsFree, slot.ToString());
            for (int i = 1; i < items.Count; i++)
            {
                CosmeticDefinition a = items[i - 1], b = items[i];
                Assert.AreEqual(slot, b.slot);
                if (a.prisms > 0) Assert.Greater(b.prisms, 0, "Prism items come last: " + b.id);
                if (a.prisms > 0 && b.prisms > 0) Assert.LessOrEqual(a.prisms, b.prisms, b.id);
            }
        }
    }

    [Test]
    public void BuyingWithPrismsLeavesShardsAlone()
    {
        CosmeticDefinition rainbow = CosmeticCatalog.Get("trail_rainbow");
        PlayerProfile profile = NewProfile(5000, rainbow.prisms);
        Assert.IsTrue(MetaShop.BuyCosmetic(profile, rainbow));
        Assert.AreEqual(0, profile.prisms);
        Assert.AreEqual(5000, profile.shards);
        Assert.AreEqual("trail_rainbow", profile.selectedTrail);
    }

    [Test]
    public void CantAffordMeansNothingChanges()
    {
        CosmeticDefinition nebula = CosmeticCatalog.Get("skin_nebula");
        PlayerProfile profile = NewProfile(99999, nebula.prisms - 1);
        Assert.IsFalse(MetaShop.BuyCosmetic(profile, nebula));
        Assert.AreEqual(nebula.prisms - 1, profile.prisms);
        Assert.IsFalse(profile.OwnsCosmetic(nebula.id));
    }

    [Test]
    public void EquipNeedsOwnershipAndTheRightSlot()
    {
        PlayerProfile profile = NewProfile();
        Assert.IsFalse(MetaShop.Equip(profile, CosmeticCatalog.Get("trail_violet")));

        profile.AddCosmetic("trail_violet");
        Assert.IsTrue(MetaShop.Equip(profile, CosmeticCatalog.Get("trail_violet")));
        Assert.AreEqual("trail_violet", profile.selectedTrail);
        Assert.AreEqual(CosmeticCatalog.DefaultSkin, profile.selectedSkin);
    }

    [Test]
    public void NormalizeResetsUnownedOrWrongSlotSelections()
    {
        var profile = new PlayerProfile { selectedSkin = "skin_nebula", selectedTrail = "skin_cyan" };
        profile.Normalize();
        Assert.AreEqual(CosmeticCatalog.DefaultSkin, profile.selectedSkin);
        Assert.AreEqual(CosmeticCatalog.DefaultTrail, profile.selectedTrail);
    }

    [Test]
    public void PrismPacksGrantPrisms()
    {
        PlayerProfile profile = NewProfile();
        Assert.AreEqual(FulfillmentResult.Granted, StoreFulfillment.Grant(profile, StoreCatalog.PrismsMedium, "t1"));
        Assert.AreEqual(300, profile.prisms);
        Assert.AreEqual(0, profile.shards);
        Assert.IsTrue(StoreCatalog.IsPrismPack(StoreCatalog.PrismsSmall));
        Assert.IsFalse(StoreCatalog.IsPrismPack(StoreCatalog.ShardsSmall));
    }

    [Test]
    public void SpendPrismsNeverGoesNegative()
    {
        PlayerProfile profile = NewProfile(0, 5);
        Assert.IsFalse(profile.SpendPrisms(6));
        Assert.AreEqual(5, profile.prisms);
        Assert.IsFalse(profile.SpendPrisms(-1));
    }
}
