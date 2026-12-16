using System.Collections.Generic;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The final boss (Sector 3). A huge core in the middle of the arena, armored while its
    /// orbiting nodes live. Destroy every node to expose it for a few seconds, then ricochet
    /// off it to deal damage before the nodes return. It sends out shockwave rings that hurt
    /// a stopped comet, calls in minions, and shrinks the arena at each phase.
    /// </summary>
    public class CoreBoss : Enemy, IDashObstacle, IBoss
    {

        #region Fields/Variables

        [Header("Core")]
        public float bossHealth = 30f;
        public float coreRadius = 2f;
        public float orbitRadius = 4.4f;
        public float introTime = 2f;
        public float phaseChangeTime = 1.6f;
        public float hitCooldown = 0.2f;

        [Header("Rings")]
        public float ringTelegraph = 0.8f;
        public float ringSpeed = 7f;
        [Tooltip("Half the ring's thickness for hits, on top of the comet's radius.")]
        public float ringBand = 0.3f;

        [Header("Minions")]
        public float minionInterval = 7f;
        public int maxMinions = 12;
        [Tooltip("Endless mode: more minions per wave and a higher cap. Set before Begin.")]
        public float minionScale = 1f;

        public static readonly float[] Thresholds = { 0.66f, 0.33f };

        private static readonly string[][] MinionWaves =
        {
            new[] { EnemyIds.Drifter, EnemyIds.Drifter, EnemyIds.Drifter, EnemyIds.Phantom },
            new[] { EnemyIds.Drifter, EnemyIds.Drifter, EnemyIds.Phantom, EnemyIds.Mender, EnemyIds.Dart },
            new[] { EnemyIds.Drifter, EnemyIds.Phantom, EnemyIds.Phantom, EnemyIds.Mine, EnemyIds.Dart },
        };

        public string DisplayName { get { return "THE CORE"; } }
        public float[] PhaseTicks { get { return Thresholds; } }
        public int Phase { get; private set; }
        public float HealthFraction { get { return Mathf.Clamp01(Health / maxHealth); } }
        public bool IsInvulnerable { get { return introTimer > 0f || phaseChangeTimer > 0f; } }
        public override bool IsBossPart { get { return true; } }

        /// <summary>True while any node lives (or the exposed window is over): hits just bounce off.</summary>
        public bool IsArmored { get { return nodes.Count > 0; } }

        /// <summary>Seconds left in the exposed window (0 while armored).</summary>
        public float ExposedTimeLeft { get { return IsArmored ? 0f : exposedTimer; } }

        /// <summary>Radii of the shockwave rings in flight, for the bot.</summary>
        public IReadOnlyList<float> RingRadii { get { return ringRadii; } }
        public float RingSpeed { get { return ringSpeed; } }

        public static CoreBoss Current { get; private set; }

        private class Ring
        {
            public LineRenderer line;
            public float radius;
            public bool hit;
        }

        private readonly List<CoreNode> nodes = new List<CoreNode>();
        private readonly List<Ring> rings = new List<Ring>();
        private readonly List<float> ringRadii = new List<float>();
        private NeonShape inner;
        private LineRenderer orbitLine;
        private float introTimer, phaseChangeTimer, hitCooldownTimer;
        private float exposedTimer;
        private float orbitAngle;
        private float pulseTimer, telegraphTimer;
        private float minionTimer;

        #endregion


        #region MonoBehaviour Methods

        protected override void OnEnable()
        {
            base.OnEnable();
            DashObstacles.Register(this);
            Current = this;
            Enemy.enemyKilled += OnEnemyKilled;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            DashObstacles.Unregister(this);
            Enemy.enemyKilled -= OnEnemyKilled;
            if (Current == this) Current = null;
            BossEvents.Forget(this);
        }

        #endregion


        #region Public Methods

        /// <summary>Starts the fight in the middle of the arena.</summary>
        public void Begin()
        {
            OnSpawned();
            Phase = 0;
            introTimer = introTime;
            pulseTimer = CoreRules.PulseInterval(0) + introTime;
            minionTimer = introTime + 2f;

            // Never appear on top of the comet.
            CometController comet = CometController.Instance;
            if (comet != null)
            {
                Vector2 away = comet.Position - Position;
                float clear = orbitRadius + 2f;
                if (away.magnitude < clear)
                    comet.PushTo(Position + (away.sqrMagnitude > 0.01f ? away.normalized : Vector2.left) * clear);
            }

            SpawnNodes();
            BossEvents.RaiseAppeared(this);
            GameAudio.Play(GameAudio.CorePulse, 1f, 0f);
        }

        public bool TryDeflect(Vector2 start, Vector2 end, float cometRadius, out Vector2 hitPoint, out Vector2 normal, out bool isDashHit)
        {
            hitPoint = end;
            normal = Vector2.zero;
            isDashHit = false;
            if (!IsAlive) return false;

            // Always a bumper; once exposed, bumping it also hurts it.
            if (!Geometry2D.BounceOffCircle(Position, coreRadius, start, end, cometRadius, out hitPoint, out normal)) return false;
            isDashHit = !IsArmored && !IsInvulnerable;
            return true;
        }

        public override void ApplyKnockback(Vector2 velocity, float stunSeconds)
        {
        }

        #endregion


        #region Enemy Overrides

        protected override void BuildVisuals()
        {
            enemyId = BossIds.Core;
            maxHealth = bossHealth;
            radius = coreRadius;
            points = 8000;
            sparkValue = 40;

            outline = NeonShape.Create(transform, "core", coreRadius * 1.05f, ShapeFactory.Circle(coreRadius, 32), NeonColors.White, 6, 0.16f);
            inner = NeonShape.Create(transform, "prism_inner", coreRadius * 0.5f, ShapeFactory.Triangle(coreRadius * 0.5f), NeonColors.White, 7, 0.1f);

            orbitLine = ShapeFactory.CreatePolygon(transform, "Orbit", ShapeFactory.Circle(orbitRadius, 48), NeonColors.WithAlpha(NeonColors.Enemy, 0.15f), 0.04f, 2);
        }

        protected override Color BaseColor()
        {
            if (IsInvulnerable || IsArmored) return NeonColors.White;
            return NeonColors.Enemy;
        }

        protected override float AdjustDamage(float amount, DamageSource source)
        {
            if (IsInvulnerable || IsArmored || hitCooldownTimer > 0f) return 0f;

            hitCooldownTimer = hitCooldown;
            float damage = amount * BossRules.DamageMultiplier(source);

            // Never skip a phase in one hit.
            if (Phase < Thresholds.Length)
            {
                float floor = Thresholds[Phase] * maxHealth;
                if (Health > floor && Health - damage < floor)
                    damage = Health - floor;
            }
            return damage;
        }

        protected override void Tick(float deltaTime)
        {
            if (hitCooldownTimer > 0f) hitCooldownTimer -= deltaTime;
            if (introTimer > 0f) introTimer -= deltaTime;
            if (phaseChangeTimer > 0f)
            {
                phaseChangeTimer -= deltaTime;
                if (phaseChangeTimer <= 0f) SpawnNodes();
            }

            transform.position = Vector2.zero;
            CheckPhase();
            UpdateNodes(deltaTime);
            UpdateExposure(deltaTime);
            UpdateRings(deltaTime);
            PushCometOutOfCore();

            if (introTimer <= 0f && phaseChangeTimer <= 0f)
                UpdateMinions(deltaTime);

            UpdateVisuals(deltaTime);
        }

        protected override void OnDied()
        {
            foreach (CoreNode node in new List<CoreNode>(nodes))
                if (node != null) Destroy(node.gameObject);
            nodes.Clear();
            ClearRings();
            EnemyProjectiles.ClearAll();

            for (int i = 0; i < 8; i++)
                EffectSpawner.Kill(Position + Random.insideUnitCircle * coreRadius * 2f, i % 2 == 0 ? NeonColors.Enemy : NeonColors.White);
            EffectSpawner.Shockwave(Position, 9f);
            ScreenShake.Add(1f);
            if (TimeController.Instance != null) TimeController.Instance.HitStop(0.6f);

            // The arena opens back up for the victory lap.
            Arena.ResizeTo(Arena.OriginalSize, 1.5f);
            BossEvents.RaiseDefeated(this);
        }

        #endregion


        #region Private Methods

        private void CheckPhase()
        {
            int target = BossRules.PhaseFor(HealthFraction - 0.0001f, Thresholds);
            if (target <= Phase) return;

            Phase = target;
            phaseChangeTimer = phaseChangeTime;
            exposedTimer = 0f;
            ClearRings();
            EnemyProjectiles.ClearAll();
            pulseTimer = CoreRules.PulseInterval(Phase) + phaseChangeTime;

            Arena.ResizeTo(CoreRules.ArenaSize(Phase, Arena.OriginalSize), phaseChangeTime);
            EffectSpawner.Shockwave(Position, 6f);
            ScreenShake.Add(0.7f);
            GameAudio.Play(GameAudio.ArenaShrink, 0.9f, 0f);
            outline.SetColor(BaseColor());
            BossEvents.RaisePhaseChanged(Phase + 1);
        }

        private void SpawnNodes()
        {
            if (!IsAlive) return;
            int count = CoreRules.NodeCount(Phase);
            for (int i = 0; i < count; i++)
                nodes.Add(CoreNode.Create(this, i));
            UpdateNodes(0f);
            outline.SetColor(BaseColor());
        }

        private void UpdateNodes(float deltaTime)
        {
            orbitAngle += CoreRules.OrbitSpeed(Phase) * deltaTime;
            for (int i = 0; i < nodes.Count; i++)
            {
                float angle = (orbitAngle + i * 360f / nodes.Count) * Mathf.Deg2Rad;
                nodes[i].transform.position = Position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * orbitRadius;
            }
        }

        /// <summary>Exposed window: counts down once the last node dies, then the nodes return.</summary>
        private void UpdateExposure(float deltaTime)
        {
            if (IsArmored || phaseChangeTimer > 0f || introTimer > 0f) return;

            exposedTimer -= deltaTime;
            if (exposedTimer <= 0f)
            {
                SpawnNodes();
                EffectSpawner.Shockwave(Position, orbitRadius + 1f);
            }
        }

        private void OnEnemyKilled(Enemy enemy)
        {
            if (!(enemy is CoreNode node) || node.Core != this) return;

            nodes.Remove(node);
            if (nodes.Count == 0)
            {
                // Exposed! Ricochet off the core before the nodes come back.
                exposedTimer = CoreRules.ExposedTime(Phase);
                outline.SetColor(BaseColor());
                EffectSpawner.Shockwave(Position, coreRadius + 1.5f);
                GameAudio.Play(GameAudio.PhaseShift, 0.8f, 0f);
            }
        }

        private void UpdateRings(float deltaTime)
        {
            if (introTimer <= 0f && phaseChangeTimer <= 0f)
            {
                if (telegraphTimer > 0f)
                {
                    telegraphTimer -= deltaTime;
                    if (telegraphTimer <= 0f) FireRing();
                }
                else
                {
                    pulseTimer -= deltaTime;
                    if (pulseTimer <= 0f)
                    {
                        pulseTimer = CoreRules.PulseInterval(Phase);
                        telegraphTimer = ringTelegraph;
                        GameAudio.Play(GameAudio.BeamCharge, 0.5f, 0f);
                    }
                }
            }

            CometController comet = CometController.Instance;
            float cometDistance = comet != null ? (comet.Position - Position).magnitude : -100f;
            float maxRadius = Arena.Bounds.size.magnitude;

            ringRadii.Clear();
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                Ring ring = rings[i];
                ring.radius += ringSpeed * deltaTime;
                if (ring.radius > maxRadius)
                {
                    Destroy(ring.line.gameObject);
                    rings.RemoveAt(i);
                    continue;
                }

                ShapeFactory.SetPoints(ring.line, ShapeFactory.Circle(ring.radius, 64));
                float fade = 1f - Mathf.Clamp01(ring.radius / maxRadius) * 0.6f;
                ShapeFactory.SetColor(ring.line, NeonColors.WithAlpha(NeonColors.Danger, fade));
                ringRadii.Add(ring.radius);

                // Each ring can hit once, and only a stopped comet (dashing through it is safe).
                if (!ring.hit && comet != null && Mathf.Abs(cometDistance - ring.radius) <= comet.Radius + ringBand)
                {
                    ring.hit = true;
                    comet.TryDamage("core ring");
                }
            }
        }

        private void FireRing()
        {
            LineRenderer line = ShapeFactory.CreateLine(transform, "Ring", NeonColors.Danger, 0.16f, 5);
            line.loop = true;
            rings.Add(new Ring { line = line, radius = coreRadius });
            ScreenShake.Add(0.15f);
            GameAudio.Play(GameAudio.CorePulse, 0.7f, 0.05f);
        }

        private void ClearRings()
        {
            foreach (Ring ring in rings)
                if (ring.line != null) Destroy(ring.line.gameObject);
            rings.Clear();
            ringRadii.Clear();
            telegraphTimer = 0f;
        }

        private void UpdateMinions(float deltaTime)
        {
            minionTimer -= deltaTime;
            if (minionTimer > 0f || WaveDirector.Instance == null) return;
            minionTimer = minionInterval;

            int minions = 0;
            foreach (Enemy enemy in Enemy.Active)
                if (enemy.IsAlive && !enemy.IsBossPart) minions++;

            int cap = EndlessBossRules.ScaleCap(maxMinions, minionScale, PrototypeTuning.Instance.maxAliveEnemies);
            foreach (string enemyId in EndlessBossRules.ScaleMinions(MinionWaves[Mathf.Clamp(Phase, 0, MinionWaves.Length - 1)], minionScale))
            {
                if (minions >= cap) break;
                WaveDirector.Instance.SpawnWithWarning(enemyId);
                minions++;
            }
        }

        private void PushCometOutOfCore()
        {
            CometController comet = CometController.Instance;
            if (comet == null || comet.IsDashing || comet.Health.IsDead) return;

            Vector2 away = comet.Position - Position;
            float contact = coreRadius + comet.Radius;
            if (away.sqrMagnitude >= contact * contact) return;

            Vector2 direction = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.left;
            comet.PushTo(Position + direction * (contact + 0.6f));
        }

        private void UpdateVisuals(float deltaTime)
        {
            outline.transform.Rotate(0f, 0f, 25f * deltaTime);
            inner.transform.Rotate(0f, 0f, -60f * deltaTime);

            // Telegraph: flash orange before a ring. Exposed: pulse faster as time runs out.
            Color color = BaseColor();
            if (telegraphTimer > 0f && !GameSettings.ReduceFlashing && Mathf.Repeat(Time.time * 10f, 1f) > 0.5f)
                color = NeonColors.Danger;
            else if (!IsArmored && !IsInvulnerable && exposedTimer < 2f && !GameSettings.ReduceFlashing && Mathf.Repeat(Time.time * 8f, 1f) > 0.5f)
                color = NeonColors.White;
            outline.SetColor(color);
            inner.SetColor(IsArmored ? NeonColors.WithAlpha(NeonColors.White, 0.5f) : NeonColors.White);
            orbitLine.enabled = IsArmored;
        }

        #endregion

    }

}
