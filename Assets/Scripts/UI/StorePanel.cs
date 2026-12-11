using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Main menu store: Starter Pack, Remove Ads, Comet Bundle, Shard and Prism packs, with localized
    /// prices from the store and a Restore Purchases button (Apple requires one).
    /// </summary>
    public class StorePanel : MonoBehaviour
    {
        #region Fields/Variables

        private System.Action onBack;
        private TextMeshProUGUI shardsTxt;
        private TextMeshProUGUI statusTxt;
        private readonly List<Card> cards = new List<Card>();
        private Button backButton;

        private class Card
        {
            public StoreProduct product;
            public Button button;
            public TextMeshProUGUI buttonTxt;
        }

        #endregion

        #region MonoBehaviour Methods

        private void OnEnable()
        {
            ProfileService.profileChanged += OnProfileChanged;
            StoreService.storeReady += Refresh;
            StoreService.purchaseCompleted += OnPurchaseCompleted;
            StoreService.purchaseFailed += OnPurchaseFailed;
            StoreService.purchaseDeferred += OnPurchaseDeferred;
            StoreService.restoreFinished += OnRestoreFinished;
            statusTxt.text = StoreService.IsReady ? "" : "Connecting to the store...";
            Refresh();
        }

        private void OnDisable()
        {
            ProfileService.profileChanged -= OnProfileChanged;
            StoreService.storeReady -= Refresh;
            StoreService.purchaseCompleted -= OnPurchaseCompleted;
            StoreService.purchaseFailed -= OnPurchaseFailed;
            StoreService.purchaseDeferred -= OnPurchaseDeferred;
            StoreService.restoreFinished -= OnRestoreFinished;
        }

        private void Update()
        {
            if (GameInput.BackPressed()) Back();
        }

        #endregion

        #region Public Methods

        /// <summary>Builds the panel under a canvas. Starts hidden; call Show().</summary>
        public static StorePanel Create(Transform canvas, System.Action onBack)
        {
            RectTransform root = UIFactory.CreateRect("Store", canvas);
            UIFactory.Stretch(root);
            UIFactory.CreateBackdrop(root);
            root.gameObject.SetActive(false);

            StorePanel panel = root.gameObject.AddComponent<StorePanel>();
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
            Image frame = UIFactory.CreatePanel(root, UITheme.Magenta, UITheme.PanelFill, true);
            UIFactory.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1720f, 980f));

            TextMeshProUGUI title = UIFactory.CreateText(frame.transform, "STORE", 64, UITheme.Magenta, TextAnchor.MiddleLeft);
            UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -24f), new Vector2(800f, 84f));
            shardsTxt = MetaMenuText.CreateShards(frame.transform);

            // Bundles across the top, then Shard packs, then Prism packs.
            var bundles = new List<StoreProduct>();
            var shardPacks = new List<StoreProduct>();
            var prismPacks = new List<StoreProduct>();
            foreach (StoreProduct product in StoreCatalog.All)
            {
                if (product.kind == StoreProductKind.NonConsumable) bundles.Add(product);
                else if (StoreCatalog.IsPrismPack(product.id)) prismPacks.Add(product);
                else shardPacks.Add(product);
            }

            AddRow(frame.transform, bundles, -120f, 520f, 250f, UITheme.Magenta);
            AddRow(frame.transform, shardPacks, -390f, 380f, 220f, UITheme.Yellow);
            AddRow(frame.transform, prismPacks, -628f, 380f, 220f, UITheme.Violet);

            // Status sits between the title and the balance.
            statusTxt = UIFactory.CreateText(frame.transform, "", 28, UITheme.White, TextAnchor.MiddleCenter, false, false);
            UIFactory.Place(statusTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 50f));
            UIFactory.FitText(statusTxt, 18f);

            Button restore = UIFactory.CreateButton(frame.transform, "Restore Purchases", UITheme.White, Restore, 30);
            UIFactory.Place((RectTransform)restore.transform, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(-15f, 20f), new Vector2(440f, 84f));
            backButton = UIFactory.CreateButton(frame.transform, "Back", UITheme.White, Back, 38);
            UIFactory.Place((RectTransform)backButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(15f, 20f), new Vector2(440f, 84f));
        }

        private void AddRow(Transform parent, List<StoreProduct> products, float top, float width, float height, Color color)
        {
            const float Gap = 30f;
            float startX = -(products.Count - 1) * (width + Gap) * 0.5f;
            for (int i = 0; i < products.Count; i++)
                cards.Add(BuildCard(parent, products[i], new Vector2(startX + i * (width + Gap), top), new Vector2(width, height), color));
        }

        private Card BuildCard(Transform parent, StoreProduct product, Vector2 position, Vector2 size, Color color)
        {
            var card = new Card { product = product };
            Image panel = UIFactory.CreatePanel(parent, color, UITheme.PanelFill);
            UIFactory.Place(panel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), position, size);

            float textWidth = size.x - UIFactory.CardPadding * 2f;
            TextMeshProUGUI nameTxt = UIFactory.CreateText(panel.transform, product.displayName.ToUpperInvariant(), 40, color, TextAnchor.MiddleCenter);
            UIFactory.Place(nameTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(textWidth, 56f));
            UIFactory.FitText(nameTxt, 26f);

            TextMeshProUGUI descriptionTxt = UIFactory.CreateText(panel.transform, product.description, 26, UITheme.White, TextAnchor.UpperCenter, false, false);
            UIFactory.Place(descriptionTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(textWidth, size.y - 186f));
            UIFactory.FitText(descriptionTxt, 18f);

            card.button = UIFactory.CreateButton(panel.transform, "", color, () => Buy(card), 34);
            UIFactory.Place((RectTransform)card.button.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(size.x - 80f, 84f));
            card.buttonTxt = card.button.GetComponentInChildren<TextMeshProUGUI>();
            return card;
        }

        private void Refresh()
        {
            PlayerProfile profile = ProfileService.Current;
            if (shardsTxt != null) shardsTxt.text = MetaMenuText.Balance(profile);

            foreach (Card card in cards)
            {
                bool owned = card.product.kind == StoreProductKind.NonConsumable && profile.OwnsProduct(card.product.id);
                bool canBuy = !owned && StoreService.IsReady;
                card.buttonTxt.text = owned ? "OWNED" : StoreService.PriceFor(card.product);
                card.button.interactable = canBuy;
            }
        }

        private void Buy(Card card)
        {
            if (StoreService.IsPurchasing) return;
            statusTxt.text = "Purchasing...";
            StoreService.Purchase(card.product);
        }

        private void Restore()
        {
            statusTxt.text = "Restoring...";
            StoreService.Restore();
        }

        private void OnPurchaseCompleted(StoreProduct product)
        {
            GameAudio.Play(GameAudio.ShopBuy, 0.9f, 0f);
            statusTxt.text = "Thank you! " + product.displayName + " added.";
            Refresh();
        }

        private void OnPurchaseFailed(string productId, string message)
        {
            // An empty message means the player cancelled.
            statusTxt.text = message;
            Refresh();
        }

        private void OnPurchaseDeferred(string productId)
        {
            statusTxt.text = "Waiting for approval. It will be added once approved.";
        }

        private void OnRestoreFinished(bool success, string message)
        {
            statusTxt.text = message;
            Refresh();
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
