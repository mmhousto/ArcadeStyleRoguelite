using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Main menu screen for picking a comet, or unlocking one with Shards.
    /// </summary>
    public class CometsPanel : MonoBehaviour
    {
        #region Fields/Variables

        private System.Action onBack;
        private TextMeshProUGUI shardsTxt;
        private readonly List<Card> cards = new List<Card>();
        private Button backButton;

        private class Card
        {
            public CometDefinition comet;
            public Image frame;
            public Button button;
            public TextMeshProUGUI buttonTxt;
        }

        #endregion

        #region MonoBehaviour Methods

        private void OnEnable()
        {
            ProfileService.profileChanged += OnProfileChanged;
            Refresh();
        }

        private void OnDisable()
        {
            ProfileService.profileChanged -= OnProfileChanged;
        }

        private void Update()
        {
            if (GameInput.BackPressed()) Back();
        }

        #endregion

        #region Public Methods

        /// <summary>Builds the panel under a canvas. Starts hidden; call Show().</summary>
        public static CometsPanel Create(Transform canvas, System.Action onBack)
        {
            RectTransform root = UIFactory.CreateRect("Comets", canvas);
            UIFactory.Stretch(root);
            UIFactory.CreateBackdrop(root);
            root.gameObject.SetActive(false);

            CometsPanel panel = root.gameObject.AddComponent<CometsPanel>();
            panel.onBack = onBack;
            panel.Build(root);
            return panel;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            UIFactory.Select(cards.Count > 0 ? cards[0].button : backButton);
        }

        #endregion

        #region Private Methods

        private void Build(RectTransform root)
        {
            Image frame = UIFactory.CreatePanel(root, UITheme.Cyan, UITheme.PanelFill, true);
            UIFactory.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1720f, 980f));

            TextMeshProUGUI title = UIFactory.CreateText(frame.transform, "COMETS", 64, UITheme.Cyan, TextAnchor.MiddleLeft);
            UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -24f), new Vector2(800f, 84f));
            shardsTxt = MetaMenuText.CreateShards(frame.transform);

            // 3 x 2 grid of cards.
            const float CardWidth = 520f, CardHeight = 360f;
            for (int i = 0; i < CometCatalog.All.Length; i++)
            {
                int column = i % 3, row = i / 3;
                Vector2 position = new Vector2((column - 1) * (CardWidth + 30f), -130f - row * (CardHeight + 24f));
                cards.Add(BuildCard(frame.transform, CometCatalog.All[i], position, new Vector2(CardWidth, CardHeight)));
            }

            backButton = UIFactory.CreateButton(frame.transform, "Back", UITheme.White, Back, 38);
            UIFactory.Place((RectTransform)backButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(400f, 90f));
        }

        private Card BuildCard(Transform parent, CometDefinition comet, Vector2 position, Vector2 size)
        {
            var card = new Card { comet = comet };
            card.frame = UIFactory.CreatePanel(parent, UITheme.Dim, UITheme.PanelFill);
            UIFactory.Place(card.frame.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), position, size);

            TextMeshProUGUI nameTxt = UIFactory.CreateText(card.frame.transform, comet.displayName.ToUpperInvariant(), 44, UITheme.Cyan, TextAnchor.MiddleCenter);
            UIFactory.Place(nameTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(size.x - UIFactory.CardPadding * 2f, 60f));
            UIFactory.FitText(nameTxt, 30f);

            TextMeshProUGUI descriptionTxt = UIFactory.CreateText(card.frame.transform, comet.description, 26, UITheme.White, TextAnchor.UpperCenter, false, false);
            UIFactory.Place(descriptionTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(size.x - UIFactory.CardPadding * 2f, 140f));
            UIFactory.FitText(descriptionTxt, 20f);

            card.button = UIFactory.CreateButton(card.frame.transform, "", UITheme.Cyan, () => OnCardPressed(card), 32);
            UIFactory.Place((RectTransform)card.button.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(size.x - 80f, 84f));
            card.buttonTxt = card.button.GetComponentInChildren<TextMeshProUGUI>();
            return card;
        }

        private void Refresh()
        {
            PlayerProfile profile = ProfileService.Current;
            if (shardsTxt != null) shardsTxt.text = MetaMenuText.Shards(profile.shards);

            foreach (Card card in cards)
            {
                bool selected = profile.selectedComet == card.comet.id;
                bool unlocked = profile.IsUnlocked(card.comet.id);
                card.frame.transform.GetChild(0).GetComponent<Image>().color = selected ? UITheme.Cyan : UITheme.Dim;

                if (selected)
                    SetButton(card, "SELECTED", UITheme.Magenta, false);
                else if (unlocked)
                    SetButton(card, "SELECT", UITheme.Yellow, true);
                else
                {
                    bool affordable = MetaShop.CanUnlock(profile, card.comet);
                    SetButton(card, "UNLOCK " + card.comet.price.ToString("N0"), affordable ? UITheme.Yellow : NeonColors.Disabled, affordable);
                }
            }
        }

        private static void SetButton(Card card, string label, Color color, bool interactable)
        {
            card.buttonTxt.text = label;
            UIFactory.SetTextColor(card.buttonTxt, color);
            card.button.interactable = interactable;
        }

        private void OnCardPressed(Card card)
        {
            if (ProfileService.Current.IsUnlocked(card.comet.id))
                ProfileService.SelectComet(card.comet);
            else if (ProfileService.UnlockComet(card.comet))
                GameAudio.Play(GameAudio.ShopBuy, 0.8f, 0f);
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
