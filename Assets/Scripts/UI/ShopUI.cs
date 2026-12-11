using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The shop between sectors: three upgrades and a shield repair, bought with Sparks,
    /// plus a reroll and Continue. Cards dim when you can't afford them.
    /// </summary>
    public class ShopUI : MonoBehaviour
    {
        private const float InputDelay = 0.3f;
        private const float CardWidth = 330f;
        private const float CardHeight = 540f;
        private const float CardGap = 30f;

        private class Card
        {
            public Button button;
            public Image frame;
            public Image icon;
            public TextMeshProUGUI kind, title, level, description, price;
            public ShopOffer offer;
        }

        public bool IsOpen { get; private set; }

        private RectTransform root;
        private TextMeshProUGUI titleText, sparksText;
        private readonly List<Card> cards = new List<Card>();
        private Button rerollButton, continueButton;
        private TextMeshProUGUI rerollText;
        private float openTimer;

        private void Awake()
        {
            Build();
        }

        private void OnEnable()
        {
            WaveDirector.shopOpened += Open;
            WaveDirector.shopChanged += Refresh;
            WaveDirector.shopClosed += Close;
            RunManager.sparksChanged += OnSparksChanged;
        }

        private void OnDisable()
        {
            WaveDirector.shopOpened -= Open;
            WaveDirector.shopChanged -= Refresh;
            WaveDirector.shopClosed -= Close;
            RunManager.sparksChanged -= OnSparksChanged;
        }

        private void Update()
        {
            if (!IsOpen) return;

            openTimer += Time.unscaledDeltaTime;
            if (openTimer < InputDelay)
            {
                SetInteractable(false);
                return;
            }
            if (openTimer - Time.unscaledDeltaTime < InputDelay) Refresh();
        }

        private void Open(ShopInventory shop)
        {
            IsOpen = true;
            openTimer = 0f;
            root.gameObject.SetActive(true);

            WaveDirector director = WaveDirector.Instance;
            titleText.text = director != null ? "SECTOR " + director.SectorNumber + " CLEAR" : "SHOP";
            GameAudio.Play(GameAudio.ShopOpen, 0.8f, 0f);

            Refresh();
            UIFactory.Select(continueButton);
        }

        private void Close()
        {
            IsOpen = false;
            root.gameObject.SetActive(false);
        }

        private void OnSparksChanged(int sparks)
        {
            if (IsOpen) Refresh();
        }

        private void Refresh()
        {
            WaveDirector director = WaveDirector.Instance;
            RunManager run = RunManager.Instance;
            CometController comet = CometController.Instance;
            if (director == null || director.Shop == null || run == null || comet == null) return;

            ShopInventory shop = director.Shop;
            bool shieldsFull = comet.Health.Shields >= comet.Health.MaxShields;
            bool ready = openTimer >= InputDelay;
            sparksText.text = run.Sparks + " SPARKS";

            for (int i = 0; i < cards.Count; i++)
            {
                Card card = cards[i];
                card.offer = i < shop.Offers.Count ? shop.Offers[i] : null;
                card.button.gameObject.SetActive(card.offer != null);
                if (card.offer == null) continue;

                Fill(card, card.offer, run.Inventory, comet);
                bool canBuy = ShopInventory.CanBuy(card.offer, run.Sparks, shieldsFull);
                card.button.interactable = ready && canBuy;
                card.button.GetComponent<CanvasGroup>().alpha = canBuy || card.offer.sold ? 1f : 0.45f;
            }

            rerollText.text = "REROLL  " + shop.RerollPrice;
            rerollButton.interactable = ready && run.Sparks >= shop.RerollPrice;
            continueButton.interactable = ready;
        }

        private void SetInteractable(bool interactable)
        {
            foreach (Card card in cards) card.button.interactable = interactable;
            rerollButton.interactable = interactable;
            continueButton.interactable = interactable;
        }

        private static void Fill(Card card, ShopOffer offer, UpgradeInventory inventory, CometController comet)
        {
            Color color;
            if (offer.kind == ShopOfferKind.Upgrade)
            {
                UpgradeDefinition upgrade = offer.upgrade;
                color = UITheme.RarityColor(upgrade.rarity);
                card.icon.sprite = SpriteLibrary.UpgradeIcon(upgrade.id);
                card.kind.text = upgrade.IsEvolution ? "EVOLUTION" : upgrade.rarity.ToString().ToUpper();
                card.title.text = upgrade.displayName.ToUpper();
                int owned = inventory != null ? inventory.GetStacks(upgrade.id) : 0;
                card.level.text = owned == 0 ? "NEW" : "LEVEL " + (owned + 1) + " / " + upgrade.maxStacks;
                card.description.text = upgrade.FullDescription;
            }
            else
            {
                color = UITheme.Cyan;
                card.icon.sprite = SpriteLibrary.UI("shield_full");
                card.kind.text = "SERVICE";
                card.title.text = "REPAIR";
                card.level.text = comet.Health.Shields + " / " + comet.Health.MaxShields + " SHIELDS";
                card.description.text = "Repair one shield.";
            }

            card.frame.transform.Find("Frame").GetComponent<Image>().color = color;
            card.icon.color = color;
            card.icon.enabled = card.icon.sprite != null;
            card.kind.color = color;
            card.level.color = UITheme.Cyan;
            card.price.text = offer.sold ? "SOLD" : offer.price + " SPARKS";
            UIFactory.SetTextColor(card.price, offer.sold ? UITheme.Dim : UITheme.Yellow);
        }

        private void Buy(int index)
        {
            WaveDirector director = WaveDirector.Instance;
            if (director == null || index >= cards.Count || cards[index].offer == null) return;

            if (director.BuyShopOffer(cards[index].offer))
                GameAudio.Play(GameAudio.ShopBuy, 0.8f, 0f);
        }

        private void Reroll()
        {
            if (WaveDirector.Instance != null && WaveDirector.Instance.RerollShop())
                GameAudio.Play(GameAudio.UiSelect, 0.7f, 0f);
        }

        private void Continue()
        {
            if (WaveDirector.Instance != null) WaveDirector.Instance.LeaveShop();
        }

        private void Build()
        {
            Canvas canvas = UIFactory.CreateCanvas("Shop Canvas", 22, transform);
            root = UIFactory.CreateRect("Shop", canvas.transform);
            UIFactory.Stretch(root);
            UIFactory.CreateBackdrop(root);

            titleText = UIFactory.CreateText(root, "SHOP", 72, UITheme.Cyan, TextAnchor.MiddleCenter);
            UIFactory.Place(titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1600f, 90f));
            sparksText = UIFactory.CreateText(root, "0 SPARKS", 44, UITheme.Yellow, TextAnchor.MiddleCenter);
            UIFactory.Place(sparksText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(1000f, 56f));

            const int count = ShopInventory.UpgradeOffers + 1;
            float startX = -(count - 1) * (CardWidth + CardGap) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                int index = i;
                Card card = new Card();
                card.button = UIFactory.CreateButton(root, "", UITheme.White, () => Buy(index));
                card.button.gameObject.AddComponent<CanvasGroup>();
                card.frame = (Image)card.button.targetGraphic;
                UIFactory.Place((RectTransform)card.button.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(startX + i * (CardWidth + CardGap), 20f), new Vector2(CardWidth, CardHeight));

                Transform t = card.button.transform;
                card.kind = UIFactory.CreateText(t, "", 26, UITheme.White, TextAnchor.MiddleCenter);
                UIFactory.Place(card.kind.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(CardWidth - UIFactory.CardPadding * 2f, 36f));
                card.icon = UIFactory.CreateImage(t, null, UITheme.White);
                UIFactory.Place(card.icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(140f, 140f));
                card.title = UIFactory.CreateText(t, "", 38, UITheme.White, TextAnchor.MiddleCenter);
                UIFactory.Place(card.title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -222f), new Vector2(CardWidth - UIFactory.CardPadding * 2f, 52f));
                UIFactory.FitText(card.title, 26f);
                card.level = UIFactory.CreateText(t, "", 24, UITheme.Cyan, TextAnchor.MiddleCenter);
                UIFactory.Place(card.level.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -276f), new Vector2(CardWidth - UIFactory.CardPadding * 2f, 34f));
                card.description = UIFactory.CreateText(t, "", 26, UITheme.White, TextAnchor.UpperCenter, false, false);
                UIFactory.Place(card.description.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -320f), new Vector2(CardWidth - UIFactory.CardPadding * 2f, 130f));
                UIFactory.FitText(card.description, 18f);
                card.price = UIFactory.CreateText(t, "", 34, UITheme.Yellow, TextAnchor.MiddleCenter);
                UIFactory.Place(card.price.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(CardWidth - UIFactory.CardPadding * 2f, 46f));
                UIFactory.FitText(card.price, 24f);
                cards.Add(card);
            }

            rerollButton = UIFactory.CreateButton(root, "REROLL", UITheme.Yellow, Reroll, 34);
            UIFactory.Place((RectTransform)rerollButton.transform, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 50f), new Vector2(380f, 100f));
            rerollText = rerollButton.GetComponentInChildren<TextMeshProUGUI>();

            continueButton = UIFactory.CreateButton(root, "CONTINUE", UITheme.Cyan, Continue, 40);
            UIFactory.Place((RectTransform)continueButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(20f, 50f), new Vector2(380f, 100f));

            root.gameObject.SetActive(false);
        }
    }

}
