namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// A daily mission: reach a target over the day's runs for a Shards reward.
    /// Combo is the best single run; everything else adds up across runs.
    /// </summary>
    public class MissionDefinition
    {
        /// <summary>Stable ID. Saved in the profile; never rename after release.</summary>
        public string id;
        public MissionKind kind;
        public int target;
        public int reward;

        public MissionDefinition(string id, MissionKind kind, int target, int reward)
        {
            this.id = id;
            this.kind = kind;
            this.target = target;
            this.reward = reward;
        }

        /// <summary>True when progress is the best run, not a running total.</summary>
        public bool IsBest { get { return kind == MissionKind.Combo; } }

        public string Description
        {
            get
            {
                switch (kind)
                {
                    case MissionKind.Kills: return "Destroy " + target + " enemies";
                    case MissionKind.MultiKills: return "Get " + target + " multi kills";
                    case MissionKind.MegaKills: return target == 1 ? "Get a mega kill (5 in one dash)" : "Get " + target + " mega kills";
                    case MissionKind.Combo: return "Reach a " + target + " combo";
                    case MissionKind.WavesCleared: return "Clear " + target + " waves";
                    case MissionKind.FastClears: return "Fast clear " + target + " waves";
                    case MissionKind.BossesDefeated: return target == 1 ? "Defeat a boss" : "Defeat " + target + " bosses";
                    case MissionKind.RunsFinished: return "Finish " + target + " runs";
                    case MissionKind.SparksEarned: return "Collect " + target + " Sparks";
                    default: return id;
                }
            }
        }

        /// <summary>This mission's number from a run snapshot.</summary>
        public int Value(RunStats stats)
        {
            if (stats == null) return 0;
            switch (kind)
            {
                case MissionKind.Kills: return stats.kills;
                case MissionKind.MultiKills: return stats.multiKills;
                case MissionKind.MegaKills: return stats.megaKills;
                case MissionKind.Combo: return stats.bestCombo;
                case MissionKind.WavesCleared: return stats.wavesCleared;
                case MissionKind.FastClears: return stats.fastClears;
                case MissionKind.BossesDefeated: return stats.bossesDefeated;
                case MissionKind.RunsFinished: return stats.runsFinished;
                case MissionKind.SparksEarned: return stats.sparksEarned;
                default: return 0;
            }
        }
    }

}
