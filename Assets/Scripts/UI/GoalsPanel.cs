using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Main menu screen for daily missions, the Daily Run and the feats that unlock upgrades.
    /// </summary>
    public class GoalsPanel : MonoBehaviour
    {
        #region Fields/Variables

        /// <summary>Space above and below the text inside each row.</summary>
        private const float RowInset = 24f;

        private Action onBack;
        private Action onPlayDaily;
        private BalanceDisplay balance;
        private TextMeshProUGUI resetTxt;
        private TextMeshProUGUI dailyTxt;
        private Button dailyButton;
        private TextMeshProUGUI dailyButtonTxt;
        private Button backButton;
        private readonly List<MissionRow> missionRows = new List<MissionRow>();
        private readonly List<FeatRow> featRows = new List<FeatRow>();
        private float nextClockUpdate;

        private class MissionRow
        {
            public Image frame;
            public TextMeshProUGUI descriptionTxt;
            public TextMeshProUGUI progressTxt;
        }

        private class FeatRow
        {
            public FeatDefinition feat;
            public Image frame;
            public TextMeshProUGUI nameTxt;
            public TextMeshProUGUI rewardTxt;
            public string unlocks;
        }

        #endregion

        #region MonoBehaviour Methods

        private void OnEnable()
        {
            ProfileService.profileChanged += OnProfileChanged;
            ProfileService.RefreshMissions();
            Refresh();
        }

        private void OnDisable()
        {
            ProfileService.profileChanged -= OnProfileChanged;
        }

        private void Update()
        {
            if (GameInput.BackPressed()) Back();

            // The countdowns tick down while the panel is open; a new day brings new missions.
            if (Time.unscaledTime >= nextClockUpdate)
            {
                nextClockUpdate = Time.unscaledTime + 1f;
                if (ProfileService.Current.missionDay != DailyCalendar.Today()) ProfileService.RefreshMissions();
                RefreshClock();
            }
        }

        #endregion

        #region Public Methods

        /// <summary>Builds the panel under a canvas. Starts hidden; call Show().</summary>
        public static GoalsPanel Create(Transform canvas, Action onBack, Action onPlayDaily)
        {
            RectTransform root = UIFactory.CreateRect("Goals", canvas);
            UIFactory.Stretch(root);
            UIFactory.CreateBackdrop(root);
            root.gameObject.SetActive(false);

            GoalsPanel panel = root.gameObject.AddComponent<GoalsPanel>();
            panel.onBack = onBack;
            panel.onPlayDaily = onPlayDaily;
            panel.Build(root);
            return panel;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            UIFactory.Select(dailyButton.interactable ? dailyButton : backButton);
        }

        #endregion

        #region Private Methods

        private void Build(RectTransform root)
        {
            Image frame = UIFactory.CreatePanel(root, UITheme.Cyan, UITheme.PanelFill, true);
            UIFactory.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1720f, 980f));

            TextMeshProUGUI title = UIFactory.CreateText(frame.transform, "GOALS", 64, UITheme.Cyan, TextAnchor.MiddleLeft);
            UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -24f), new Vector2(600f, 84f));
            balance = MetaMenuText.CreateBalance(frame.transform);

            const float ColumnWidth = 790f;
            const float LeftX = -415f, RightX = 415f;

            // Left: today's missions, then the Daily Run.
            // Rows leave RowInset above and below their text so it clears the frame and glow.
            Header(frame.transform, "DAILY MISSIONS", LeftX, -110f, ColumnWidth);
            resetTxt = UIFactory.CreateText(frame.transform, "", 26, UITheme.Dim, TextAnchor.MiddleRight, false, false);
            UIFactory.Place(resetTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(LeftX, -110f), new Vector2(ColumnWidth - 20f, 44f));
            for (int i = 0; i < MissionCatalog.PerDay; i++)
                missionRows.Add(BuildMissionRow(frame.transform, new Vector2(LeftX, -160f - i * 134f), new Vector2(ColumnWidth, 124f)));

            Header(frame.transform, "DAILY RUN", LeftX, -566f, ColumnWidth);
            Image dailyBox = UIFactory.CreatePanel(frame.transform, UITheme.Dim, UITheme.PanelFill);
            UIFactory.Place(dailyBox.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(LeftX, -614f), new Vector2(ColumnWidth, 240f));
            dailyTxt = UIFactory.CreateText(dailyBox.transform, "", 26, UITheme.White, TextAnchor.UpperLeft, false, false);
            UIFactory.Place(dailyTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -RowInset), new Vector2(ColumnWidth - UIFactory.CardPadding * 2f, 94f));
            UIFactory.FitText(dailyTxt, 18f);
            dailyButton = UIFactory.CreateButton(dailyBox.transform, "PLAY DAILY", UITheme.Cyan, () => onPlayDaily?.Invoke(), 34);
            UIFactory.Place((RectTransform)dailyButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(ColumnWidth - 80f, 84f));
            dailyButtonTxt = dailyButton.GetComponentInChildren<TextMeshProUGUI>();

            // Right: feats that unlock upgrades.
            Header(frame.transform, "UNLOCKS", RightX, -110f, ColumnWidth);
            for (int i = 0; i < FeatCatalog.All.Length; i++)
                featRows.Add(BuildFeatRow(frame.transform, FeatCatalog.All[i], new Vector2(RightX, -160f - i * 130f), new Vector2(ColumnWidth, 120f)));

            // Back sits under the left column so the unlocks can run to the bottom.
            backButton = UIFactory.CreateButton(frame.transform, "Back", UITheme.White, Back, 38);
            UIFactory.Place((RectTransform)backButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(LeftX, 24f), new Vector2(400f, 84f));
        }

        private static void Header(Transform parent, string label, float x, float top, float width)
        {
            TextMeshProUGUI header = UIFactory.CreateText(parent, label, 34, UITheme.Dim, TextAnchor.MiddleLeft, true, false);
            UIFactory.Place(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x + 10f, top), new Vector2(width - 20f, 44f));
        }

        private static MissionRow BuildMissionRow(Transform parent, Vector2 position, Vector2 size)
        {
            var row = new MissionRow();
            row.frame = UIFactory.CreatePanel(parent, UITheme.Dim, UITheme.PanelFill);
            UIFactory.Place(row.frame.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), position, size);

            float textWidth = size.x - UIFactory.CardPadding * 2f;
            row.descriptionTxt = UIFactory.CreateText(row.frame.transform, "", 30, UITheme.White, TextAnchor.MiddleLeft, true, false);
            UIFactory.Place(row.descriptionTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -RowInset), new Vector2(textWidth, 40f));
            UIFactory.FitText(row.descriptionTxt, 20f);

            row.progressTxt = UIFactory.CreateText(row.frame.transform, "", 26, UITheme.Yellow, TextAnchor.MiddleLeft, false, false);
            UIFactory.Place(row.progressTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -RowInset - 44f), new Vector2(textWidth, 34f));
            return row;
        }

        private static FeatRow BuildFeatRow(Transform parent, FeatDefinition feat, Vector2 position, Vector2 size)
        {
            var row = new FeatRow { feat = feat };
            row.frame = UIFactory.CreatePanel(parent, UITheme.Dim, UITheme.PanelFill);
            UIFactory.Place(row.frame.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), position, size);

            float textWidth = size.x - UIFactory.CardPadding * 2f;
            UpgradeDefinition upgrade = UpgradeCatalog.Get(feat.unlocksUpgrade);
            row.unlocks = upgrade != null ? upgrade.displayName.ToUpperInvariant() : feat.unlocksUpgrade;

            row.nameTxt = UIFactory.CreateText(row.frame.transform, feat.displayName.ToUpperInvariant() + ":  " + feat.description, 26, UITheme.White, TextAnchor.MiddleLeft, true, false);
            UIFactory.Place(row.nameTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -RowInset), new Vector2(textWidth, 36f));
            UIFactory.FitText(row.nameTxt, 18f);

            row.rewardTxt = UIFactory.CreateText(row.frame.transform, "", 24, UITheme.Violet, TextAnchor.MiddleLeft, false, false);
            UIFactory.Place(row.rewardTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -RowInset - 40f), new Vector2(textWidth, 32f));
            UIFactory.FitText(row.rewardTxt, 18f);
            return row;
        }

        private void Refresh()
        {
            PlayerProfile profile = ProfileService.Current;
            if (balance != null) balance.Set(profile);

            for (int i = 0; i < missionRows.Count; i++)
            {
                MissionRow row = missionRows[i];
                MissionDefinition mission = i < profile.missionIds.Length ? MissionCatalog.Get(profile.missionIds[i]) : null;
                row.frame.gameObject.SetActive(mission != null);
                if (mission == null) continue;

                bool done = i < profile.missionDone.Length && profile.missionDone[i];
                int progress = i < profile.missionProgress.Length ? profile.missionProgress[i] : 0;
                row.descriptionTxt.text = mission.Description.ToUpperInvariant();
                row.progressTxt.text = done
                    ? "DONE   +" + mission.reward + " SHARDS"
                    : Mathf.Min(progress, mission.target) + " / " + mission.target + "      REWARD " + mission.reward + " SHARDS";
                UIFactory.SetTextColor(row.progressTxt, done ? UITheme.Cyan : UITheme.Yellow);
                row.frame.transform.GetChild(0).GetComponent<Image>().color = done ? UITheme.Cyan : UITheme.Dim;
            }

            foreach (FeatRow row in featRows)
            {
                bool earned = profile.HasFeat(row.feat.id);
                row.frame.transform.GetChild(0).GetComponent<Image>().color = earned ? UITheme.Cyan : UITheme.Dim;
                UIFactory.SetTextColor(row.nameTxt, earned ? UITheme.Cyan : UITheme.White);
                row.rewardTxt.text = (earned ? "UNLOCKED " : "UNLOCKS ") + row.unlocks + "   +" + row.feat.prisms + " PRISMS";
                row.rewardTxt.alpha = earned ? 0.55f : 1f;
            }

            RefreshClock();
        }

        /// <summary>Countdowns and the Daily Run status, which change with the time of day.</summary>
        private void RefreshClock()
        {
            PlayerProfile profile = ProfileService.Current;
            int today = DailyCalendar.Today();
            string reset = DailyCalendar.FormatCountdown(DailyCalendar.UntilNextDay(DateTime.UtcNow));
            resetTxt.text = "NEW IN " + reset;

            string best = profile.bestDailyScore > 0 ? "\nBest daily score: " + profile.bestDailyScore.ToString("N0") : "";
            if (!DailyRunRules.IsUnlocked(profile))
            {
                int left = Mathf.Max(1, DailyRunRules.RunsToUnlock - profile.runsFinished);
                dailyTxt.text = "One attempt a day on the same run as everyone else. Starter comet, no Lab.\nFinish " + left + " more run" + (left == 1 ? "" : "s") + " to unlock.";
                SetDailyButton("LOCKED", false);
            }
            else if (DailyRunRules.PlayedToday(profile, today))
            {
                dailyTxt.text = "Today's score: " + profile.lastDailyScore.ToString("N0") + best + "\nNext Daily Run in " + reset + ".";
                SetDailyButton("RANKS", GameServices.IsAvailable);
            }
            else
            {
                dailyTxt.text = "One attempt a day on the same run as everyone else. Starter comet, no Lab, no revives." + best;
                SetDailyButton("PLAY DAILY", true);
            }
        }

        private void SetDailyButton(string label, bool interactable)
        {
            if (dailyButtonTxt.text == label && dailyButton.interactable == interactable) return;
            dailyButtonTxt.text = label;
            dailyButton.interactable = interactable;
            UIFactory.SetTextColor(dailyButtonTxt, interactable ? UITheme.Cyan : NeonColors.Disabled);
        }

        private void OnProfileChanged(PlayerProfile profile)
        {
            Refresh();
        }

        private void Back()
        {
            gameObject.SetActive(false);
            onBack?.Invoke();
        }

        #endregion
    }

}
