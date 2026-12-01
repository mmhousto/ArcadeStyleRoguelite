using System.Collections.Generic;
using NUnit.Framework;
using Com.MMsGamingCo.Ricomet;

// Checks evolutions only appear once both parts are owned, then always get offered.
public class EvolutionTests
{
    [Test]
    public void EveryEvolutionCombinesTwoRealUpgrades()
    {
        foreach (UpgradeDefinition upgrade in UpgradeCatalog.All)
        {
            if (!upgrade.IsEvolution) continue;
            Assert.AreEqual(UpgradeRarity.Legendary, upgrade.rarity, upgrade.id);
            Assert.AreEqual(2, upgrade.requires.Length, upgrade.id);
            foreach (string part in upgrade.requires)
            {
                UpgradeDefinition required = UpgradeCatalog.Get(part);
                Assert.IsNotNull(required, upgrade.id + " needs unknown " + part);
                Assert.IsFalse(required.IsEvolution, upgrade.id + " needs another evolution");
            }
        }
    }

    [Test]
    public void EvolutionsNeverAppearByChance()
    {
        for (int seed = 0; seed < 300; seed++)
            foreach (UpgradeDefinition offered in UpgradeCatalog.RollOffer(new SeededRandom(seed), new UpgradeInventory(), 3))
                Assert.IsFalse(offered.IsEvolution, "Seed " + seed + " offered " + offered.id);
    }

    [Test]
    public void OwningBothPartsGuaranteesTheEvolution()
    {
        var inventory = new UpgradeInventory();
        inventory.Add("trail_fire");
        Assert.IsNull(UpgradeCatalog.AvailableEvolution(inventory));

        inventory.Add("bounce_wall");
        Assert.AreEqual("evo_inferno", UpgradeCatalog.AvailableEvolution(inventory).id);

        for (int seed = 0; seed < 50; seed++)
        {
            List<UpgradeDefinition> offer = UpgradeCatalog.RollOffer(new SeededRandom(seed), inventory, 3);
            Assert.AreEqual(3, offer.Count);
            CollectionAssert.Contains(offer, UpgradeCatalog.Get("evo_inferno"));
        }
    }

    [Test]
    public void TakenEvolutionIsNotOfferedAgain()
    {
        var inventory = new UpgradeInventory();
        inventory.Add("trail_fire");
        inventory.Add("bounce_wall");
        inventory.Add("evo_inferno");
        Assert.IsNull(UpgradeCatalog.AvailableEvolution(inventory));
    }

    [Test]
    public void MeteorMakesShockwavesBiggerAndHarder()
    {
        PrototypeTuning tuning = UnityEngine.ScriptableObject.CreateInstance<PrototypeTuning>();
        var inventory = new UpgradeInventory();
        inventory.Add("impact_shockwave");
        inventory.Add("impact_heavy");
        CometStats before = CometStats.Build(tuning, inventory);
        inventory.Add("evo_meteor");
        CometStats after = CometStats.Build(tuning, inventory);

        Assert.Greater(after.shockwaveRadius, before.shockwaveRadius);
        Assert.AreEqual(2f, after.shockwaveDamage);
    }
}
