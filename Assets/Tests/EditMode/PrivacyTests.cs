using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using Com.MMsGamingCo.Core;
using Com.MMsGamingCo.Ricomet;

// Checks which regions are asked for ad consent, the stored choice, and that "Delete my data" clears the saves only after the cloud copy is gone.
public class PrivacyTests
{
    private class FakeCloud : ICloudProfileBackend
    {
        public bool deleteSucceeds = true;
        public int deleteCalls;

        public void QueueUpload(PlayerProfile profile) { }

        public Task<bool> DeleteCloudData()
        {
            deleteCalls++;
            return Task.FromResult(deleteSucceeds);
        }
    }

    private string folder;
    private string savedConsent;

    [SetUp]
    public void SetUp()
    {
        folder = Path.Combine(Path.GetTempPath(), "RicometPrivacyTests");
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        SaveSystem.saveFolder = folder;
        ProfileService.Reload();

        // Keep the developer's own answer from the Editor.
        savedConsent = PlayerPrefs.HasKey(AdConsent.ConsentKey) ? PlayerPrefs.GetInt(AdConsent.ConsentKey).ToString() : null;
    }

    [TearDown]
    public void TearDown()
    {
        ProfileService.RegisterCloud(null);
        SaveSystem.saveFolder = null;
        ProfileService.Reload();
        if (Directory.Exists(folder)) Directory.Delete(folder, true);

        if (savedConsent == null) PlayerPrefs.DeleteKey(AdConsent.ConsentKey);
        else PlayerPrefs.SetInt(AdConsent.ConsentKey, int.Parse(savedConsent));
    }

    #region Consent regions

    [Test]
    public void EuUkAndSwissPlayersAreAsked()
    {
        foreach (string code in new[] { "DE", "fr", "GB", "IE", "NO", "CH", "DEU", "GBR", "che" })
            Assert.IsTrue(AdConsent.IsConsentRegion(code), code);
    }

    [Test]
    public void OtherPlayersAreNotAsked()
    {
        foreach (string code in new[] { "US", "USA", "CA", "JP", "BR", "AU", "", null })
            Assert.IsFalse(AdConsent.IsConsentRegion(code), code ?? "null");
    }

    [Test]
    public void EitherDeviceRegionOrStoreCountryTriggersThePrompt()
    {
        Assert.IsTrue(AdConsent.IsRequiredFor("US", "DEU"));
        Assert.IsTrue(AdConsent.IsRequiredFor("GB", "USA"));
        Assert.IsFalse(AdConsent.IsRequiredFor("US", "USA"));
        Assert.IsFalse(AdConsent.IsRequiredFor("US", ""));
    }

    [Test]
    public void UnknownRegionIsAsked()
    {
        Assert.IsTrue(AdConsent.IsRequiredFor("", ""));
        Assert.IsTrue(AdConsent.IsRequiredFor(null, null));
    }

    [Test]
    public void ChoiceIsSavedAndReported()
    {
        bool? reported = null;
        System.Action<bool> listener = value => reported = value;
        AdConsent.consentChanged += listener;
        try
        {
            AdConsent.Set(false);
            Assert.IsTrue(AdConsent.HasAnswered);
            Assert.IsFalse(AdConsent.PersonalizedAds);
            Assert.AreEqual(false, reported);

            AdConsent.Set(true);
            Assert.IsTrue(AdConsent.PersonalizedAds);
            Assert.AreEqual(true, reported);
        }
        finally
        {
            AdConsent.consentChanged -= listener;
        }
    }

    #endregion

    #region Delete my data

    [Test]
    public void DeleteRemovesLocalSavesAfterTheCloud()
    {
        var cloud = new FakeCloud();
        ProfileService.RegisterCloud(cloud);
        ProfileService.EarnShards(500);
        SaveSystem.Save(new TutorialSave(), TutorialSave.Slot);

        string error = ProfileService.DeleteAllData().GetAwaiter().GetResult();

        Assert.IsNull(error);
        Assert.AreEqual(1, cloud.deleteCalls);
        Assert.IsFalse(SaveSystem.Exists(PlayerProfile.Slot));
        Assert.IsFalse(SaveSystem.Exists(TutorialSave.Slot));
        Assert.AreEqual(0, ProfileService.Current.shards);
    }

    [Test]
    public void FailedCloudDeleteKeepsLocalSaves()
    {
        var cloud = new FakeCloud { deleteSucceeds = false };
        ProfileService.RegisterCloud(cloud);
        ProfileService.EarnShards(500);

        string error = ProfileService.DeleteAllData().GetAwaiter().GetResult();

        StringAssert.StartsWith("Error: ", error);
        Assert.IsTrue(SaveSystem.Exists(PlayerProfile.Slot));
        Assert.AreEqual(500, ProfileService.Current.shards);
    }

    [Test]
    public void DeleteWithoutCloudClearsLocalSaves()
    {
        ProfileService.EarnShards(500);

        string error = ProfileService.DeleteAllData().GetAwaiter().GetResult();

        Assert.IsNull(error);
        Assert.IsFalse(SaveSystem.Exists(PlayerProfile.Slot));
    }

    #endregion
}
