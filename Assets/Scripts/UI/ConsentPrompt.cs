using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Asks whether ad partners may personalize ads. Shown before ads start to players in the
    /// EEA, UK and Switzerland, and from Settings for everyone. Accept and Decline are the same
    /// size so neither is pushed.
    /// </summary>
    public class ConsentPrompt : MonoBehaviour
    {
        #region Fields/Variables

        private const string Body =
            "Ricomet is free because it shows ads. With your permission, our ad partners (Unity LevelPlay and Unity Ads) " +
            "use your device's identifiers and how you interact with ads to show ads that suit you and to measure them.\n\n" +
            "If you decline, you still see ads, but they aren't personalized. You can change this any time in Settings.";

        private Action onClosed;
        private Button acceptButton;
        private Button declineButton;

        #endregion

        #region Public Methods

        /// <summary>Builds the prompt under a canvas. Starts hidden; call Show().</summary>
        public static ConsentPrompt Create(Transform canvas, Action onClosed)
        {
            RectTransform root = UIFactory.CreateRect("Ad Consent", canvas);
            UIFactory.Stretch(root);
            UIFactory.CreateBackdrop(root);
            root.gameObject.SetActive(false);

            ConsentPrompt prompt = root.gameObject.AddComponent<ConsentPrompt>();
            prompt.onClosed = onClosed;
            prompt.Build(root);
            return prompt;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            // Highlight the current choice for controllers and keyboards; a new player starts on Decline.
            UIFactory.Select(AdConsent.HasAnswered && AdConsent.PersonalizedAds ? acceptButton : declineButton);
        }

        #endregion

        #region Private Methods

        private void Build(RectTransform root)
        {
            Image frame = UIFactory.CreatePanel(root, UITheme.Cyan, UITheme.PanelFill, true);
            UIFactory.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240f, 800f));

            TextMeshProUGUI title = UIFactory.CreateText(frame.transform, "YOUR PRIVACY", 60, UITheme.Cyan, TextAnchor.MiddleCenter);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1100f, 80f));

            TextMeshProUGUI body = UIFactory.CreateText(frame.transform, Body, 32, UITheme.White, TextAnchor.UpperLeft, false, false);
            UIFactory.Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(1100f, 380f));
            UIFactory.FitText(body, 24f);

            Button policy = UIFactory.CreateButton(frame.transform, "Privacy policy", UITheme.Dim, OpenPolicy, 28);
            UIFactory.Place((RectTransform)policy.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 168f), new Vector2(360f, 70f));

            acceptButton = UIFactory.CreateButton(frame.transform, "Accept", UITheme.Cyan, () => Choose(true), 38);
            UIFactory.Place((RectTransform)acceptButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(15f, 40f), new Vector2(440f, 100f));
            declineButton = UIFactory.CreateButton(frame.transform, "Decline", UITheme.Cyan, () => Choose(false), 38);
            UIFactory.Place((RectTransform)declineButton.transform, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(-15f, 40f), new Vector2(440f, 100f));
        }

        private void Choose(bool personalizedAds)
        {
            AdConsent.Set(personalizedAds);
            gameObject.SetActive(false);
            onClosed?.Invoke();
        }

        private void OpenPolicy()
        {
            Application.OpenURL(AdConsent.PrivacyPolicyUrl);
        }

        private void Update()
        {
            // Back keeps the current choice, but only once there is one: the first time, the player has to pick.
            if (AdConsent.HasAnswered && GameInput.BackPressed())
            {
                gameObject.SetActive(false);
                onClosed?.Invoke();
            }
        }

        #endregion
    }

}
