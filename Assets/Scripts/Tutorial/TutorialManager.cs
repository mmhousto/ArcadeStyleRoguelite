using TMPro;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Shows tutorial hints over gameplay. Watches what the player does, feeds it to a
    /// TutorialSequence, and saves each completed hint so it never shows again.
    /// Turned off while the playtest bot is flying.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {

        #region Fields/Variables

        private static TutorialManager _instance;

        public static TutorialManager Instance { get { return _instance; } }

        private readonly TutorialContext context = new TutorialContext();
        private TutorialSequence sequence;
        private TutorialSave save;
        private string doneText = "";
        private float doneTimer = 0f;
        private UnityEngine.UI.Image panel;
        private UnityEngine.UI.Image panelFrame;

        // The ui_fill / ui_frame art has an 18-unit transparent border around the visible box.
        private const float FrameMargin = 18f;
        private const float TextPadding = 18f;
        private const float MinPanelHeight = 110f;
        private TMPro.TextMeshProUGUI headerText, hintText;

        #endregion


        #region MonoBehaviour Methods

        private void Awake()
        {
            _instance = this;
            save = Com.MMsGamingCo.Core.SaveSystem.Load<TutorialSave>(TutorialSave.Slot);
            sequence = new TutorialSequence(TutorialSteps.All(), save.completedSteps);
            BuildPanel();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void OnEnable()
        {
            CometController.dashStarted += OnDashStarted;
            CometController.wallBounced += OnWallBounced;
            CometController.obstacleDeflected += OnDeflected;
            Enemy.enemyKilled += OnEnemyKilled;
            Enemy.enemyDamaged += OnEnemyDamaged;
            WaveDirector.upgradeChosen += OnUpgradeChosen;
            WaveDirector.shopChanged += OnShopChanged;
            RunManager.sparksChanged += OnSparksChanged;
        }

        private void OnDisable()
        {
            CometController.dashStarted -= OnDashStarted;
            CometController.wallBounced -= OnWallBounced;
            CometController.obstacleDeflected -= OnDeflected;
            Enemy.enemyKilled -= OnEnemyKilled;
            Enemy.enemyDamaged -= OnEnemyDamaged;
            WaveDirector.upgradeChosen -= OnUpgradeChosen;
            WaveDirector.shopChanged -= OnShopChanged;
            RunManager.sparksChanged -= OnSparksChanged;
        }

        private void Update()
        {
            if (doneTimer > 0f) doneTimer -= Time.unscaledDeltaTime;
            if (!IsRunning()) return;

            PollContext();

            string completedId = sequence.Update(context, Time.unscaledDeltaTime);
            if (completedId != null)
            {
                save.MarkCompleted(completedId);
                Com.MMsGamingCo.Core.SaveSystem.Save(save, TutorialSave.Slot);
                doneText = "Nice!";
                doneTimer = 0.8f;
            }
        }

        private void LateUpdate()
        {
            bool running = IsRunning();
            bool showHint = running && sequence.IsVisible(context);
            bool showDone = running && !showHint && doneTimer > 0f;

            panel.gameObject.SetActive(showHint || showDone);
            if (!showHint && !showDone) return;

            headerText.gameObject.SetActive(showHint);
            hintText.text = showHint ? sequence.Current.text : doneText;

            // While picking, sit bottom-left beside the reroll button; otherwise bottom center.
            // The height grows to fit the text, so long hints never spill out of the box.
            float width = context.pickerOpen ? 520f : 1150f;
            float textWidth = width - 2f * (FrameMargin + TextPadding);
            float textHeight = hintText.GetPreferredValues(hintText.text, textWidth, 0f).y;
            float height = Mathf.Max(MinPanelHeight, textHeight + 2f * (FrameMargin + TextPadding));

            RectTransform rect = panel.rectTransform;
            if (context.pickerOpen)
                UIFactory.Place(rect, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 30f), new Vector2(width, height));
            else
                UIFactory.Place(rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(width, height));
            UIFactory.SetTextColor(hintText, showHint ? UITheme.White : UITheme.Yellow);
            hintText.alignment = showHint ? TMPro.TextAlignmentOptions.Left : TMPro.TextAlignmentOptions.Center;
            // "Nice!" floats on its own, without the panel behind it.
            panel.enabled = showHint;
            if (panelFrame != null) panelFrame.enabled = showHint;
            hintText.canvasRenderer.SetAlpha(showHint ? 1f : Mathf.Clamp01(doneTimer / 0.3f));
        }

        private void BuildPanel()
        {
            Canvas canvas = UIFactory.CreateCanvas("Tutorial Canvas", 25, transform);
            RectTransform safeArea = UIFactory.CreateSafeArea(canvas.transform);

            panel = UIFactory.CreatePanel(safeArea, UITheme.Cyan, UITheme.PanelFill);
            Transform frame = panel.transform.Find("Frame");
            panelFrame = frame != null ? frame.GetComponent<UnityEngine.UI.Image>() : null;
            // Header sits just above the visible frame (the frame art has a transparent margin).
            headerText = UIFactory.CreateText(panel.transform, "HOW TO PLAY", 24, UITheme.Cyan, TextAnchor.LowerLeft);
            headerText.rectTransform.anchorMin = new Vector2(0f, 1f);
            headerText.rectTransform.anchorMax = new Vector2(1f, 1f);
            headerText.rectTransform.pivot = new Vector2(0f, 0f);
            headerText.rectTransform.offsetMin = new Vector2(FrameMargin + 6f, -FrameMargin + 6f);
            headerText.rectTransform.offsetMax = new Vector2(-FrameMargin, -FrameMargin + 38f);

            // Hint text fills the inside of the visible frame.
            hintText = UIFactory.CreateText(panel.transform, "", 34, UITheme.White, TextAnchor.MiddleLeft, true, false);
            hintText.rectTransform.anchorMin = Vector2.zero;
            hintText.rectTransform.anchorMax = Vector2.one;
            hintText.rectTransform.offsetMin = new Vector2(FrameMargin + TextPadding, FrameMargin + TextPadding);
            hintText.rectTransform.offsetMax = new Vector2(-(FrameMargin + TextPadding), -(FrameMargin + TextPadding));

            panel.gameObject.SetActive(false);
        }

        #endregion


        #region Public Methods

        /// <summary>Forgets every completed hint so the tutorial plays again from the start.</summary>
        public void ResetTutorial()
        {
            save = new TutorialSave();
            Com.MMsGamingCo.Core.SaveSystem.Save(save, TutorialSave.Slot);
            sequence = new TutorialSequence(TutorialSteps.All(), save.completedSteps);
            doneTimer = 0f;
        }

        #endregion


        #region Private Methods

        private bool IsRunning()
        {
            CometController comet = CometController.Instance;
            RunManager run = RunManager.Instance;
            if (comet == null || run == null || run.IsOver) return false;
            return !comet.IsBotControlled && !sequence.IsFinished;
        }

        private void PollContext()
        {
            CometController comet = CometController.Instance;
            if (comet.State == CometController.CometState.Aiming && !comet.Input.InDeadZone)
                context.aimSeconds += Time.unscaledDeltaTime;

            context.bestCombo = RunManager.Instance.Combo.Best;
            WaveDirector director = WaveDirector.Instance;
            context.shopOpen = director != null && director.CurrentPhase == WaveDirector.Phase.Shop;
            // The shop counts as a picker screen: its hints show there, gameplay hints wait.
            context.pickerOpen = director != null && (director.CurrentPhase == WaveDirector.Phase.Picking || context.shopOpen);
            context.sparksVisible = SparkSpawner.Instance != null && SparkSpawner.Instance.ActiveCount > 0;

            foreach (Enemy enemy in Enemy.Active)
            {
                if (enemy.enemyId == EnemyIds.Dart) context.dartSeen = true;
                else if (enemy.enemyId == EnemyIds.Splitter) context.splitterSeen = true;
                else if (enemy.enemyId == EnemyIds.Turret) context.turretSeen = true;
                else if (enemy.enemyId == EnemyIds.Mine) context.mineSeen = true;
                else if (enemy.enemyId == EnemyIds.Phantom) context.phantomSeen = true;
                else if (enemy.enemyId == EnemyIds.Mender) context.menderSeen = true;
                else if (enemy.enemyId == EnemyIds.Hive) context.hiveSeen = true;
            }

            CoreBoss core = CoreBoss.Current;
            context.coreActive = core != null && core.IsAlive;
            context.coreExposed = context.coreActive && !core.IsArmored && !core.IsInvulnerable;
            if (context.coreActive && core.RingRadii.Count > 0) context.coreRingsSeen = true;

            context.evolutionOffered = false;
            if (director != null && director.CurrentPhase == WaveDirector.Phase.Picking)
                foreach (UpgradeDefinition offered in director.CurrentOffer)
                    if (offered.IsEvolution) context.evolutionOffered = true;

            IBoss boss = BossEvents.Current;
            context.bossActive = boss != null && boss.IsAlive;
            context.prismActive = boss is PrismBoss && boss.IsAlive;
            context.serpentActive = boss is SerpentBoss && boss.IsAlive;
            if (boss != null && boss.IsAlive)
            {
                context.bossPhase = boss.Phase + 1;
                if (boss is PrismBoss prism && prism.BeamsDangerous) context.beamsWarning = true;
            }
        }

        private void OnDashStarted()
        {
            context.dashes++;
        }

        private void OnWallBounced()
        {
            context.wallBounces++;
        }

        private void OnDeflected()
        {
            context.shieldDeflects++;
        }

        private void OnEnemyKilled(Enemy enemy)
        {
            context.kills++;
            if (enemy.enemyId == EnemyIds.Dart) context.dartKills++;
            else if (enemy.enemyId == EnemyIds.Splitter) context.splitterKills++;
            else if (enemy.enemyId == EnemyIds.Turret) context.turretKills++;
            else if (enemy.enemyId == EnemyIds.Mine) context.mineKills++;
            else if (enemy.enemyId == EnemyIds.Phantom) context.phantomKills++;
            else if (enemy.enemyId == EnemyIds.Mender) context.menderKills++;
            else if (enemy.enemyId == EnemyIds.Hive) context.hiveKills++;
        }

        private void OnEnemyDamaged(Enemy enemy, DamageSource source)
        {
            if (enemy is PrismBoss && source == DamageSource.Dash)
                context.bossDashHits++;
            if (enemy is SerpentSegment segment && segment.IsHead && source == DamageSource.Dash)
                context.serpentHeadHits++;
            if (enemy is CoreBoss && source == DamageSource.Dash)
                context.coreHits++;
        }

        private void OnUpgradeChosen()
        {
            context.upgradesTaken++;
            // Taking an evolution shows up as owning one.
            RunManager run = RunManager.Instance;
            if (run == null) return;
            int evolutions = 0;
            foreach (string id in run.Inventory.OwnedIds)
            {
                UpgradeDefinition upgrade = UpgradeCatalog.Get(id);
                if (upgrade != null && upgrade.IsEvolution) evolutions++;
            }
            context.evolutionsTaken = evolutions;
        }

        private void OnShopChanged()
        {
            context.shopPurchases++;
        }

        private int lastSparks = 0;

        private void OnSparksChanged(int sparks)
        {
            if (sparks > lastSparks) context.sparksCollected += sparks - lastSparks;
            lastSparks = sparks;
        }

        #endregion

    }

}
