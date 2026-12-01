using NUnit.Framework;
using UnityEngine;
using Com.MMsGamingCo.Ricomet;

// Checks the Core gets harder each phase and its shrinking arena still fits the fight.
public class CoreRulesTests
{
    [Test]
    public void EachPhaseIsHarder()
    {
        for (int phase = 1; phase < 3; phase++)
        {
            Assert.Greater(CoreRules.NodeCount(phase), CoreRules.NodeCount(phase - 1));
            Assert.Less(CoreRules.ExposedTime(phase), CoreRules.ExposedTime(phase - 1));
            Assert.Less(CoreRules.PulseInterval(phase), CoreRules.PulseInterval(phase - 1));
        }
    }

    [Test]
    public void ArenaShrinksEachPhase()
    {
        Vector2 original = new Vector2(30f, 16f);
        Assert.AreEqual(original, CoreRules.ArenaSize(0, original));
        Assert.Less(CoreRules.ArenaSize(1, original).x, original.x);
        Assert.Less(CoreRules.ArenaSize(2, original).y, CoreRules.ArenaSize(1, original).y);
    }

    [Test]
    public void SmallestArenaStillFitsTheNodeOrbit()
    {
        // Orbit radius 4.4 plus a node (0.5) must fit inside half the smallest arena height.
        Vector2 smallest = CoreRules.ArenaSize(2, new Vector2(30f, 16f));
        Assert.Greater(smallest.y * 0.5f, 4.4f + 0.5f);
    }
}
