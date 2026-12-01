using System.Collections.Generic;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Sector layouts, plus generated waves for endless mode. Defined in code for
    /// now; they move to ScriptableObjects when level design starts in earnest.
    /// </summary>
    public static class SectorCatalog
    {
        private const string D = EnemyIds.Drifter;
        private const string T = EnemyIds.Dart;
        private const string S = EnemyIds.Splitter;
        private const string U = EnemyIds.Turret;
        private const string M = EnemyIds.Mine;
        private const string P = EnemyIds.Phantom;
        private const string H = EnemyIds.Mender;
        private const string V = EnemyIds.Hive;

        /// <summary>The standard run: every sector in order.</summary>
        public static List<SectorDefinition> StandardRun()
        {
            return new List<SectorDefinition> { Sector1(), Sector2(), Sector3() };
        }

        /// <summary>Sector 1: teaches the dash, then Darts, then Splitters, then the Prism.</summary>
        public static SectorDefinition Sector1()
        {
            return new SectorDefinition("sector_1", "Outskirts", BossIds.Prism, "#5A40E6",
                // Wave 1: just Drifters, in loose groups. Learn to chain.
                new WaveDefinition(20f,
                    new SpawnGroup(D, 6, 0f, 0.4f),
                    new SpawnGroup(D, 6, 5f, 0.3f),
                    new SpawnGroup(D, 8, 11f, 0.25f)),

                // Wave 2: first Darts mixed into Drifters.
                new WaveDefinition(25f,
                    new SpawnGroup(D, 8, 0f, 0.3f),
                    new SpawnGroup(T, 2, 4f, 2f),
                    new SpawnGroup(D, 10, 9f, 0.25f),
                    new SpawnGroup(T, 3, 14f, 1.5f)),

                // Wave 3: Splitters arrive.
                new WaveDefinition(28f,
                    new SpawnGroup(S, 3, 0f, 1.5f),
                    new SpawnGroup(D, 10, 3f, 0.3f),
                    new SpawnGroup(T, 3, 8f, 1.5f),
                    new SpawnGroup(S, 3, 13f, 1f),
                    new SpawnGroup(D, 10, 16f, 0.2f)),

                // Wave 4: everything at once.
                new WaveDefinition(32f,
                    new SpawnGroup(D, 14, 0f, 0.2f),
                    new SpawnGroup(T, 4, 3f, 1f),
                    new SpawnGroup(S, 4, 6f, 1.2f),
                    new SpawnGroup(D, 16, 12f, 0.15f),
                    new SpawnGroup(T, 5, 16f, 0.8f),
                    new SpawnGroup(S, 3, 20f, 0.8f)));
        }

        /// <summary>
        /// Sector 2: Turrets punish standing still, Spike Mines reward hitting them near
        /// crowds. Ends with the Serpent.
        /// </summary>
        public static SectorDefinition Sector2()
        {
            return new SectorDefinition("sector_2", "Reactor", BossIds.Serpent, "#2ED573",
                // Wave 1: Turrets introduced with Drifter cover.
                new WaveDefinition(24f,
                    new SpawnGroup(D, 10, 0f, 0.3f),
                    new SpawnGroup(U, 2, 3f, 2f),
                    new SpawnGroup(D, 12, 9f, 0.25f),
                    new SpawnGroup(T, 3, 13f, 1.5f)),

                // Wave 2: Spike Mines among crowds.
                new WaveDefinition(28f,
                    new SpawnGroup(M, 4, 0f, 0.8f),
                    new SpawnGroup(D, 14, 2f, 0.2f),
                    new SpawnGroup(U, 2, 8f, 2f),
                    new SpawnGroup(M, 3, 12f, 1f),
                    new SpawnGroup(D, 12, 14f, 0.2f)),

                // Wave 3: Splitters and Turrets together.
                new WaveDefinition(32f,
                    new SpawnGroup(S, 4, 0f, 1f),
                    new SpawnGroup(U, 3, 3f, 1.5f),
                    new SpawnGroup(D, 14, 6f, 0.2f),
                    new SpawnGroup(T, 4, 11f, 1f),
                    new SpawnGroup(M, 4, 15f, 0.8f),
                    new SpawnGroup(S, 3, 19f, 1f)),

                // Wave 4: everything.
                new WaveDefinition(36f,
                    new SpawnGroup(D, 18, 0f, 0.15f),
                    new SpawnGroup(U, 3, 2f, 1.2f),
                    new SpawnGroup(M, 5, 5f, 0.8f),
                    new SpawnGroup(T, 5, 9f, 0.9f),
                    new SpawnGroup(S, 4, 13f, 1f),
                    new SpawnGroup(D, 18, 17f, 0.15f),
                    new SpawnGroup(U, 2, 21f, 1f)));
        }

        /// <summary>
        /// Sector 3: Phantoms test timing, Menders undo damage, Hives flood the arena.
        /// Ends with the Core.
        /// </summary>
        public static SectorDefinition Sector3()
        {
            return new SectorDefinition("sector_3", "Core", BossIds.Core, "#3D7BFF",
                // Wave 1: Phantoms among Drifters.
                new WaveDefinition(26f,
                    new SpawnGroup(D, 12, 0f, 0.25f),
                    new SpawnGroup(P, 4, 3f, 1.2f),
                    new SpawnGroup(D, 14, 9f, 0.2f),
                    new SpawnGroup(P, 4, 14f, 1f),
                    new SpawnGroup(T, 3, 17f, 1.2f)),

                // Wave 2: Menders keeping Splitters and Turrets topped up.
                new WaveDefinition(30f,
                    new SpawnGroup(S, 4, 0f, 1f),
                    new SpawnGroup(H, 2, 2f, 3f),
                    new SpawnGroup(U, 3, 5f, 1.5f),
                    new SpawnGroup(D, 16, 8f, 0.2f),
                    new SpawnGroup(P, 4, 14f, 1f),
                    new SpawnGroup(M, 4, 18f, 0.8f)),

                // Wave 3: Hives.
                new WaveDefinition(34f,
                    new SpawnGroup(V, 2, 0f, 4f),
                    new SpawnGroup(D, 14, 2f, 0.2f),
                    new SpawnGroup(T, 4, 7f, 1f),
                    new SpawnGroup(H, 1, 10f, 1f),
                    new SpawnGroup(V, 1, 14f, 1f),
                    new SpawnGroup(P, 5, 17f, 0.8f),
                    new SpawnGroup(S, 3, 21f, 1f)),

                // Wave 4: everything.
                new WaveDefinition(40f,
                    new SpawnGroup(D, 20, 0f, 0.15f),
                    new SpawnGroup(P, 5, 3f, 0.8f),
                    new SpawnGroup(U, 3, 5f, 1.2f),
                    new SpawnGroup(H, 2, 8f, 3f),
                    new SpawnGroup(M, 5, 11f, 0.8f),
                    new SpawnGroup(V, 2, 14f, 4f),
                    new SpawnGroup(T, 5, 18f, 0.8f),
                    new SpawnGroup(S, 4, 22f, 1f),
                    new SpawnGroup(D, 20, 25f, 0.15f)));
        }

        /// <summary>
        /// A generated wave for endless mode. Gets denser and harder with each wave.
        /// </summary>
        public static WaveDefinition EndlessWave(int waveNumber, SeededRandom random)
        {
            float difficulty = 1f + waveNumber * 0.2f;
            var groups = new List<SpawnGroup>();
            float time = 0f;

            int groupCount = 4 + waveNumber / 2;
            for (int i = 0; i < groupCount; i++)
            {
                float roll = random.Value();
                string enemyId = roll < 0.55f ? D : roll < 0.8f ? T : S;
                int count = enemyId == D
                    ? random.Range(6, 10) + (int)(difficulty * 2f)
                    : random.Range(2, 4) + (int)(difficulty * 0.5f);
                float interval = enemyId == D ? 0.25f / difficulty + 0.08f : 1.2f / difficulty + 0.3f;

                groups.Add(new SpawnGroup(enemyId, count, time, interval));
                time += random.Range(3f, 5f) / difficulty + 1.5f;
            }

            return new WaveDefinition(25f + waveNumber, groups.ToArray());
        }
    }

}
