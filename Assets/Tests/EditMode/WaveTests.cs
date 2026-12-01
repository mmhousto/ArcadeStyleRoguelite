using System.Collections.Generic;
using NUnit.Framework;
using Com.MMsGamingCo.Ricomet;

// Checks sector layouts and generated endless waves.
public class WaveTests
{
    private static readonly HashSet<string> KnownEnemies = new HashSet<string>
    {
        EnemyIds.Drifter, EnemyIds.DrifterMini, EnemyIds.Dart, EnemyIds.Splitter, EnemyIds.Turret, EnemyIds.Mine,
        EnemyIds.Phantom, EnemyIds.Mender, EnemyIds.Hive
    };

    [Test]
    public void Sector1HasFourWavesAndTheBoss()
    {
        SectorDefinition sector = SectorCatalog.Sector1();
        Assert.AreEqual(4, sector.waves.Count);
        Assert.IsTrue(sector.HasBoss);
        Assert.AreEqual("boss_prism", sector.bossId);
    }

    [Test]
    public void StandardRunHasAllSectorsInOrder()
    {
        var run = SectorCatalog.StandardRun();
        Assert.AreEqual(3, run.Count);
        Assert.AreEqual("sector_3", run[2].id);
        Assert.AreEqual(BossIds.Core, run[2].bossId);
        Assert.AreEqual("sector_1", run[0].id);
        Assert.AreEqual(BossIds.Prism, run[0].bossId);
        Assert.AreEqual("sector_2", run[1].id);
        Assert.AreEqual(BossIds.Serpent, run[1].bossId);
    }

    [Test]
    public void SectorIdsAreUnique()
    {
        var seen = new HashSet<string>();
        foreach (SectorDefinition sector in SectorCatalog.StandardRun())
            Assert.IsTrue(seen.Add(sector.id), "Duplicate sector id: " + sector.id);
    }

    [Test]
    public void SectorTwoIsBiggerThanSectorOne()
    {
        int first = 0, second = 0;
        foreach (WaveDefinition wave in SectorCatalog.Sector1().waves) first += wave.TotalEnemies();
        foreach (WaveDefinition wave in SectorCatalog.Sector2().waves) second += wave.TotalEnemies();
        Assert.Greater(second, first);
    }

    [Test]
    public void SectorWavesOnlyUseKnownEnemies()
    {
        var allWaves = new List<WaveDefinition>(SectorCatalog.Sector1().waves);
        allWaves.AddRange(SectorCatalog.Sector2().waves);
        allWaves.AddRange(SectorCatalog.Sector3().waves);
        foreach (WaveDefinition wave in allWaves)
        {
            Assert.Greater(wave.TotalEnemies(), 0);
            foreach (SpawnGroup group in wave.groups)
            {
                Assert.IsTrue(KnownEnemies.Contains(group.enemyId), "Unknown enemy: " + group.enemyId);
                Assert.Greater(group.count, 0);
            }
        }
    }

    [Test]
    public void WavesGetBigger()
    {
        List<WaveDefinition> waves = SectorCatalog.Sector1().waves;
        for (int i = 1; i < waves.Count; i++)
            Assert.GreaterOrEqual(waves[i].TotalEnemies(), waves[i - 1].TotalEnemies(), "Wave " + (i + 1));
    }

    [Test]
    public void SpawnDurationIsLastSpawn()
    {
        var wave = new WaveDefinition(20f, new SpawnGroup("a", 3, 2f, 1f), new SpawnGroup("b", 1, 1f, 5f));
        Assert.AreEqual(4f, wave.SpawnDuration(), 0.001f);
        Assert.AreEqual(4, wave.TotalEnemies());
    }

    [Test]
    public void EndlessWavesAreRepeatableAndGrow()
    {
        WaveDefinition a = SectorCatalog.EndlessWave(1, new SeededRandom(5));
        WaveDefinition b = SectorCatalog.EndlessWave(1, new SeededRandom(5));
        Assert.AreEqual(a.TotalEnemies(), b.TotalEnemies());
        Assert.AreEqual(a.groups.Count, b.groups.Count);

        WaveDefinition later = SectorCatalog.EndlessWave(10, new SeededRandom(5));
        Assert.Greater(later.TotalEnemies(), a.TotalEnemies());

        foreach (SpawnGroup group in later.groups)
            Assert.IsTrue(KnownEnemies.Contains(group.enemyId));
    }

    [Test]
    public void SectorThreeIsBiggerThanSectorTwo()
    {
        int second = 0, third = 0;
        foreach (WaveDefinition wave in SectorCatalog.Sector2().waves) second += wave.TotalEnemies();
        foreach (WaveDefinition wave in SectorCatalog.Sector3().waves) third += wave.TotalEnemies();
        Assert.Greater(third, second);
    }
}
