using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Every daily mission. Three are picked each day, the same for every player.
    /// Never rename or remove a shipped ID; add new missions at the end.
    /// </summary>
    public static class MissionCatalog
    {
        public const int PerDay = 3;

        public static readonly MissionDefinition[] All =
        {
            new MissionDefinition("mission_kills_100", MissionKind.Kills, 100, 40),
            new MissionDefinition("mission_kills_250", MissionKind.Kills, 250, 80),
            new MissionDefinition("mission_multikill_3", MissionKind.MultiKills, 3, 50),
            new MissionDefinition("mission_multikill_10", MissionKind.MultiKills, 10, 90),
            new MissionDefinition("mission_megakill_1", MissionKind.MegaKills, 1, 70),
            new MissionDefinition("mission_combo_20", MissionKind.Combo, 20, 40),
            new MissionDefinition("mission_combo_40", MissionKind.Combo, 40, 80),
            new MissionDefinition("mission_waves_6", MissionKind.WavesCleared, 6, 40),
            new MissionDefinition("mission_waves_12", MissionKind.WavesCleared, 12, 80),
            new MissionDefinition("mission_fastclear_3", MissionKind.FastClears, 3, 60),
            new MissionDefinition("mission_boss_1", MissionKind.BossesDefeated, 1, 60),
            new MissionDefinition("mission_boss_3", MissionKind.BossesDefeated, 3, 120),
            new MissionDefinition("mission_runs_3", MissionKind.RunsFinished, 3, 50),
            new MissionDefinition("mission_sparks_150", MissionKind.SparksEarned, 150, 40),
            new MissionDefinition("mission_sparks_400", MissionKind.SparksEarned, 400, 80),
        };

        private static Dictionary<string, MissionDefinition> byId;

        public static MissionDefinition Get(string id)
        {
            if (byId == null)
            {
                byId = new Dictionary<string, MissionDefinition>();
                foreach (MissionDefinition mission in All) byId[mission.id] = mission;
            }
            if (string.IsNullOrEmpty(id)) return null;
            byId.TryGetValue(id, out MissionDefinition found);
            return found;
        }
    }

}
