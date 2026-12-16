using System.Collections.Generic;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Sector 2 boss. A long chain of segments winding around the arena behind an armored
    /// head. Dash through body segments to break them off; once the body is gone, the head
    /// is exposed. It speeds up as it shrinks, spits orbs, and calls in minions at the end.
    /// </summary>
    public class SerpentBoss : MonoBehaviour, IBoss
    {

        #region Fields/Variables

        [Header("Serpent")]
        public int bodySegments = 16;
        [Tooltip("Dash hits to kill the exposed head. Other damage (Arc, explosions...) doesn't hurt it.")]
        public int headHits = 3;
        [Tooltip("Shield ring around the exposed head, like the Prism's. X = solid, - = gap.")]
        public string headShieldPattern = "XXX-XXX-";
        public float headShieldRadius = 2.2f;
        [Tooltip("Shield spin in degrees per second.")]
        public float headShieldSpeed = 80f;
        [Tooltip("Distance between segments along the path.")]
        public float spacing = 0.95f;
        public float introTime = 2f;
        [Tooltip("Seconds the Serpent can't be hurt when its phase changes.")]
        public float phaseChangeTime = 1.2f;
        [Tooltip("Seconds between head hits, so one dash can only land one.")]
        public float hitCooldown = 0.35f;

        [Header("Movement per phase")]
        public float[] speeds = { 4.5f, 6f, 7.5f };
        public float[] turnRates = { 110f, 140f, 170f };

        [Header("Attacks")]
        [Tooltip("Seconds between 3-orb spreads in phases 1, 2 and 3.")]
        public float[] spreadIntervals = { 4.5f, 3.2f, 3.2f };
        public float ringInterval = 3.5f;
        [Tooltip("Seconds between minion waves in phases 1, 2 and 3.")]
        public float[] minionIntervals = { 3.5f, 6f, 5f };
        [Tooltip("Most minions (not counting the Serpent) alive at once.")]
        public int maxMinions = 14;
        public int maxTurrets = 2;
        [Tooltip("Endless mode: more minions per wave and a higher cap. Set before Begin.")]
        public float minionScale = 1f;
        public float orbSpeed = 5.5f;

        // Health bar ticks where the phase changes: half the body gone (16/24), then the body gone (8/24).
        public static readonly float[] Thresholds = { 16f / 24f, 8f / 24f };

        /// <summary>Minions called in each wave, per phase. The mix gets nastier as the Serpent shrinks.</summary>
        private static readonly string[][] MinionWaves =
        {
            new[] { EnemyIds.Drifter, EnemyIds.Drifter, EnemyIds.Drifter, EnemyIds.Dart },
            new[] { EnemyIds.Drifter, EnemyIds.Drifter, EnemyIds.Mine, EnemyIds.Turret, EnemyIds.Dart },
            new[] { EnemyIds.Drifter, EnemyIds.Drifter, EnemyIds.Dart, EnemyIds.Mine, EnemyIds.Splitter },
        };

        public string DisplayName { get { return "SERPENT"; } }
        public bool IsAlive { get { return head != null && head.IsAlive; } }
        public bool IsInvulnerable { get { return introTimer > 0f || phaseChangeTimer > 0f; } }
        public float[] PhaseTicks { get { return Thresholds; } }
        public Vector2 Position { get { return head != null ? head.Position : (Vector2)transform.position; } }
        public int Phase { get; private set; }
        public int BodyCount { get { return body.Count; } }

        public float HealthFraction
        {
            get { return SerpentRules.HealthFraction(body.Count, bodySegments, head != null ? Mathf.Max(0f, head.Health) : 0f, headHits); }
        }

        /// <summary>The spinning ring around the exposed head (phase 3).</summary>
        public RotatingShield HeadShield { get; private set; }
        public bool HeadShieldUp { get { return IsAlive && body.Count == 0; } }

        private SerpentSegment head;
        private readonly List<LineRenderer> shieldArcs = new List<LineRenderer>();
        private readonly List<SerpentSegment> body = new List<SerpentSegment>();
        // Head positions, newest first; segments sit at fixed distances along it.
        private readonly List<Vector2> trail = new List<Vector2>();
        private const float TrailStep = 0.1f;

        private Vector2 heading = Vector2.left;
        private Vector2 target;
        private float retargetTimer;
        private float wiggleTime;
        private float introTimer;
        private float phaseChangeTimer;
        private bool wasInvulnerable;
        private readonly List<float> recentBreaks = new List<float>();
        private float hitCooldownTimer;
        private float spreadTimer, ringTimer, minionTimer;

        #endregion


        #region MonoBehaviour Methods

        private void OnEnable()
        {
            Enemy.enemyKilled += OnSegmentKilled;
        }

        private void OnDisable()
        {
            Enemy.enemyKilled -= OnSegmentKilled;
            BossEvents.Forget(this);
        }

        private void Update()
        {
            if (!IsAlive) return;

            float dt = Time.deltaTime;
            if (hitCooldownTimer > 0f) hitCooldownTimer -= dt;
            if (introTimer > 0f) introTimer -= dt;
            if (phaseChangeTimer > 0f) phaseChangeTimer -= dt;

            CheckPhase();
            RefreshColorsIfNeeded();
            MoveHead(dt);
            PlaceSegments();
            UpdateHeadShield(dt);

            if (introTimer <= 0f)
                UpdateAttacks(dt);
        }

        #endregion


        #region Public Methods

        /// <summary>Builds the chain entering from start, heading inward, and starts the fight.</summary>
        public void Begin(Vector2 start)
        {
            heading = (-start).sqrMagnitude > 0.01f ? (-start).normalized : Vector2.left;
            head = SerpentSegment.Create(this, true, headHits);
            HeadShield = new RotatingShield(headShieldRadius, RotatingShield.Pattern(headShieldPattern));
            head.transform.position = start;

            // Lay the trail out straight behind the head so the body starts in a line.
            int points = Mathf.CeilToInt((bodySegments + 2) * spacing / TrailStep) + 2;
            for (int i = 0; i < points; i++)
                trail.Add(Arena.Clamp(start - heading * i * TrailStep, 0.5f));

            for (int i = 0; i < bodySegments; i++)
                body.Add(SerpentSegment.Create(this, false, 1f));

            PlaceSegments();
            introTimer = introTime;
            spreadTimer = spreadIntervals[0];
            ringTimer = ringInterval;
            // First minions arrive right after the intro.
            minionTimer = introTime + 0.5f;
            PickTarget();

            BossEvents.RaiseAppeared(this);
            GameAudio.Play(GameAudio.SerpentRoar, 0.9f, 0f);
        }

        /// <summary>
        /// Damage a body segment takes. Blocked during phase changes, below the current phase's
        /// floor, and once a burst has already broken SerpentRules.BurstCap segments.
        /// </summary>
        public float BodyDamage(float amount)
        {
            if (IsInvulnerable) return 0f;

            float now = Time.time;
            recentBreaks.RemoveAll(t => now - t > SerpentRules.BurstWindow);
            if (!SerpentRules.CanBreakSegment(body.Count, Phase, bodySegments, recentBreaks.Count)) return 0f;

            // Body segments have 1 health, so any damage breaks one.
            recentBreaks.Add(now);
            return amount;
        }

        /// <summary>
        /// Damage the exposed head takes: exactly one hit per dash, whatever the dash damage, so
        /// it always takes headHits dashes. Arc, explosions and other effects don't hurt it.
        /// </summary>
        public float HeadDamage(float amount, DamageSource source)
        {
            if (source != DamageSource.Dash || hitCooldownTimer > 0f) return 0f;
            hitCooldownTimer = hitCooldown;
            return 1f;
        }

        #endregion


        #region Private Methods

        private void CheckPhase()
        {
            int target = SerpentRules.PhaseFor(body.Count, bodySegments);
            if (target <= Phase) return;

            Phase = target;
            phaseChangeTimer = phaseChangeTime;
            recentBreaks.Clear();
            head.RefreshColor();
            EffectSpawner.Shockwave(head.Position, 3f);
            ScreenShake.Add(0.5f);
            BossEvents.RaisePhaseChanged(Phase + 1);
            GameAudio.Play(GameAudio.SerpentRoar, 0.8f, 0f);
        }

        /// <summary>Segments glow white while the Serpent can't be hurt (intro, phase change).</summary>
        private void RefreshColorsIfNeeded()
        {
            bool invulnerable = IsInvulnerable;
            if (invulnerable == wasInvulnerable) return;

            wasInvulnerable = invulnerable;
            head.RefreshColor();
            foreach (SerpentSegment segment in body)
                segment.RefreshColor();
        }

        private void MoveHead(float dt)
        {
            int phase = Mathf.Clamp(Phase, 0, speeds.Length - 1);
            float speed = speeds[phase] * (introTimer > 0f ? 0.6f : 1f);

            retargetTimer -= dt;
            if (retargetTimer <= 0f || (target - head.Position).sqrMagnitude < 2f)
                PickTarget();

            // Turn toward the target, with a slither.
            wiggleTime += dt;
            Vector2 desired = (target - head.Position).normalized;
            float wiggle = Mathf.Sin(wiggleTime * 3f) * 35f;
            desired = Rotate(desired, wiggle);
            heading = RotateTowards(heading, desired, turnRates[phase] * dt).normalized;

            // Steer away from walls.
            Rect bounds = Arena.Bounds;
            Vector2 next = head.Position + heading * speed * dt;
            if (next.x < bounds.xMin + 1.2f || next.x > bounds.xMax - 1.2f) heading.x = -heading.x;
            if (next.y < bounds.yMin + 1.2f || next.y > bounds.yMax - 1.2f) heading.y = -heading.y;

            head.transform.position = Arena.Clamp(head.Position + heading * speed * dt, head.Radius);
            head.FaceDirection(heading);

            // Record the path for the body to follow.
            if (trail.Count == 0 || (trail[0] - head.Position).sqrMagnitude >= TrailStep * TrailStep)
            {
                trail.Insert(0, head.Position);
                int keep = Mathf.CeilToInt((body.Count + 2) * spacing / TrailStep) + 4;
                if (trail.Count > keep) trail.RemoveRange(keep, trail.Count - keep);
            }
        }

        /// <summary>Puts each body segment at its distance along the trail.</summary>
        private void PlaceSegments()
        {
            float travelled = 0f;
            int segment = 0;
            float nextAt = spacing;

            for (int i = 1; i < trail.Count && segment < body.Count; i++)
            {
                float step = (trail[i] - trail[i - 1]).magnitude;
                while (segment < body.Count && travelled + step >= nextAt)
                {
                    float t = step > 0.0001f ? (nextAt - travelled) / step : 0f;
                    Vector2 position = Vector2.Lerp(trail[i - 1], trail[i], t);
                    body[segment].transform.position = position;
                    body[segment].FaceDirection(trail[i - 1] - trail[i]);
                    segment++;
                    nextAt += spacing;
                }
                travelled += step;
            }

            // Not enough trail yet: stack the rest at the end.
            for (; segment < body.Count; segment++)
                body[segment].transform.position = trail[trail.Count - 1];
        }

        private void PickTarget()
        {
            retargetTimer = Random.Range(2.5f, 4f);
            CometController comet = CometController.Instance;

            // Later phases hunt the comet more often.
            float huntChance = Phase == 0 ? 0.25f : Phase == 1 ? 0.5f : 0.7f;
            if (comet != null && Random.value < huntChance)
                target = comet.Position;
            else
                target = Arena.RandomPoint(new SeededRandom(Random.Range(1, 99999)), 2.5f);
        }

        private void UpdateAttacks(float dt)
        {
            CometController comet = CometController.Instance;
            Vector2 toComet = comet != null ? comet.Position - head.Position : heading;
            Vector2 aim = toComet.sqrMagnitude > 0.01f ? toComet.normalized : heading;
            int phase = Mathf.Clamp(Phase, 0, 2);

            // Orb spreads from the start, faster once it's lost half its body.
            spreadTimer -= dt;
            if (spreadTimer <= 0f)
            {
                spreadTimer = spreadIntervals[Mathf.Min(phase, spreadIntervals.Length - 1)];
                for (int i = -1; i <= 1; i++)
                    EnemyProjectiles.Fire(head.Position, Rotate(aim, i * 18f) * orbSpeed);
                GameAudio.Play(GameAudio.OrbFire, 0.6f);
            }

            if (phase >= 2)
            {
                ringTimer -= dt;
                if (ringTimer <= 0f)
                {
                    ringTimer = ringInterval;
                    EnemyProjectiles.FireRing(head.Position, 8, orbSpeed * 0.8f, Random.Range(0f, 45f));
                }
            }

            // Minions in every phase.
            minionTimer -= dt;
            if (minionTimer <= 0f && WaveDirector.Instance != null)
            {
                minionTimer = minionIntervals[Mathf.Min(phase, minionIntervals.Length - 1)];
                SpawnMinions(MinionWaves[phase]);
            }
        }

        private void SpawnMinions(string[] wave)
        {
            int cap = EndlessBossRules.ScaleCap(maxMinions, minionScale, PrototypeTuning.Instance.maxAliveEnemies);
            int minions = 0, turrets = 0;
            foreach (Enemy enemy in Enemy.Active)
            {
                if (enemy.IsBossPart || !enemy.IsAlive) continue;
                minions++;
                if (enemy.enemyId == EnemyIds.Turret) turrets++;
            }

            foreach (string enemyId in EndlessBossRules.ScaleMinions(wave, minionScale))
            {
                if (minions >= cap) return;
                if (enemyId == EnemyIds.Turret)
                {
                    // Turrets don't move, so too many of them would wall off the arena.
                    if (turrets >= maxTurrets) continue;
                    turrets++;
                }
                WaveDirector.Instance.SpawnWithWarning(enemyId);
                minions++;
            }
        }

        private void OnSegmentKilled(Enemy enemy)
        {
            if (!(enemy is SerpentSegment segment) || segment.Serpent != this) return;

            if (segment.IsHead)
            {
                Defeated();
                return;
            }

            body.Remove(segment);
            if (body.Count == 0)
            {
                // Head exposed: it raises a spinning shield ring.
                head.RefreshColor();
                EffectSpawner.Shockwave(head.Position, 2.5f);
                BuildShieldArcs();
            }
        }

        private void UpdateHeadShield(float dt)
        {
            if (!HeadShieldUp || HeadShield == null) return;

            HeadShield.Rotation += headShieldSpeed * dt;
            // The arcs are children of the head (which never rotates itself), so they follow it.
            Color color = IsInvulnerable ? NeonColors.WithAlpha(NeonColors.White, 0.6f) : NeonColors.Enemy;
            foreach (LineRenderer arc in shieldArcs)
            {
                arc.transform.localRotation = Quaternion.Euler(0f, 0f, HeadShield.Rotation);
                ShapeFactory.SetColor(arc, color);
            }
        }

        private void BuildShieldArcs()
        {
            foreach (LineRenderer arc in shieldArcs)
                if (arc != null) Destroy(arc.gameObject);
            shieldArcs.Clear();

            float segmentAngle = HeadShield.SegmentAngle;
            for (int i = 0; i < HeadShield.Segments.Length; i++)
            {
                if (!HeadShield.Segments[i]) continue;

                var points = new Vector2[9];
                for (int p = 0; p < points.Length; p++)
                {
                    float angle = (i * segmentAngle + segmentAngle * p / (points.Length - 1)) * Mathf.Deg2Rad;
                    points[p] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * headShieldRadius;
                }

                LineRenderer arc = ShapeFactory.CreateLine(head.transform, "Head Shield", NeonColors.Enemy, 0.16f, 6);
                ShapeFactory.SetPoints(arc, points);
                shieldArcs.Add(arc);
            }
        }

        private void Defeated()
        {
            EnemyProjectiles.ClearAll();

            // Explosions down the length of the trail for the finale.
            for (int i = 0; i < trail.Count; i += Mathf.Max(1, trail.Count / 8))
                EffectSpawner.Kill(trail[i], i % 2 == 0 ? NeonColors.Enemy : NeonColors.White);
            EffectSpawner.Shockwave(head.Position, 6f);
            ScreenShake.Add(1f);
            if (TimeController.Instance != null) TimeController.Instance.HitStop(0.5f);

            BossEvents.RaiseDefeated(this);
            Destroy(this.gameObject, 0.1f);
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private static Vector2 RotateTowards(Vector2 from, Vector2 to, float maxDegrees)
        {
            float angle = Vector2.SignedAngle(from, to);
            return Rotate(from, Mathf.Clamp(angle, -maxDegrees, maxDegrees));
        }

        #endregion

    }

}
