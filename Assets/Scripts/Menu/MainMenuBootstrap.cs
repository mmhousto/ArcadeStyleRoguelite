using Com.MMsGamingCo.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Builds the main menu from code: the neon arena with an attract-mode comet in the
    /// background, the title, Play / Daily / Comets / Style / Lab / Store / Goals / Settings /
    /// Credits / Ranks or Quit, Shards and Prisms, best score and version. Shows the daily login
    /// reward when there's one to claim.
    /// Put this on one empty GameObject in the MainMenu scene.
    /// </summary>
    public class MainMenuBootstrap : MonoBehaviour
    {
        [SerializeField]
        private float MenuArenaScale = 0.9f;

        /// <summary>Space between a menu button's frame and its label.</summary>
        private const float MenuButtonPadding = 40f;

        private RectTransform menuRoot;
        private RectTransform footerRoot;
        private RectTransform creditsRoot;
        private SettingsPanel settings;
        private CometsPanel comets;
        private LabPanel lab;
        private StorePanel store;
        private StylePanel style;
        private GoalsPanel goals;
        private DailyRewardPopup dailyReward;
        private ConsentPrompt consentPrompt;
        private Button dailyButton;
        private TextMeshProUGUI dailyTxt;
        private BalanceDisplay balance;
        private TextMeshProUGUI cometTxt;
        private Button playButton;

        private void Awake()
        {
            Application.targetFrameRate = PreferencesManager.GetTargetFrameRate();
            Time.timeScale = 1f;
            GameFlow.Configure();
            GameAudio.EnsureAudioManager();
            IOSHaptics.Register();

            // The camera frames the full-size arena, but the menu draws a smaller one so the
            // Shards, company and version text sit outside its border.
            Vector2 arenaSize = PrototypeTuning.Instance.arenaSize;
            SetupCamera(arenaSize);
            CreateChild<Arena>("Arena").Build(arenaSize * MenuArenaScale);
            CreateChild<EffectSpawner>("Effects");
            CreateChild<ParticleBursts>("Particles");
            CreateChild<MenuAttractMode>("Attract Mode");

            BuildUI();
        }

        private void Start()
        {
            GameAudio.PlayMusic(GameAudio.MenuMusic, 1f);
            ProfileService.RefreshMissions();
            // EEA/UK players answer the ad consent question once, before ads start.
            if (AdConsent.NeedsPrompt)
            {
                SetMenuVisible(false);
                consentPrompt.Show();
            }
            else
            {
                ShowDailyRewardOrMenu();
            }
        }

        private void OnEnable()
        {
            ProfileService.profileChanged += OnProfileChanged;
        }

        private void OnDisable()
        {
            ProfileService.profileChanged -= OnProfileChanged;
        }

        private void Update()
        {
            if (creditsRoot.gameObject.activeSelf && GameInput.BackPressed())
                CloseCredits();
        }

        #region UI

        private void BuildUI()
        {
            Canvas canvas = UIFactory.CreateCanvas("Menu Canvas", 10, transform);
            RectTransform safe = UIFactory.CreateSafeArea(canvas.transform);

            menuRoot = UIFactory.CreateRect("Menu", safe);
            UIFactory.Stretch(menuRoot);

            // Company and version text sit at the true bottom edge, under the home bar inset,
            // but still clear of the notch on the sides.
            footerRoot = UIFactory.CreateSafeArea(canvas.transform, "Menu Footer", false);

            TextMeshProUGUI title = UIFactory.CreateText(menuRoot, "RICOMET", 190, UITheme.Cyan, TextAnchor.MiddleCenter);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(1600f, 230f));

            TextMeshProUGUI tagline = UIFactory.CreateText(menuRoot, "RICOCHET  /  COMET  /  NEON", 34, UITheme.Magenta, TextAnchor.MiddleCenter, false);
            UIFactory.Place(tagline.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -310f), new Vector2(1600f, 50f));

            RectTransform buttons = UIFactory.CreateRect("Buttons", menuRoot);
            UIFactory.Place(buttons, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, 170f), new Vector2(1000f, 640f));
            UIFactory.AddVerticalLayout(buttons, 18f);

            // Play and the Daily Run share the top row.
            RectTransform playRow = UIFactory.CreateRect("Play Row", buttons);
            UIFactory.AddHorizontalLayout(playRow, 18f);
            UIFactory.SetLayoutHeight(playRow, 136f);
            playButton = UIFactory.CreateButton(playRow, "PLAY", UITheme.Cyan, Play, 66);
            SetSize(playButton, 620f, 136f);
            dailyButton = UIFactory.CreateButton(playRow, "DAILY", UITheme.Yellow, PlayDaily, 44);
            SetSize(dailyButton, 362f, 136f);
            dailyTxt = dailyButton.GetComponentInChildren<TextMeshProUGUI>();

            // Comets, Style, Lab and Store under Play.
            const float RowWidth = 236f;
            RectTransform metaRow = UIFactory.CreateRect("Meta Row", buttons);
            UIFactory.AddHorizontalLayout(metaRow, 18f);
            UIFactory.SetLayoutHeight(metaRow, 110f);
            SetSize(UIFactory.CreateButton(metaRow, "COMETS", UITheme.Cyan, OpenComets, 38), RowWidth, 110f);
            SetSize(UIFactory.CreateButton(metaRow, "STYLE", UITheme.Violet, OpenStyle, 38), RowWidth, 110f);
            SetSize(UIFactory.CreateButton(metaRow, "LAB", UITheme.Yellow, OpenLab, 38), RowWidth, 110f);
            SetSize(UIFactory.CreateButton(metaRow, "STORE", UITheme.Magenta, OpenStore, 38), RowWidth, 110f);

            // Goals, Settings, Credits and Ranks (iOS) or Quit (desktop).
            RectTransform optionsRow = UIFactory.CreateRect("Options Row", buttons);
            UIFactory.AddHorizontalLayout(optionsRow, 18f);
            UIFactory.SetLayoutHeight(optionsRow, 100f);
            const float OptionWidth = RowWidth;
            SetSize(UIFactory.CreateButton(optionsRow, "GOALS", UITheme.Cyan, OpenGoals, 32), OptionWidth, 100f);
            SetSize(UIFactory.CreateButton(optionsRow, "SETTINGS", UITheme.White, OpenSettings, 32), OptionWidth, 100f);
            SetSize(UIFactory.CreateButton(optionsRow, "CREDITS", UITheme.White, OpenCredits, 32), OptionWidth, 100f);
#if UNITY_IOS
            // Game Center leaderboards and achievements.
            SetSize(UIFactory.CreateButton(optionsRow, "RANKS", UITheme.Cyan, GameServices.ShowLeaderboards, 32), OptionWidth, 100f);
#elif !(UNITY_ANDROID || UNITY_WEBGL)
            // Desktop only: mobile apps don't quit themselves.
            SetSize(UIFactory.CreateButton(optionsRow, "QUIT", UITheme.Magenta, Application.Quit, 32), OptionWidth, 100f);
#endif

            cometTxt = UIFactory.CreateText(buttons, "", 28, UITheme.Dim, TextAnchor.MiddleCenter, false, false);
            UIFactory.SetLayoutHeight(cometTxt, 40f);

            balance = MetaMenuText.CreateBalance(menuRoot);
            RefreshProfile();

            PrototypeSave save = SaveSystem.Load<PrototypeSave>(PrototypeSave.Slot);
            string best = save.bestScore > 0
                ? "BEST " + save.bestScore.ToString("N0") + "    BEST COMBO " + save.bestCombo + (save.bestSector > 0 ? "    BEST SECTOR " + save.bestSector : "")
                : "DRAG BACK, LET GO, RICOCHET";
            TextMeshProUGUI bestText = UIFactory.CreateText(menuRoot, best, 32, UITheme.Yellow, TextAnchor.MiddleCenter, false);
            UIFactory.Place(bestText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(1600f, 50f));

            TextMeshProUGUI company = UIFactory.CreateText(footerRoot, "MM'S GAMING CO", 26, UITheme.Dim, TextAnchor.LowerLeft, false, false);
            UIFactory.Place(company.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 16f), new Vector2(600f, 40f));
            TextMeshProUGUI version = UIFactory.CreateText(footerRoot, "V" + Application.version, 26, UITheme.Dim, TextAnchor.LowerRight, false, false);
            UIFactory.Place(version.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 16f), new Vector2(400f, 40f));

            BuildCredits(canvas.transform);
            settings = SettingsPanel.Create(canvas.transform, ShowMenu);
            comets = CometsPanel.Create(canvas.transform, ShowMenu);
            lab = LabPanel.Create(canvas.transform, ShowMenu);
            store = StorePanel.Create(canvas.transform, ShowMenu);
            style = StylePanel.Create(canvas.transform, ShowMenu);
            goals = GoalsPanel.Create(canvas.transform, ShowMenu, PlayDaily);
            dailyReward = DailyRewardPopup.Create(canvas.transform, ShowMenu);
            consentPrompt = ConsentPrompt.Create(canvas.transform, ShowDailyRewardOrMenu);
        }

        private void BuildCredits(Transform canvas)
        {
            creditsRoot = UIFactory.CreateRect("Credits", canvas);
            UIFactory.Stretch(creditsRoot);
            UIFactory.CreateBackdrop(creditsRoot);

            Image panel = UIFactory.CreatePanel(creditsRoot, UITheme.Magenta, UITheme.PanelFill, true);
            UIFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 760f));

            TextMeshProUGUI title = UIFactory.CreateText(panel.transform, "CREDITS", 64, UITheme.Magenta, TextAnchor.MiddleCenter);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1000f, 90f));

            TextMeshProUGUI body = UIFactory.CreateText(panel.transform,
                "A game by MM's Gaming Co\n\n" +
                "Made with Unity\n\n" +
                "Orbitron font by The Orbitron Project Authors\nSIL Open Font License 1.1\n\n" +
                "Placeholder art and audio generated for development",
                32, UITheme.White, TextAnchor.UpperCenter, false, false);
            UIFactory.Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(980f, 420f));

            Button back = UIFactory.CreateButton(panel.transform, "BACK", UITheme.White, CloseCredits, 40);
            UIFactory.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(360f, 100f));
            creditsRoot.gameObject.SetActive(false);
        }

        #endregion

        #region Actions

        private void Play()
        {
            GameAudio.Play(GameAudio.WaveStart, 0.8f, 0f);
            GameFlow.StartRun();
        }

        /// <summary>Starts today's Daily Run, or opens Goals to show why it can't start (locked or played).</summary>
        private void PlayDaily()
        {
            PlayerProfile profile = ProfileService.Current;
            int today = DailyCalendar.Today();
            if (DailyRunRules.CanStart(profile, today))
            {
                GameAudio.Play(GameAudio.WaveStart, 0.8f, 0f);
                GameFlow.StartDailyRun();
            }
            else if (goals.gameObject.activeSelf)
            {
                // Pressed from Goals after today's run: show the leaderboards.
                if (DailyRunRules.PlayedToday(profile, today)) GameServices.ShowLeaderboards();
            }
            else
            {
                OpenGoals();
            }
        }

        private void OpenStyle()
        {
            SetMenuVisible(false);
            style.Show();
        }

        private void OpenGoals()
        {
            SetMenuVisible(false);
            goals.Show();
        }

        private void OpenComets()
        {
            SetMenuVisible(false);
            comets.Show();
        }

        private void OpenStore()
        {
            SetMenuVisible(false);
            store.Show();
        }

        private void OpenLab()
        {
            SetMenuVisible(false);
            lab.Show();
        }

        private void RefreshProfile()
        {
            PlayerProfile profile = ProfileService.Current;
            balance.Set(profile);
            cometTxt.text = "FLYING " + CometCatalog.GetOrDefault(profile.selectedComet).displayName.ToUpperInvariant();

            int today = DailyCalendar.Today();
            bool available = DailyRunRules.CanStart(profile, today);
            dailyTxt.text = available ? "DAILY" : DailyRunRules.IsUnlocked(profile) ? "DAILY DONE" : "DAILY LOCKED";
            UIFactory.SetTextColor(dailyTxt, available ? UITheme.Yellow : NeonColors.Disabled);
        }

        private void OnProfileChanged(PlayerProfile profile)
        {
            RefreshProfile();
        }

        private void OpenSettings()
        {
            SetMenuVisible(false);
            settings.Show();
        }

        private void SetMenuVisible(bool visible)
        {
            menuRoot.gameObject.SetActive(visible);
            footerRoot.gameObject.SetActive(visible);
        }

        private void ShowDailyRewardOrMenu()
        {
            if (dailyReward.ShowIfClaimable())
                SetMenuVisible(false);
            else
                ShowMenu();
        }

        private void ShowMenu()
        {
            SetMenuVisible(true);
            UIFactory.Select(playButton);
        }

        private void OpenCredits()
        {
            SetMenuVisible(false);
            creditsRoot.gameObject.SetActive(true);
            UIFactory.Select(creditsRoot.GetComponentInChildren<Button>());
        }

        private void CloseCredits()
        {
            creditsRoot.gameObject.SetActive(false);
            ShowMenu();
        }

        #endregion

        /// <summary>Sizes a menu button and gives its label extra room from the frame and glow.</summary>
        private static void SetSize(Button button, float width, float height)
        {
            ((RectTransform)button.transform).sizeDelta = new Vector2(width, height);
            UIFactory.SetButtonPadding(button, MenuButtonPadding, height * 0.2f);
        }

        private void SetupCamera(Vector2 arenaSize)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
            }

            cam.orthographic = true;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.transform.rotation = Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = NeonColors.Background;
            cam.orthographicSize = Mathf.Max(arenaSize.y * 0.5f + 1f, (arenaSize.x * 0.5f + 1f) / Mathf.Max(0.1f, cam.aspect));
            if (cam.GetComponent<ScreenShake>() == null) cam.gameObject.AddComponent<ScreenShake>();
        }

        private T CreateChild<T>(string childName) where T : Component
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            return child.AddComponent<T>();
        }
    }

}
