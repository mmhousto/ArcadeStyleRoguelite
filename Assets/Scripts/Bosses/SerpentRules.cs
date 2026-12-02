namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Rules that stop the Serpent being skipped through: phase is set by how much body is
    /// left, a phase can't be cut short in one burst, and only so many segments break at once.
    /// </summary>
    public static class SerpentRules
    {
        /// <summary>Most body segments that can break within one BurstWindow, from any source.</summary>
        public const int BurstCap = 4;

        /// <summary>Seconds a burst lasts for BurstCap.</summary>
        public const float BurstWindow = 0.75f;

        /// <summary>
        /// Health bar fill: the body is the first two thirds, the head the last third, so the
        /// phase ticks sit at 2/3 (half the body gone) and 1/3 (head exposed).
        /// </summary>
        public static float HealthFraction(int bodyLeft, int bodySegments, float headLeft, float headMax)
        {
            float bodyPart = bodySegments > 0 ? (float)bodyLeft / bodySegments : 0f;
            float headPart = headMax > 0f ? headLeft / headMax : 0f;
            float fraction = bodyPart * (2f / 3f) + headPart * (1f / 3f);
            return fraction < 0f ? 0f : fraction > 1f ? 1f : fraction;
        }

        /// <summary>0 while more than half the body is left, 1 while any is left, 2 once the head is exposed.</summary>
        public static int PhaseFor(int bodyLeft, int bodySegments)
        {
            if (bodyLeft > bodySegments / 2) return 0;
            if (bodyLeft > 0) return 1;
            return 2;
        }

        /// <summary>Body segments that must remain until the phase changes: half in phase 0, none after.</summary>
        public static int BodyFloor(int phase, int bodySegments)
        {
            return phase == 0 ? bodySegments / 2 : 0;
        }

        /// <summary>Can another body segment break right now?</summary>
        public static bool CanBreakSegment(int bodyLeft, int phase, int bodySegments, int recentBreaks)
        {
            if (recentBreaks >= BurstCap) return false;
            return bodyLeft > BodyFloor(phase, bodySegments);
        }
    }

}
