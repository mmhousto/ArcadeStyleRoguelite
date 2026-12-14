using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Com.MMsGamingCo.Core;
using Com.MMsGamingCo.Ricomet;

// Balance sweep: the bot plays 50 full runs on the base tuning (fresh profile, Nova, no Lab) and
// writes one CSV row per run to Logs/Playtests/sweep-<time>.csv for Tools/analyze_playtests.py.
// Explicit, so it only runs when picked in the Test Runner or by name. Deaths don't fail it.
[Explicit("Takes about an hour. Run it on purpose from the Test Runner or the command line.")]
public class BotBalanceSweep
{
    private const int Runs = 50;
    private const int FirstSeed = 1001;
    private const float GameSpeed = 10f;
    private const float TimeoutGameSeconds = 1800f;

    // One CSV for the whole sweep, named when the first run starts.
    private static string sweepPath;

    private string saveFolder;
    private int savedVSync;
    private int savedFrameRate;

    private static IEnumerable<int> Seeds()
    {
        for (int i = 0; i < Runs; i++)
            yield return FirstSeed + i;
    }

    [SetUp]
    public void SetUp()
    {
        if (sweepPath == null)
            sweepPath = Path.Combine(PlaytestReport.Folder, "sweep-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".csv");

        // Never touch the player's real saves, and start every run from the same fresh profile.
        saveFolder = Path.Combine(Path.GetTempPath(), "RicometSweep_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(saveFolder);
        SaveSystem.saveFolder = saveFolder;
        ProfileService.Reload();
        ProfileService.cloudEnabled = false;
    }

    [TearDown]
    public void TearDown()
    {
        PrototypeBootstrap.seedOverride = null;
        PrototypeBootstrap.botOverride = null;
        TimeController.speedMultiplier = 1f;
        QualitySettings.vSyncCount = savedVSync;
        Application.targetFrameRate = savedFrameRate;
        SaveSystem.saveFolder = null;
        ProfileService.Reload();
        ProfileService.cloudEnabled = true;
        if (Directory.Exists(saveFolder))
            Directory.Delete(saveFolder, true);
    }

    [UnityTest, Timeout(1800000)]
    public IEnumerator BotPlaysAFullRun([ValueSource(nameof(Seeds))] int seed)
    {
        PrototypeBootstrap.seedOverride = seed;
        PrototypeBootstrap.botOverride = true;
        TimeController.speedMultiplier = GameSpeed;
        savedVSync = QualitySettings.vSyncCount;
        savedFrameRate = Application.targetFrameRate;
        // Uncap the frame rate so each frame covers as little game time as possible at 10x.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;

        SceneManager.LoadScene("Prototype");
        yield return null;
        yield return null;

        RunManager run = RunManager.Instance;
        Assert.IsNotNull(run, "The Prototype scene didn't start a run.");
        Assert.IsTrue(BotDirector.Instance != null && BotDirector.Instance.IsActive, "The bot isn't flying the comet.");

        int frames = 0;
        float realStart = Time.realtimeSinceStartup;
        while (!run.IsOver && run.RunTime < TimeoutGameSeconds)
        {
            frames++;
            yield return null;
        }
        float realSeconds = Time.realtimeSinceStartup - realStart;

        PlaytestReport report = PlaytestReport.Build(seed);
        report.AppendToSweep(sweepPath);
        Debug.Log("Sweep run " + (seed - FirstSeed + 1) + "/" + Runs + ", seed " + seed + ": " + report.Outcome + " in "
            + realSeconds.ToString("0") + " s real, " + (run.RunTime / Mathf.Max(1, frames) * 1000f).ToString("0") + " ms game time per frame. " + sweepPath);
    }
}
