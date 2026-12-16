using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Full list of the upgrades owned this run, opened by tapping the HUD upgrade row.
    /// Pauses the run while open; the X button, Escape or gamepad B closes it and resumes.
    /// </summary>
    public class UpgradeListPanel : MonoBehaviour
    {
        #region Fields/Variables

        private const float PanelWidth = 1240f;
        private const float PanelHeight = 900f;
        private const float ListWidth = 1140f;
        private const float EntryHeight = 150f;
        private const float EntryGap = 12f;

        private static UpgradeListPanel _instance;

        public static UpgradeListPanel Instance { get { return _instance; } }

        /// <summary>True while the list is open.</summary>
        public static bool IsShowing { get { return _instance != null && _instance.IsOpen; } }

        /// <summary>Frame the list closed on, so Escape doesn't also open the pause menu that frame.</summary>
        public static int ClosedFrame { get; private set; } = -1;

        public bool IsOpen { get; private set; }

        private RectTransform root;
        private RectTransform content;
        private ScrollRect scroll;
        private TextMeshProUGUI emptyText;
        private Button closeButton;

        #endregion


        #region MonoBehaviour Methods

        private void Awake()
        {
            _instance = this;
            Build();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            if (IsOpen && (GameInput.BackPressed() || GameInput.PausePressed())) Close();
        }

        #endregion


        #region Public Methods

        /// <summary>Pauses the run and shows the owned upgrades, if pausing is allowed right now.</summary>
        public void Open()
        {
            if (IsOpen || !PauseMenu.CanPause()) return;
            if (PauseMenu.Instance != null && PauseMenu.Instance.IsOpen) return;

            Fill();
            IsOpen = true;
            root.gameObject.SetActive(true);
            scroll.verticalNormalizedPosition = 1f;
            PauseMenu.SetGamePaused(true);
            UIFactory.Select(closeButton);
        }

        /// <summary>Hides the list and resumes the run.</summary>
        public void Close()
        {
            if (!IsOpen) return;

            IsOpen = false;
            ClosedFrame = Time.frameCount;
            root.gameObject.SetActive(false);
            PauseMenu.SetGamePaused(false);
        }

        #endregion


        #region Private Methods

        private void Build()
        {
            Canvas canvas = UIFactory.CreateCanvas("Upgrade List Canvas", 31, transform);
            root = UIFactory.CreateRect("Upgrade List", canvas.transform);
            UIFactory.Stretch(root);
            UIFactory.CreateBackdrop(root);

            Image panel = UIFactory.CreatePanel(root, UITheme.Cyan, UITheme.PanelFill, true);
            UIFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PanelWidth, PanelHeight));

            TextMeshProUGUI title = UIFactory.CreateText(panel.transform, "UPGRADES", 64, UITheme.Cyan, TextAnchor.MiddleCenter);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(800f, 90f));

            closeButton = UIFactory.CreateButton(panel.transform, "X", UITheme.Magenta, Close, 48);
            UIFactory.SetButtonPadding(closeButton, 8f, 8f);
            UIFactory.Place((RectTransform)closeButton.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(120f, 120f));

            // Viewport: clips the entries and catches drags between them.
            RectTransform viewport = UIFactory.CreateRect("List", panel.transform);
            UIFactory.Place(viewport, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(ListWidth, PanelHeight - 200f));
            Image dragArea = viewport.gameObject.AddComponent<Image>();
            dragArea.color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();

            content = UIFactory.CreateRect("Entries", viewport);
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(ListWidth, 0f);

            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;

            emptyText = UIFactory.CreateText(viewport, "NO UPGRADES YET", 40, UITheme.Dim, TextAnchor.MiddleCenter);
            UIFactory.Stretch(emptyText.rectTransform);

            root.gameObject.SetActive(false);
        }

        private void Fill()
        {
            for (int i = content.childCount - 1; i >= 0; i--)
                Destroy(content.GetChild(i).gameObject);

            RunManager run = RunManager.Instance;
            int count = 0;
            if (run != null)
            {
                foreach (string id in run.Inventory.OwnedIds)
                {
                    UpgradeDefinition upgrade = UpgradeCatalog.Get(id);
                    if (upgrade == null) continue;
                    BuildEntry(upgrade, run.Inventory.GetStacks(id), -count * (EntryHeight + EntryGap));
                    count++;
                }
            }

            content.sizeDelta = new Vector2(ListWidth, Mathf.Max(0f, count * (EntryHeight + EntryGap) - EntryGap));
            emptyText.gameObject.SetActive(count == 0);
        }

        private void BuildEntry(UpgradeDefinition upgrade, int stacks, float top)
        {
            Color rarityColor = UITheme.RarityColor(upgrade.rarity);

            RectTransform entry = UIFactory.CreateRect(upgrade.id, content);
            UIFactory.Place(entry, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, top), new Vector2(ListWidth, EntryHeight));

            // Same tile as the HUD row, a little larger.
            Image frame = UIFactory.CreatePanel(entry, rarityColor, UITheme.PanelFill);
            UIFactory.Place(frame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-10f, 0f), new Vector2(140f, 140f));
            Image icon = UIFactory.CreateImage(frame.transform, SpriteLibrary.UpgradeIcon(upgrade.id), rarityColor);
            UIFactory.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(76f, 76f));
            icon.enabled = icon.sprite != null;

            TextMeshProUGUI name = UIFactory.CreateText(entry, upgrade.displayName.ToUpper(), 36, rarityColor, TextAnchor.UpperLeft);
            UIFactory.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(140f, -8f), new Vector2(640f, 48f));

            string rarity = upgrade.IsEvolution ? "EVOLUTION" : upgrade.rarity.ToString().ToUpper();
            string level = upgrade.maxStacks > 1 ? "LEVEL " + stacks + " / " + upgrade.maxStacks : "";
            TextMeshProUGUI info = UIFactory.CreateText(entry, rarity + (level.Length > 0 ? "   " + level : ""), 24, UITheme.Dim, TextAnchor.UpperRight, true, false);
            UIFactory.Place(info.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -14f), new Vector2(360f, 36f));

            TextMeshProUGUI description = UIFactory.CreateText(entry, upgrade.FullDescription, 26, UITheme.White, TextAnchor.UpperLeft, false, false);
            UIFactory.Place(description.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(140f, -58f), new Vector2(ListWidth - 150f, EntryHeight - 60f));
        }

        #endregion
    }

}
