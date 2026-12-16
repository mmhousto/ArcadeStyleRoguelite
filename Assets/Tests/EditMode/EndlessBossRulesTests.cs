using NUnit.Framework;
using Com.MMsGamingCo.Ricomet;

// Checks endless bosses come every 4 waves, cycle Prism, Serpent, Core, and get tougher each time.
public class EndlessBossRulesTests
{
    [Test]
    public void BossComesAfterEveryFourthWave()
    {
        Assert.IsFalse(EndlessBossRules.IsBossAfter(0));
        Assert.IsFalse(EndlessBossRules.IsBossAfter(1));
        Assert.IsFalse(EndlessBossRules.IsBossAfter(3));
        Assert.IsTrue(EndlessBossRules.IsBossAfter(4));
        Assert.IsFalse(EndlessBossRules.IsBossAfter(5));
        Assert.IsTrue(EndlessBossRules.IsBossAfter(8));
    }

    [Test]
    public void BossesCycleFromPrismToCore()
    {
        Assert.AreEqual(BossIds.Prism, EndlessBossRules.BossFor(1));
        Assert.AreEqual(BossIds.Serpent, EndlessBossRules.BossFor(2));
        Assert.AreEqual(BossIds.Core, EndlessBossRules.BossFor(3));
        Assert.AreEqual(BossIds.Prism, EndlessBossRules.BossFor(4));
        Assert.AreEqual(BossIds.Core, EndlessBossRules.BossFor(6));
    }

    [Test]
    public void EachBossHasMoreHealthAndMinions()
    {
        Assert.Greater(EndlessBossRules.HealthScale(1), 1f);
        Assert.Greater(EndlessBossRules.MinionScale(1), 1f);
        for (int n = 1; n < 10; n++)
        {
            Assert.Greater(EndlessBossRules.HealthScale(n + 1), EndlessBossRules.HealthScale(n));
            Assert.Greater(EndlessBossRules.MinionScale(n + 1), EndlessBossRules.MinionScale(n));
        }
    }

    [Test]
    public void ScaledMinionWavesRepeatTheList()
    {
        string[] wave = { "a", "b", "c", "d" };
        Assert.AreSame(wave, EndlessBossRules.ScaleMinions(wave, 1f));
        CollectionAssert.AreEqual(new[] { "a", "b", "c", "d", "a", "b" }, EndlessBossRules.ScaleMinions(wave, 1.5f));
        Assert.AreEqual(12, EndlessBossRules.ScaleMinions(wave, 3f).Length);
    }

    [Test]
    public void ScaledCapNeverPassesTheLimit()
    {
        Assert.AreEqual(12, EndlessBossRules.ScaleCap(12, 1f, 45));
        Assert.AreEqual(18, EndlessBossRules.ScaleCap(12, 1.5f, 45));
        Assert.AreEqual(45, EndlessBossRules.ScaleCap(12, 10f, 45));
    }
}
