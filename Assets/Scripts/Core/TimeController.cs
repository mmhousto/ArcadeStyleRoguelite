using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The only script that changes Time.timeScale. Combines aim slow motion, hit
    /// stop and pausing so they never fight over the value.
    /// </summary>
    public class TimeController : MonoBehaviour
    {
        private static TimeController _instance;

        public static TimeController Instance { get { return _instance; } }

        private const float BaseFixedDeltaTime = 0.02f;

        /// <summary>Multiplies game speed. Automated playtests run faster than real time.</summary>
        public static float speedMultiplier = 1f;

        /// <summary>
        /// Real seconds as the player feels them: unscaled time sped up by speedMultiplier, so
        /// focus, hit stop and the bot's aim keep the same pace against the game at any test speed.
        /// </summary>
        public static float PlayerDeltaTime { get { return Time.unscaledDeltaTime * Mathf.Max(0.1f, speedMultiplier); } }
        private const float HitStopScale = 0.02f;

        private float aimScale = 1f;
        private float hitStopTimer = 0f;
        private bool paused = false;

        public bool IsPaused { get { return paused; } }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(this.gameObject);
                return;
            }
            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance != this) return;

            _instance = null;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = BaseFixedDeltaTime;
        }

        private void Update()
        {
            // Hit stop counts down in real time, since game time is nearly frozen.
            if (hitStopTimer > 0f)
                hitStopTimer -= PlayerDeltaTime;

            Apply();
        }

        /// <summary>Sets the slow-motion scale used while aiming. 1 = normal speed.</summary>
        public void SetAimScale(float scale)
        {
            aimScale = Mathf.Clamp(scale, 0.01f, 1f);
            Apply();
        }

        /// <summary>Briefly freezes the game to make a hit land harder.</summary>
        public void HitStop(float seconds)
        {
            hitStopTimer = Mathf.Max(hitStopTimer, seconds);
            Apply();
        }

        public void SetPaused(bool isPaused)
        {
            paused = isPaused;
            Apply();
        }

        private void Apply()
        {
            float scale = aimScale;
            if (hitStopTimer > 0f) scale = Mathf.Min(scale, HitStopScale);
            if (paused) scale = 0f;

            Time.timeScale = scale * Mathf.Max(0.1f, speedMultiplier);
            // Keep physics steps smooth in slow motion. Sped-up tests keep the normal step,
            // so collisions behave the same as at 1x.
            Time.fixedDeltaTime = BaseFixedDeltaTime * Mathf.Clamp(scale, 0.05f, 1f);
        }
    }

}
