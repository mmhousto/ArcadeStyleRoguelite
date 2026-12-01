namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// What the player has done so far this run, for deciding which tutorial hint to
    /// show and when it's done. Filled in by TutorialManager; plain data so the
    /// tutorial rules can be tested.
    /// </summary>
    public class TutorialContext
    {
        public float aimSeconds;
        public int dashes;
        public int kills;
        public int wallBounces;
        public int bestCombo;
        public bool pickerOpen;
        public int upgradesTaken;
        public bool dartSeen;
        public int dartKills;
        public bool splitterSeen;
        public int splitterKills;
        public bool bossActive;
        public bool prismActive;
        public bool serpentActive;
        public int serpentHeadHits;
        public int sparksCollected;
        public bool sparksVisible;
        public bool shopOpen;
        public int shopPurchases;
        public bool turretSeen;
        public int turretKills;
        public bool mineSeen;
        public int mineKills;
        public bool phantomSeen;
        public int phantomKills;
        public bool menderSeen;
        public int menderKills;
        public bool hiveSeen;
        public int hiveKills;
        public bool coreActive;
        public bool coreExposed;
        public int coreHits;
        public bool coreRingsSeen;
        public bool evolutionOffered;
        public int evolutionsTaken;
        public int bossDashHits;
        public int shieldDeflects;
        public bool beamsWarning;
        public int bossPhase;
    }

}
