using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Comet skins and dash trails. Basic single colors cost Shards; unique colors, pulsing skins
    /// and multi-color trails cost Prisms (MinPrisms to MaxPrisms). Never rename or remove a shipped ID; add new items at
    /// the end (the Style screen sorts by price, so order here doesn't matter for display).
    /// </summary>
    public static class CosmeticCatalog
    {
        public const string DefaultSkin = "skin_cyan";
        public const string DefaultTrail = "trail_cyan";

        /// <summary>Shards for a basic one-color skin or trail.</summary>
        public const int BasicPrice = 1000;

        /// <summary>Range of Prism prices, cheapest unique color to the top item.</summary>
        public const int MinPrisms = 60;
        public const int MaxPrisms = 500;

        public static readonly CosmeticDefinition[] All =
        {
            // 0.9 items. Ice, Lime and Violet became Prism colors; the trails with two or more colors too.
            new CosmeticDefinition(DefaultSkin, CosmeticSlot.Skin, "Cyan", new[] { "#00F0FF" }, 0, 0),
            new CosmeticDefinition("skin_ice", CosmeticSlot.Skin, "Ice", new[] { "#DDF8FF" }, 0, 60),
            new CosmeticDefinition("skin_lime", CosmeticSlot.Skin, "Lime", new[] { "#B6FF3B" }, 0, 60),
            new CosmeticDefinition("skin_violet", CosmeticSlot.Skin, "Violet", new[] { "#9B7BFF" }, 0, 80),
            new CosmeticDefinition("skin_aurora", CosmeticSlot.Skin, "Aurora", new[] { "#6DFF4F", "#00F0FF" }, 0, 200),
            new CosmeticDefinition("skin_nebula", CosmeticSlot.Skin, "Nebula", new[] { "#9B7BFF", "#00F0FF" }, 0, 500),

            new CosmeticDefinition(DefaultTrail, CosmeticSlot.Trail, "Cyan", new[] { "#00F0FF" }, 0, 0),
            new CosmeticDefinition("trail_lime", CosmeticSlot.Trail, "Lime", new[] { "#B6FF3B", "#00F0FF" }, 0, 60),
            new CosmeticDefinition("trail_violet", CosmeticSlot.Trail, "Violet", new[] { "#9B7BFF", "#4F6BFF" }, 0, 80),
            new CosmeticDefinition("trail_white", CosmeticSlot.Trail, "Comet Tail", new[] { "#FFFFFF", "#9BEFFF" }, 0, 100),
            new CosmeticDefinition("trail_sunset", CosmeticSlot.Trail, "Sunset", new[] { "#FFD23F", "#FF6B9E", "#9B7BFF" }, 0, 150),
            new CosmeticDefinition("trail_rainbow", CosmeticSlot.Trail, "Spectrum", new[] { "#FF4F4F", "#FFD23F", "#4FFF7C", "#4FA8FF", "#B04FFF" }, 0, 500),

            // Basic skins (Shards).
            new CosmeticDefinition("skin_red", CosmeticSlot.Skin, "Red", new[] { "#FF3B3B" }, BasicPrice, 0),
            new CosmeticDefinition("skin_orange", CosmeticSlot.Skin, "Orange", new[] { "#FF8A2B" }, BasicPrice, 0),
            new CosmeticDefinition("skin_yellow", CosmeticSlot.Skin, "Yellow", new[] { "#FFE03B" }, BasicPrice, 0),
            new CosmeticDefinition("skin_green", CosmeticSlot.Skin, "Green", new[] { "#3BFF5A" }, BasicPrice, 0),
            new CosmeticDefinition("skin_blue", CosmeticSlot.Skin, "Blue", new[] { "#3B7BFF" }, BasicPrice, 0),
            new CosmeticDefinition("skin_purple", CosmeticSlot.Skin, "Purple", new[] { "#A64BFF" }, BasicPrice, 0),
            new CosmeticDefinition("skin_pink", CosmeticSlot.Skin, "Pink", new[] { "#FF5BC8" }, BasicPrice, 0),
            new CosmeticDefinition("skin_white", CosmeticSlot.Skin, "White", new[] { "#FFFFFF" }, BasicPrice, 0),

            // Basic trails (Shards, one color).
            new CosmeticDefinition("trail_red", CosmeticSlot.Trail, "Red", new[] { "#FF3B3B" }, BasicPrice, 0),
            new CosmeticDefinition("trail_orange", CosmeticSlot.Trail, "Orange", new[] { "#FF8A2B" }, BasicPrice, 0),
            new CosmeticDefinition("trail_yellow", CosmeticSlot.Trail, "Yellow", new[] { "#FFE03B" }, BasicPrice, 0),
            new CosmeticDefinition("trail_green", CosmeticSlot.Trail, "Green", new[] { "#3BFF5A" }, BasicPrice, 0),
            new CosmeticDefinition("trail_blue", CosmeticSlot.Trail, "Blue", new[] { "#3B7BFF" }, BasicPrice, 0),
            new CosmeticDefinition("trail_purple", CosmeticSlot.Trail, "Purple", new[] { "#A64BFF" }, BasicPrice, 0),
            new CosmeticDefinition("trail_pink", CosmeticSlot.Trail, "Pink", new[] { "#FF5BC8" }, BasicPrice, 0),
            new CosmeticDefinition("trail_white_basic", CosmeticSlot.Trail, "White", new[] { "#FFFFFF" }, BasicPrice, 0),

            // Unique skins (Prisms).
            new CosmeticDefinition("skin_fire", CosmeticSlot.Skin, "Fire", new[] { "#FF5A1F", "#FFC23B" }, 0, 250),
            new CosmeticDefinition("skin_gold", CosmeticSlot.Skin, "Gold", new[] { "#FFC83D" }, 0, 120),
            new CosmeticDefinition("skin_rose", CosmeticSlot.Skin, "Rose Gold", new[] { "#FFB3A7" }, 0, 120),
            new CosmeticDefinition("skin_mint", CosmeticSlot.Skin, "Mint", new[] { "#7DFFC9" }, 0, 60),
            new CosmeticDefinition("skin_plasma", CosmeticSlot.Skin, "Plasma", new[] { "#FF4FD8", "#4FA8FF" }, 0, 350),
            new CosmeticDefinition("skin_toxic", CosmeticSlot.Skin, "Toxic", new[] { "#B6FF3B", "#3BFF5A" }, 0, 200),

            // Multi-color trails (Prisms).
            new CosmeticDefinition("trail_fire", CosmeticSlot.Trail, "Fire", new[] { "#FFD23F", "#FF6A1F", "#FF2E2E" }, 0, 200),
            new CosmeticDefinition("trail_ice", CosmeticSlot.Trail, "Ice", new[] { "#FFFFFF", "#9BEFFF", "#3B7BFF" }, 0, 150),
            new CosmeticDefinition("trail_toxic", CosmeticSlot.Trail, "Toxic", new[] { "#B6FF3B", "#3BFF5A", "#00F0FF" }, 0, 150),
            new CosmeticDefinition("trail_plasma", CosmeticSlot.Trail, "Plasma", new[] { "#FF4FD8", "#9B7BFF", "#4FA8FF" }, 0, 300),
            new CosmeticDefinition("trail_gold", CosmeticSlot.Trail, "Gold Rush", new[] { "#FFF3B0", "#FFC83D", "#FF8A2B" }, 0, 250),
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

        /// <summary>A slot's items for display: free first, then Shard items, then Prism items, each by price.</summary>
        public static List<CosmeticDefinition> InSlot(CosmeticSlot slot)
        {
            var items = new List<CosmeticDefinition>();
            foreach (CosmeticDefinition item in All)
                if (item.slot == slot) items.Add(item);

            // Stable sort, so equal prices keep catalog order.
            var sorted = new List<CosmeticDefinition>();
            foreach (int tier in new[] { 0, 1, 2 })
            {
                var group = items.FindAll(item => Tier(item) == tier);
                for (int i = 1; i < group.Count; i++)
                {
                    CosmeticDefinition current = group[i];
                    int j = i - 1;
                    while (j >= 0 && Price(group[j]) > Price(current))
                    {
                        group[j + 1] = group[j];
                        j--;
                    }
                    group[j + 1] = current;
                }
                sorted.AddRange(group);
            }
            return sorted;
        }

        private static int Tier(CosmeticDefinition item)
        {
            return item.IsFree ? 0 : item.prisms > 0 ? 2 : 1;
        }

        private static int Price(CosmeticDefinition item)
        {
            return item.prisms > 0 ? item.prisms : item.shards;
        }
    }

}
