using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Com.MMsGamingCo.Ricomet;

// Checks store fulfillment, pack pricing, stable product IDs, ad rules, profile schema 2 migration, cloud merge and achievements.
public class MonetizationTests
{
    private static readonly long Now = new DateTime(2027, 1, 10, 12, 0, 0, DateTimeKind.Utc).Ticks;

    private static PlayerProfile NewProfile()
    {
        var profile = new PlayerProfile();
        profile.Normalize();
        return profile;
    }

    /// <summary>A profile that has played long enough for interstitials.</summary>
    private static PlayerProfile VeteranProfile()
    {
        PlayerProfile profile = NewProfile();
        profile.runsFinished = 10;
        profile.runsSinceInterstitial = 5;
        profile.firstPlayTicks = Now - TimeSpan.FromDays(3).Ticks;
        return profile;
    }

    #region Product IDs

    [Test]
    public void ProductIdsAreUniqueAndStable()
    {
        var ids = new HashSet<string>();
        foreach (StoreProduct product in StoreCatalog.All)
            Assert.IsTrue(ids.Add(product.id), "Duplicate product id " + product.id);

        // Shipped to App Store Connect. Never rename or remove these.
        Assert.AreEqual("com.mmsgamingco.ricomet.removeads", StoreCatalog.RemoveAds);
        Assert.AreEqual("com.mmsgamingco.ricomet.starterpack", StoreCatalog.StarterPack);
        Assert.AreEqual("com.mmsgamingco.ricomet.cometbundle", StoreCatalog.CometBundle);
        Assert.AreEqual("com.mmsgamingco.ricomet.shards500", StoreCatalog.ShardsSmall);
        Assert.AreEqual("com.mmsgamingco.ricomet.shards3000", StoreCatalog.ShardsMedium);
        Assert.AreEqual("com.mmsgamingco.ricomet.shards6500", StoreCatalog.ShardsLarge);
        Assert.AreEqual("com.mmsgamingco.ricomet.shards14000", StoreCatalog.ShardsHuge);
        Assert.AreEqual("com.mmsgamingco.ricomet.prisms100", StoreCatalog.PrismsSmall);
        Assert.AreEqual("com.mmsgamingco.ricomet.prisms300", StoreCatalog.PrismsMedium);
        Assert.AreEqual("com.mmsgamingco.ricomet.prisms650", StoreCatalog.PrismsLarge);
    }

    [Test]
    public void BundlesAreNonConsumableAndShardPacksAreConsumable()
    {
        Assert.AreEqual(StoreProductKind.NonConsumable, StoreCatalog.Get(StoreCatalog.RemoveAds).kind);
        Assert.AreEqual(StoreProductKind.NonConsumable, StoreCatalog.Get(StoreCatalog.StarterPack).kind);
        Assert.AreEqual(StoreProductKind.NonConsumable, StoreCatalog.Get(StoreCatalog.CometBundle).kind);
        Assert.AreEqual(StoreProductKind.Consumable, StoreCatalog.Get(StoreCatalog.ShardsSmall).kind);
        Assert.AreEqual(StoreProductKind.Consumable, StoreCatalog.Get(StoreCatalog.ShardsHuge).kind);
    }

    #endregion

    #region Pricing

    [Test]
    public void LargestShardPackBuysLessThanHalfOfEverything()
    {
        int largestPack = 0;
        foreach (StoreProduct product in StoreCatalog.All)
        {
            if (product.kind != StoreProductKind.Consumable) continue;
            PlayerProfile profile = NewProfile();
            product.grant(profile);
            largestPack = Math.Max(largestPack, profile.shards);
        }

        int everything = 0;
        foreach (CometDefinition comet in CometCatalog.All) everything += comet.price;
        foreach (LabUpgrade upgrade in LabCatalog.All)
            foreach (int cost in upgrade.costs) everything += cost;

        Assert.Greater(largestPack, 0);
        Assert.Less(largestPack * 2, everything);
    }

    #endregion

    #region Fulfillment

    [Test]
    public void ShardPackGrantsShardsOncePerTransaction()
    {
        PlayerProfile profile = NewProfile();
        Assert.AreEqual(FulfillmentResult.Granted, StoreFulfillment.Grant(profile, StoreCatalog.ShardsSmall, "t1"));
        Assert.AreEqual(FulfillmentResult.AlreadyGranted, StoreFulfillment.Grant(profile, StoreCatalog.ShardsSmall, "t1"));
        Assert.AreEqual(500, profile.shards);

        Assert.AreEqual(FulfillmentResult.Granted, StoreFulfillment.Grant(profile, StoreCatalog.ShardsSmall, "t2"));
        Assert.AreEqual(1000, profile.shards);
        Assert.AreEqual(2, profile.purchaseCount);
    }

    [Test]
    public void NonConsumableIsGrantedOnlyOnceEvenWhenRestored()
    {
        PlayerProfile profile = NewProfile();
        Assert.AreEqual(FulfillmentResult.Granted, StoreFulfillment.Grant(profile, StoreCatalog.StarterPack, "a"));
        Assert.AreEqual(FulfillmentResult.AlreadyGranted, StoreFulfillment.Grant(profile, StoreCatalog.StarterPack, "b"));

        Assert.AreEqual(StoreCatalog.StarterPackShards, profile.shards);
        Assert.IsTrue(profile.IsUnlocked("comet_volt"));
        Assert.IsTrue(profile.OwnsProduct(StoreCatalog.StarterPack));
    }

    [Test]
    public void UnknownProductIsNotGrantedOrConfirmed()
    {
        PlayerProfile profile = NewProfile();
        Assert.AreEqual(FulfillmentResult.UnknownProduct, StoreFulfillment.Grant(profile, "com.mmsgamingco.ricomet.future", "t"));
        Assert.AreEqual(0, profile.purchaseCount);
    }

    [Test]
    public void CometBundleUnlocksEveryComet()
    {
        PlayerProfile profile = NewProfile();
        StoreFulfillment.Grant(profile, StoreCatalog.CometBundle, "t");
        foreach (CometDefinition comet in CometCatalog.All)
            Assert.IsTrue(profile.IsUnlocked(comet.id), comet.id);
    }

    [Test]
    public void CometBundleOwnersGetCometsAddedLater()
    {
        // Simulates a comet added after the bundle was bought: missing from the save.
        var profile = new PlayerProfile { ownedProducts = new[] { StoreCatalog.CometBundle } };
        profile.Normalize();
        Assert.IsTrue(profile.IsUnlocked("comet_void"));
    }

    [Test]
    public void TransactionMemoryKeepsOnlyTheMostRecent()
    {
        PlayerProfile profile = NewProfile();
        for (int i = 0; i < PlayerProfile.TransactionMemory + 10; i++)
            profile.RecordTransaction("t" + i);

        Assert.AreEqual(PlayerProfile.TransactionMemory, profile.processedTransactions.Length);
        Assert.IsFalse(profile.HasProcessedTransaction("t0"));
        Assert.IsTrue(profile.HasProcessedTransaction("t" + (PlayerProfile.TransactionMemory + 9)));
    }

    #endregion

    #region Ad Rules

    [Test]
    public void NoInterstitialsInTheFirstThreeRuns()
    {
        PlayerProfile profile = VeteranProfile();
        profile.runsFinished = AdRules.FreeRuns;
        Assert.IsFalse(AdRules.InterstitialAllowed(profile, Now));
        profile.runsFinished = AdRules.FreeRuns + 1;
        Assert.IsTrue(AdRules.InterstitialAllowed(profile, Now));
    }

    [Test]
    public void NoInterstitialsOnTheFirstDay()
    {
        PlayerProfile profile = VeteranProfile();
        profile.firstPlayTicks = Now - TimeSpan.FromHours(20).Ticks;
        Assert.IsFalse(AdRules.InterstitialAllowed(profile, Now));
    }

    [Test]
    public void InterstitialsNeedThreeRunsAndThreeMinutesBetween()
    {
        PlayerProfile profile = VeteranProfile();
        profile.runsSinceInterstitial = 2;
        Assert.IsFalse(AdRules.InterstitialAllowed(profile, Now));

        profile.runsSinceInterstitial = 3;
        profile.lastInterstitialTicks = Now - TimeSpan.FromMinutes(2).Ticks;
        Assert.IsFalse(AdRules.InterstitialAllowed(profile, Now));

        profile.lastInterstitialTicks = Now - TimeSpan.FromMinutes(4).Ticks;
        Assert.IsTrue(AdRules.InterstitialAllowed(profile, Now));
    }

    [Test]
    public void AnyPurchaseRemovesInterstitials()
    {
        PlayerProfile profile = VeteranProfile();
        StoreFulfillment.Grant(profile, StoreCatalog.ShardsSmall, "t");
        Assert.IsFalse(AdRules.InterstitialAllowed(profile, Now));
        Assert.IsFalse(profile.RewardsWithoutAds, "Only Remove Ads skips rewarded videos.");
    }

    [Test]
    public void RemoveAdsMakesRewardsFree()
    {
        PlayerProfile profile = VeteranProfile();
        StoreFulfillment.Grant(profile, StoreCatalog.RemoveAds, "t");
        Assert.IsTrue(profile.RewardsWithoutAds);
        Assert.IsTrue(profile.InterstitialsRemoved);
    }

    #endregion

    #region Save Format

    [Test]
    public void SchemaOneProfileUpgradesToCurrent()
    {
        // A 0.7 profile: no store or ad fields.
        string json = "{\"schemaVersion\":1,\"lastSavedTicks\":5,\"shards\":250,\"totalShardsEarned\":400," +
            "\"unlockedComets\":[\"comet_nova\",\"comet_volt\"],\"selectedComet\":\"comet_volt\",\"labIds\":[\"lab_focus\"],\"labLevels\":[1]}";
        PlayerProfile profile = JsonUtility.FromJson<PlayerProfile>(json);
        profile.Normalize();

        Assert.AreEqual(profile.CurrentSchemaVersion, profile.schemaVersion);
        Assert.AreEqual(250, profile.shards);
        Assert.AreEqual("comet_volt", profile.selectedComet);
        Assert.AreEqual(1, profile.GetLabLevel("lab_focus"));
        Assert.IsNotNull(profile.ownedProducts);
        Assert.IsNotNull(profile.processedTransactions);
        Assert.AreEqual(0, profile.purchaseCount);
    }

    [Test]
    public void MergeKeepsEverythingEitherDeviceGained()
    {
        PlayerProfile phone = NewProfile();
        phone.lastSavedTicks = 100;
        phone.shards = 50;
        phone.Unlock("comet_volt");
        phone.AddOwnedProduct(StoreCatalog.RemoveAds);
        phone.SetLabLevel("lab_sparks", 2);

        PlayerProfile cloud = NewProfile();
        cloud.lastSavedTicks = 200;
        cloud.shards = 900;
        cloud.Unlock("comet_ember");
        cloud.SetLabLevel("lab_sparks", 1);
        cloud.SetLabLevel("lab_hull", 1);

        PlayerProfile merged = PlayerProfile.Merge(phone, cloud);

        Assert.AreEqual(900, merged.shards, "The newer save's Shards win.");
        Assert.IsTrue(merged.IsUnlocked("comet_volt"));
        Assert.IsTrue(merged.IsUnlocked("comet_ember"));
        Assert.IsTrue(merged.OwnsProduct(StoreCatalog.RemoveAds));
        Assert.AreEqual(2, merged.GetLabLevel("lab_sparks"));
        Assert.AreEqual(1, merged.GetLabLevel("lab_hull"));
    }

    [Test]
    public void MergeWithNothingReturnsTheOtherProfile()
    {
        PlayerProfile profile = NewProfile();
        Assert.AreSame(profile, PlayerProfile.Merge(profile, null));
        Assert.AreSame(profile, PlayerProfile.Merge(null, profile));
    }

    [Test]
    public void MergeKeepsTheEarliestFirstPlay()
    {
        PlayerProfile a = NewProfile();
        a.lastSavedTicks = 10;
        a.firstPlayTicks = 500;
        PlayerProfile b = NewProfile();
        b.lastSavedTicks = 20;
        b.firstPlayTicks = 900;

        Assert.AreEqual(500, PlayerProfile.Merge(a, b).firstPlayTicks);
    }

    #endregion

    #region Achievements

    [Test]
    public void AchievementsFollowProgress()
    {
        List<string> early = GameServiceRules.AchievementsForRun(0, false, 20, 1);
        Assert.AreEqual(0, early.Count);

        List<string> clear = GameServiceRules.AchievementsForRun(3, true, 120, 2);
        CollectionAssert.Contains(clear, GameCenterIds.BeatPrism);
        CollectionAssert.Contains(clear, GameCenterIds.BeatSerpent);
        CollectionAssert.Contains(clear, GameCenterIds.ClearRun);
        CollectionAssert.Contains(clear, GameCenterIds.Combo50);
        CollectionAssert.Contains(clear, GameCenterIds.Combo100);
        CollectionAssert.Contains(clear, GameCenterIds.UnlockComet);
    }

    #endregion
}
