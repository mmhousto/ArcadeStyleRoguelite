using System;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// What a run has done so far. Missions and feats compare two snapshots, so a run that
    /// continues (revive, endless) only counts what's new.
    /// </summary>
    [Serializable]
    public class RunStats
    {
        public int score;
        public int kills;
        /// <summary>Dashes that destroyed 3 or more enemies.</summary>
        public int multiKills;
        /// <summary>Dashes that destroyed 5 or more enemies.</summary>
        public int megaKills;
        public int bestDashKills;
        public int bestCombo;
        public int wavesCleared;
        public int fastClears;
        public int bossesDefeated;
        public int sparksEarned;
        /// <summary>1 once the run has ended at least once.</summary>
        public int runsFinished;
        public bool victory;
        public bool daily;

        public RunStats Copy()
        {
            return (RunStats)MemberwiseClone();
        }
    }

}
