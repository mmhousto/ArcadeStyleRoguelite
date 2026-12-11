using System;
using System.Collections.Generic;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Game Center through Unity's Social API: sign-in, the best score leaderboard and
    /// achievements. Does nothing outside iOS devices, so the Editor and Steam builds are
    /// unaffected (Steam gets its own backend later).
    /// </summary>
    public static class GameServices
    {
        private static bool signInStarted;
        private static readonly HashSet<string> reported = new HashSet<string>();

        /// <summary>Raised once Game Center sign-in succeeds (the Cloud Save account links to it).</summary>
        public static event Action signedIn;

        public static bool IsAvailable
        {
            get
            {
#if UNITY_IOS && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        public static bool IsSignedIn { get { return IsAvailable && Social.localUser.authenticated; } }

        /// <summary>Signs in once per launch. Game Center shows its own banner or sign-in sheet.</summary>
        public static void SignIn()
        {
            if (!IsAvailable || signInStarted) return;
            signInStarted = true;
            Social.localUser.Authenticate(success =>
            {
                if (success) signedIn?.Invoke();
                else Debug.Log("Game Center: not signed in.");
            });
        }

        /// <summary>Reports a finished run: score to the leaderboards and any achievements earned.</summary>
        public static void ReportRun(int score, int sectorsCleared, bool victory, int bestCombo, int cometsOwned, bool daily)
        {
            if (!IsSignedIn) return;

            if (score > 0)
            {
                Social.ReportScore(score, GameCenterIds.BestScore, success => { });
                if (daily) Social.ReportScore(score, GameCenterIds.DailyRun, success => { });
            }

            foreach (string id in GameServiceRules.AchievementsForRun(sectorsCleared, victory, bestCombo, cometsOwned))
            {
                // Game Center ignores repeats, but there's no need to send them every run.
                if (!reported.Add(id)) continue;
                Social.ReportProgress(id, 100.0, success => { if (!success) reported.Remove(id); });
            }
        }

        public static void ShowLeaderboards()
        {
            if (IsSignedIn) Social.ShowLeaderboardUI();
            else SignInAgain();
        }

        public static void ShowAchievements()
        {
            if (IsSignedIn) Social.ShowAchievementsUI();
            else SignInAgain();
        }

        private static void SignInAgain()
        {
            signInStarted = false;
            SignIn();
        }
    }

}
