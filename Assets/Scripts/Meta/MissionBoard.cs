using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Daily mission rules: which three missions a day has, and progress from runs.
    /// Pure, so it's tested; ProfileService saves the result.
    /// </summary>
    public static class MissionBoard
    {
        /// <summary>The day's missions, the same for everyone. Never two of the same kind.</summary>
        public static List<MissionDefinition> PickForDay(int day)
        {
            var random = new SeededRandom(day * 7919 + 101);
            var candidates = new List<MissionDefinition>(MissionCatalog.All);
            var picked = new List<MissionDefinition>();
            while (picked.Count < MissionCatalog.PerDay && candidates.Count > 0)
            {
                MissionDefinition mission = candidates[random.Range(0, candidates.Count)];
                picked.Add(mission);
                candidates.RemoveAll(other => other.kind == mission.kind);
            }
            return picked;
        }

        /// <summary>Starts a new day's missions if the saved ones are from an earlier day.</summary>
        public static bool EnsureDay(PlayerProfile profile, int day)
        {
            if (profile.missionDay == day && profile.missionIds.Length == MissionCatalog.PerDay) return false;

            List<MissionDefinition> missions = PickForDay(day);
            profile.missionDay = day;
            profile.missionIds = new string[missions.Count];
            profile.missionProgress = new int[missions.Count];
            profile.missionDone = new bool[missions.Count];
            for (int i = 0; i < missions.Count; i++) profile.missionIds[i] = missions[i].id;
            return true;
        }

        /// <summary>
        /// Adds what a run did between two snapshots. Finished missions pay their Shards
        /// right away. Returns the missions finished by this call.
        /// </summary>
        public static List<MissionDefinition> Apply(PlayerProfile profile, int day, RunStats before, RunStats after)
        {
            EnsureDay(profile, day);
            var finished = new List<MissionDefinition>();
            for (int i = 0; i < profile.missionIds.Length; i++)
            {
                MissionDefinition mission = MissionCatalog.Get(profile.missionIds[i]);
                if (mission == null || profile.missionDone[i]) continue;

                if (mission.IsBest)
                    profile.missionProgress[i] = System.Math.Max(profile.missionProgress[i], mission.Value(after));
                else
                    profile.missionProgress[i] += System.Math.Max(0, mission.Value(after) - mission.Value(before));

                if (profile.missionProgress[i] >= mission.target)
                {
                    profile.missionProgress[i] = mission.target;
                    profile.missionDone[i] = true;
                    profile.Earn(mission.reward);
                    finished.Add(mission);
                }
            }
            return finished;
        }
    }

}
