using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The Lab: permanent upgrades bought with Shards. Never rename or remove a shipped ID.
    /// </summary>
    public static class LabCatalog
    {
        public static readonly LabUpgrade[] All =
        {
            new LabUpgrade("lab_sparks", "Spark Cache", "Start each run with +25 Sparks.", "spark_pickup",
                new[] { 250, 700, 1500 }, (stats, level) => stats.startSparks += 25 * level),

            new LabUpgrade("lab_reroll", "Reroll Chip", "+1 free upgrade reroll each sector.", "icon_energy_refund",
                new[] { 400, 1300 }, (stats, level) => stats.freeRerolls += level),

            new LabUpgrade("lab_focus", "Focus Lens", "+20% slow-motion focus.", "icon_energy_focus",
                new[] { 350, 900 }, (stats, level) => stats.focusMultiplier += 0.2f * level),

            new LabUpgrade("lab_haggle", "Haggler", "Shop prices 10% lower per level.", "icon_eco_greed",
                new[] { 800, 2000 }, (stats, level) => stats.shopDiscount += 0.1f * level),

            new LabUpgrade("lab_shards", "Shard Lens", "+10% Shards from every run.", "icon_split_shatter",
                new[] { 500, 1300, 2800 }, (stats, level) => stats.shardMultiplier += 0.1f * level),

            new LabUpgrade("lab_capacitor", "Capacitor", "Kills refund a little more energy.", "icon_energy_capacity",
                new[] { 700, 1700 }, (stats, level) => stats.killRefundBonus += 0.05f * level),

            new LabUpgrade("lab_choice", "Wider Choice", "See 4 upgrades instead of 3.", "icon_bounce_enemy",
                new[] { 3500 }, (stats, level) => stats.extraUpgradeChoices += level),

            new LabUpgrade("lab_hull", "Hull Plating", "+1 max shield.", "icon_def_shield",
                new[] { 4500 }, (stats, level) => stats.extraShields += level),
        };

        private static Dictionary<string, LabUpgrade> byId;

        public static LabUpgrade Get(string id)
        {
            if (byId == null)
            {
                byId = new Dictionary<string, LabUpgrade>();
                foreach (LabUpgrade upgrade in All) byId[upgrade.id] = upgrade;
            }
            if (string.IsNullOrEmpty(id)) return null;
            byId.TryGetValue(id, out LabUpgrade found);
            return found;
        }
    }

}
