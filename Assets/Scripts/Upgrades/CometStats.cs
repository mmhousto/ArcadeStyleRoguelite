namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The comet's numbers for the current run: tuning values plus every upgrade
    /// taken. Rebuilt whenever an upgrade is added.
    /// </summary>
    public class CometStats
    {
        // Dash
        public float dashDistance;
        public float dashSpeed;
        public float dashDamage;
        public int wallBounces;
        /// <summary>Times per dash a kill can redirect the comet at the next enemy.</summary>
        public int killRedirects;

        // Energy and focus
        public float maxCharges;
        public float killRefund;
        public float secondsPerCharge;
        public float focusSeconds;

        // Defense
        public int maxShields;
        /// <summary>Invulnerable time after a dash ends. 0 = only the normal grace period.</summary>
        public float phaseSeconds;

        // Effects. 0 means the effect is off.
        public float shockwaveRadius;
        /// <summary>Damage a landing shockwave deals (Meteor raises it).</summary>
        public float shockwaveDamage;
        /// <summary>Radius of a shockwave released on each wall bounce (Inferno Web). 0 = off.</summary>
        public float bounceShockwaveRadius;
        public float trailSeconds;
        public int chainTargets;
        public float chainRange;
        public int shatterFragments;
        /// <summary>Lightning nova every this many combo kills. 0 = off.</summary>
        public int overloadEvery;
        /// <summary>Friendly mines dropped per dash (Mine Layer).</summary>
        public int minesPerDash;

        // Economy
        public float sparkMultiplier;
        /// <summary>Distance Sparks start flying to the comet.</summary>
        public float pickupRadius;

        /// <summary>Hits absorbed per wave without losing a shield (Barrier).</summary>
        public int barrierCharges;

        /// <summary>Radius enemies are pulled in from when a dash ends (Void comet). 0 = off.</summary>
        public float landingPullRadius;

        /// <summary>Base stats from tuning, before upgrades.</summary>
        public static CometStats FromTuning(PrototypeTuning tuning)
        {
            return new CometStats
            {
                dashDistance = tuning.dashDistance,
                dashSpeed = tuning.dashSpeed,
                dashDamage = tuning.dashDamage,
                wallBounces = tuning.bounceOffWalls ? tuning.maxWallBounces : 0,
                killRedirects = 0,
                maxCharges = tuning.maxCharges,
                killRefund = tuning.killRefund,
                secondsPerCharge = tuning.secondsPerCharge,
                focusSeconds = tuning.focusSeconds,
                maxShields = tuning.maxShields,
                phaseSeconds = 0f,
                shockwaveRadius = 0f,
                shockwaveDamage = 1f,
                bounceShockwaveRadius = 0f,
                trailSeconds = 0f,
                chainTargets = 0,
                chainRange = 4.5f,
                shatterFragments = 0,
                overloadEvery = 0,
                minesPerDash = 0,
                sparkMultiplier = 1f,
                pickupRadius = 2.6f,
                barrierCharges = 0,
                landingPullRadius = 0f,
            };
        }

        /// <summary>Base stats with every owned upgrade applied.</summary>
        public static CometStats Build(PrototypeTuning tuning, UpgradeInventory inventory)
        {
            return Build(tuning, inventory, null, null);
        }

        /// <summary>
        /// Base stats, then the comet's passive and the Lab, then every owned upgrade, so
        /// upgrades that multiply (Overdrive) also scale the comet's changes.
        /// </summary>
        public static CometStats Build(PrototypeTuning tuning, UpgradeInventory inventory, CometDefinition comet, MetaStats meta)
        {
            CometStats stats = FromTuning(tuning);
            if (inventory != null)
            {
                foreach (string id in inventory.OwnedIds)
                {
                    UpgradeDefinition upgrade = UpgradeCatalog.Get(id);
                    if (upgrade != null)
                        upgrade.apply(stats, inventory.GetStacks(id));
                }
            }

            // After upgrades, because some upgrades set a stat outright (Plasma Trail sets the
            // trail time) and would wipe out a passive applied earlier.
            comet?.passive?.Invoke(stats);
            meta?.ApplyTo(stats);
            if (stats.maxShields < 1) stats.maxShields = 1;
            return stats;
        }
    }

}
