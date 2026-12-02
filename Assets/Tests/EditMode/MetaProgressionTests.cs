using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Com.MMsGamingCo.Ricomet;

// Checks the player profile save, Shard rewards, comet unlocks, Lab purchases and their effect on runs.
public class MetaProgressionTests
{
    private static PlayerProfile NewProfile(int shards = 0)
    {
        var profile = new PlayerProfile { shards = shards };
        profile.Normalize();
        return profile;
    }

    #region Profile

    [Test]
    public void NewProfileOwnsAndFliesTheStarterComet()
    {
        PlayerProfile profile = NewProfile();
        Assert.IsTrue(profile.IsUnlocked(CometCatalog.DefaultId));
        Assert.AreEqual(CometCatalog.DefaultId, profile.selectedComet);
    }

    [Test]
    public void NormalizeFixesMissingArraysAndBadSelection()
    {
        var profile = new PlayerProfile { unlockedComets = null, labIds = null, labLevels = null, selectedComet = "comet_void", shards = -5 };
        profile.Normalize();

        Assert.IsNotNull(profile.labIds);
        Assert.IsNotNull(profile.labLevels);
        Assert.AreEqual(CometCatalog.DefaultId, profile.selectedComet);
        Assert.AreEqual(0, profile.shards);
    }

    [Test]
    public void NormalizeDropsUnknownSelectedComet()
    {
        var profile = new PlayerProfile { unlockedComets = new[] { "comet_removed" }, selectedComet = "comet_removed" };
        profile.Normalize();
        Assert.AreEqual(CometCatalog.DefaultId, profile.selectedComet);
    }

    [Test]
    public void NormalizeRepairsMismatchedLabArrays()
    {
        var profile = new PlayerProfile { labIds = new[] { "lab_sparks", "lab_focus" }, labLevels = new[] { 2 } };
        profile.Normalize();

        Assert.AreEqual(2, profile.labLevels.Length);
        Assert.AreEqual(2, profile.GetLabLevel("lab_sparks"));
        Assert.AreEqual(0, profile.GetLabLevel("lab_focus"));
    }

    [Test]
    public void ProfileSurvivesJsonRoundTrip()
    {
        PlayerProfile profile = NewProfile(500);
        profile.Unlock("comet_volt");
        profile.selectedComet = "comet_volt";
        profile.SetLabLevel("lab_shards", 2);

        PlayerProfile loaded = JsonUtility.FromJson<PlayerProfile>(JsonUtility.ToJson(profile));
        loaded.Normalize();

        Assert.AreEqual(500, loaded.shards);
        Assert.AreEqual("comet_volt", loaded.selectedComet);
        Assert.AreEqual(2, loaded.GetLabLevel("lab_shards"));
        Assert.AreEqual(profile.CurrentSchemaVersion, loaded.schemaVersion);
    }

    [Test]
    public void SpendingMoreThanYouHaveSpendsNothing()
    {
        PlayerProfile profile = NewProfile(100);
        Assert.IsFalse(profile.Spend(101));
        Assert.AreEqual(100, profile.shards);
        Assert.IsTrue(profile.Spend(100));
        Assert.AreEqual(0, profile.shards);
    }

    [Test]
    public void EarningCountsTowardLifetimeTotal()
    {
        PlayerProfile profile = NewProfile();
        profile.Earn(40);
        profile.Spend(10);
        profile.Earn(-5);
        Assert.AreEqual(30, profile.shards);
        Assert.AreEqual(40, profile.totalShardsEarned);
    }

    #endregion

    #region IDs

    [Test]
    public void CometIdsAreUniqueAndStable()
    {
        var ids = new HashSet<string>();
        foreach (CometDefinition comet in CometCatalog.All)
            Assert.IsTrue(ids.Add(comet.id), "Duplicate comet id " + comet.id);

        // Shipped IDs. Never rename or remove these.
        foreach (string id in new[] { "comet_nova", "comet_volt", "comet_ember", "comet_glacier", "comet_gemini", "comet_void" })
            Assert.IsNotNull(CometCatalog.Get(id), id);
    }

    [Test]
    public void LabIdsAreUniqueAndStable()
    {
        var ids = new HashSet<string>();
        foreach (LabUpgrade upgrade in LabCatalog.All)
            Assert.IsTrue(ids.Add(upgrade.id), "Duplicate lab id " + upgrade.id);

        foreach (string id in new[] { "lab_sparks", "lab_reroll", "lab_focus", "lab_haggle", "lab_shards", "lab_capacitor", "lab_choice", "lab_hull" })
            Assert.IsNotNull(LabCatalog.Get(id), id);
    }

    [Test]
    public void StarterCometIsFreeAndOthersCostShards()
    {
        foreach (CometDefinition comet in CometCatalog.All)
        {
            if (comet.id == CometCatalog.DefaultId)
                Assert.AreEqual(0, comet.price);
            else
                Assert.Greater(comet.price, 0, comet.id);
        }
    }

    [Test]
    public void CometStartingUpgradesExist()
    {
        foreach (CometDefinition comet in CometCatalog.All)
            foreach (string id in comet.startingUpgrades)
                Assert.IsNotNull(UpgradeCatalog.Get(id), comet.id + " starts with unknown upgrade " + id);
    }

    [Test]
    public void LabCostsRiseWithLevel()
    {
        foreach (LabUpgrade upgrade in LabCatalog.All)
            for (int i = 1; i < upgrade.costs.Length; i++)
                Assert.Greater(upgrade.costs[i], upgrade.costs[i - 1], upgrade.id);
    }

    #endregion

    #region Spending

    [Test]
    public void UnlockingACometNeedsEnoughShards()
    {
        CometDefinition volt = CometCatalog.Get("comet_volt");
        PlayerProfile profile = NewProfile(volt.price - 1);

        Assert.IsFalse(MetaShop.Unlock(profile, volt));
        profile.Earn(1);
        Assert.IsTrue(MetaShop.Unlock(profile, volt));
        Assert.IsTrue(profile.IsUnlocked(volt.id));
        Assert.AreEqual(0, profile.shards);
    }

    [Test]
    public void OwnedCometCannotBeBoughtTwice()
    {
        CometDefinition volt = CometCatalog.Get("comet_volt");
        PlayerProfile profile = NewProfile(volt.price * 3);
        MetaShop.Unlock(profile, volt);

        Assert.IsFalse(MetaShop.Unlock(profile, volt));
        Assert.AreEqual(volt.price * 2, profile.shards);
    }

    [Test]
    public void LockedCometCannotBeSelected()
    {
        PlayerProfile profile = NewProfile();
        Assert.IsFalse(MetaShop.Select(profile, CometCatalog.Get("comet_void")));
        Assert.AreEqual(CometCatalog.DefaultId, profile.selectedComet);
    }

    [Test]
    public void LabLevelsCostTheirListedPriceUntilMaxed()
    {
        LabUpgrade upgrade = LabCatalog.Get("lab_sparks");
        int total = 0;
        foreach (int cost in upgrade.costs) total += cost;
        PlayerProfile profile = NewProfile(total + 50);

        for (int level = 0; level < upgrade.MaxLevel; level++)
            Assert.IsTrue(MetaShop.BuyLab(profile, upgrade));

        Assert.AreEqual(upgrade.MaxLevel, profile.GetLabLevel(upgrade.id));
        Assert.AreEqual(50, profile.shards);
        Assert.AreEqual(-1, upgrade.NextCost(upgrade.MaxLevel));
        Assert.IsFalse(MetaShop.BuyLab(profile, upgrade));
        Assert.AreEqual(50, profile.shards);
    }

    #endregion

    #region Rewards

    [Test]
    public void ShardBreakdownAddsUpEverySource()
    {
        List<ShardRewards.Line> lines = ShardRewards.Breakdown(12500, 10, 2, true, 23);
        int expected = 12 + 10 * ShardRewards.ShardsPerWave + 2 * ShardRewards.ShardsPerBoss + 4 + ShardRewards.VictoryBonus;
        Assert.AreEqual(expected, ShardRewards.Total(lines, 1f));
    }

    [Test]
    public void DefeatEarnsNoClearBonus()
    {
        List<ShardRewards.Line> won = ShardRewards.Breakdown(0, 0, 0, true, 0);
        List<ShardRewards.Line> lost = ShardRewards.Breakdown(0, 0, 0, false, 0);
        Assert.AreEqual(ShardRewards.VictoryBonus, ShardRewards.Total(won, 1f) - ShardRewards.Total(lost, 1f));
    }

    [Test]
    public void ShardMultiplierRoundsDown()
    {
        List<ShardRewards.Line> lines = ShardRewards.Breakdown(0, 3, 0, false, 0);
        Assert.AreEqual(13, ShardRewards.Total(lines, 1.1f));
    }

    [Test]
    public void NegativeInputsEarnNothing()
    {
        Assert.AreEqual(0, ShardRewards.Total(ShardRewards.Breakdown(-500, -2, -1, false, -10), 1f));
    }

    #endregion

    #region Run Effects

    [Test]
    public void EmptyLabChangesNothing()
    {
        MetaStats meta = MetaStats.Build(NewProfile());
        Assert.AreEqual(0, meta.extraShields);
        Assert.AreEqual(0, meta.startSparks);
        Assert.AreEqual(1f, meta.shardMultiplier);
        Assert.AreEqual(0f, meta.shopDiscount);
    }

    [Test]
    public void LabLevelsStack()
    {
        PlayerProfile profile = NewProfile();
        profile.SetLabLevel("lab_sparks", 3);
        profile.SetLabLevel("lab_shards", 2);
        profile.SetLabLevel("lab_hull", 1);

        MetaStats meta = MetaStats.Build(profile);
        Assert.AreEqual(75, meta.startSparks);
        Assert.AreEqual(1.2f, meta.shardMultiplier, 0.001f);
        Assert.AreEqual(1, meta.extraShields);
    }

    [Test]
    public void CometPassiveAndLabApplyToStats()
    {
        PrototypeTuning tuning = ScriptableObject.CreateInstance<PrototypeTuning>();
        CometStats baseStats = CometStats.Build(tuning, new UpgradeInventory());

        var meta = new MetaStats { extraShields = 1 };
        CometStats glacier = CometStats.Build(tuning, new UpgradeInventory(), CometCatalog.Get("comet_glacier"), meta);

        Assert.AreEqual(baseStats.maxShields + 2, glacier.maxShields);
        Assert.Less(glacier.dashSpeed, baseStats.dashSpeed);
    }

    [Test]
    public void EmberTrailBonusSurvivesPlasmaTrail()
    {
        PrototypeTuning tuning = ScriptableObject.CreateInstance<PrototypeTuning>();
        var inventory = new UpgradeInventory();
        inventory.Add("trail_fire");

        float plain = CometStats.Build(tuning, inventory).trailSeconds;
        float ember = CometStats.Build(tuning, inventory, CometCatalog.Get("comet_ember"), null).trailSeconds;
        Assert.AreEqual(plain + 0.6f, ember, 0.001f);
    }

    [Test]
    public void ShieldsNeverDropBelowOne()
    {
        PrototypeTuning tuning = ScriptableObject.CreateInstance<PrototypeTuning>();
        tuning.maxShields = 1;
        CometStats stats = CometStats.Build(tuning, new UpgradeInventory(), CometCatalog.Get("comet_void"), null);
        Assert.AreEqual(1, stats.maxShields);
    }

    [Test]
    public void ShopDiscountLowersPricesButNeverToZero()
    {
        var shop = new ShopInventory { Discount = 0.1f };
        Assert.AreEqual(54, shop.Discounted(60));
        Assert.AreEqual(1, shop.Discounted(1));

        shop.Discount = 5f;
        Assert.GreaterOrEqual(shop.Discounted(100), 1);
    }

    [Test]
    public void StockedShopUsesDiscountedPrices()
    {
        var shop = new ShopInventory { Discount = 0.2f };
        shop.Stock(new SeededRandom(3), new UpgradeInventory());
        foreach (ShopOffer offer in shop.Offers)
        {
            int full = offer.kind == ShopOfferKind.Upgrade ? ShopInventory.PriceFor(offer.upgrade.rarity) : ShopInventory.RepairPrice;
            Assert.AreEqual(shop.Discounted(full), offer.price);
        }
    }

    #endregion
}
