using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The login streak reward, shown on the main menu once a day: seven days with Prisms on
    /// day 7. Missing a day starts the cycle over.
    /// </summary>
    public class DailyRewardPopup : MonoBehaviour
    {
        #region Fields/Variables

        private Action onClosed;
        private TextMeshProUGUI subtitleTxt;
        private Button claimButton;
        private readonly List<Image> dayFrames = new List<Image>();
        private readonly List<TextMeshProUGUI> dayTexts = new List<TextMeshProUGUI>();
        private int streakDay;

        #endregion

        #region Public Methods

        /// <summary>Builds the popup under a canvas. Starts hidden; call Show().</summary>
        public static DailyRewardPopup Create(Transform canvas, Action onClosed)
        {
            RectTransform root = UIFactory.CreateRect("Daily Reward", canvas);
            UIFactory.Stretch(root);
            UIFactory.CreateBackdrop(root);
            root.gameObject.SetActive(false);

            DailyRewardPopup popup = root.gameObject.AddComponent<DailyRewardPopup>();
            popup.onClosed = onClosed;
            popup.Build(root);
            return popup;
        }

        /// <summary>Shows today's reward if it hasn't been claimed. Returns false if there's nothing to claim.</summary>
        public bool ShowIfClaimable()
        {
            PlayerProfile profile = ProfileService.Current;
            int today = DailyCalendar.Today();
            if (!LoginStreak.CanClaim(profile, today)) return false;

            streakDay = LoginStreak.NextDay(profile, today);
            subtitleTxt.text = streakDay == 1 && profile.lastLoginDay > 0 && profile.streakDay < LoginStreak.CycleLength
                ? "STREAK RESET. COME BACK TOMORROW FOR DAY 2."
                : "DAY " + streakDay + " OF " + LoginStreak.CycleLength + ". PRISMS ON DAY 7.";
            for (int i = 0; i < dayFrames.Count; i++)
            {
                int day = i + 1;
                Color color = day < streakDay ? UITheme.Cyan : day == streakDay ? UITheme.Yellow : UITheme.Dim;
                dayFrames[i].transform.GetChild(0).GetComponent<Image>().color = color;
                UIFactory.SetTextColor(dayTexts[i], day == streakDay ? UITheme.Yellow : day < streakDay ? UITheme.Cyan : UITheme.White);
            }

            gameObject.SetActive(true);
            UIFactory.Select(claimButton);
            return true;
        }

        #endregion

        #region Private Methods

        private void Build(RectTransform root)
        {
            Image frame = UIFactory.CreatePanel(root, UITheme.Yellow, UITheme.PanelFill, true);
            UIFactory.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1260f, 640f));

            TextMeshProUGUI title = UIFactory.CreateText(frame.transform, "DAILY REWARD", 64, UITheme.Yellow, TextAnchor.MiddleCenter);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1100f, 84f));

            subtitleTxt = UIFactory.CreateText(frame.transform, "", 28, UITheme.White, TextAnchor.MiddleCenter, false, false);
            UIFactory.Place(subtitleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -116f), new Vector2(1100f, 44f));
            UIFactory.FitText(subtitleTxt, 20f);

            const float Width = 150f, Height = 200f, Gap = 14f;
            float startX = -(LoginStreak.CycleLength - 1) * (Width + Gap) * 0.5f;
            for (int i = 0; i < LoginStreak.CycleLength; i++)
            {
                StreakReward reward = LoginStreak.RewardFor(i + 1);
                Image day = UIFactory.CreatePanel(frame.transform, UITheme.Dim, UITheme.PanelFill);
                UIFactory.Place(day.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(startX + i * (Width + Gap), -190f), new Vector2(Width, Height));

                TextMeshProUGUI dayTxt = UIFactory.CreateText(day.transform, "DAY " + reward.day, 26, UITheme.White, TextAnchor.MiddleCenter, true, false);
                UIFactory.Place(dayTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(Width - 30f, 40f));
                UIFactory.FitText(dayTxt, 18f);

                string amount = reward.shards + "\nSHARDS" + (reward.prisms > 0 ? "\n<color=#" + ColorUtility.ToHtmlStringRGB(UITheme.Violet) + ">+" + reward.prisms + " PRISMS</color>" : "");
                TextMeshProUGUI amountTxt = UIFactory.CreateText(day.transform, amount, 24, UITheme.Yellow, TextAnchor.MiddleCenter, false, false);
                UIFactory.Place(amountTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(Width - 24f, 110f));
                UIFactory.FitText(amountTxt, 16f);

                dayFrames.Add(day);
                dayTexts.Add(dayTxt);
            }

            claimButton = UIFactory.CreateButton(frame.transform, "CLAIM", UITheme.Yellow, Claim, 46);
            UIFactory.Place((RectTransform)claimButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(420f, 110f));
        }

        private void Claim()
        {
            StreakReward reward = ProfileService.ClaimLoginReward();
            if (reward.day > 0) GameAudio.Play(GameAudio.ShopBuy, 0.9f, 0f);
            gameObject.SetActive(false);
            onClosed?.Invoke();
        }

        #endregion
    }

}
