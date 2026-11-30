using NUnit.Framework;
using Com.MMsGamingCo.Ricomet;

// Checks old prototype saves upgrade to the current format.
public class SaveMigrationTests
{
    [Test]
    public void OldClearedSectorBecomesBestSectorOne()
    {
        // Before 0.6 a run was one sector, so any cleared sector means best sector 1.
        var save = new PrototypeSave { schemaVersion = 3, sectorsCleared = 2, bestSector = 0 };
        save.Normalize();
        Assert.AreEqual(1, save.bestSector);
        Assert.AreEqual(4, save.schemaVersion);
    }

    [Test]
    public void OldSaveWithNoClearsStaysAtZero()
    {
        var save = new PrototypeSave { schemaVersion = 2, sectorsCleared = 0 };
        save.Normalize();
        Assert.AreEqual(0, save.bestSector);
    }

    [Test]
    public void CurrentSaveIsLeftAlone()
    {
        var save = new PrototypeSave { schemaVersion = 4, sectorsCleared = 5, bestSector = 2 };
        save.Normalize();
        Assert.AreEqual(2, save.bestSector);
    }
}
