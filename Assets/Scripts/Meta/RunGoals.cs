using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>Missions finished and feats earned by one end-of-run update, for the end screen.</summary>
    public class RunGoals
    {
        public List<MissionDefinition> missions = new List<MissionDefinition>();
        public List<FeatDefinition> feats = new List<FeatDefinition>();
    }

}
