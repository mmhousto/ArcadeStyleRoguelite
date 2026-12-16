using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Endless mode bosses: one after every few waves, cycling Prism, Serpent, Core, each
    /// with more health and more minions than the last.
    /// </summary>
    public static class EndlessBossRules
    {
        /// <summary>Endless waves cleared between bosses.</summary>
        public const int WavesBetweenBosses = 4;

        /// <summary>Extra boss health per endless boss, as a fraction of the base.</summary>
        public const float HealthStep = 0.25f;

        /// <summary>Extra minions per endless boss, as a fraction of the base.</summary>
        public const float MinionStep = 0.25f;

        private static readonly string[] Order = { BossIds.Prism, BossIds.Serpent, BossIds.Core };

        /// <summary>True if clearing this endless wave (1-based) brings in a boss.</summary>
        public static bool IsBossAfter(int endlessWave)
        {
            return endlessWave > 0 && endlessWave % WavesBetweenBosses == 0;
        }

        /// <summary>Which boss is the nth endless boss (1-based).</summary>
        public static string BossFor(int bossNumber)
        {
            if (bossNumber < 1) bossNumber = 1;
            return Order[(bossNumber - 1) % Order.Length];
        }

        /// <summary>Health multiplier for the nth endless boss: tougher than the sector fight from the first.</summary>
        public static float HealthScale(int bossNumber)
        {
            return 1f + HealthStep * (bossNumber < 1 ? 1 : bossNumber);
        }

        /// <summary>Minion multiplier for the nth endless boss.</summary>
        public static float MinionScale(int bossNumber)
        {
            return 1f + MinionStep * (bossNumber < 1 ? 1 : bossNumber);
        }

        /// <summary>
        /// A boss minion wave grown by scale: the list repeats from the start until it has
        /// round(length * scale) entries. A scale of 1 or less returns it unchanged.
        /// </summary>
        public static string[] ScaleMinions(string[] wave, float scale)
        {
            if (wave == null || wave.Length == 0 || scale <= 1f) return wave;

            int count = (int)System.Math.Round(wave.Length * scale);
            var scaled = new List<string>(count);
            for (int i = 0; i < count; i++)
                scaled.Add(wave[i % wave.Length]);
            return scaled.ToArray();
        }

        /// <summary>A minion cap grown by scale, never above the arena's limit.</summary>
        public static int ScaleCap(int cap, float scale, int limit)
        {
            int scaled = (int)System.Math.Round(cap * (scale < 1f ? 1f : scale));
            return scaled > limit ? limit : scaled;
        }
    }

}
