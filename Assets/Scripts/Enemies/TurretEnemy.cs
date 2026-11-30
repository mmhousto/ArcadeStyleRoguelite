using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Barely moves. Turns to face the comet, flashes orange, then fires an orb at it.
    /// Punishes standing still; takes two hits.
    /// </summary>
    public class TurretEnemy : Enemy
    {
        private const float Cooldown = 2.6f;
        private const float WindupTime = 0.5f;
        private const float ShotSpeed = 6.5f;

        private float timer;
        private bool winding;

        protected override void BuildVisuals()
        {
            enemyId = EnemyIds.Turret;
            radius = 0.6f;
            maxHealth = 2f;
            points = 250;
            sparkValue = 3;
            outline = NeonShape.Create(transform, "turret", radius * 1.05f, ShapeFactory.Circle(radius, 14), NeonColors.Enemy, 6);
        }

        public override void OnSpawned()
        {
            base.OnSpawned();
            timer = Random.Range(1f, Cooldown);
            winding = false;
        }

        protected override Color BaseColor()
        {
            return winding ? NeonColors.Danger : NeonColors.Enemy;
        }

        protected override void Tick(float deltaTime)
        {
            Vector2 toTarget = TargetPosition() - Position;
            Face(toTarget);
            transform.position = Position + Separation(1.4f) * deltaTime;

            timer -= deltaTime;
            if (!winding && timer <= WindupTime)
            {
                winding = true;
                outline.SetColor(BaseColor());
            }

            float pulse = winding ? 1f + 0.15f * Mathf.Sin(Time.time * 30f) : 1f;
            outline.transform.localScale = Vector3.one * pulse;

            if (timer > 0f) return;

            if (toTarget.sqrMagnitude > 0.01f)
            {
                EnemyProjectiles.Fire(Position + toTarget.normalized * radius, toTarget.normalized * ShotSpeed);
                GameAudio.Play(GameAudio.TurretFire, 0.5f, 0.08f);
            }
            timer = Cooldown;
            winding = false;
            outline.SetColor(BaseColor());
        }
    }

}
