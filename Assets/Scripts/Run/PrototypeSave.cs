using System;
using Com.MMsGamingCo.Core;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Best results from the prototype. Replaced by the full player profile later.
    /// </summary>
    [Serializable]
    public class PrototypeSave : SaveDataBase
    {
        public const string Slot = "prototype";

        public int bestScore = 0;
        public int bestCombo = 0;
        public float bestTime = 0f;
        public int runsPlayed = 0;
        public int bestWave = 0;
        public int sectorsCleared = 0;
        public int bossesDefeated = 0;
        /// <summary>Most sectors cleared in one run.</summary>
        public int bestSector = 0;

        public override int CurrentSchemaVersion { get { return 4; } }

        public override void Normalize()
        {
            // Version 1 (0.1) had no wave tracking, 2 (0.2) no boss count, 3 (0.5) no best
            // sector. Before 0.6 a run was one sector, so a cleared sector means bestSector 1.
            if (schemaVersion < 4 && bestSector == 0 && sectorsCleared > 0)
                bestSector = 1;
            base.Normalize();
        }
    }

}
