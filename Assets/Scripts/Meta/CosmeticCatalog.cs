using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Comet skins and dash trails. Skins stay in cool colors so the comet never looks like an
    /// enemy (magenta), danger (orange) or a pickup (yellow). Never rename or remove a shipped
    /// ID; add new items at the end.
    /// </summary>
    public static class CosmeticCatalog
    {
        public const string DefaultSkin = "skin_cyan";
        public const string DefaultTrail = "trail_cyan";

        public static readonly CosmeticDefinition[] All =
        {
            new CosmeticDefinition(DefaultSkin, CosmeticSlot.Skin, "Cyan", new[] { "#00F0FF" }, 0, 0),
            new CosmeticDefinition("skin_ice", CosmeticSlot.Skin, "Ice", new[] { "#DDF8FF" }, 1500, 0),
            new CosmeticDefinition("skin_lime", CosmeticSlot.Skin, "Lime", new[] { "#6DFF4F" }, 2500, 0),
            new CosmeticDefinition("skin_violet", CosmeticSlot.Skin, "Violet", new[] { "#9B7BFF" }, 3500, 0),
            new CosmeticDefinition("skin_aurora", CosmeticSlot.Skin, "Aurora", new[] { "#6DFF4F", "#00F0FF" }, 0, 80),
            new CosmeticDefinition("skin_nebula", CosmeticSlot.Skin, "Nebula", new[] { "#9B7BFF", "#00F0FF" }, 0, 120),

            new CosmeticDefinition(DefaultTrail, CosmeticSlot.Trail, "Cyan", new[] { "#00F0FF" }, 0, 0),
            new CosmeticDefinition("trail_lime", CosmeticSlot.Trail, "Lime", new[] { "#6DFF4F", "#00F0FF" }, 1500, 0),
            new CosmeticDefinition("trail_violet", CosmeticSlot.Trail, "Violet", new[] { "#9B7BFF", "#4F6BFF" }, 2500, 0),
            new CosmeticDefinition("trail_white", CosmeticSlot.Trail, "Comet Tail", new[] { "#FFFFFF", "#9BEFFF" }, 3000, 0),
            new CosmeticDefinition("trail_sunset", CosmeticSlot.Trail, "Sunset", new[] { "#FFD23F", "#FF6B9E", "#9B7BFF" }, 0, 60),
            new CosmeticDefinition("trail_rainbow", CosmeticSlot.Trail, "Spectrum", new[] { "#FF4F4F", "#FFD23F", "#4FFF7C", "#4FA8FF", "#B04FFF" }, 0, 120),
        };

        private static Dictionary<string, CosmeticDefinition> byId;

        public static CosmeticDefinition Get(string id)
        {
            if (byId == null)
            {
                byId = new Dictionary<string, CosmeticDefinition>();
                foreach (CosmeticDefinition item in All) byId[item.id] = item;
            }
            if (string.IsNullOrEmpty(id)) return null;
            byId.TryGetValue(id, out CosmeticDefinition found);
            return found;
        }

        public static string DefaultFor(CosmeticSlot slot)
        {
            return slot == CosmeticSlot.Skin ? DefaultSkin : DefaultTrail;
        }

        public static List<CosmeticDefinition> InSlot(CosmeticSlot slot)
        {
            var items = new List<CosmeticDefinition>();
            foreach (CosmeticDefinition item in All)
                if (item.slot == slot) items.Add(item);
            return items;
        }
    }

}
