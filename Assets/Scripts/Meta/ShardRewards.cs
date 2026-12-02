using System.Collections.Generic;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// How many Shards a run earns, line by line for the end screen. Leftover Sparks
    /// convert too, so saving some is a real choice.
    /// </summary>
    public static class ShardRewards
    {
        public const int PointsPerShard = 1000;
        public const int ShardsPerWave = 4;
        public const int ShardsPerBoss = 40;
        public const int VictoryBonus = 100;
        public const int SparksPerShard = 5;

        public struct Line
        {
            public string label;
            public int shards;
        }

        /// <summary>Every source of Shards for a run, before the Shard Lens multiplier.</summary>
        public static List<Line> Breakdown(int score, int wavesCleared, int bossesDefeated, bool victory, int leftoverSparks)
        {
            var lines = new List<Line>
            {
                new Line { label = "Score", shards = Mathf.Max(0, score) / PointsPerShard },
                new Line { label = "Waves cleared", shards = Mathf.Max(0, wavesCleared) * ShardsPerWave },
                new Line { label = "Bosses defeated", shards = Mathf.Max(0, bossesDefeated) * ShardsPerBoss },
                new Line { label = "Leftover Sparks", shards = Mathf.Max(0, leftoverSparks) / SparksPerShard },
            };
            if (victory) lines.Add(new Line { label = "Run cleared", shards = VictoryBonus });
            return lines;
        }

        /// <summary>Total with the multiplier applied, rounded down.</summary>
        public static int Total(List<Line> lines, float multiplier)
        {
            int sum = 0;
            foreach (Line line in lines) sum += line.shards;
            return Mathf.FloorToInt(sum * Mathf.Max(0f, multiplier));
        }
    }

}
