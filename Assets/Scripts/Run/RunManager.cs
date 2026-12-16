using System;
using Com.MMsGamingCo.Core;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Tracks the current run: score, combo, kills, time, upgrades and how it ended.
    /// </summary>
    public class RunManager : MonoBehaviour
    {

        #region Fields/Variables

        private static RunManager _instance;

        public static RunManager Instance { get { return _instance; } }

        public int Seed { get; private set; }
        public RunMode Mode { get; private set; }
        public bool IsDaily { get { return Mode == RunMode.Daily; } }
        /// <summary>Sparks to spend in the shop. Reset each run.</summary>
        public int Sparks { get; private set; }
        public int SparksEarned { get; private set; }
        public int SectorsCleared { get; private set; }
        public int WavesCleared { get; private set; }

        /// <summary>The comet flown this run, and what the Lab adds.</summary>
        public CometDefinition Comet { get; private set; }
        public MetaStats Meta { get; private set; } = new MetaStats();

        /// <summary>Shards earned so far this run, and where they came from (for the end screen).</summary>
        public int ShardsEarned { get; private set; }
        private bool clearedRun;

        /// <summary>Rewarded ads already used this run.</summary>
        public bool ReviveUsed { get; private set; }
        public bool ShardsDoubled { get; private set; }

        /// <summary>Extra Shards from Double Shards, shown on the end screen.</summary>
        public int BonusShards { get; private set; }
        public System.Collections.Generic.List<ShardRewards.Line> ShardLines { get; private set; } = new System.Collections.Generic.List<ShardRewards.Line>();
        public int Score { get; private set; }
        public int Kills { get; private set; }
        public float RunTime { get; private set; }
        public ComboTracker Combo { get; private set; }
        public UpgradeInventory Inventory { get; private set; }
        public PrototypeSave Save { get; private set; }

        /// <summary>True once the run has ended, in victory or defeat.</summary>
        public bool IsOver { get; private set; }
        public bool IsVictory { get; private set; }
        public bool IsNewBest { get; private set; }

        /// <summary>Running totals for missions and feats.</summary>
        public RunStats Stats { get; private set; } = new RunStats();

        /// <summary>Missions finished and feats earned this run, for the end screen.</summary>
        public RunGoals Goals { get; private set; } = new RunGoals();

        /// <summary>Raised with the trick name when the player pulls one off, for HUD popups.</summary>
        public static event Action<string> trickPerformed;

        /// <summary>Raised with the new total whenever Sparks change.</summary>
        public static event Action<int> sparksChanged;

        /// <summary>Raised with the combo count after every kill.</summary>
        public static event Action<int> comboChanged;

        /// <summary>Raised when an upgrade is added from anywhere (picker, shop, comet loadout).</summary>
        public static event Action upgradesChanged;

        private PrototypeTuning tuning;
        private bool runCounted = false;
        private RunStats appliedStats = new RunStats();
        private int dailyDay;

        #endregion


        #region MonoBehaviour Methods

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(this.gameObject);
                return;
            }
            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void OnEnable()
        {
            Enemy.enemyKilled += OnEnemyKilled;
            CometController.dashEnded += OnDashEnded;
            CometHealth.cometDied += OnCometDied;
            WaveDirector.waveCleared += OnWaveCleared;
            WaveDirector.shieldRepaired += OnShieldRepaired;
            BossEvents.bossDefeated += OnBossDefeated;
        }

        private void OnDisable()
        {
            Enemy.enemyKilled -= OnEnemyKilled;
            CometController.dashEnded -= OnDashEnded;
            CometHealth.cometDied -= OnCometDied;
            WaveDirector.waveCleared -= OnWaveCleared;
            WaveDirector.shieldRepaired -= OnShieldRepaired;
            BossEvents.bossDefeated -= OnBossDefeated;
        }

        private void Update()
        {
            if (IsOver) return;

            RunTime += Time.deltaTime;
            Combo.Tick(Time.time);
        }

        #endregion


        #region Public Methods

        public void Setup(PrototypeTuning newTuning, int seed, RunMode mode = RunMode.Standard, int day = 0)
        {
            tuning = newTuning;
            Seed = seed;
            Mode = mode;
            dailyDay = day;
            Stats.daily = IsDaily;
            Combo = new ComboTracker(tuning.comboWindow, tuning.maxComboMultiplier);
            Combo.milestoneReached += OnComboMilestone;
            Inventory = new UpgradeInventory();
            Save = SaveSystem.Load<PrototypeSave>(PrototypeSave.Slot);

            PlayerProfile profile = ProfileService.Current;
            if (IsDaily)
            {
                // Same for everyone: starter comet, no Lab, every upgrade in the pool.
                Comet = CometCatalog.GetOrDefault(CometCatalog.DefaultId);
                Meta = new MetaStats();
            }
            else
            {
                Comet = CometCatalog.GetOrDefault(profile.selectedComet);
                Meta = MetaStats.Build(profile);
                Inventory.Locked = FeatRules.LockedUpgrades(profile);
            }
            Sparks = Meta.startSparks;
        }

        /// <summary>
        /// Gives the comet its starting upgrades and applies its passive and the Lab.
        /// Called once the comet exists.
        /// </summary>
        public void ApplyLoadout()
        {
            foreach (string id in Comet.startingUpgrades)
                Inventory.Add(id);
            RebuildStats();

            // Start with every shield, whatever the comet's maximum.
            CometController comet = CometController.Instance;
            if (comet != null)
                while (comet.Health.Shields < comet.Health.MaxShields) comet.Health.RestoreShield();
            sparksChanged?.Invoke(Sparks);
            upgradesChanged?.Invoke();
        }

        /// <summary>Adds Sparks, applying the Greed multiplier.</summary>
        public void AddSparks(int amount)
        {
            if (amount <= 0) return;

            float multiplier = CometController.Instance != null ? CometController.Instance.Stats.sparkMultiplier : 1f;
            int gained = Mathf.Max(1, Mathf.RoundToInt(amount * multiplier));
            Sparks += gained;
            SparksEarned += gained;
            sparksChanged?.Invoke(Sparks);
        }

        /// <summary>Spends Sparks. Returns false (and spends nothing) if there aren't enough.</summary>
        public bool SpendSparks(int amount)
        {
            if (amount < 0 || Sparks < amount) return false;
            Sparks -= amount;
            sparksChanged?.Invoke(Sparks);
            return true;
        }

        public void AddScore(int points)
        {
            if (!IsOver && points > 0)
                Score += points;
        }

        /// <summary>Adds an upgrade and pushes the new stats to the comet.</summary>
        public void AddUpgrade(string upgradeId)
        {
            if (Inventory.Add(upgradeId))
            {
                RebuildStats();
                upgradesChanged?.Invoke();
            }
        }

        /// <summary>Recalculates comet stats from tuning and upgrades.</summary>
        public void RebuildStats()
        {
            if (CometController.Instance != null)
                CometController.Instance.ApplyStats(CometStats.Build(tuning, Inventory, Comet, Meta));
        }

        /// <summary>Ends the run and saves results. Victory = sector cleared.</summary>
        public void EndRun(bool victory)
        {
            if (IsOver) return;

            IsOver = true;
            IsVictory = victory;

            bool firstEnd = !runCounted;
            if (!runCounted)
            {
                Save.runsPlayed++;
                runCounted = true;
            }
            if (victory) Save.sectorsCleared++;

            IsNewBest = Score > Save.bestScore;
            Save.bestScore = Mathf.Max(Save.bestScore, Score);
            Save.bestCombo = Mathf.Max(Save.bestCombo, Combo.Best);
            Save.bestTime = Mathf.Max(Save.bestTime, RunTime);
            if (WaveDirector.Instance != null)
                Save.bestWave = Mathf.Max(Save.bestWave, WaveDirector.Instance.WaveNumber);
            SaveSystem.Save(Save, PrototypeSave.Slot);

            AwardShards(victory);
            ApplyGoals();

            if (firstEnd) ProfileService.RecordRunFinished();
            GameServices.ReportRun(Score, SectorsCleared, victory || clearedRun, Combo.Best, ProfileService.Current.unlockedComets.Length, IsDaily);
        }

        /// <summary>Can the end screen offer a revive? Once per run, after a defeat.</summary>
        public bool CanRevive
        {
            // No revives in the Daily Run: everyone gets one life on the leaderboard.
            get { return IsOver && !IsVictory && !ReviveUsed && !IsDaily && CometController.Instance != null && CometController.Instance.Health.IsDead; }
        }

        /// <summary>Rewarded revive: the run continues with one shield. Shards already paid stay paid.</summary>
        public void Revive()
        {
            if (!CanRevive) return;

            ReviveUsed = true;
            IsOver = false;
            CometController.Instance.Revive();
            if (WaveDirector.Instance != null) WaveDirector.Instance.ResumeAfterRevive();
        }

        /// <summary>Rewarded Double Shards: pays this run's Shards again, once.</summary>
        public void DoubleShards()
        {
            if (ShardsDoubled || ShardsEarned <= 0) return;

            ShardsDoubled = true;
            BonusShards += ShardsEarned;
            ProfileService.EarnShards(ShardsEarned);
        }

        /// <summary>
        /// Pays out Shards for the run so far. After a victory the player can keep going in
        /// endless, so later calls only pay what's new.
        /// </summary>
        private void AwardShards(bool victory)
        {
            // Keep the clear bonus once earned, even if endless ends in defeat.
            if (victory) clearedRun = true;
            ShardLines = ShardRewards.Breakdown(Score, WavesCleared, SectorsCleared, clearedRun, Sparks);
            int total = ShardRewards.Total(ShardLines, Meta.shardMultiplier);
            int fresh = total - ShardsEarned;
            if (fresh <= 0) return;

            ShardsEarned = total;
            ProfileService.EarnShards(fresh);
        }

        /// <summary>Keeps playing after a sector clear (endless).</summary>
        public void ContinueRun()
        {
            IsOver = false;
            IsVictory = false;
        }

        /// <summary>Starts a fresh standard run by reloading the scene.</summary>
        public void Restart()
        {
            GameFlow.RestartRun();
        }

        #endregion


        #region Private Methods

        /// <summary>Counts what's new since the last end (revive, endless) toward missions and feats.</summary>
        private void ApplyGoals()
        {
            Stats.score = Score;
            Stats.kills = Kills;
            Stats.bestCombo = Combo.Best;
            Stats.wavesCleared = WavesCleared;
            Stats.sparksEarned = SparksEarned;
            Stats.victory = Stats.victory || clearedRun;
            Stats.runsFinished = 1;

            RunGoals goals = ProfileService.ApplyRun(appliedStats, Stats, dailyDay);
            appliedStats = Stats.Copy();
            Goals.missions.AddRange(goals.missions);
            Goals.feats.AddRange(goals.feats);
        }

        private void OnEnemyKilled(Enemy enemy)
        {
            if (IsOver) return;

            Kills++;
            Combo.RegisterKill(Time.time);
            Score += Mathf.RoundToInt(enemy.points * Combo.Multiplier);
            comboChanged?.Invoke(Combo.Count);
        }

        private void OnDashEnded(Vector2 position, int kills)
        {
            if (IsOver) return;
            Stats.bestDashKills = Mathf.Max(Stats.bestDashKills, kills);
            if (kills < 3) return;

            Stats.multiKills++;
            if (kills >= 5) Stats.megaKills++;

            // Multi-kill bonus grows with each extra enemy.
            int bonus = (kills - 2) * 150;
            AddScore(Mathf.RoundToInt(bonus * Combo.Multiplier));
            trickPerformed?.Invoke(kills >= 5 ? "MEGA KILL x" + kills : "MULTI KILL x" + kills);
        }

        private void OnComboMilestone(int milestone)
        {
            ScreenShake.Add(0.3f);
            trickPerformed?.Invoke(milestone + " COMBO!");
        }

        private void OnWaveCleared(int waveNumber, int timeBonus)
        {
            WavesCleared++;
            if (timeBonus > 0) Stats.fastClears++;
            if (timeBonus > 0)
                trickPerformed?.Invoke("FAST CLEAR +" + timeBonus);
        }

        private void OnShieldRepaired()
        {
            trickPerformed?.Invoke("SHIELD REPAIRED");
        }

        private void OnBossDefeated()
        {
            Save.bossesDefeated++;
            Stats.bossesDefeated++;
            // Endless bosses don't clear a sector.
            if (WaveDirector.Instance == null || !WaveDirector.Instance.IsEndless)
            {
                SectorsCleared++;
                Save.bestSector = Mathf.Max(Save.bestSector, SectorsCleared);
            }
            string boss = WaveDirector.Instance != null ? BossIds.DisplayName(WaveDirector.Instance.CurrentBossId) : "BOSS";
            trickPerformed?.Invoke(boss + " DESTROYED");
        }

        private void OnCometDied()
        {
            EndRun(false);
        }

        #endregion

    }

}
