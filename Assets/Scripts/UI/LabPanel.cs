using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Main menu screen for the Lab: permanent upgrades bought with Shards.
    /// </summary>
    public class LabPanel : MonoBehaviour
    {
        #region Fields/Variables

        private System.Action onBack;
        private TextMeshProUGUI shardsTxt;
        private readonly List<Row> rows = new List<Row>();
        private Button backButton;

        private class Row
        {
            public LabUpgrade upgrade;
            public TextMeshProUGUI levelTxt;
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
        public static LabPanel Create(Transform canvas, System.Action onBack)
        {
            RectTransform root = UIFactory.CreateRect("Lab", canvas);
            UIFactory.Stretch(root);
            UIFactory.CreateBackdrop(root);
            root.gameObject.SetActive(false);

            LabPanel panel = root.gameObject.AddComponent<LabPanel>();
            panel.onBack = onBack;
            panel.Build(root);
            return panel;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            UIFactory.Select(rows.Count > 0 ? rows[0].button : backButton);
        }

        #endregion

        #region Private Methods

        private void Build(RectTransform root)
        {
            Image frame = UIFactory.CreatePanel(root, UITheme.Yellow, UITheme.PanelFill, true);
            UIFactory.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1720f, 980f));

            TextMeshProUGUI title = UIFactory.CreateText(frame.transform, "LAB", 64, UITheme.Yellow, TextAnchor.MiddleLeft);
            UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -24f), new Vector2(800f, 84f));
            shardsTxt = MetaMenuText.CreateShards(frame.transform);

            // Two columns of four.
            const float RowWidth = 800f, RowHeight = 170f;
            for (int i = 0; i < LabCatalog.All.Length; i++)
            {
                int column = i % 2, row = i / 2;
                Vector2 position = new Vector2((column == 0 ? -1f : 1f) * (RowWidth + 30f) * 0.5f, -125f - row * (RowHeight + 16f));
                rows.Add(BuildRow(frame.transform, LabCatalog.All[i], position, new Vector2(RowWidth, RowHeight)));
            }

            backButton = UIFactory.CreateButton(frame.transform, "Back", UITheme.White, Back, 38);
            UIFactory.Place((RectTransform)backButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(400f, 90f));
        }

        private Row BuildRow(Transform parent, LabUpgrade upgrade, Vector2 position, Vector2 size)
        {
            var row = new Row { upgrade = upgrade };
            Image panel = UIFactory.CreatePanel(parent, UITheme.Dim, UITheme.PanelFill);
            UIFactory.Place(panel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), position, size);

            TextMeshProUGUI nameTxt = UIFactory.CreateText(panel.transform, upgrade.displayName.ToUpperInvariant(), 34, UITheme.Yellow, TextAnchor.MiddleLeft);
            UIFactory.Place(nameTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(UIFactory.CardPadding, -18f), new Vector2(400f, 50f));
            UIFactory.FitText(nameTxt, 24f);

            row.levelTxt = UIFactory.CreateText(panel.transform, "", 28, UITheme.White, TextAnchor.MiddleRight, false, false);
            UIFactory.Place(row.levelTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(330f, -18f), new Vector2(150f, 50f));

            TextMeshProUGUI descriptionTxt = UIFactory.CreateText(panel.transform, upgrade.description, 24, UITheme.White, TextAnchor.UpperLeft, false, false);
            UIFactory.Place(descriptionTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(UIFactory.CardPadding, -72f), new Vector2(450f, 80f));
            UIFactory.FitText(descriptionTxt, 18f);

            row.button = UIFactory.CreateButton(panel.transform, "", UITheme.Yellow, () => OnBuy(row), 30);
            UIFactory.Place((RectTransform)row.button.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(260f, 96f));
            row.buttonTxt = row.button.GetComponentInChildren<TextMeshProUGUI>();
            return row;
        }

        private void Refresh()
        {
            PlayerProfile profile = ProfileService.Current;
            if (shardsTxt != null) shardsTxt.text = MetaMenuText.Shards(profile.shards);

            foreach (Row row in rows)
            {
                int level = profile.GetLabLevel(row.upgrade.id);
                int cost = row.upgrade.NextCost(level);
                row.levelTxt.text = "LV " + level + "/" + row.upgrade.MaxLevel;

                bool canBuy = MetaShop.CanBuyLab(profile, row.upgrade);
                row.buttonTxt.text = cost < 0 ? "MAXED" : "BUY " + cost.ToString("N0");
                UIFactory.SetTextColor(row.buttonTxt, canBuy ? UITheme.Yellow : NeonColors.Disabled);
                row.button.interactable = canBuy;
            }
        }

        private void OnBuy(Row row)
        {
            if (ProfileService.BuyLab(row.upgrade))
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
