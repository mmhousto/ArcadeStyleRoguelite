using Com.MMsGamingCo.Core;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Com.MMsGamingCo.Ricomet.Editor
{

    /// <summary>
    /// Ricomet menu: watch the bot play, play yourself, run the bot playtests, and
    /// reset the tutorial or saves.
    /// </summary>
    [InitializeOnLoad]
    public static class PlaytestMenu
    {
        private const string PrototypeScene = "Assets/Scenes/Prototype.unity";
        private const string MainMenuScene = "Assets/Scenes/MainMenu.unity";

        static PlaytestMenu()
        {
            // Watching the bot only lasts for one play session.
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    SessionState.SetBool(PrototypeBootstrap.WatchBotKey, false);
                    SessionState.SetBool(PrototypeBootstrap.RecordKey, false);
                }
            };
        }

        [MenuItem("Ricomet/Playtest/Watch Bot Play", false, 1)]
        public static void WatchBot()
        {
            Play(true);
        }

        /// <summary>Watch Bot Play without the debug line, for capturing trailers and clips.</summary>
        [MenuItem("Ricomet/Playtest/Record Bot Gameplay", false, 2)]
        public static void RecordBot()
        {
            Play(true, true);
        }

        [MenuItem("Ricomet/Playtest/Play Run Scene", false, 3)]
        public static void PlayMyself()
        {
            Play(false);
        }

        [MenuItem("Ricomet/Playtest/Play From Main Menu", false, 4)]
        public static void PlayFromMenu()
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            SessionState.SetBool(PrototypeBootstrap.WatchBotKey, false);
            EditorSceneManager.OpenScene(MainMenuScene);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("Ricomet/Playtest/Run Bot Playtests (Test Runner)", false, 20)]
        public static void OpenTestRunner()
        {
            EditorApplication.ExecuteMenuItem("Window/General/Test Runner");
        }

        [MenuItem("Ricomet/Playtest/Open Playtest Reports", false, 21)]
        public static void OpenReports()
        {
            string folder = System.IO.Path.GetFullPath("Logs/Playtests");
            System.IO.Directory.CreateDirectory(folder);
            EditorUtility.RevealInFinder(folder);
        }

        [MenuItem("Ricomet/Saves/Reset Tutorial", false, 40)]
        public static void ResetTutorial()
        {
            SaveSystem.Delete(TutorialSave.Slot);
            EditorUtility.DisplayDialog("Ricomet", "Tutorial reset. It will play again from the start.", "OK");
        }

        [MenuItem("Ricomet/Saves/Delete Prototype Save", false, 41)]
        public static void DeletePrototypeSave()
        {
            if (EditorUtility.DisplayDialog("Ricomet", "Delete best scores and stats from the prototype save?", "Delete", "Cancel"))
                SaveSystem.Delete(PrototypeSave.Slot);
        }

        [MenuItem("Ricomet/Saves/Reset Today's Daily Run and Reward", false, 42)]
        public static void ResetDaily()
        {
            // Lets the Daily Run, login reward and missions be tested again without waiting a day.
            PlayerProfile profile = ProfileService.Current;
            profile.lastDailyDay = 0;
            profile.lastLoginDay = 0;
            profile.missionDay = 0;
            ProfileService.Save();
            EditorUtility.DisplayDialog("Ricomet", "Today's Daily Run, login reward and missions are reset.", "OK");
        }

        [MenuItem("Ricomet/Saves/Unlock Daily Run", false, 43)]
        public static void UnlockDaily()
        {
            PlayerProfile profile = ProfileService.Current;
            profile.runsFinished = System.Math.Max(profile.runsFinished, DailyRunRules.RunsToUnlock);
            ProfileService.Save();
        }

        [MenuItem("Ricomet/Saves/Add 10,000 Shards", false, 44)]
        public static void AddShards()
        {
            ProfileService.EarnShards(10000);
        }

        [MenuItem("Ricomet/Saves/Add 100 Prisms", false, 45)]
        public static void AddPrisms()
        {
            ProfileService.EarnPrisms(100);
        }

        private const string SimulateEuMenu = "Ricomet/Privacy/Simulate EU Player";

        /// <summary>Pretends the device is in Germany, so the ad consent prompt shows in the Editor.</summary>
        [MenuItem(SimulateEuMenu, false, 60)]
        public static void ToggleSimulateEu()
        {
            if (UnityEngine.PlayerPrefs.HasKey(AdConsent.RegionOverrideKey))
                UnityEngine.PlayerPrefs.DeleteKey(AdConsent.RegionOverrideKey);
            else
                UnityEngine.PlayerPrefs.SetString(AdConsent.RegionOverrideKey, "DE");
            UnityEngine.PlayerPrefs.Save();
            AdConsent.Reset();
        }

        [MenuItem(SimulateEuMenu, true)]
        public static bool ToggleSimulateEuValidate()
        {
            Menu.SetChecked(SimulateEuMenu, UnityEngine.PlayerPrefs.HasKey(AdConsent.RegionOverrideKey));
            return true;
        }

        [MenuItem("Ricomet/Privacy/Reset Ad Consent", false, 61)]
        public static void ResetAdConsent()
        {
            AdConsent.Reset();
            EditorUtility.DisplayDialog("Ricomet", "Ad consent reset. EU/UK players (or Simulate EU Player) are asked again on the main menu.", "OK");
        }

        private static void Play(bool bot, bool record = false)
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            SessionState.SetBool(PrototypeBootstrap.WatchBotKey, bot);
            SessionState.SetBool(PrototypeBootstrap.RecordKey, record);
            EditorSceneManager.OpenScene(PrototypeScene);
            EditorApplication.EnterPlaymode();
        }
    }

}
