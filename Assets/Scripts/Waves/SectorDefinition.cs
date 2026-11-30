using System;
using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// A sector: a run of waves in one arena, ending with a boss.
    /// </summary>
    [Serializable]
    public class SectorDefinition
    {
        /// <summary>Stable ID. Never rename after release.</summary>
        public string id;
        public string displayName;
        public List<WaveDefinition> waves = new List<WaveDefinition>();
        [UnityEngine.Tooltip("Boss fought after the last wave. Empty = no boss.")]
        public string bossId;
        [UnityEngine.Tooltip("Arena border and grid color, as hex (e.g. #5A40E6). Never a gameplay color.")]
        public string theme = "#5A40E6";

        public bool HasBoss { get { return !string.IsNullOrEmpty(bossId); } }

        public SectorDefinition(string id, string displayName, string bossId, string theme, params WaveDefinition[] sectorWaves)
        {
            this.id = id;
            this.displayName = displayName;
            this.bossId = bossId;
            this.theme = theme;
            waves.AddRange(sectorWaves);
        }
    }

}
