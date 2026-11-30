using System;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The current boss and boss events, shared by every boss so the HUD, audio,
    /// tutorial and bot don't need to know which boss is up.
    /// </summary>
    public static class BossEvents
    {
        /// <summary>The boss being fought, or null.</summary>
        public static IBoss Current { get; private set; }

        public static event Action<IBoss> bossAppeared;

        /// <summary>Raised with the new phase number (1-based).</summary>
        public static event Action<int> phaseChanged;

        public static event Action bossDefeated;

        public static void RaiseAppeared(IBoss boss)
        {
            Current = boss;
            bossAppeared?.Invoke(boss);
        }

        public static void RaisePhaseChanged(int phase)
        {
            phaseChanged?.Invoke(phase);
        }

        public static void RaiseDefeated(IBoss boss)
        {
            bossDefeated?.Invoke();
            if (Current == boss) Current = null;
        }

        /// <summary>Forgets a boss that was removed without being defeated (e.g. scene reload).</summary>
        public static void Forget(IBoss boss)
        {
            if (Current == boss) Current = null;
        }
    }

}
