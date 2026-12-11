using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Every playable comet. Never rename or remove a shipped ID; add new comets at the end.
    /// </summary>
    public static class CometCatalog
    {
        public const string DefaultId = "comet_nova";

        public static readonly CometDefinition[] All =
        {
            new CometDefinition(DefaultId, "Nova", "Balanced. Starts with Shockwave.",
                0, new[] { "impact_shockwave" }, stats => { }),

            new CometDefinition("comet_volt", "Volt", "Starts with Arc. Kills refund more energy, but only 2 shields.",
                800, new[] { "chain_lightning" }, stats =>
                {
                    stats.maxShields -= 1;
                    stats.killRefund += 0.1f;
                }),

            new CometDefinition("comet_ember", "Ember", "Starts with Plasma Trail, and its trail lasts longer.",
                1200, new[] { "trail_fire" }, stats => stats.trailSeconds += 0.6f),

            new CometDefinition("comet_glacier", "Glacier", "Slower dashes, but +1 shield and a Barrier from the start.",
                1800, new[] { "def_barrier" }, stats =>
                {
                    stats.maxShields += 1;
                    stats.dashSpeed *= 0.85f;
                }),

            new CometDefinition("comet_gemini", "Gemini", "Starts with Shatter and Seeker. Fragments everywhere.",
                2500, new[] { "split_shatter", "bounce_enemy" }, stats => { }),

            new CometDefinition("comet_void", "Void", "Landing pulls nearby enemies in. Only 2 shields. For experts.",
                3500, new string[0], stats =>
                {
                    stats.maxShields -= 1;
                    stats.landingPullRadius = 5f;
                }),
        };

        private static Dictionary<string, CometDefinition> byId;

        public static CometDefinition Get(string id)
        {
            if (byId == null)
            {
                byId = new Dictionary<string, CometDefinition>();
                foreach (CometDefinition comet in All) byId[comet.id] = comet;
            }
            if (string.IsNullOrEmpty(id)) return null;
            byId.TryGetValue(id, out CometDefinition found);
            return found;
        }

        /// <summary>The comet for an ID, or Nova if the ID is unknown.</summary>
        public static CometDefinition GetOrDefault(string id)
        {
            return Get(id) ?? Get(DefaultId);
        }
    }

}
