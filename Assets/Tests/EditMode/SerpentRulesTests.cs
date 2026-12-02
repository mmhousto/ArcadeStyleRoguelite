using NUnit.Framework;
using Com.MMsGamingCo.Ricomet;

// Checks the Serpent can't be skipped through in one dash.
public class SerpentRulesTests
{
    private const int Body = 16;

    [Test]
    public void PhaseFollowsBodyLeft()
    {
        Assert.AreEqual(0, SerpentRules.PhaseFor(16, Body));
        Assert.AreEqual(0, SerpentRules.PhaseFor(9, Body));
        Assert.AreEqual(1, SerpentRules.PhaseFor(8, Body));
        Assert.AreEqual(1, SerpentRules.PhaseFor(1, Body));
        Assert.AreEqual(2, SerpentRules.PhaseFor(0, Body));
    }

    [Test]
    public void OneBurstBreaksAtMostTheCap()
    {
        int body = Body, breaks = 0;
        while (SerpentRules.CanBreakSegment(body, 0, Body, breaks))
        {
            body--;
            breaks++;
        }
        Assert.AreEqual(SerpentRules.BurstCap, breaks);
    }

    [Test]
    public void PhaseOneStopsAtHalf()
    {
        // Even with no burst limit, phase 0 can't go below half the body.
        Assert.IsTrue(SerpentRules.CanBreakSegment(9, 0, Body, 0));
        Assert.IsFalse(SerpentRules.CanBreakSegment(8, 0, Body, 0));
        Assert.IsTrue(SerpentRules.CanBreakSegment(8, 1, Body, 0));
    }

    [Test]
    public void ReachingTheHeadTakesSeveralBursts()
    {
        // Simulate bursts that each break as much as the rules allow.
        int body = Body, phase = 0, bursts = 0;
        while (body > 0 && bursts < 50)
        {
            int breaks = 0;
            while (SerpentRules.CanBreakSegment(body, phase, Body, breaks))
            {
                body--;
                breaks++;
            }
            phase = SerpentRules.PhaseFor(body, Body);
            bursts++;
        }

        Assert.AreEqual(0, body);
        Assert.GreaterOrEqual(bursts, 4);
    }

    [Test]
    public void HealthBarTicksLineUpWithPhases()
    {
        // Full, half the body gone, body gone (head full), dead.
        Assert.AreEqual(1f, SerpentRules.HealthFraction(16, Body, 3f, 3f), 0.001f);
        Assert.AreEqual(2f / 3f, SerpentRules.HealthFraction(8, Body, 3f, 3f), 0.001f);
        Assert.AreEqual(1f / 3f, SerpentRules.HealthFraction(0, Body, 3f, 3f), 0.001f);
        Assert.AreEqual(0f, SerpentRules.HealthFraction(0, Body, 0f, 3f), 0.001f);
    }

    [Test]
    public void EachHeadHitIsAThirdOfTheLastPhase()
    {
        Assert.AreEqual(2f / 9f, SerpentRules.HealthFraction(0, Body, 2f, 3f), 0.001f);
        Assert.AreEqual(1f / 9f, SerpentRules.HealthFraction(0, Body, 1f, 3f), 0.001f);
    }
}
