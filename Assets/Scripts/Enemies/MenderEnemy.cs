using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Keeps its distance and pulses every few seconds, fully healing damaged enemies
    /// nearby (Splitters, Turrets, Hives, Core nodes). Take it out first.
    /// </summary>
    public class MenderEnemy : Enemy
    {
        public const float HealRadius = 4.5f;
        private const float HealInterval = 3f;
        private const float PreferredDistance = 7f;
        private const float Speed = 1.8f;

        private float healTimer;

        protected override void BuildVisuals()
        {
            enemyId = EnemyIds.Mender;
            radius = 0.55f;
            maxHealth = 2f;
            points = 300;
            sparkValue = 3;
            outline = NeonShape.Create(transform, "mender", radius * 1.15f, ShapeFactory.Circle(radius, 12), NeonColors.Enemy, 6);
        }

        public override void OnSpawned()
        {
            base.OnSpawned();
            healTimer = HealInterval;
        }

        protected override void Tick(float deltaTime)
        {
            // Hang back at a distance from the comet.
            Vector2 toTarget = TargetPosition() - Position;
            float distance = toTarget.magnitude;
            Vector2 move = distance > 0.01f ? toTarget / distance * (distance > PreferredDistance ? 1f : -1f) : Vector2.zero;
            transform.position = Position + (move + Separation(1.5f)) * Speed * deltaTime;
            outline.transform.Rotate(0f, 0f, 60f * deltaTime);

            healTimer -= deltaTime;
            if (healTimer > 0f) return;

            healTimer = HealInterval;
            Heal();
        }

        private void Heal()
        {
            bool healedAny = false;
            foreach (Enemy enemy in Enemy.Active)
            {
                if (enemy == this || !enemy.IsAlive || enemy.Health >= enemy.maxHealth) continue;
                if ((enemy.Position - Position).sqrMagnitude > HealRadius * HealRadius) continue;
                // Bosses heal too much from one pulse; only their minor parts are healed.
                if (enemy is PrismBoss || enemy is CoreBoss) continue;
                if (enemy is SerpentSegment segment && segment.IsHead) continue;

                enemy.Heal();
                EffectSpawner.Lightning(Position, enemy.Position, NeonColors.Enemy);
                healedAny = true;
            }

            EffectSpawner.HealPulse(Position, HealRadius);
            if (healedAny) GameAudio.Play(GameAudio.Heal, 0.5f, 0.05f);
        }
    }

}
