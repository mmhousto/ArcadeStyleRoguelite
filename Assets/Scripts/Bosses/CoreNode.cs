using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// One of the nodes orbiting the Core. While any node is alive the Core is armored.
    /// Nodes take two hits and fire an orb at the comet now and then.
    /// </summary>
    public class CoreNode : Enemy
    {
        private const float FireInterval = 4.5f;
        private const float ShotSpeed = 5.5f;

        private float fireTimer;

        public CoreBoss Core { get; private set; }

        public override bool IsBossPart { get { return true; } }

        public static CoreNode Create(CoreBoss core, int index)
        {
            GameObject nodeObject = new GameObject("Core Node");
            nodeObject.SetActive(false);
            nodeObject.transform.SetParent(core.transform, false);
            CoreNode node = nodeObject.AddComponent<CoreNode>();
            node.Core = core;
            nodeObject.SetActive(true);
            node.OnSpawned();
            // Stagger shots so the nodes don't all fire together.
            node.fireTimer = 2f + index * 0.8f;
            return node;
        }

        protected override void BuildVisuals()
        {
            enemyId = EnemyIds.CoreNode;
            radius = 0.5f;
            maxHealth = 2f;
            points = 300;
            sparkValue = 2;
            outline = NeonShape.Create(transform, "core_node", radius * 1.1f, ShapeFactory.RegularPolygon(radius, 4, 45f), NeonColors.Enemy, 7);
        }

        protected override float AdjustDamage(float amount, DamageSource source)
        {
            return Core != null && Core.IsInvulnerable ? 0f : amount;
        }

        public override void ApplyKnockback(Vector2 velocity, float stunSeconds)
        {
            // Locked in orbit.
        }

        protected override void Tick(float deltaTime)
        {
            outline.transform.Rotate(0f, 0f, 120f * deltaTime);

            if (Core == null || Core.IsInvulnerable) return;

            fireTimer -= deltaTime;
            if (fireTimer > 0f) return;
            fireTimer = FireInterval;

            Vector2 toTarget = TargetPosition() - Position;
            if (toTarget.sqrMagnitude > 0.01f)
            {
                EnemyProjectiles.Fire(Position, toTarget.normalized * ShotSpeed);
                GameAudio.Play(GameAudio.OrbFire, 0.4f, 0.1f);
            }
        }
    }

}
