using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Com.MMsGamingCo.Ricomet;

// Checks daily missions, the login streak, feats that unlock upgrades, Daily Run rules, stable IDs and the schema 3 save.
public class GoalsTests
{
    private const int Today = 345;

    private static PlayerProfile NewProfile()
    {
        var profile = new PlayerProfile();
        profile.Normalize();
        return profile;
    }

    #region IDs

    [Test]
    public void MissionFeatAndCosmeticIdsAreStable()
    {
        // Shipped IDs are saved in profiles. Never rename or reorder these; add new ones at the end.
        string[] missions =
        {
            "mission_kills_100", "mission_kills_250", "mission_multikill_3", "mission_multikill_10", "mission_megakill_1",
            "mission_combo_20", "mission_combo_40", "mission_waves_6", "mission_waves_12", "mission_fastclear_3",
            "mission_boss_1", "mission_boss_3", "mission_runs_3", "mission_sparks_150", "mission_sparks_400",
        };
        for (int i = 0; i < missions.Length; i++) Assert.AreEqual(missions[i], MissionCatalog.All[i].id);

        string[] feats = { "feat_prism", "feat_combo25", "feat_megakill", "feat_serpent", "feat_clear", "feat_daily" };
        for (int i = 0; i < feats.Length; i++) Assert.AreEqual(feats[i], FeatCatalog.All[i].id);

        string[] cosmetics =
        {
            "skin_cyan", "skin_ice", "skin_lime", "skin_violet", "skin_aurora", "skin_nebula",
            "trail_cyan", "trail_lime", "trail_violet", "trail_white", "trail_sunset", "trail_rainbow",
            "skin_red", "skin_orange", "skin_yellow", "skin_green", "skin_blue", "skin_purple", "skin_pink", "skin_white",
            "trail_red", "trail_orange", "trail_yellow", "trail_green", "trail_blue", "trail_purple", "trail_pink", "trail_white_basic",
            "skin_fire", "skin_gold", "skin_rose", "skin_mint", "skin_plasma", "skin_toxic",
            "trail_fire", "trail_ice", "trail_toxic", "trail_plasma", "trail_gold",
        };
        for (int i = 0; i < cosmetics.Length; i++) Assert.AreEqual(cosmetics[i], CosmeticCatalog.All[i].id);
    }

    [Test]
    public void IdsAreUnique()
    {
        var seen = new HashSet<string>();
        foreach (MissionDefinition mission in MissionCatalog.All) Assert.IsTrue(seen.Add(mission.id), mission.id);
        foreach (FeatDefinition feat in FeatCatalog.All) Assert.IsTrue(seen.Add(feat.id), feat.id);
        foreach (CosmeticDefinition item in CosmeticCatalog.All) Assert.IsTrue(seen.Add(item.id), item.id);
    }

    #endregion

    #region Missions

    [Test]
    public void SameDayAlwaysPicksTheSameMissions()
    {
        List<MissionDefinition> first = MissionBoard.PickForDay(Today);
        List<MissionDefinition> second = MissionBoard.PickForDay(Today);
        Assert.AreEqual(MissionCatalog.PerDay, first.Count);
        for (int i = 0; i < first.Count; i++) Assert.AreEqual(first[i].id, second[i].id);
    }

    [Test]
    public void DailyMissionsNeverRepeatAKind()
    {
        for (int day = 1; day < 400; day++)
        {
            var kinds = new HashSet<MissionKind>();
            foreach (MissionDefinition mission in MissionBoard.PickForDay(day))
                Assert.IsTrue(kinds.Add(mission.kind), "Day " + day);
        }
    }

    [Test]
    public void MissionsAddUpAcrossRunsAndPayOnce()
    {
        PlayerProfile profile = NewProfile();
        MissionBoard.EnsureDay(profile, Today);
        profile.missionIds[0] = "mission_kills_100";

        var run = new RunStats { kills = 60 };
        Assert.AreEqual(0, MissionBoard.Apply(profile, Today, new RunStats(), run).Count);
        Assert.AreEqual(60, profile.missionProgress[0]);

        List<MissionDefinition> done = MissionBoard.Apply(profile, Today, new RunStats(), new RunStats { kills = 50 });
        Assert.AreEqual(1, done.Count);
        Assert.IsTrue(profile.missionDone[0]);
        Assert.AreEqual(40, profile.shards);

        MissionBoard.Apply(profile, Today, new RunStats(), new RunStats { kills = 500 });
        Assert.AreEqual(40, profile.shards, "A finished mission never pays twice.");
    }

    [Test]
    public void ContinuedRunOnlyCountsWhatsNew()
    {
        PlayerProfile profile = NewProfile();
        MissionBoard.EnsureDay(profile, Today);
        profile.missionIds[0] = "mission_kills_250";

        var before = new RunStats { kills = 80 };
        var after = new RunStats { kills = 100 };
        MissionBoard.Apply(profile, Today, new RunStats(), before);
        MissionBoard.Apply(profile, Today, before, after);
        Assert.AreEqual(100, profile.missionProgress[0]);
    }

    [Test]
    public void ComboMissionUsesTheBestRun()
    {
        PlayerProfile profile = NewProfile();
        MissionBoard.EnsureDay(profile, Today);
        profile.missionIds[0] = "mission_combo_40";

        MissionBoard.Apply(profile, Today, new RunStats(), new RunStats { bestCombo = 25 });
        MissionBoard.Apply(profile, Today, new RunStats(), new RunStats { bestCombo = 18 });
        Assert.AreEqual(25, profile.missionProgress[0]);
    }

    [Test]
    public void NewDayBringsFreshMissions()
    {
        PlayerProfile profile = NewProfile();
        MissionBoard.EnsureDay(profile, Today);
        profile.missionProgress[1] = 5;
        profile.missionDone[2] = true;

        Assert.IsTrue(MissionBoard.EnsureDay(profile, Today + 1));
        Assert.AreEqual(Today + 1, profile.missionDay);
        Assert.AreEqual(0, profile.missionProgress[1]);
        Assert.IsFalse(profile.missionDone[2]);
        Assert.IsFalse(MissionBoard.EnsureDay(profile, Today + 1));
    }

    #endregion

    #region Login Streak

    [Test]
    public void StreakClaimsOncePerDay()
    {
        PlayerProfile profile = NewProfile();
        StreakReward reward = LoginStreak.Claim(profile, Today);
        Assert.AreEqual(1, reward.day);
        Assert.AreEqual(50, profile.shards);

        Assert.IsFalse(LoginStreak.CanClaim(profile, Today));
        Assert.AreEqual(0, LoginStreak.Claim(profile, Today).day);
        Assert.AreEqual(50, profile.shards);
    }

    [Test]
    public void DaySevenPaysPrismsThenTheCycleRepeats()
    {
        PlayerProfile profile = NewProfile();
        for (int i = 0; i < 7; i++) LoginStreak.Claim(profile, Today + i);
        Assert.AreEqual(7, profile.streakDay);
        Assert.AreEqual(15, profile.prisms);

        Assert.AreEqual(1, LoginStreak.Claim(profile, Today + 7).day);
    }

    [Test]
    public void MissingADayRestartsTheStreak()
    {
        PlayerProfile profile = NewProfile();
        LoginStreak.Claim(profile, Today);
        LoginStreak.Claim(profile, Today + 1);
        Assert.AreEqual(2, profile.streakDay);

        Assert.AreEqual(1, LoginStreak.Claim(profile, Today + 3).day);
    }

    #endregion

    #region Feats

    [Test]
    public void NewPlayersStartWithEveryFeatUpgradeLocked()
    {
        HashSet<string> locked = FeatRules.LockedUpgrades(NewProfile());
        Assert.AreEqual(FeatCatalog.All.Length, locked.Count);
        foreach (FeatDefinition feat in FeatCatalog.All) Assert.IsTrue(locked.Contains(feat.unlocksUpgrade));
    }

    [Test]
    public void FeatUpgradesAreRealAndNeverAStartingUpgrade()
    {
        foreach (FeatDefinition feat in FeatCatalog.All)
        {
            UpgradeDefinition upgrade = UpgradeCatalog.Get(feat.unlocksUpgrade);
            Assert.IsNotNull(upgrade, feat.id);
            Assert.IsFalse(upgrade.IsEvolution, feat.id);
            foreach (CometDefinition comet in CometCatalog.All)
                CollectionAssert.DoesNotContain(comet.startingUpgrades, feat.unlocksUpgrade, comet.id);
        }
    }

    [Test]
    public void LockedUpgradesAreNeverOffered()
    {
        var inventory = new UpgradeInventory { Locked = FeatRules.LockedUpgrades(NewProfile()) };
        for (int seed = 1; seed < 200; seed++)
        {
            foreach (UpgradeDefinition upgrade in UpgradeCatalog.RollOffer(new SeededRandom(seed), inventory, 4))
                Assert.IsFalse(inventory.Locked.Contains(upgrade.id), upgrade.id);
        }
    }

    [Test]
    public void LockedUpgradesCanStillBeGiven()
    {
        var inventory = new UpgradeInventory { Locked = new HashSet<string> { "impact_heavy" } };
        Assert.IsTrue(inventory.Add("impact_heavy"));
    }

    [Test]
    public void BeatingTheFirstBossEarnsPrismBreakerOnce()
    {
        PlayerProfile profile = NewProfile();
        List<FeatDefinition> earned = FeatRules.Apply(profile, new RunStats { bossesDefeated = 1 });
        Assert.AreEqual(1, earned.Count);
        Assert.AreEqual(FeatCatalog.BeatPrism, earned[0].id);
        Assert.AreEqual(10, profile.prisms);
        Assert.IsFalse(FeatRules.LockedUpgrades(profile).Contains("impact_heavy"));

        Assert.AreEqual(0, FeatRules.Apply(profile, new RunStats { bossesDefeated = 1 }).Count);
        Assert.AreEqual(10, profile.prisms);
    }

    [Test]
    public void FinishingADailyRunEarnsDailyDriver()
    {
        CollectionAssert.Contains(FeatRules.Qualifies(new RunStats { daily = true, runsFinished = 1 }), FeatCatalog.FinishDaily);
        CollectionAssert.DoesNotContain(FeatRules.Qualifies(new RunStats { runsFinished = 1 }), FeatCatalog.FinishDaily);
    }

    [Test]
    public void OldRecordsGrantTheFeatsAlreadyEarned()
    {
        CollectionAssert.AreEquivalent(new[] { FeatCatalog.BeatPrism, FeatCatalog.BeatSerpent, FeatCatalog.Combo25 },
            FeatRules.FromRecords(2, 30));
        CollectionAssert.Contains(FeatRules.FromRecords(3, 0), FeatCatalog.ClearRun);
        Assert.AreEqual(0, FeatRules.FromRecords(0, 10).Count);
    }

    #endregion

    #region Daily Run

    [Test]
    public void DailyRunUnlocksAfterThreeRunsOrAClear()
    {
        PlayerProfile profile = NewProfile();
        Assert.IsFalse(DailyRunRules.IsUnlocked(profile));
        profile.runsFinished = DailyRunRules.RunsToUnlock;
        Assert.IsTrue(DailyRunRules.IsUnlocked(profile));

        PlayerProfile cleared = NewProfile();
        cleared.AddFeat(FeatCatalog.ClearRun);
        Assert.IsTrue(DailyRunRules.IsUnlocked(cleared));
    }

    [Test]
    public void DailyRunIsOneAttemptPerDay()
    {
        PlayerProfile profile = NewProfile();
        profile.runsFinished = 5;
        Assert.IsTrue(DailyRunRules.CanStart(profile, Today));

        DailyRunRules.Start(profile, Today);
        Assert.IsFalse(DailyRunRules.CanStart(profile, Today));
        Assert.IsTrue(DailyRunRules.CanStart(profile, Today + 1));
    }

    [Test]
    public void DailyScoreOnlyCountsForTheDayItStarted()
    {
        PlayerProfile profile = NewProfile();
        DailyRunRules.Start(profile, Today);
        DailyRunRules.RecordScore(profile, Today, 9000);
        DailyRunRules.RecordScore(profile, Today, 4000);
        DailyRunRules.RecordScore(profile, Today + 1, 50000);
        Assert.AreEqual(9000, profile.lastDailyScore);
        Assert.AreEqual(9000, profile.bestDailyScore);
    }

    [Test]
    public void DailySeedIsTheSameForEveryone()
    {
        Assert.AreEqual(DailyRunRules.Seed(Today), DailyRunRules.Seed(Today));
        Assert.AreNotEqual(DailyRunRules.Seed(Today), DailyRunRules.Seed(Today + 1));
    }

    [Test]
    public void CalendarDaysChangeAtMidnightUtc()
    {
        var lateNight = new DateTime(2026, 12, 11, 23, 59, 0, DateTimeKind.Utc);
        Assert.AreEqual(DailyCalendar.Day(lateNight) + 1, DailyCalendar.Day(lateNight.AddMinutes(2)));
        Assert.AreEqual(1, DailyCalendar.Day(new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)));
        Assert.AreEqual(DailyCalendar.Day(lateNight), DailyCalendar.Day(DailyCalendar.Date(DailyCalendar.Day(lateNight))));
    }

    #endregion

    #region Save Format

    [Test]
    public void SchemaTwoProfileUpgradesToSchemaThree()
    {
        // A 0.8 profile: no Prisms, feats, cosmetics or daily fields.
        string json = "{\"schemaVersion\":2,\"lastSavedTicks\":5,\"shards\":900,\"unlockedComets\":[\"comet_nova\"]," +
            "\"selectedComet\":\"comet_nova\",\"ownedProducts\":[\"com.mmsgamingco.ricomet.removeads\"],\"runsFinished\":12}";
        PlayerProfile profile = JsonUtility.FromJson<PlayerProfile>(json);
        profile.Normalize();

        Assert.AreEqual(3, profile.schemaVersion);
        Assert.AreEqual(900, profile.shards);
        Assert.AreEqual(0, profile.prisms);
        Assert.AreEqual(CosmeticCatalog.DefaultSkin, profile.selectedSkin);
        Assert.AreEqual(CosmeticCatalog.DefaultTrail, profile.selectedTrail);
        Assert.IsTrue(profile.OwnsCosmetic(CosmeticCatalog.DefaultSkin));
        Assert.IsNotNull(profile.feats);
        Assert.AreEqual(0, profile.missionIds.Length);
        Assert.IsFalse(profile.featsBackfilled);
    }

    [Test]
    public void NormalizeFixesMismatchedMissionArrays()
    {
        var profile = new PlayerProfile { missionIds = new[] { "mission_kills_100", "mission_combo_20" }, missionProgress = new[] { 7 }, missionDone = null };
        profile.Normalize();
        Assert.AreEqual(2, profile.missionProgress.Length);
        Assert.AreEqual(7, profile.missionProgress[0]);
        Assert.AreEqual(2, profile.missionDone.Length);
    }

    [Test]
    public void SchemaThreeRoundTripsThroughJson()
    {
        PlayerProfile profile = NewProfile();
        profile.EarnPrisms(40);
        profile.AddFeat(FeatCatalog.BeatPrism);
        profile.AddCosmetic("skin_lime");
        profile.selectedSkin = "skin_lime";
        MissionBoard.EnsureDay(profile, Today);
        profile.missionProgress[1] = 12;
        LoginStreak.Claim(profile, Today);

        PlayerProfile loaded = JsonUtility.FromJson<PlayerProfile>(JsonUtility.ToJson(profile));
        loaded.Normalize();
        Assert.AreEqual(40, loaded.prisms);
        Assert.IsTrue(loaded.HasFeat(FeatCatalog.BeatPrism));
        Assert.AreEqual("skin_lime", loaded.selectedSkin);
        Assert.AreEqual(12, loaded.missionProgress[1]);
        Assert.AreEqual(Today, loaded.lastLoginDay);
    }

    [Test]
    public void MergeKeepsFeatsCosmeticsAndUsedDailies()
    {
        PlayerProfile phone = NewProfile();
        phone.lastSavedTicks = 100;
        phone.AddFeat(FeatCatalog.BeatPrism);
        phone.AddCosmetic("trail_lime");
        phone.lastDailyDay = Today;
        phone.lastDailyScore = 7000;
        phone.lastLoginDay = Today;
        phone.streakDay = 4;

        PlayerProfile tablet = NewProfile();
        tablet.lastSavedTicks = 200;
        tablet.AddFeat(FeatCatalog.Combo25);
        tablet.prisms = 30;
        tablet.lastLoginDay = Today - 1;
        tablet.streakDay = 3;

        PlayerProfile merged = PlayerProfile.Merge(phone, tablet);
        Assert.IsTrue(merged.HasFeat(FeatCatalog.BeatPrism));
        Assert.IsTrue(merged.HasFeat(FeatCatalog.Combo25));
        Assert.IsTrue(merged.OwnsCosmetic("trail_lime"));
        Assert.AreEqual(30, merged.prisms, "The newer save's balance wins.");
        Assert.AreEqual(Today, merged.lastDailyDay, "A Daily Run used on either device stays used.");
        Assert.AreEqual(7000, merged.lastDailyScore);
        Assert.AreEqual(Today, merged.lastLoginDay, "A reward claimed on either device stays claimed.");
        Assert.AreEqual(4, merged.streakDay);
    }

    [Test]
    public void MergeKeepsTheMostMissionProgressForTheSameDay()
    {
        PlayerProfile a = NewProfile();
        MissionBoard.EnsureDay(a, Today);
        a.lastSavedTicks = 100;
        a.missionProgress[0] = 50;

        PlayerProfile b = NewProfile();
        MissionBoard.EnsureDay(b, Today);
        b.lastSavedTicks = 200;
        b.missionProgress[0] = 20;
        b.missionDone[2] = true;

        PlayerProfile merged = PlayerProfile.Merge(a, b);
        Assert.AreEqual(50, merged.missionProgress[0]);
        Assert.IsTrue(merged.missionDone[2]);
    }

    #endregion
}
