using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Main menu screen for comet skins and dash trails, bought with Shards or Prisms.
    /// Purely visual. Each row scrolls sideways (drag, mouse wheel, or move the selection with a
    /// gamepad). The menu comet behind the panel previews what's equipped.
    /// </summary>
    public class StylePanel : MonoBehaviour
    {
        #region Fields/Variables

        private System.Action onBack;
        private BalanceDisplay balance;
        private readonly List<Card> cards = new List<Card>();
        private Button backButton;

        private const float CardWidth = 250f, CardHeight = 300f, CardGap = 20f, RowWidth = 1600f;

        private class Card
        {
            public CosmeticDefinition item;
            public ScrollRect row;
            public float x;
            public Image frame;
            public Image preview;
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
            KeepSelectionInView();

            // Two-color skins pulse in their previews like they do in game.
            foreach (Card card in cards)
            {
                if (card.preview != null && card.item.colors.Length > 1)
                    card.preview.color = PlayerLook.SkinColor(card.item, Time.unscaledTime);
            }
        }

        #endregion

        #region Public Methods

        /// <summary>Builds the panel under a canvas. Starts hidden; call Show().</summary>
        public static StylePanel Create(Transform canvas, System.Action onBack)
        {
            RectTransform root = UIFactory.CreateRect("Style", canvas);
            UIFactory.Stretch(root);
            UIFactory.CreateBackdrop(root);
            root.gameObject.SetActive(false);

            StylePanel panel = root.gameObject.AddComponent<StylePanel>();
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
            Image frame = UIFactory.CreatePanel(root, UITheme.Violet, UITheme.PanelFill, true);
            UIFactory.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1720f, 980f));

            TextMeshProUGUI title = UIFactory.CreateText(frame.transform, "STYLE", 64, UITheme.Violet, TextAnchor.MiddleLeft);
            UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -24f), new Vector2(600f, 84f));
            balance = MetaMenuText.CreateBalance(frame.transform);

            AddRow(frame.transform, "SKINS", CosmeticSlot.Skin, -112f);
            AddRow(frame.transform, "TRAILS", CosmeticSlot.Trail, -480f);

            backButton = UIFactory.CreateButton(frame.transform, "Back", UITheme.White, Back, 38);
            UIFactory.Place((RectTransform)backButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(400f, 84f));
        }

        private void AddRow(Transform parent, string label, CosmeticSlot slot, float top)
        {
            List<CosmeticDefinition> items = CosmeticCatalog.InSlot(slot);
            TextMeshProUGUI header = UIFactory.CreateText(parent, label + "   <size=70%>DRAG TO SEE ALL " + items.Count + "</size>", 34, UITheme.Dim, TextAnchor.MiddleLeft, true, false);
            UIFactory.Place(header.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64f, top), new Vector2(900f, 44f));

            // Viewport: clips the cards and catches drags in the gaps between them.
            RectTransform viewport = UIFactory.CreateRect(label + " Row", parent);
            UIFactory.Place(viewport, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, top - 52f), new Vector2(RowWidth, CardHeight));
            Image dragArea = viewport.gameObject.AddComponent<Image>();
            dragArea.color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = UIFactory.CreateRect("Cards", viewport);
            content.anchorMin = content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 1f);
            content.sizeDelta = new Vector2(items.Count * (CardWidth + CardGap) - CardGap, CardHeight);
            content.anchoredPosition = Vector2.zero;

            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;

            for (int i = 0; i < items.Count; i++)
            {
                Card card = BuildCard(content, items[i], new Vector2(i * (CardWidth + CardGap), 0f), new Vector2(CardWidth, CardHeight));
                card.row = scroll;
                card.x = i * (CardWidth + CardGap);
                cards.Add(card);
            }
        }

        /// <summary>Scrolls a row so the card a gamepad or keyboard selected is fully visible.</summary>
        private void KeepSelectionInView()
        {
            EventSystem events = EventSystem.current;
            GameObject selected = events != null ? events.currentSelectedGameObject : null;
            if (selected == null) return;

            foreach (Card card in cards)
            {
                if (card.button.gameObject != selected) continue;

                RectTransform content = card.row.content;
                float offset = -content.anchoredPosition.x;
                float target = offset;
                if (card.x < offset) target = card.x;
                else if (card.x + CardWidth > offset + RowWidth) target = card.x + CardWidth - RowWidth;
                if (!Mathf.Approximately(target, offset))
                    content.anchoredPosition = new Vector2(-target, content.anchoredPosition.y);
                return;
            }
        }

        private Card BuildCard(Transform parent, CosmeticDefinition item, Vector2 position, Vector2 size)
        {
            var card = new Card { item = item };
            card.frame = UIFactory.CreatePanel(parent, UITheme.Dim, UITheme.PanelFill);
            UIFactory.Place(card.frame.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), position, size);

            if (item.slot == CosmeticSlot.Skin)
            {
                card.preview = UIFactory.CreateImage(card.frame.transform, SpriteLibrary.UI("comet"), PlayerLook.SkinColor(item, 0f));
                card.preview.preserveAspect = true;
                UIFactory.Place(card.preview.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(104f, 104f));
            }
            else
            {
                BuildTrailPreview(card.frame.transform, item);
            }

            TextMeshProUGUI nameTxt = UIFactory.CreateText(card.frame.transform, item.displayName.ToUpperInvariant(), 30, UITheme.White, TextAnchor.MiddleCenter);
            UIFactory.Place(nameTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(size.x - UIFactory.CardPadding, 44f));
            UIFactory.FitText(nameTxt, 20f);

            card.button = UIFactory.CreateButton(card.frame.transform, "", UITheme.Yellow, () => OnCardPressed(card), 26);
            UIFactory.Place((RectTransform)card.button.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(size.x - 40f, 84f));
            card.buttonTxt = card.button.GetComponentInChildren<TextMeshProUGUI>();
            return card;
        }

        /// <summary>A short strip of the trail's colors, head to tail.</summary>
        private static void BuildTrailPreview(Transform parent, CosmeticDefinition item)
        {
            const float StripWidth = 170f, StripHeight = 26f;
            int count = Mathf.Max(1, item.colors.Length);
            float segment = StripWidth / count;
            for (int i = 0; i < count; i++)
            {
                Image piece = UIFactory.CreateImage(parent, null, PlayerLook.Pop(PlayerLook.TrailColor(item, i)));
                UIFactory.Place(piece.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 1f),
                    new Vector2(-StripWidth * 0.5f + i * segment, -68f), new Vector2(segment, StripHeight));
            }
        }

        private void Refresh()
        {
            PlayerProfile profile = ProfileService.Current;
            if (balance != null) balance.Set(profile);

            foreach (Card card in cards)
            {
                CosmeticDefinition item = card.item;
                bool equipped = (item.slot == CosmeticSlot.Skin ? profile.selectedSkin : profile.selectedTrail) == item.id;
                bool owned = profile.OwnsCosmetic(item.id);
                card.frame.transform.GetChild(0).GetComponent<Image>().color = equipped ? UITheme.Violet : UITheme.Dim;

                if (equipped)
                    SetButton(card, "EQUIPPED", UITheme.Magenta, false);
                else if (owned)
                    SetButton(card, "EQUIP", UITheme.Yellow, true);
                else
                {
                    bool affordable = MetaShop.CanBuyCosmetic(profile, item);
                    string price = item.prisms > 0 ? item.prisms.ToString("N0") + " PRISMS" : item.shards.ToString("N0") + " SHARDS";
                    Color color = item.prisms > 0 ? UITheme.Violet : UITheme.Yellow;
                    SetButton(card, price, affordable ? color : NeonColors.Disabled, affordable);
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
            if (ProfileService.Current.OwnsCosmetic(card.item.id))
                ProfileService.EquipCosmetic(card.item);
            else if (ProfileService.BuyCosmetic(card.item))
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
