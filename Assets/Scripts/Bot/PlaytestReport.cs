using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Summary of one bot run, written to Logs/Playtests in the project folder.
    /// </summary>
    public class PlaytestReport
    {
        public int seed;
        public bool victory;
        public bool reachedBoss;
        public int bossPhaseReached;
        public float timeToBoss;
        public int shieldsAtBoss;
        public string bossName = "";
        public int sectorReached;
        public int sectorsCleared;
        public int sparksEarned;
        public float runTime;
        public int wave;
        public int score;
        public int kills;
        public int bestCombo;
        public int hitsTaken;
        public int shieldDeflects;
        public string[] picks = new string[0];
        public string[] hits = new string[0];
        public int bossesDefeated;
        public int shopPurchases;
        public float[] bossArrivalTimes = new float[0];
        public float[] bossDefeatTimes = new float[0];
        public int[] hitsBySector = new int[0];

        /// <summary>Header for the balance sweep CSV (one row per run, see ToSweepCsvRow).</summary>
        public const string SweepCsvHeader =
            "seed,victory,outcome,sector_reached,sectors_cleared,wave,boss,boss_phase,run_seconds,boss_arrivals,boss_defeats," +
            "hits,hits_by_sector,shields_at_boss,shield_ricochets,sparks,shop_purchases,score,kills,best_combo,upgrades,hit_log";

        public static PlaytestReport Build(int seed)
        {
            var report = new PlaytestReport { seed = seed };

            RunManager run = RunManager.Instance;
            if (run != null)
            {
                report.victory = run.IsVictory;
                report.runTime = run.RunTime;
                report.score = run.Score;
                report.kills = run.Kills;
                report.bestCombo = run.Combo.Best;
                report.sectorsCleared = run.SectorsCleared;
                report.sparksEarned = run.SparksEarned;
            }

            if (WaveDirector.Instance != null)
            {
                report.wave = WaveDirector.Instance.WaveNumber;
                report.sectorReached = WaveDirector.Instance.SectorNumber;
            }

            BotDirector bot = BotDirector.Instance;
            if (bot != null)
            {
                report.reachedBoss = bot.ReachedBoss;
                report.bossPhaseReached = bot.BossPhaseReached;
                report.timeToBoss = bot.TimeToBoss;
                report.shieldsAtBoss = bot.ShieldsAtBoss;
                report.bossName = bot.BossName;
                report.hitsTaken = bot.HitsTaken;
                report.shieldDeflects = bot.ShieldDeflects;
                report.picks = bot.Picks.ToArray();
                report.hits = bot.HitLog.ToArray();
                report.bossesDefeated = bot.BossesDefeated;
                report.shopPurchases = bot.ShopPurchases;
                report.bossArrivalTimes = bot.BossArrivalTimes.ToArray();
                report.bossDefeatTimes = bot.BossDefeatTimes.ToArray();
                report.hitsBySector = bot.HitsBySector.ToArray();
            }

            return report;
        }

        public string Outcome
        {
            get
            {
                if (victory) return "CLEARED THE RUN";
                bool diedAtBoss = reachedBoss && sectorsCleared < sectorReached;
                if (diedAtBoss) return "DIED AT " + bossName + " (phase " + bossPhaseReached + ", sector " + sectorReached + ")";
                return "DIED IN SECTOR " + sectorReached + ", WAVE " + wave;
            }
        }

        public string ToMarkdown()
        {
            var text = new StringBuilder();
            text.AppendLine("# Ricomet bot playtest, seed " + seed);
            text.AppendLine();
            text.AppendLine("**" + Outcome + "**");
            text.AppendLine();
            text.AppendLine("| | |");
            text.AppendLine("|---|---|");
            text.AppendLine("| Run time | " + FormatTime(runTime) + " |");
            text.AppendLine("| Reached boss | " + (reachedBoss ? "yes, at " + FormatTime(timeToBoss) + " with " + shieldsAtBoss + " shields" : "no") + " |");
            text.AppendLine("| Sectors cleared | " + sectorsCleared + " |");
            text.AppendLine("| Sparks earned | " + sparksEarned + " |");
            text.AppendLine("| Score | " + score.ToString("N0") + " |");
            text.AppendLine("| Kills | " + kills + " |");
            text.AppendLine("| Best combo | " + bestCombo + " |");
            text.AppendLine("| Hits taken | " + hitsTaken + " |");
            text.AppendLine("| Shield ricochets | " + shieldDeflects + " |");
            text.AppendLine();
            text.AppendLine("Upgrades: " + (picks.Length > 0 ? string.Join(", ", picks) : "none"));
            text.AppendLine();
            text.AppendLine("Hits: " + (hits.Length > 0 ? string.Join("; ", hits) : "none"));
            return text.ToString();
        }

        /// <summary>CSV row for summary.csv, one line per run.</summary>
        public string ToCsvRow()
        {
            return string.Join(",", DateTime.Now.ToString("s"), seed, Outcome.Replace(",", ""), runTime.ToString("0"),
                timeToBoss.ToString("0"), bossPhaseReached, score, kills, bestCombo, hitsTaken, "\"" + string.Join("; ", picks) + "\"");
        }

        /// <summary>One row for the balance sweep CSV. Lists inside a cell are separated by ";".</summary>
        public string ToSweepCsvRow()
        {
            return string.Join(",",
                seed, victory ? 1 : 0, Quote(Outcome), sectorReached, sectorsCleared, wave, Quote(bossName), bossPhaseReached,
                runTime.ToString("0.0", CultureInfo.InvariantCulture), Quote(JoinTimes(bossArrivalTimes)), Quote(JoinTimes(bossDefeatTimes)),
                hitsTaken, Quote(string.Join(";", hitsBySector)), shieldsAtBoss, shieldDeflects, sparksEarned, shopPurchases,
                score, kills, bestCombo, Quote(string.Join("; ", picks)), Quote(string.Join(" | ", hits)));
        }

        /// <summary>Appends this run to a balance sweep CSV, writing the header first if the file is new.</summary>
        public void AppendToSweep(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (!File.Exists(path)) File.WriteAllText(path, SweepCsvHeader + "\n");
            File.AppendAllText(path, ToSweepCsvRow() + "\n");
        }

        /// <summary>Folder for reports: Logs/Playtests in the project.</summary>
        public static string Folder
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Playtests")); }
        }

        private static string Quote(string value)
        {
            return "\"" + (value ?? "").Replace("\"", "'") + "\"";
        }

        private static string JoinTimes(float[] times)
        {
            var parts = new string[times.Length];
            for (int i = 0; i < times.Length; i++)
                parts[i] = times[i].ToString("0.0", CultureInfo.InvariantCulture);
            return string.Join(";", parts);
        }

        /// <summary>Writes the report and appends to summary.csv. Returns the report's path.</summary>
        public string Write()
        {
            string folder = Folder;
            Directory.CreateDirectory(folder);

            string path = Path.Combine(folder, "playtest-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-seed" + seed + ".md");
            File.WriteAllText(path, ToMarkdown());

            string summary = Path.Combine(folder, "summary.csv");
            if (!File.Exists(summary))
                File.WriteAllText(summary, "time,seed,outcome,run_seconds,boss_seconds,boss_phase,score,kills,best_combo,hits,upgrades\n");
            File.AppendAllText(summary, ToCsvRow() + "\n");

            return path;
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.FloorToInt(seconds);
            return (total / 60) + ":" + (total % 60).ToString("00");
        }
    }

}
