using Com.MMsGamingCo.Core;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Scene names and flow: Unity splash, then MainMenu, then the run scene.
    /// Scenes are light, so loads skip the loading screen.
    /// </summary>
    public static class GameFlow
    {
        public const string MainMenuScene = "MainMenu";
        public const string RunScene = "Prototype";

        /// <summary>The kind of run the next run scene load starts.</summary>
        public static RunMode Mode { get; private set; } = RunMode.Standard;

        /// <summary>Day number of the Daily Run being played.</summary>
        public static int DailyDay { get; private set; }

        /// <summary>Points the Core SceneLoader at Ricomet's scenes. Safe to call more than once.</summary>
        public static void Configure()
        {
            SceneLoader.mainMenuSceneName = MainMenuScene;
            SceneLoader.loadingSceneName = null;

            // Each starts once; later calls do nothing.
            StoreService.Initialize();
            AdsService.Initialize();
            GameServices.SignIn();
        }

        public static void StartRun()
        {
            Configure();
            Mode = RunMode.Standard;
            SceneLoader.LoadScene(RunScene, false);
        }

        /// <summary>Starts today's Daily Run, using up today's attempt. Does nothing if it's not available.</summary>
        public static void StartDailyRun()
        {
            int today = DailyCalendar.Today();
            if (!DailyRunRules.CanStart(ProfileService.Current, today)) return;

            Configure();
            ProfileService.StartDailyRun(today);
            Mode = RunMode.Daily;
            DailyDay = today;
            SceneLoader.LoadScene(RunScene, false);
        }

        /// <summary>Restarts the run scene as a standard run (a Daily Run is never replayed).</summary>
        public static void RestartRun()
        {
            Mode = RunMode.Standard;
            SceneLoader.ReloadCurrentScene();
        }

        public static void ToMainMenu()
        {
            Configure();
            SceneLoader.LoadScene(MainMenuScene, false);
        }
    }

}
