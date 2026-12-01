using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The Core's numbers per phase (0, 1, 2): more nodes, shorter exposed windows,
    /// faster pulses, and a smaller arena each time.
    /// </summary>
    public static class CoreRules
    {
        private static readonly int[] NodeCounts = { 4, 5, 6 };
        private static readonly float[] ArenaScales = { 1f, 0.86f, 0.74f };
        private static readonly float[] ExposedTimes = { 7f, 6f, 5f };
        private static readonly float[] PulseIntervals = { 5f, 4f, 3.2f };
        private static readonly float[] OrbitSpeeds = { 40f, 55f, 70f };

        public static int NodeCount(int phase) { return NodeCounts[Clamp(phase)]; }
        public static float ExposedTime(int phase) { return ExposedTimes[Clamp(phase)]; }
        public static float PulseInterval(int phase) { return PulseIntervals[Clamp(phase)]; }
        public static float OrbitSpeed(int phase) { return OrbitSpeeds[Clamp(phase)]; }

        /// <summary>Arena size for a phase, shrinking from the size it was built at.</summary>
        public static Vector2 ArenaSize(int phase, Vector2 original)
        {
            return original * ArenaScales[Clamp(phase)];
        }

        private static int Clamp(int phase)
        {
            return phase < 0 ? 0 : phase > 2 ? 2 : phase;
        }
    }

}
