using System;
using System.Collections.Generic;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Runs a sector: wave intro, spawning, wave clear, upgrade pick, next wave.
    /// After the last wave the sector is cleared; the player can then continue
    /// into endless waves. Every spawn is warned with a shrinking ring first.
    /// </summary>
    public class WaveDirector : MonoBehaviour
    {

        #region Fields/Variables

        private static WaveDirector _instance;

        public static WaveDirector Instance { get { return _instance; } }

        public enum Phase { Intro, Fighting, Cleared, Picking, BossIntro, Boss, Shop, SectorClear, Stopped }

        private class PendingSpawn
        {
            public string enemyId;
            public Vector2 position;
            public float timer;
        }

        public Phase CurrentPhase { get; private set; } = Phase.Stopped;
        public SectorDefinition Sector { get; private set; }

        /// <summary>0-based index of the current sector in the run.</summary>
        public int SectorIndex { get; private set; }
        public int SectorNumber { get { return SectorIndex + 1; } }
        public int SectorCount { get { return sectors.Count; } }
        public bool IsFinalSector { get { return SectorIndex >= sectors.Count - 1; } }

        /// <summary>The open shop, or null outside the shop.</summary>
        public ShopInventory Shop { get; private set; }
        public bool IsEndless { get; private set; }

        /// <summary>1-based wave number, counting on through endless waves.</summary>
        public int WaveNumber { get { return waveIndex + 1; } }
        public int WaveCount { get { return Sector != null ? Sector.waves.Count : 0; } }
        public int RerollsLeft { get; private set; }

        /// <summary>The once-per-run rewarded reroll has been used.</summary>
        public bool AdRerollUsed { get; private set; }

        private Phase phaseBeforeDeath = Phase.Stopped;

        /// <summary>Sparks for the next picker reroll once the free ones are used up.</summary>
        public int PickerRerollPrice { get; private set; } = FirstPaidReroll;

        public const int FirstPaidReroll = 30;
        public const int PaidRerollStep = 15;
        public List<UpgradeDefinition> CurrentOffer { get; private set; } = new List<UpgradeDefinition>();

        /// <summary>Enemies still to spawn plus enemies alive.</summary>
        public int EnemiesRemaining
        {
            get
            {
                if (IsBossFight) return pending.Count + Enemy.Active.Count;
                return Mathf.Max(0, waveTotal - spawnedThisWave) + pending.Count + Enemy.Active.Count;
            }
        }

        /// <summary>Raised with the wave number when a wave's intro starts.</summary>
        public static event Action<int> waveStarted;

        /// <summary>Raised with the wave number and time bonus when a wave is cleared.</summary>
        public static event Action<int, int> waveCleared;

        /// <summary>Raised when an upgrade offer is ready to show.</summary>
        public static event Action<List<UpgradeDefinition>> upgradeOfferReady;

        /// <summary>Raised when the picker should close.</summary>
        public static event Action upgradeChosen;

        public static event Action sectorCleared;

        /// <summary>Raised when clearing a wave repaired a shield.</summary>
        public static event Action shieldRepaired;

        /// <summary>Raised when the boss warning starts.</summary>
        public static event Action bossIncoming;

        /// <summary>Raised with the sector number (1-based) when a sector starts.</summary>
        public static event Action<int> sectorStarted;

        public static event Action<ShopInventory> shopOpened;

        /// <summary>Raised after a purchase or reroll, so the shop UI can refresh.</summary>
        public static event Action shopChanged;

        public static event Action shopClosed;

        public bool IsBossFight { get { return CurrentPhase == Phase.BossIntro || CurrentPhase == Phase.Boss; } }
        public bool BossDefeated { get; private set; }

        /// <summary>The boss for the current or next boss fight: the sector's, or in endless the one in rotation.</summary>
        public string CurrentBossId { get { return endlessBossId ?? (Sector != null ? Sector.bossId : null); } }

        /// <summary>Endless bosses started this run (1 for the first).</summary>
        public int EndlessBossCount { get; private set; }

        private PrototypeTuning tuning;
        private SeededRandom spawnRandom;
        private SeededRandom upgradeRandom;
        private WaveDefinition wave;
        private int waveIndex = -1;
        private float phaseTimer;
        private float waveTime;
        private int waveTotal;
        private int spawnedThisWave;
        private int[] spawnedPerGroup;
        private bool bossNext = false;
        private string endlessBossId;
        // Wave index the last endless boss followed, so clearing that boss doesn't call it again.
        private int endlessBossWave = -1;
        private List<SectorDefinition> sectors = new List<SectorDefinition>();
        private const float BossWarningTime = 2.2f;
        private readonly List<PendingSpawn> pending = new List<PendingSpawn>();

        #endregion


        #region MonoBehaviour Methods

        private void Awake()
        {
            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void OnEnable()
        {
            CometHealth.cometDied += OnCometDied;
            BossEvents.bossDefeated += OnBossDefeated;
        }

        private void OnDisable()
        {
            CometHealth.cometDied -= OnCometDied;
            BossEvents.bossDefeated -= OnBossDefeated;
        }

        private void Update()
        {
            switch (CurrentPhase)
            {
                case Phase.Intro:
                    phaseTimer -= Time.deltaTime;
                    if (phaseTimer <= 0f)
                    {
                        CurrentPhase = Phase.Fighting;
                        waveTime = 0f;
                    }
                    break;

                case Phase.Fighting:
                    UpdateFighting(Time.deltaTime);
                    break;

                case Phase.Cleared:
                    phaseTimer -= Time.deltaTime;
                    if (phaseTimer <= 0f)
                        AfterWaveCleared();
                    break;

                case Phase.BossIntro:
                    phaseTimer -= Time.deltaTime;
                    if (phaseTimer <= 0f)
                        SpawnBoss();
                    break;

                case Phase.Boss:
                    // Boss spawns its own minions; just let pending warnings resolve.
                    UpdatePending(Time.deltaTime);
                    break;
            }
        }

        #endregion


        #region Public Methods

        /// <summary>Starts a run through the given sectors, in order.</summary>
        public void Setup(PrototypeTuning newTuning, List<SectorDefinition> run, SeededRandom spawnSeed, SeededRandom upgradeSeed)
        {
            tuning = newTuning;
            sectors = new List<SectorDefinition>(run);
            spawnRandom = spawnSeed;
            upgradeRandom = upgradeSeed;
            StartSector(0);
        }

        /// <summary>Buys something in the shop. Returns false if it can't be bought.</summary>
        public bool BuyShopOffer(ShopOffer offer)
        {
            RunManager run = RunManager.Instance;
            CometController comet = CometController.Instance;
            if (CurrentPhase != Phase.Shop || Shop == null || run == null || comet == null) return false;
            if (!Shop.Offers.Contains(offer)) return false;

            bool shieldsFull = comet.Health.Shields >= comet.Health.MaxShields;
            if (!ShopInventory.CanBuy(offer, run.Sparks, shieldsFull) || !run.SpendSparks(offer.price)) return false;

            if (offer.kind == ShopOfferKind.Upgrade)
            {
                offer.sold = true;
                run.AddUpgrade(offer.upgrade.id);
            }
            else
            {
                comet.Health.RestoreShield();
            }

            shopChanged?.Invoke();
            return true;
        }

        /// <summary>Restocks the shop's upgrades for the reroll price.</summary>
        public bool RerollShop()
        {
            RunManager run = RunManager.Instance;
            if (CurrentPhase != Phase.Shop || Shop == null || run == null) return false;
            if (!run.SpendSparks(Shop.RerollPrice)) return false;

            Shop.Reroll(upgradeRandom, run.Inventory);
            shopChanged?.Invoke();
            return true;
        }

        /// <summary>Leaves the shop and starts the next sector.</summary>
        public void LeaveShop()
        {
            if (CurrentPhase != Phase.Shop) return;

            Shop = null;
            SetPickingPaused(false);
            shopClosed?.Invoke();
            StartSector(SectorIndex + 1);
        }

        /// <summary>Takes an upgrade from the current offer and starts the next wave.</summary>
        public void ChooseUpgrade(UpgradeDefinition upgrade)
        {
            if (CurrentPhase != Phase.Picking || upgrade == null || !CurrentOffer.Contains(upgrade)) return;

            if (RunManager.Instance != null)
                RunManager.Instance.AddUpgrade(upgrade.id);

            SetPickingPaused(false);
            upgradeChosen?.Invoke();

            if (bossNext)
                StartBossIntro();
            else
                StartWave(waveIndex + 1);
        }

        /// <summary>Rolls a new offer if a reroll is left.</summary>
        public bool Reroll()
        {
            if (!CanReroll()) return false;

            if (RerollsLeft > 0)
            {
                RerollsLeft--;
            }
            else
            {
                // Out of free rerolls: pay in Sparks, a little more each time this sector.
                RunManager.Instance.SpendSparks(PickerRerollPrice);
                PickerRerollPrice += PaidRerollStep;
            }

            OfferUpgrades();
            return true;
        }

        /// <summary>True if the picker can reroll now: a free reroll is left, or there are Sparks to pay.</summary>
        public bool CanReroll()
        {
            if (CurrentPhase != Phase.Picking) return false;
            if (RerollsLeft > 0) return true;
            return RunManager.Instance != null && RunManager.Instance.Sparks >= PickerRerollPrice;
        }

        /// <summary>After clearing the sector, keep going with generated waves.</summary>
        public void ContinueEndless()
        {
            if (CurrentPhase != Phase.SectorClear) return;

            IsEndless = true;
            EndlessBossCount = 0;
            endlessBossId = null;
            endlessBossWave = -1;
            if (RunManager.Instance != null)
                RunManager.Instance.ContinueRun();
            OfferUpgrades();
        }

        /// <summary>Gives one free reroll after a rewarded ad (once per run).</summary>
        public void GrantAdReroll()
        {
            if (AdRerollUsed) return;
            AdRerollUsed = true;
            RerollsLeft++;
        }

        /// <summary>Picks up where the run stopped when the comet died (rewarded revive).</summary>
        public void ResumeAfterRevive()
        {
            if (CurrentPhase != Phase.Stopped || phaseBeforeDeath == Phase.Stopped) return;
            CurrentPhase = phaseBeforeDeath;
            phaseBeforeDeath = Phase.Stopped;
        }

        /// <summary>Spawns an enemy after a warning ring. Used by waves and by bosses calling in minions.</summary>
        public void SpawnWithWarning(string enemyId)
        {
            if (CurrentPhase == Phase.Stopped || CurrentPhase == Phase.SectorClear || CurrentPhase == Phase.Shop) return;
            QueueSpawn(enemyId);
        }

        #endregion


        #region Private Methods

        private void StartSector(int index)
        {
            SectorIndex = Mathf.Clamp(index, 0, sectors.Count - 1);
            Sector = sectors[SectorIndex];
            RerollsLeft = tuning.rerollsPerSector + (RunManager.Instance != null ? RunManager.Instance.Meta.freeRerolls : 0);
            PickerRerollPrice = FirstPaidReroll;
            BossDefeated = false;
            IsEndless = false;
            endlessBossId = null;
            endlessBossWave = -1;
            Arena.SetTheme(Sector.theme);
            sectorStarted?.Invoke(SectorNumber);
            StartWave(0);
        }

        private void OpenShop()
        {
            CurrentPhase = Phase.Shop;
            Shop = new ShopInventory();
            if (RunManager.Instance != null) Shop.Discount = RunManager.Instance.Meta.shopDiscount;
            Shop.Stock(upgradeRandom, RunManager.Instance != null ? RunManager.Instance.Inventory : null);
            SetPickingPaused(true);
            shopOpened?.Invoke(Shop);
        }

        private void StartBossIntro()
        {
            bossNext = false;
            CurrentPhase = Phase.BossIntro;
            phaseTimer = BossWarningTime;
            bossIncoming?.Invoke();
        }

        private void SpawnBoss()
        {
            CurrentPhase = Phase.Boss;

            // Appear on the far side of the arena from the comet, never on top of it.
            Vector2 comet = CometController.Instance != null ? CometController.Instance.Position : Vector2.zero;
            float x = comet.x > 0f ? -Arena.Bounds.width * 0.22f : Arena.Bounds.width * 0.22f;

            // Endless bosses take more hits and call in more minions each time around.
            bool endless = endlessBossId != null;
            float healthScale = endless ? EndlessBossRules.HealthScale(EndlessBossCount) : 1f;
            float minionScale = endless ? EndlessBossRules.MinionScale(EndlessBossCount) : 1f;
            string bossId = CurrentBossId;

            if (bossId == BossIds.Core)
            {
                GameObject coreObject = new GameObject("Core Boss");
                coreObject.transform.SetParent(transform, false);
                coreObject.transform.position = Vector2.zero;
                CoreBoss core = coreObject.AddComponent<CoreBoss>();
                core.maxHealth = core.bossHealth * healthScale;
                core.minionScale = minionScale;
                core.Begin();
                return;
            }

            if (bossId == BossIds.Serpent)
            {
                // The Serpent slithers in from the far edge. Its health is its body and head.
                GameObject serpentObject = new GameObject("Serpent Boss");
                serpentObject.transform.SetParent(transform, false);
                float edge = Arena.Bounds.width * 0.5f - 2f;
                SerpentBoss serpent = serpentObject.AddComponent<SerpentBoss>();
                serpent.bodySegments = Mathf.RoundToInt(serpent.bodySegments * healthScale);
                serpent.headHits = Mathf.RoundToInt(serpent.headHits * healthScale);
                serpent.minionScale = minionScale;
                serpent.Begin(new Vector2(comet.x > 0f ? -edge : edge, 0f));
                return;
            }

            GameObject bossObject = new GameObject("Prism Boss");
            bossObject.transform.SetParent(transform, false);
            bossObject.transform.position = new Vector2(x, 0f);
            PrismBoss prism = bossObject.AddComponent<PrismBoss>();
            prism.maxHealth = prism.bossHealth * healthScale;
            prism.minionScale = minionScale;
            prism.Begin();
        }

        private void OnBossDefeated()
        {
            BossDefeated = true;
            pending.Clear();

            // Sparks left on the field are collected automatically.
            if (SparkSpawner.Instance != null) SparkSpawner.Instance.CollectAll();

            // The boss takes its minions with it.
            var leftovers = new List<Enemy>(Enemy.Active);
            foreach (Enemy enemy in leftovers)
            {
                if (enemy.IsBossPart) continue;
                EffectSpawner.Kill(enemy.Position, NeonColors.Enemy);
            }
            if (EnemyFactory.Instance != null)
                EnemyFactory.Instance.ClearAll();

            CurrentPhase = Phase.Cleared;
            phaseTimer = 2f;
        }

        private void StartWave(int index)
        {
            waveIndex = index;
            wave = index < WaveCount ? Sector.waves[index] : SectorCatalog.EndlessWave(index - WaveCount + 1, spawnRandom);
            waveTotal = wave.TotalEnemies();
            spawnedThisWave = 0;
            spawnedPerGroup = new int[wave.groups.Count];
            pending.Clear();

            CurrentPhase = Phase.Intro;
            phaseTimer = tuning.waveIntroTime;
            waveStarted?.Invoke(WaveNumber);
        }

        private void UpdateFighting(float deltaTime)
        {
            waveTime += deltaTime;
            UpdatePending(deltaTime);

            for (int g = 0; g < wave.groups.Count; g++)
            {
                SpawnGroup group = wave.groups[g];
                while (spawnedPerGroup[g] < group.count && waveTime >= group.startTime + spawnedPerGroup[g] * group.interval)
                {
                    // Hold spawns while the arena is full; they come once there's room.
                    if (Enemy.Active.Count + pending.Count >= tuning.maxAliveEnemies) return;

                    QueueSpawn(group.enemyId);
                    spawnedPerGroup[g]++;
                    spawnedThisWave++;
                }
            }

            if (spawnedThisWave >= waveTotal && pending.Count == 0 && Enemy.Active.Count == 0)
                OnWaveCleared();
        }

        private void OnWaveCleared()
        {
            int timeBonus = Mathf.Max(0, Mathf.RoundToInt((wave.parTime - waveTime) * tuning.timeBonusPerSecond));
            if (RunManager.Instance != null)
                RunManager.Instance.AddScore(timeBonus);

            CurrentPhase = Phase.Cleared;
            phaseTimer = tuning.waveClearDelay;
            RepairShields();
            waveCleared?.Invoke(WaveNumber, timeBonus);
        }

        /// <summary>Clearing a wave repairs shields, so early mistakes don't snowball into the boss.</summary>
        private void RepairShields()
        {
            CometController comet = CometController.Instance;
            if (comet == null || comet.Health.IsDead) return;

            int before = comet.Health.Shields;
            for (int i = 0; i < tuning.shieldsRepairedPerWave; i++)
                comet.Health.RestoreShield();

            if (comet.Health.Shields > before)
                shieldRepaired?.Invoke();
        }

        private void AfterWaveCleared()
        {
            bool lastSectorWave = !IsEndless && waveIndex >= WaveCount - 1;
            if (lastSectorWave && Sector.HasBoss && !BossDefeated)
            {
                // Pick an upgrade, then the boss.
                bossNext = true;
                OfferUpgrades();
                return;
            }

            if (lastSectorWave && !IsFinalSector)
            {
                // Between sectors: the shop, then the next sector.
                OpenShop();
                return;
            }

            int endlessWave = waveIndex - WaveCount + 1;
            if (IsEndless && waveIndex != endlessBossWave && EndlessBossRules.IsBossAfter(endlessWave))
            {
                // Every few endless waves: pick an upgrade, then the next boss in rotation.
                endlessBossWave = waveIndex;
                EndlessBossCount++;
                endlessBossId = EndlessBossRules.BossFor(EndlessBossCount);
                bossNext = true;
                OfferUpgrades();
                return;
            }

            if (lastSectorWave)
            {
                CurrentPhase = Phase.SectorClear;
                if (CometController.Instance != null)
                    CometController.Instance.InputLocked = true;
                if (RunManager.Instance != null)
                    RunManager.Instance.EndRun(true);
                sectorCleared?.Invoke();
                return;
            }

            OfferUpgrades();
        }

        private void OfferUpgrades()
        {
            CurrentPhase = Phase.Picking;
            UpgradeInventory inventory = RunManager.Instance != null ? RunManager.Instance.Inventory : null;
            int choices = tuning.upgradeChoices + (RunManager.Instance != null ? RunManager.Instance.Meta.extraUpgradeChoices : 0);
            CurrentOffer = UpgradeCatalog.RollOffer(upgradeRandom, inventory, choices);

            // Everything is maxed: skip straight to the next wave (or the boss).
            if (CurrentOffer.Count == 0)
            {
                if (bossNext) StartBossIntro();
                else StartWave(waveIndex + 1);
                return;
            }

            SetPickingPaused(true);
            upgradeOfferReady?.Invoke(CurrentOffer);
        }

        private void SetPickingPaused(bool picking)
        {
            if (TimeController.Instance != null)
                TimeController.Instance.SetPaused(picking);
            if (CometController.Instance != null)
                CometController.Instance.InputLocked = picking;
        }

        private void QueueSpawn(string enemyId)
        {
            Vector2 position = FindSpawnPoint();
            pending.Add(new PendingSpawn { enemyId = enemyId, position = position, timer = tuning.spawnWarningTime });
            EffectSpawner.SpawnWarning(position, NeonColors.Enemy, tuning.spawnWarningTime);
        }

        private void UpdatePending(float deltaTime)
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                pending[i].timer -= deltaTime;
                if (pending[i].timer > 0f) continue;

                if (EnemyFactory.Instance != null)
                    EnemyFactory.Instance.Spawn(pending[i].enemyId, pending[i].position);
                pending.RemoveAt(i);
            }
        }

        /// <summary>A random point, mostly near the edges, that isn't too close to the comet.</summary>
        private Vector2 FindSpawnPoint()
        {
            Vector2 comet = CometController.Instance != null ? CometController.Instance.Position : Vector2.zero;
            Vector2 best = Vector2.zero;
            float bestDistance = -1f;

            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector2 point = Arena.RandomPoint(spawnRandom, 1f);

                if (spawnRandom.Chance(0.7f))
                {
                    if (spawnRandom.Chance(0.5f)) point.x = Mathf.Sign(point.x) * (Arena.Bounds.width * 0.5f - 1f);
                    else point.y = Mathf.Sign(point.y) * (Arena.Bounds.height * 0.5f - 1f);
                }

                float distance = Vector2.Distance(point, comet);
                if (distance >= tuning.minSpawnDistanceFromComet) return point;
                if (distance > bestDistance)
                {
                    bestDistance = distance;
                    best = point;
                }
            }

            return best;
        }

        private void OnCometDied()
        {
            phaseBeforeDeath = CurrentPhase;
            Stop();
        }

        private void Stop()
        {
            CurrentPhase = Phase.Stopped;
            pending.Clear();
        }

        #endregion

    }

}
