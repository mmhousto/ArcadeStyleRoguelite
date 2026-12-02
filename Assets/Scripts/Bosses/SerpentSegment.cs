using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// One link of the Serpent. Body segments break in one hit. The head is armored
    /// (a bumper the comet ricochets off) until every body segment is gone, then it
    /// can be hurt, still ricocheting the comet off so it never stops inside.
    /// </summary>
    public class SerpentSegment : Enemy, IDashObstacle
    {
        public bool IsHead { get; private set; }
        public SerpentBoss Serpent { get; private set; }

        public override bool IsBossPart { get { return true; } }

        /// <summary>Head only: true while body segments remain.</summary>
        public bool IsArmored { get { return IsHead && Serpent != null && Serpent.BodyCount > 0; } }

        /// <summary>Creates a segment. Configured before Awake so the right art is built.</summary>
        public static SerpentSegment Create(SerpentBoss serpent, bool head, float headHealth)
        {
            GameObject segmentObject = new GameObject(head ? "Serpent Head" : "Serpent Segment");
            segmentObject.SetActive(false);
            segmentObject.transform.SetParent(serpent.transform, false);

            SerpentSegment segment = segmentObject.AddComponent<SerpentSegment>();
            segment.IsHead = head;
            segment.Serpent = serpent;
            segment.maxHealth = head ? headHealth : 1f;
            segmentObject.SetActive(true);
            segment.OnSpawned();
            return segment;
        }

        protected override void BuildVisuals()
        {
            enemyId = IsHead ? EnemyIds.SerpentHead : EnemyIds.SerpentSegment;
            radius = IsHead ? 0.8f : 0.55f;
            points = IsHead ? 5000 : 100;
            sparkValue = IsHead ? 25 : 1;
            string art = IsHead ? "serpent_head" : "serpent_segment";
            Vector2[] fallback = IsHead ? ShapeFactory.Arrow(radius * 1.2f, radius * 0.8f) : ShapeFactory.RegularPolygon(radius, 4, 0f);
            outline = NeonShape.Create(transform, art, radius * 1.1f, fallback, NeonColors.Enemy, IsHead ? 7 : 6);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            DashObstacles.Register(this);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            DashObstacles.Unregister(this);
        }

        protected override Color BaseColor()
        {
            // White reads as "can't hurt this": the armored head, and everything during a phase change.
            if (IsArmored) return NeonColors.White;
            if (Serpent != null && Serpent.IsInvulnerable) return NeonColors.WithAlpha(NeonColors.White, 0.7f);
            return NeonColors.Enemy;
        }

        protected override void Tick(float deltaTime)
        {
            // The Serpent positions every segment; nothing to do here.
        }

        protected override float AdjustDamage(float amount, DamageSource source)
        {
            if (Serpent == null || Serpent.IsInvulnerable) return 0f;
            if (!IsHead) return Serpent.BodyDamage(amount);
            if (IsArmored) return 0f;
            return Serpent.HeadDamage(amount, source);
        }

        public override void ApplyKnockback(Vector2 velocity, float stunSeconds)
        {
            // The chain moves as one; segments can't be pushed.
        }

        public bool TryDeflect(Vector2 start, Vector2 end, float cometRadius, out Vector2 hitPoint, out Vector2 normal, out bool isDashHit)
        {
            hitPoint = end;
            normal = Vector2.zero;
            isDashHit = false;
            if (!IsHead || !IsAlive) return false;

            // The head is always a bumper; once exposed, bumping it also hurts it.
            bool hitHead = Geometry2D.BounceOffCircle(Position, radius, start, end, cometRadius, out Vector2 headPoint, out Vector2 headNormal);

            // Once exposed it also has a one-way spinning shield: slip through a gap to reach it.
            bool hitShield = false;
            Vector2 shieldPoint = end, shieldNormal = Vector2.zero;
            if (Serpent.HeadShieldUp && Serpent.HeadShield != null)
                hitShield = Serpent.HeadShield.TryDeflect(Position, start, end, cometRadius, out shieldPoint, out shieldNormal);

            if (hitShield && (!hitHead || (shieldPoint - start).sqrMagnitude < (headPoint - start).sqrMagnitude))
            {
                hitPoint = shieldPoint;
                normal = shieldNormal;
                return true;
            }

            if (!hitHead) return false;
            hitPoint = headPoint;
            normal = headNormal;
            isDashHit = !IsArmored && !Serpent.IsInvulnerable;
            return true;
        }

        /// <summary>Points the segment along its direction of travel.</summary>
        public void FaceDirection(Vector2 direction)
        {
            Face(direction);
        }

        public void RefreshColor()
        {
            outline.SetColor(BaseColor());
        }
    }

}
