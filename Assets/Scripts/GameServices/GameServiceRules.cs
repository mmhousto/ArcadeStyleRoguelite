using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>Which achievements a finished run earns. Pure, so it's tested.</summary>
    public static class GameServiceRules
    {
        public static List<string> AchievementsForRun(int sectorsCleared, bool victory, int bestCombo, int cometsOwned)
        {
            var earned = new List<string>();
            if (sectorsCleared >= 1) earned.Add(GameCenterIds.BeatPrism);
            if (sectorsCleared >= 2) earned.Add(GameCenterIds.BeatSerpent);
            if (victory || sectorsCleared >= 3) earned.Add(GameCenterIds.ClearRun);
            if (bestCombo >= 50) earned.Add(GameCenterIds.Combo50);
            if (bestCombo >= 100) earned.Add(GameCenterIds.Combo100);
            if (cometsOwned >= 2) earned.Add(GameCenterIds.UnlockComet);
            return earned;
        }
    }

}
