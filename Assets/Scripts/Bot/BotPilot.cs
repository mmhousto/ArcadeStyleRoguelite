using System.Collections.Generic;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The playtest bot's aim. Every few frames it simulates a fan of dashes (with
    /// wall bounces and shield ricochets), scores each by kills and boss hits minus
    /// how dangerous the landing spot is, and fires the best one. It predicts its
    /// energy after each dash and only attacks if it will still have a full charge
    /// to escape with; it spends its last charge only when staying put means a hit.
    /// Turrets are the exception: it goes straight for any it can reach unless the landing is unsafe.
    /// With ShowAim on it aims like a player first (aim line, focus slow-motion), for recording.
    /// </summary>
    public class BotPilot : IAimSource
    {

        #region Fields/Variables

        private const int DirectionCount = 72;
        private static readonly float[] Powers = { 0.4f, 0.7f, 1f };
        private const float ThinkInterval = 0.04f;
        private const float KillScore = 10f;
        private const float BossHitScore = 40f;
        private const float DangerWeight = 12f;
        private const float EscapeDanger = 1f;
        // Highest landing danger the bot accepts to go straight for a Turret.
        private const float TurretRushDanger = 1.5f;
        private const float LookAhead = 1.2f;
        // Real seconds the aim is held before a shown dash, and how fast the line swings onto target.
        private const float AimHold = 0.45f;
        private const float EscapeAimHold = 0.2f;
        private const float AimTurnSpeed = 14f;
        private const float AimThinkInterval = 0.1f;

        /// <summary>Aims visibly before each dash (aim line, focus ring, slow-motion). Off for automated playtests.</summary>
        public bool ShowAim { get; set; }

        public bool IsAiming { get; private set; }
        public bool InDeadZone { get { return false; } }
        public Vector2 Direction { get; private set; } = Vector2.right;
        public float Power { get; private set; } = 1f;
        public bool DashRequested { get; private set; }

        /// <summary>Last decision, for reports: turret, attack, boss, escape, escape+attack, trapped or wait.</summary>
        public string LastDecision { get; private set; } = "wait";

        private float thinkTimer = 0f;
        private float aimTimer = 0f;
        private Vector2 targetDirection = Vector2.right;
        private readonly List<Vector2> path = new List<Vector2>();
        private readonly HashSet<Enemy> pathKills = new HashSet<Enemy>();
        // Set by SimulatePath when the dash would ricochet off a boss core (a hit).
        private bool pathHitsBossCore = false;

        private struct Plan
        {
            public Vector2 direction;
            public float power;
            public float score;
            public float kills;
            public bool bossHit;
            public int turretHits;
            public Vector2 landing;
            public float landingDanger;
            /// <summary>Predicted energy after the dash: spend one, plus kill and boss-hit refunds.</summary>
            public float energyAfter;
        }

        #endregion


        #region Public Methods

        public void Tick()
        {
            DashRequested = false;

            CometController comet = CometController.Instance;
            if (comet == null || comet.Health.IsDead || comet.IsDashing || comet.InputLocked)
            {
                IsAiming = false;
                return;
            }

            if (IsAiming)
            {
                TickAim(comet);
                return;
            }

            thinkTimer -= Time.deltaTime;
            if (thinkTimer > 0f) return;
            thinkTimer = ThinkInterval;

            if (!comet.Energy.CanDash)
            {
                LastDecision = "wait";
                return;
            }

            Decide(comet);
        }

        public void Cancel()
        {
            DashRequested = false;
            IsAiming = false;
        }

        #endregion


        #region Decision

        private void Decide(CometController comet)
        {
            float hereDanger = Danger(comet.Position, comet.Radius, null, false);

            // Best attack that still leaves a full charge to escape with afterwards.
            Plan bestSafeAttack = default;
            Plan bestAnyAttack = default;
            Plan safest = default;
            Plan bestTurret = default;
            bestSafeAttack.score = float.MinValue;
            bestTurret.score = float.MinValue;

            // No Turret in reach: the safe dash that lands closest to one, if it closes the gap.
            TurretEnemy nearestTurret = NearestTurret(comet.Position);
            Plan bestApproach = default;
            float approachDistance = nearestTurret != null ? (nearestTurret.Position - comet.Position).magnitude - 2f : 0f;
            bestAnyAttack.score = float.MinValue;
            safest.landingDanger = float.MaxValue;

            for (int d = 0; d < DirectionCount; d++)
            {
                float angle = d * Mathf.PI * 2f / DirectionCount;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

                foreach (float power in Powers)
                {
                    Plan plan = Evaluate(comet, direction, power);

                    if (plan.score > bestAnyAttack.score) bestAnyAttack = plan;
                    if (plan.turretHits > 0 && plan.landingDanger < TurretRushDanger && TurretScore(plan) > TurretScore(bestTurret))
                        bestTurret = plan;
                    if (plan.energyAfter >= 1f && plan.score > bestSafeAttack.score) bestSafeAttack = plan;

                    if (nearestTurret != null && plan.energyAfter >= 1f && plan.landingDanger < EscapeDanger)
                    {
                        float distance = (nearestTurret.Position - plan.landing).magnitude;
                        if (distance < approachDistance)
                        {
                            approachDistance = distance;
                            bestApproach = plan;
                        }
                    }

                    // Safest landing; ties go to the one that leaves more energy, then more score.
                    bool safer = plan.landingDanger < safest.landingDanger - 0.01f;
                    bool tie = Mathf.Abs(plan.landingDanger - safest.landingDanger) <= 0.01f &&
                        (plan.energyAfter > safest.energyAfter || (Mathf.Approximately(plan.energyAfter, safest.energyAfter) && plan.score > safest.score));
                    if (safer || tie) safest = plan;
                }
            }

            const float MinAttackScore = KillScore * 0.5f;

            // Turrets punish dodging, so take them out first. The boss still comes first.
            if (bestTurret.turretHits > 0 && !bestSafeAttack.bossHit)
            {
                Fire(bestTurret, "turret");
                return;
            }

            // Any hit counts: tough enemies (Turret, Hive, Mender, Splitter) need a first hit that kills nothing.
            if (bestSafeAttack.score >= MinAttackScore && (bestSafeAttack.kills > 0f || bestSafeAttack.bossHit))
            {
                Fire(bestSafeAttack, bestSafeAttack.bossHit ? "boss" : "attack");
            }
            else if (bestApproach.power > 0f && hereDanger < EscapeDanger)
            {
                Fire(bestApproach, "approach turret");
            }
            else if (hereDanger >= EscapeDanger)
            {
                // About to get hit standing here: move, even if it spends the last charge.
                // An attack that lands safer than here is better than a plain escape (kills refund).
                bool attackIsSafer = bestAnyAttack.score >= MinAttackScore && bestAnyAttack.landingDanger < hereDanger &&
                    bestAnyAttack.landingDanger <= safest.landingDanger + 0.5f;
                if (attackIsSafer)
                    Fire(bestAnyAttack, "escape+attack");
                else if (safest.landingDanger < hereDanger)
                    Fire(safest, "escape");
                else
                    StopAiming("trapped");
            }
            else
            {
                StopAiming("wait");
            }
        }

        private void Fire(Plan plan, string decision)
        {
            LastDecision = decision;
            Power = plan.power;

            if (ShowAim)
            {
                // Start (or keep) aiming; the dash goes when the hold ends.
                targetDirection = plan.direction;
                if (!IsAiming)
                {
                    IsAiming = true;
                    aimTimer = decision.StartsWith("escape") ? EscapeAimHold : AimHold;
                    thinkTimer = AimThinkInterval;
                }
                return;
            }

            Direction = plan.direction;
            DashRequested = true;
        }

        /// <summary>Swings the aim line onto the target, re-checks the plan as things move, then dashes.</summary>
        private void TickAim(CometController comet)
        {
            // Aiming slows time, so count in real seconds.
            float delta = TimeController.PlayerDeltaTime;

            if (!comet.Energy.CanDash)
            {
                IsAiming = false;
                return;
            }

            thinkTimer -= delta;
            if (thinkTimer <= 0f)
            {
                thinkTimer = AimThinkInterval;
                Decide(comet);
                if (!IsAiming) return;
            }

            float current = Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg;
            float target = Mathf.Atan2(targetDirection.y, targetDirection.x) * Mathf.Rad2Deg;
            float angle = Mathf.MoveTowardsAngle(current, target, AimTurnSpeed * 60f * delta) * Mathf.Deg2Rad;
            Direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            aimTimer -= delta;
            if (aimTimer > 0f) return;

            Direction = targetDirection;
            IsAiming = false;
            DashRequested = true;
        }

        private void StopAiming(string decision)
        {
            LastDecision = decision;
            IsAiming = false;
        }

        private Plan Evaluate(CometController comet, Vector2 direction, float power)
        {
            CometStats stats = comet.Stats;
            SimulatePath(comet.Position, direction, stats.dashDistance * power, stats.wallBounces, comet.Radius);

            Plan plan = new Plan { direction = direction, power = power };
            pathKills.Clear();

            foreach (Enemy enemy in Enemy.Active)
            {
                if (!enemy.IsAlive || !PathHits(enemy.Position, enemy.Radius, comet.Radius)) continue;

                if (enemy is PrismBoss boss)
                {
                    if (!boss.IsInvulnerable) plan.bossHit = true;
                    continue;
                }

                // The Core is a bumper: hits come from pathHitsBossCore below.
                if (enemy is CoreBoss) continue;

                // A faded Phantom can't be hit; don't plan around killing it.
                if (!enemy.IsHittable) continue;

                // Tough enemies need two or more hits; a hit is still progress. Darts and
                // Turrets are the biggest threats, so hitting them counts extra.
                bool dies = enemy.Health <= stats.dashDamage;
                bool threat = enemy is DartEnemy || enemy is TurretEnemy;
                if (enemy is TurretEnemy) plan.turretHits++;
                if (dies) plan.kills += threat ? 1.5f : 1f;
                else plan.kills += threat ? 0.9f : 0.6f;
                if (dies) pathKills.Add(enemy);
            }

            float refunds = pathKills.Count * stats.killRefund;
            if (plan.bossHit || (pathHitsBossCore && BossEvents.Current != null && !BossEvents.Current.IsInvulnerable))
                refunds += PrototypeTuning.Instance.bossHitRefund;
            plan.energyAfter = Mathf.Min(stats.maxCharges, comet.Energy.Current - 1f + refunds);

            // Core ricochets stop just outside the core, so PathHits can miss them.
            if (pathHitsBossCore && BossEvents.Current != null && !BossEvents.Current.IsInvulnerable)
                plan.bossHit = true;

            Vector2 landing = path[path.Count - 1];
            plan.landing = landing;
            plan.landingDanger = Danger(landing, comet.Radius, pathKills, true);

            // Shockwave clears the landing spot, so landings near groups are worth more.
            if (stats.shockwaveRadius > 0f)
                plan.kills += 0.5f * CountNear(landing, stats.shockwaveRadius, pathKills);

            // Slight preference for open space over corners.
            float centerBonus = 1f - Mathf.Clamp01(landing.magnitude / (Arena.Bounds.width * 0.5f));

            // Low on energy: kills (which refund) matter more than the boss.
            float bossScore = comet.Energy.Current < 2f ? BossHitScore * 0.5f : BossHitScore;

            plan.score = plan.kills * KillScore + (plan.bossHit ? bossScore : 0f)
                - plan.landingDanger * DangerWeight + centerBonus;
            return plan;
        }

        #endregion


        #region Simulation

        /// <summary>Same tracing as the comet's aim preview: walls use bounces, obstacles deflect for free.</summary>
        private void SimulatePath(Vector2 start, Vector2 direction, float distance, int bounces, float radius)
        {
            path.Clear();
            path.Add(start);
            pathHitsBossCore = false;

            Vector2 position = start;
            float distanceLeft = distance;

            while (distanceLeft > 0.01f && path.Count < 8)
            {
                DashCastResult hit = DashObstacles.Cast(position, direction * distanceLeft, Arena.Bounds, radius, out Vector2 end, out Vector2 normal);
                float moved = (end - position).magnitude;
                distanceLeft -= moved;
                position = end;
                path.Add(position);

                if (hit.isDashHit) pathHitsBossCore = true;
                if (!hit.HitAnything || moved < 0.001f) break;
                if (!hit.HitObstacle)
                {
                    if (bounces <= 0) break;
                    bounces--;
                }
                direction = Vector2.Reflect(direction, normal);
            }
        }

        private bool PathHits(Vector2 center, float targetRadius, float radius)
        {
            for (int i = 0; i < path.Count - 1; i++)
            {
                if (Geometry2D.SweptCircleHit(path[i], path[i + 1], radius, center, targetRadius))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// How dangerous it is to be stopped at a point over the next moment.
        /// 0 = safe; 1+ = likely to get hit. Enemies in ignore are about to die.
        /// forecast adds threats that haven't started yet (Darts in range), for picking
        /// landing spots; it's off for "am I in danger right now", so it can't cause panic escapes.
        /// </summary>
        private static float Danger(Vector2 point, float radius, HashSet<Enemy> ignore, bool forecast)
        {
            float danger = 0f;

            foreach (Enemy enemy in Enemy.Active)
            {
                if (!enemy.IsAlive || (ignore != null && ignore.Contains(enemy))) continue;

                if (enemy is PrismBoss boss)
                {
                    danger += BossDanger(boss, point, radius);
                    continue;
                }

                if (enemy is CoreBoss core)
                {
                    danger += CoreDanger(core, point, radius);
                    continue;
                }

                // A Spike Mine can blow from a stray Arc or fragment while we're stopped next to it.
                if (forecast && enemy is MineEnemy && (enemy.Position - point).sqrMagnitude < MineEnemy.BlastRadius * MineEnemy.BlastRadius)
                    danger += 0.6f;

                if (enemy is DartEnemy dart)
                {
                    if (dart.IsThreatening)
                    {
                        Vector2 chargeEnd = dart.Position + dart.ChargeDirection * dart.ChargeLength;
                        if (Geometry2D.SweptCircleHit(dart.Position, chargeEnd, dart.Radius + 0.5f, point, radius))
                            danger += 4f;
                    }
                    else if (forecast && dart.CanHurtComet)
                    {
                        // An approaching Dart will charge at wherever the comet is. Being in
                        // range of it at all is a threat, before the warning even starts.
                        float range = PrototypeTuning.Instance.dartChargeRange + 1f;
                        if ((dart.Position - point).sqrMagnitude < range * range)
                            danger += 0.5f;
                    }
                }

                // Enemies keep moving toward us, so give them a buffer. Escapes start once an
                // enemy is about 1.7 units away, early enough to react before contact.
                // Turrets barely move, so only touching one is a threat.
                float reach = enemy.Radius + radius + (enemy is TurretEnemy ? 0.5f : 2f);
                float distance = (enemy.Position - point).magnitude;
                if (distance < reach)
                    danger += (1f - distance / reach) * (enemy.IsStunned ? 0.6f : 2f);
            }

            // Orbs: check their whole path over the next moment, not a few sample points.
            foreach (EnemyProjectile projectile in EnemyProjectiles.All)
            {
                if (!projectile.IsActive) continue;

                Vector2 future = projectile.Position + projectile.Velocity * LookAhead;
                if (Geometry2D.SweptCircleHit(projectile.Position, future, projectile.HitRadius + 0.45f, point, radius))
                    danger += 3f;
            }

            return danger;
        }

        private static float BossDanger(PrismBoss boss, Vector2 point, float radius)
        {
            float danger = 0f;
            float distance = (point - boss.Position).magnitude;

            if (distance < boss.coreRadius + radius + 0.7f) danger += 5f;

            // Inside the ring is close to the beams' origin, where they sweep fastest past you.
            if (distance < boss.shieldRadius) danger += boss.BeamsDangerous ? 1.5f : 0.3f;

            if (boss.BeamsDangerous)
            {
                int count = boss.BeamCount;
                for (int i = 0; i < count; i++)
                {
                    for (float t = 0f; t <= LookAhead; t += 0.15f)
                    {
                        Vector2 direction = boss.BeamDirection(i, count, t);
                        Vector2 end = boss.Position + direction * boss.beamLength;
                        if (Geometry2D.SweptCircleHit(boss.Position, end, boss.beamHalfWidth + 0.45f, point, radius))
                        {
                            danger += boss.BeamsActive ? 6f : 4f;
                            break;
                        }
                    }
                }
            }

            return danger;
        }

        private static TurretEnemy NearestTurret(Vector2 point)
        {
            TurretEnemy nearest = null;
            float best = float.MaxValue;
            foreach (Enemy enemy in Enemy.Active)
            {
                if (!(enemy is TurretEnemy turret) || !turret.IsAlive || !turret.IsHittable) continue;

                float distance = (turret.Position - point).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = turret;
                }
            }
            return nearest;
        }

        /// <summary>Ranks Turret dashes: more Turrets hit, then a safer landing, then more energy left.</summary>
        private static float TurretScore(Plan plan)
        {
            if (plan.turretHits <= 0) return float.MinValue;
            return plan.turretHits * 100f + plan.score - plan.landingDanger * 20f + plan.energyAfter * 3f;
        }

        /// <summary>The Core: don't stop on it, and don't stop where a ring is about to pass.</summary>
        private static float CoreDanger(CoreBoss core, Vector2 point, float radius)
        {
            float danger = 0f;
            float distance = (point - core.Position).magnitude;
            if (distance < core.coreRadius + radius + 0.7f) danger += 5f;

            foreach (float ringRadius in core.RingRadii)
            {
                for (float t = 0f; t <= LookAhead; t += 0.15f)
                {
                    float future = ringRadius + core.RingSpeed * t;
                    if (Mathf.Abs(distance - future) <= radius + core.ringBand + 0.35f)
                    {
                        danger += 4f;
                        break;
                    }
                }
            }
            return danger;
        }

        private static int CountNear(Vector2 point, float range, HashSet<Enemy> ignore)
        {
            int count = 0;
            foreach (Enemy enemy in Enemy.Active)
            {
                if (enemy.IsAlive && !(enemy is PrismBoss) && !ignore.Contains(enemy) &&
                    Geometry2D.CirclesOverlap(point, range, enemy.Position, enemy.Radius))
                    count++;
            }
            return count;
        }

        #endregion

    }

}
