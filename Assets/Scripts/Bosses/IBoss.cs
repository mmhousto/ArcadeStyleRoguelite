using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// What the HUD, audio, tutorial and bot need to know about whichever boss is up.
    /// </summary>
    public interface IBoss
    {
        string DisplayName { get; }
        bool IsAlive { get; }
        bool IsInvulnerable { get; }
        float HealthFraction { get; }
        /// <summary>0-based phase.</summary>
        int Phase { get; }
        /// <summary>Health fractions where the phase changes, for the ticks on the health bar.</summary>
        float[] PhaseTicks { get; }
        Vector2 Position { get; }
    }

}
