using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The in-run HUD, built from code with uGUI: shields, score, combo, wave info,
    /// boss health, owned upgrades, banners, trick popups, a pause button and the
    /// end-of-run screen. Only buttons and menus block touches; everything else lets
    /// the player aim through it.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {

        #region Fields/Variables

        private const float BannerTime = 1.8f;
        private const float PopupTime = 1.2f;
        private const float EndButtonDelay = 0.8f;

        // Upgrade tiles. The frame art has a transparent margin, so a 96 tile shows a 60 px frame.
        private const float TileSize = 96f;
        private const float TileMargin = 18f;
        private const float TileStep = 68f;
        private const float MinTileStep = 30f;
        private const float BossBarGap = 40f;

        /// <summary>Hides the debug key line, for recording. Set before the HUD is built; [H] toggles it in play.</summary>
        public static bool hideDebugLine = false;

        private RectTransform safe;
        private readonly List<Image> shieldIcons = new List<Image>();
        private RectTransform shieldRow;
        private TextMeshProUGUI scoreText, comboText, waveText, enemiesText, timeText, debugText, sparksText;
        private Image comboBar;
        private RectTransform bossBar;
        private Image bossFill;
        private TextMeshProUGUI bossLabel;
        private readonly List<Image> bossTicks = new List<Image>();
        private RectTransform upgradeRow;
        private readonly Dictionary<string, RectTransform> upgradeTiles = new Dictionary<string, RectTransform>();
        private readonly Dictionary<string, TextMeshProUGUI> upgradeStacks = new Dictionary<string, TextMeshProUGUI>();
        private readonly List<string> upgradeOrder = new List<string>();
        private TextMeshProUGUI upgradeMoreText;
        private float upgradeLayoutWidth = -1f;
        private bool upgradeLayoutBoss;
        private TextMeshProUGUI bannerText, bannerSubText;
        private float bannerTimer;
        private TextMeshProUGUI[] popupTexts;
        private float[] popupTimers;
        private Button pauseButton;

        // End screen
        private RectTransform endScreen;
        private TextMeshProUGUI endTitle, endStats, endBuild, endShards, endGoals;
        private Button endRevive, endDouble;
        private Button endPrimary, endSecondary, endMenu;
        private float endTimer;
        private bool endShown;

        #endregion


        #region MonoBehaviour Methods

        private void Awake()
        {
            Build();
        }

        private void OnEnable()
        {
            RunManager.trickPerformed += ShowPopup;
            WaveDirector.waveStarted += OnWaveStarted;
            WaveDirector.bossIncoming += OnBossIncoming;
            BossEvents.phaseChanged += OnBossPhaseChanged;
            WaveDirector.upgradeChosen += RefreshUpgrades;
            RunManager.upgradesChanged += RefreshUpgrades;
        }

        private void OnDisable()
        {
            RunManager.trickPerformed -= ShowPopup;
            WaveDirector.waveStarted -= OnWaveStarted;
            WaveDirector.bossIncoming -= OnBossIncoming;
            BossEvents.phaseChanged -= OnBossPhaseChanged;
            WaveDirector.upgradeChosen -= RefreshUpgrades;
            RunManager.upgradesChanged -= RefreshUpgrades;
        }

        private void Update()
        {
            RunManager run = RunManager.Instance;
            CometController comet = CometController.Instance;
            if (run == null || comet == null) return;

            UpdateShields(comet);
            UpdateScore(run);
            UpdateWaveInfo(run);
            UpdateBossBar();
            UpdateUpgradeLayout(false);
            UpdateBanner();
            UpdatePopups();
            UpdateEndScreen(run);
            HandleDebugKeys();

            pauseButton.gameObject.SetActive(!run.IsOver && !comet.IsBotControlled);
        }

        #endregion


        #region Build

        private void Build()
        {
            Canvas canvas = UIFactory.CreateCanvas("HUD Canvas", 10, transform);
            safe = UIFactory.CreateSafeArea(canvas.transform);

            // Shields, top left.
            shieldRow = UIFactory.CreateRect("Shields", safe);
            UIFactory.Place(shieldRow, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(500f, 64f));
            UIFactory.AddHorizontalLayout(shieldRow, 10f, TextAnchor.MiddleLeft);

            // Score and combo, top center.
            // Sparks, under the shields (still inside the top band).
            Image sparkIcon = UIFactory.CreateImage(safe, SpriteLibrary.UI("spark_pickup"), UITheme.Yellow);
            UIFactory.Place(sparkIcon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -108f), new Vector2(40f, 40f));
            sparksText = UIFactory.CreateText(safe, "0", 32, UITheme.Yellow, TextAnchor.MiddleLeft);
            UIFactory.Place(sparksText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -108f), new Vector2(300f, 40f));

            // Everything here stays inside HudLayout.TopBand (150) so it never covers the arena.
            scoreText = UIFactory.CreateText(safe, "0", 64, UITheme.White, TextAnchor.MiddleCenter);
            UIFactory.Place(scoreText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(600f, 76f));
            comboText = UIFactory.CreateText(safe, "", 30, UITheme.Yellow, TextAnchor.MiddleCenter);
            UIFactory.Place(comboText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(600f, 38f));
            comboBar = UIFactory.CreateImage(safe, SpriteLibrary.UI("ui_fill"), UITheme.Yellow);
            UIFactory.Place(comboBar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(300f, 8f));
            comboBar.type = Image.Type.Simple;

            // Wave info, top right (left of the pause button).
            waveText = UIFactory.CreateText(safe, "", 36, UITheme.White, TextAnchor.UpperRight);
            // Spans from just right of the score to the right edge, on one line, so "ENDLESS" never
            // wraps into the enemy count. Shrinks on narrow screens (iPad) instead of wrapping.
            RectTransform waveRect = waveText.rectTransform;
            waveRect.anchorMin = new Vector2(0.5f, 1f);
            waveRect.anchorMax = new Vector2(1f, 1f);
            waveRect.pivot = new Vector2(1f, 1f);
            waveRect.offsetMin = new Vector2(200f, -60f);
            waveRect.offsetMax = new Vector2(-140f, -16f);
            waveText.textWrappingMode = TextWrappingModes.NoWrap;
            UIFactory.FitText(waveText, 24f);
            enemiesText = UIFactory.CreateText(safe, "", 26, UITheme.Magenta, TextAnchor.UpperRight, false);
            UIFactory.Place(enemiesText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-140f, -62f), new Vector2(460f, 34f));
            timeText = UIFactory.CreateText(safe, "", 24, UITheme.Dim, TextAnchor.UpperRight, false, false);
            UIFactory.Place(timeText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-140f, -100f), new Vector2(460f, 32f));

            // Pause button, top right corner.
            pauseButton = UIFactory.CreateButton(safe, "", UITheme.Cyan, () => { if (PauseMenu.Instance != null) PauseMenu.Instance.Open(); });
            UIFactory.Place((RectTransform)pauseButton.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -24f), new Vector2(90f, 90f));
            Image pauseIcon = UIFactory.CreateImage(pauseButton.transform, SpriteLibrary.UI("icon_pause"), UITheme.Cyan);
            UIFactory.Place(pauseIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80f, 80f));
            pauseButton.navigation = new Navigation { mode = Navigation.Mode.None };

            // Boss bar, bottom center.
            bossBar = UIFactory.CreateRect("Boss Bar", safe);
            // Bottom band (HudLayout.BottomBand = 110): boss bar on the right, upgrades on the left.
            UIFactory.Place(bossBar, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 24f), new Vector2(760f, 30f));
            Image bossBack = UIFactory.CreatePanel(bossBar, UITheme.Magenta, new Color(1f, 1f, 1f, 0.08f));
            UIFactory.Stretch(bossBack.rectTransform);
            bossFill = UIFactory.CreateImage(bossBar, null, UITheme.Magenta);
            bossFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            bossFill.rectTransform.anchorMax = new Vector2(1f, 1f);
            bossFill.rectTransform.offsetMin = new Vector2(8f, 8f);
            bossFill.rectTransform.offsetMax = new Vector2(-8f, -8f);
            for (int i = 0; i < 4; i++)
            {
                Image tick = UIFactory.CreateImage(bossBar, null, new Color(0f, 0f, 0f, 0.85f));
                UIFactory.Place(tick.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 30f));
                bossTicks.Add(tick);
            }
            bossLabel = UIFactory.CreateText(bossBar, "PRISM", 26, UITheme.White, TextAnchor.LowerRight);
            UIFactory.Place(bossLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 6f), new Vector2(760f, 40f));
            bossBar.gameObject.SetActive(false);

            // Owned upgrades, bottom left. Tap to see the full list.
            upgradeRow = UIFactory.CreateRect("Upgrades", safe);
            UIFactory.Place(upgradeRow, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f - TileMargin, 0f), new Vector2(TileSize, TileSize));
            Image upgradeTouch = UIFactory.CreateImage(upgradeRow, null, Color.clear, true);
            upgradeTouch.name = "Touch Area";
            UIFactory.Stretch(upgradeTouch.rectTransform);
            Button upgradeButton = upgradeTouch.gameObject.AddComponent<Button>();
            upgradeButton.transition = Selectable.Transition.None;
            Navigation noNavigation = upgradeButton.navigation;
            noNavigation.mode = Navigation.Mode.None;
            upgradeButton.navigation = noNavigation;
            upgradeButton.onClick.AddListener(OnUpgradesTapped);
            upgradeTouch.gameObject.SetActive(false);
            upgradeMoreText = UIFactory.CreateText(upgradeRow, "", 30, UITheme.White, TextAnchor.MiddleCenter);
            UIFactory.Place(upgradeMoreText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(TileMargin - 4f, 0f), new Vector2(80f, 50f));

            // Banner and popups.
            bannerText = UIFactory.CreateText(safe, "", 120, UITheme.Cyan, TextAnchor.MiddleCenter);
            UIFactory.Place(bannerText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(1600f, 150f));
            bannerSubText = UIFactory.CreateText(safe, "", 40, UITheme.White, TextAnchor.MiddleCenter, false);
            UIFactory.Place(bannerSubText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1600f, 60f));

            popupTexts = new TextMeshProUGUI[3];
            popupTimers = new float[3];
            for (int i = 0; i < popupTexts.Length; i++)
            {
                popupTexts[i] = UIFactory.CreateText(safe, "", 48, UITheme.Yellow, TextAnchor.MiddleCenter);
                UIFactory.Place(popupTexts[i].rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -200f - i * 58f), new Vector2(1200f, 60f));
            }

            // Debug keys (editor and development builds only).
            debugText = UIFactory.CreateText(safe, "", 18, UITheme.Dim, TextAnchor.LowerCenter, false, false);
            UIFactory.Place(debugText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-60f, 2f), new Vector2(900f, 24f));
            debugText.gameObject.SetActive(Debug.isDebugBuild && !hideDebugLine);

            BuildEndScreen(canvas.transform);
        }

        private void BuildEndScreen(Transform canvas)
        {
            endScreen = UIFactory.CreateRect("End Screen", canvas);
            UIFactory.Stretch(endScreen);
            UIFactory.CreateBackdrop(endScreen);

            endTitle = UIFactory.CreateText(endScreen, "GAME OVER", 130, UITheme.Magenta, TextAnchor.MiddleCenter);
            UIFactory.Place(endTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1600f, 160f));

            endStats = UIFactory.CreateText(endScreen, "", 44, UITheme.White, TextAnchor.MiddleCenter);
            UIFactory.Place(endStats.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Vector2(1600f, 140f));

            endBuild = UIFactory.CreateText(endScreen, "", 32, UITheme.Dim, TextAnchor.MiddleCenter, false, false);
            UIFactory.Place(endBuild.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -460f), new Vector2(1500f, 110f));

            endShards = UIFactory.CreateText(endScreen, "", 32, UITheme.Yellow, TextAnchor.MiddleCenter, false);
            UIFactory.Place(endShards.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -565f), new Vector2(1700f, 96f));
            UIFactory.FitText(endShards, 20f);

            // Missions (cyan) and unlocks (violet) on their own line, without the yellow glow.
            endGoals = UIFactory.CreateText(endScreen, "", 28, UITheme.Cyan, TextAnchor.MiddleCenter, false, false);
            UIFactory.Place(endGoals.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -658f), new Vector2(1700f, 42f));
            UIFactory.FitText(endGoals, 18f);

            // Rewarded ads: the player chooses to watch. Free with Remove Ads.
            endRevive = UIFactory.CreateButton(endScreen, "REVIVE", UITheme.Magenta, OnRevive, 34);
            UIFactory.Place((RectTransform)endRevive.transform, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(-15f, 285f), new Vector2(440f, 90f));
            endDouble = UIFactory.CreateButton(endScreen, "DOUBLE SHARDS", UITheme.Yellow, OnDoubleShards, 34);
            UIFactory.Place((RectTransform)endDouble.transform, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(15f, 285f), new Vector2(440f, 90f));

            endPrimary = UIFactory.CreateButton(endScreen, "Play Again", UITheme.Cyan, OnPrimary, 46);
            endSecondary = UIFactory.CreateButton(endScreen, "New Run", UITheme.White, OnSecondary, 40);
            endMenu = UIFactory.CreateButton(endScreen, "Main Menu", UITheme.White, OnMenu, 40);
            endScreen.gameObject.SetActive(false);
        }

        #endregion


        #region Updates

        private void UpdateShields(CometController comet)
        {
            int max = comet.Health.MaxShields;
            while (shieldIcons.Count < max)
            {
                Image icon = UIFactory.CreateImage(shieldRow, SpriteLibrary.UI("shield_full"), UITheme.Cyan);
                icon.rectTransform.sizeDelta = new Vector2(64f, 64f);
                shieldIcons.Add(icon);
            }

            for (int i = 0; i < shieldIcons.Count; i++)
            {
                bool exists = i < max;
                bool full = i < comet.Health.Shields;
                shieldIcons[i].gameObject.SetActive(exists);
                shieldIcons[i].sprite = SpriteLibrary.UI(full ? "shield_full" : "shield");
                shieldIcons[i].color = full ? UITheme.Cyan : new Color(1f, 1f, 1f, 0.25f);
            }
        }

        private void UpdateScore(RunManager run)
        {
            scoreText.text = run.Score.ToString("N0");
            sparksText.text = run.Sparks.ToString();

            bool combo = run.Combo.Count >= 2;
            comboText.text = combo ? "x" + run.Combo.Multiplier.ToString("0.0") + "   " + run.Combo.Count + " COMBO" : "";
            comboBar.enabled = combo;
            if (combo)
                comboBar.rectTransform.sizeDelta = new Vector2(300f * run.Combo.TimeLeftFraction(Time.time), 10f);
        }

        private void UpdateWaveInfo(RunManager run)
        {
            WaveDirector director = WaveDirector.Instance;
            if (director != null && director.IsBossFight)
            {
                waveText.text = "BOSS";
                waveText.color = UITheme.Magenta;
                enemiesText.text = "";
            }
            else if (director != null)
            {
                string sector = "S" + director.SectorNumber + "  ";
                waveText.text = director.IsEndless ? sector + "WAVE " + director.WaveNumber + "  ENDLESS" : sector + "WAVE " + director.WaveNumber + " / " + director.WaveCount;
                waveText.color = UITheme.White;
                enemiesText.text = director.EnemiesRemaining + " LEFT";
            }

            timeText.text = FormatTime(run.RunTime) + "   BEST " + run.Save.bestScore.ToString("N0");
        }

        private void UpdateBossBar()
        {
            IBoss boss = BossEvents.Current;
            bool show = boss != null && boss.IsAlive;
            bossBar.gameObject.SetActive(show);
            if (!show) return;

            // Ticks where this boss changes phase.
            float[] ticks = boss.PhaseTicks ?? new float[0];
            for (int i = 0; i < bossTicks.Count; i++)
            {
                bool used = i < ticks.Length;
                bossTicks[i].gameObject.SetActive(used);
                if (used)
                {
                    RectTransform tick = bossTicks[i].rectTransform;
                    tick.anchorMin = new Vector2(ticks[i], 0.5f);
                    tick.anchorMax = new Vector2(ticks[i], 0.5f);
                }
            }

            // Width tracks health (a filled Image would need a sprite).
            bossFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.001f, boss.HealthFraction), 1f);
            bossFill.color = boss.IsInvulnerable ? new Color(1f, 1f, 1f, 0.5f) : UITheme.Magenta;
            bossLabel.text = boss.DisplayName + "   PHASE " + (boss.Phase + 1);
        }

        private void RefreshUpgrades()
        {
            RunManager run = RunManager.Instance;
            if (run == null) return;

            upgradeOrder.Clear();
            foreach (string id in run.Inventory.OwnedIds)
            {
                UpgradeDefinition upgrade = UpgradeCatalog.Get(id);
                if (upgrade == null) continue;
                upgradeOrder.Add(id);

                if (!upgradeTiles.ContainsKey(id))
                {
                    Color rarityColor = UITheme.RarityColor(upgrade.rarity);
                    Image frame = UIFactory.CreatePanel(upgradeRow, rarityColor, UITheme.PanelFill);
                    UIFactory.Place(frame.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(TileSize, TileSize));
                    Image icon = UIFactory.CreateImage(frame.transform, SpriteLibrary.UpgradeIcon(id), rarityColor);
                    // Smaller than the frame's inside, so the icon's glow doesn't cross the frame.
                    UIFactory.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(50f, 50f));
                    icon.enabled = icon.sprite != null;
                    TextMeshProUGUI stackText = UIFactory.CreateText(frame.transform, "", 22, UITheme.White, TextAnchor.LowerRight);
                    UIFactory.Place(stackText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-TileMargin - 4f, TileMargin + 1f), new Vector2(40f, 26f));
                    upgradeTiles[id] = frame.rectTransform;
                    upgradeStacks[id] = stackText;
                }

                int stacks = run.Inventory.GetStacks(id);
                upgradeStacks[id].text = stacks > 1 ? stacks.ToString() : "";
            }

            // Tiles for upgrades no longer owned (a fresh run).
            var stale = new List<string>();
            foreach (string id in upgradeTiles.Keys)
                if (!upgradeOrder.Contains(id)) stale.Add(id);
            foreach (string id in stale)
            {
                Destroy(upgradeTiles[id].gameObject);
                upgradeTiles.Remove(id);
                upgradeStacks.Remove(id);
            }

            UpdateUpgradeLayout(true);
        }

        /// <summary>
        /// Lays the upgrade tiles out left to right, up to the boss bar. When they don't fit they overlap
        /// (newest on top), and past that the oldest hide behind a "+N" count.
        /// </summary>
        private void UpdateUpgradeLayout(bool force)
        {
            float width = safe.rect.width;
            bool boss = bossBar.gameObject.activeSelf;
            if (!force && Mathf.Approximately(width, upgradeLayoutWidth) && boss == upgradeLayoutBoss) return;
            upgradeLayoutWidth = width;
            upgradeLayoutBoss = boss;

            int count = upgradeOrder.Count;
            Transform touchArea = upgradeRow.Find("Touch Area");
            touchArea.gameObject.SetActive(count > 0);
            upgradeMoreText.gameObject.SetActive(false);
            if (count == 0) return;

            // Room for the visible frames, from the left edge to the boss bar (or the right edge).
            float right = boss ? -bossBar.anchoredPosition.x + bossBar.sizeDelta.x + BossBarGap : 40f;
            float room = Mathf.Max(TileSize, width - 40f - right);
            float frameWidth = TileSize - TileMargin * 2f;

            int shown = count;
            float step = TileStep;
            float lead = 0f;
            if (count > 1 && frameWidth + (count - 1) * TileStep > room)
            {
                step = (room - frameWidth) / (count - 1);
                if (step < MinTileStep)
                {
                    // Too many even overlapped: keep the newest, count the rest.
                    step = MinTileStep;
                    lead = 70f;
                    shown = Mathf.Max(1, Mathf.FloorToInt((room - lead - frameWidth) / step) + 1);
                }
            }

            int hidden = count - shown;
            if (hidden > 0)
            {
                upgradeMoreText.gameObject.SetActive(true);
                upgradeMoreText.text = "+" + hidden;
            }

            for (int i = 0; i < count; i++)
            {
                RectTransform tile = upgradeTiles[upgradeOrder[i]];
                bool visible = i >= hidden;
                tile.gameObject.SetActive(visible);
                if (!visible) continue;
                tile.anchoredPosition = new Vector2(lead + (i - hidden) * step, 0f);
                tile.SetAsLastSibling();
            }

            // The row (and its touch area) covers just the tiles.
            upgradeRow.sizeDelta = new Vector2(lead + (shown - 1) * step + TileSize, TileSize);
            touchArea.SetAsFirstSibling();
        }

        private void UpdateBanner()
        {
            if (bannerTimer > 0f) bannerTimer -= Time.unscaledDeltaTime;
            float alpha = Mathf.Clamp01(bannerTimer / 0.4f);
            bannerText.canvasRenderer.SetAlpha(alpha);
            bannerSubText.canvasRenderer.SetAlpha(alpha);
        }

        private void UpdatePopups()
        {
            for (int i = 0; i < popupTexts.Length; i++)
            {
                if (popupTimers[i] > 0f) popupTimers[i] -= Time.unscaledDeltaTime;
                popupTexts[i].canvasRenderer.SetAlpha(Mathf.Clamp01(popupTimers[i] / 0.3f));
            }
        }

        private void UpdateEndScreen(RunManager run)
        {
            if (!run.IsOver)
            {
                if (endShown) endScreen.gameObject.SetActive(false);
                endShown = false;
                endTimer = 0f;
                return;
            }

            if (!endShown)
            {
                endShown = true;
                ShowEndScreen(run);
            }

            endTimer += Time.unscaledDeltaTime;
            bool ready = endTimer >= EndButtonDelay;
            if (endPrimary.interactable != ready)
            {
                endPrimary.interactable = ready;
                endSecondary.interactable = ready;
                endMenu.interactable = ready;
                if (ready) UIFactory.Select(endPrimary);
            }
            RefreshAdButtons(run, ready);
        }

        /// <summary>Shows Revive and Double Shards only while they can be used and an ad (or Remove Ads) is ready.</summary>
        private void RefreshAdButtons(RunManager run, bool ready)
        {
            bool bot = CometController.Instance != null && CometController.Instance.IsBotControlled;
            bool canOffer = !bot && !AdsService.IsShowing;
            string suffix = ProfileService.Current.RewardsWithoutAds ? "" : "  (AD)";

            SetAdButton(endRevive, canOffer && run.CanRevive && AdsService.CanOfferRewarded(AdPlacement.Revive), "REVIVE" + suffix, ready);
            SetAdButton(endDouble, canOffer && !run.ShardsDoubled && run.ShardsEarned > 0 && AdsService.CanOfferRewarded(AdPlacement.DoubleShards), "DOUBLE SHARDS" + suffix, ready);
        }

        private static void SetAdButton(Button button, bool show, string label, bool ready)
        {
            if (button.gameObject.activeSelf != show) button.gameObject.SetActive(show);
            if (!show) return;
            button.interactable = ready;
            TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text.text != label) text.text = label;
        }

        /// <summary>"+120 SHARDS" with where they came from, and the new balance.</summary>
        private static string ShardsText(RunManager run)
        {
            var parts = new List<string>();
            foreach (ShardRewards.Line line in run.ShardLines)
                if (line.shards > 0) parts.Add(line.label.ToUpperInvariant() + " " + line.shards);
            if (run.Meta.shardMultiplier > 1f)
                parts.Add("LAB x" + run.Meta.shardMultiplier.ToString("0.0#"));

            if (run.BonusShards > 0) parts.Add("AD BONUS " + run.BonusShards);
            return "+" + (run.ShardsEarned + run.BonusShards).ToString("N0") + " SHARDS    (" + ProfileService.Current.shards.ToString("N0") + " TOTAL)" +
                (parts.Count > 0 ? "\n" + string.Join("   ", parts) : "");
        }

        /// <summary>"MISSION DONE ... UNLOCKED ..." for missions and feats finished this run.</summary>
        private static string GoalsText(RunGoals goals)
        {
            var parts = new List<string>();
            foreach (MissionDefinition mission in goals.missions)
                parts.Add("<color=#" + ColorUtility.ToHtmlStringRGB(UITheme.Cyan) + ">MISSION DONE: " + mission.Description.ToUpperInvariant() + " +" + mission.reward + "</color>");
            foreach (FeatDefinition feat in goals.feats)
            {
                UpgradeDefinition upgrade = UpgradeCatalog.Get(feat.unlocksUpgrade);
                string unlocked = upgrade != null ? upgrade.displayName.ToUpperInvariant() : feat.displayName.ToUpperInvariant();
                parts.Add("<color=#" + ColorUtility.ToHtmlStringRGB(UITheme.Violet) + ">UNLOCKED " + unlocked + " +" + feat.prisms + " PRISMS</color>");
            }
            return string.Join("   ", parts);
        }

        private void ShowEndScreen(RunManager run)
        {
            endScreen.gameObject.SetActive(true);
            if (run.IsDaily)
                endTitle.text = run.IsVictory ? "DAILY CLEAR" : "DAILY OVER";
            else
                endTitle.text = run.IsVictory ? "RUN CLEAR" : "GAME OVER";
            endTitle.color = run.IsVictory ? UITheme.Cyan : UITheme.Magenta;

            int wave = WaveDirector.Instance != null ? WaveDirector.Instance.WaveNumber : 0;
            int sector = WaveDirector.Instance != null ? WaveDirector.Instance.SectorNumber : 1;
            endStats.text = "SCORE " + run.Score.ToString("N0") + (run.IsNewBest ? "   NEW BEST!" : "") +
                "\nSECTOR " + sector + "  WAVE " + wave + "    BEST COMBO " + run.Combo.Best + "    KILLS " + run.Kills + "    SPARKS " + run.SparksEarned + "    TIME " + FormatTime(run.RunTime);

            var names = new List<string>();
            foreach (string id in run.Inventory.OwnedIds)
            {
                UpgradeDefinition upgrade = UpgradeCatalog.Get(id);
                int stacks = run.Inventory.GetStacks(id);
                if (upgrade != null) names.Add(stacks > 1 ? upgrade.displayName + " " + stacks : upgrade.displayName);
            }
            endBuild.text = names.Count > 0 ? "BUILD: " + string.Join(", ", names) : "NO UPGRADES TAKEN";
            endShards.text = ShardsText(run);
            endGoals.text = GoalsText(run.Goals);

            // Victory: Keep Going / New Run / Menu. Defeat: Play Again / Menu.
            // A Daily Run is never replayed: its retry starts a standard run.
            endPrimary.GetComponentInChildren<TextMeshProUGUI>().text = run.IsVictory ? "Keep Going" : run.IsDaily ? "New Run" : "Play Again";
            endSecondary.gameObject.SetActive(run.IsVictory);

            float y = 140f;
            if (run.IsVictory)
            {
                UIFactory.Place((RectTransform)endPrimary.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-420f, y), new Vector2(460f, 120f));
                UIFactory.Place((RectTransform)endSecondary.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, y), new Vector2(340f, 120f));
                UIFactory.Place((RectTransform)endMenu.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(400f, y), new Vector2(380f, 120f));
            }
            else
            {
                UIFactory.Place((RectTransform)endPrimary.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-220f, y), new Vector2(420f, 120f));
                UIFactory.Place((RectTransform)endMenu.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(220f, y), new Vector2(380f, 120f));
            }

            endPrimary.interactable = false;
            endSecondary.interactable = false;
            endMenu.interactable = false;
        }

        #endregion


        #region Events

        private void OnPrimary()
        {
            RunManager run = RunManager.Instance;
            if (run == null) return;

            if (run.IsVictory && WaveDirector.Instance != null)
                WaveDirector.Instance.ContinueEndless();
            else
                AdsService.ShowInterstitialIfDue(run.Restart);
        }

        private void OnSecondary()
        {
            if (RunManager.Instance != null) AdsService.ShowInterstitialIfDue(RunManager.Instance.Restart);
        }

        private void OnMenu()
        {
            AdsService.ShowInterstitialIfDue(GameFlow.ToMainMenu);
        }

        private void OnRevive()
        {
            AdsService.ShowRewarded(AdPlacement.Revive, rewarded =>
            {
                if (rewarded && RunManager.Instance != null) RunManager.Instance.Revive();
            });
        }

        private void OnDoubleShards()
        {
            AdsService.ShowRewarded(AdPlacement.DoubleShards, rewarded =>
            {
                RunManager run = RunManager.Instance;
                if (!rewarded || run == null) return;
                run.DoubleShards();
                endShards.text = ShardsText(run);
            });
        }

        private void OnUpgradesTapped()
        {
            if (UpgradeListPanel.Instance != null) UpgradeListPanel.Instance.Open();
        }

        private void OnWaveStarted(int waveNumber)
        {
            WaveDirector director = WaveDirector.Instance;
            bool endless = director != null && director.IsEndless;
            bool finalWave = director != null && !endless && waveNumber == director.WaveCount;
            // The first wave of a sector announces the sector instead.
            if (waveNumber == 1 && !endless && director != null)
            {
                ShowBanner("SECTOR " + director.SectorNumber, director.Sector.displayName.ToUpper(), UITheme.Cyan);
                return;
            }
            ShowBanner("WAVE " + waveNumber, endless ? "ENDLESS" : finalWave ? "FINAL WAVE" : director != null ? director.Sector.displayName.ToUpper() : "", UITheme.Cyan);
        }

        private void OnBossIncoming()
        {
            string boss = WaveDirector.Instance != null ? BossIds.DisplayName(WaveDirector.Instance.Sector.bossId) : "BOSS";
            ShowBanner("WARNING", boss + " APPROACHING", UITheme.Orange);
        }

        private void OnBossPhaseChanged(int phase)
        {
            ShowBanner("PHASE " + phase, phase == 3 ? "FINAL PHASE" : "", UITheme.Orange);
        }

        private void ShowBanner(string title, string subtitle, Color color)
        {
            bannerText.text = title;
            UIFactory.SetTextColor(bannerText, color);
            bannerSubText.text = subtitle;
            bannerTimer = BannerTime;
        }

        private void ShowPopup(string text)
        {
            // Shift older popups down; newest at the top.
            for (int i = popupTexts.Length - 1; i > 0; i--)
            {
                popupTexts[i].text = popupTexts[i - 1].text;
                popupTimers[i] = popupTimers[i - 1];
            }
            popupTexts[0].text = text;
            popupTimers[0] = PopupTime;
        }

        private void HandleDebugKeys()
        {
            UnityEngine.InputSystem.Keyboard keyboard = UnityEngine.InputSystem.Keyboard.current;
            PrototypeTuning tuning = PrototypeTuning.Instance;

            if (debugText.gameObject.activeSelf)
            {
                debugText.text = "[B] WALL BOUNCE " + (tuning.bounceOffWalls ? "ON" : "OFF") + "   [F] LIMIT FOCUS " + (tuning.limitFocus ? "ON" : "OFF") +
                    "   [P] BOT " + (BotDirector.Instance != null && BotDirector.Instance.IsActive ? "ON" : "OFF") + "   [T] RESET TUTORIAL   [H] HIDE";
            }

            if (keyboard == null) return;

            bool changed = false;
            if (keyboard.bKey.wasPressedThisFrame) { tuning.bounceOffWalls = !tuning.bounceOffWalls; changed = true; }
            if (keyboard.fKey.wasPressedThisFrame) tuning.limitFocus = !tuning.limitFocus;
            if (keyboard.pKey.wasPressedThisFrame && BotDirector.Instance != null) BotDirector.Instance.Toggle();
            if (keyboard.tKey.wasPressedThisFrame && TutorialManager.Instance != null) TutorialManager.Instance.ResetTutorial();
            if (keyboard.hKey.wasPressedThisFrame && Debug.isDebugBuild)
            {
                hideDebugLine = !hideDebugLine;
                debugText.gameObject.SetActive(!hideDebugLine);
            }

            if (changed && RunManager.Instance != null)
                RunManager.Instance.RebuildStats();
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.FloorToInt(seconds);
            return (total / 60) + ":" + (total % 60).ToString("00");
        }

        #endregion

    }

}
