using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Flickers between faded and solid. Only solid for a second out of every three:
    /// that's the only time it can be hit, and the only time it can hurt you.
    /// </summary>
    public class PhantomEnemy : Enemy
    {
        private const float Cycle = 3f;
        private const float SolidTime = 1.1f;
        private const float Speed = 2.8f;

        private float phaseTime;

        public bool IsSolid { get { return phaseTime < SolidTime; } }
        public override bool IsHittable { get { return IsSolid; } }
        public override bool DealsContactDamage { get { return IsSolid; } }

        /// <summary>Seconds until it next turns solid (0 while solid). For the bot.</summary>
        public float TimeUntilSolid { get { return IsSolid ? 0f : Cycle - phaseTime; } }

        protected override void BuildVisuals()
        {
            enemyId = EnemyIds.Phantom;
            radius = 0.5f;
            points = 200;
            sparkValue = 2;
            outline = NeonShape.Create(transform, "phantom", radius * 1.2f, ShapeFactory.Triangle(radius * 1.2f), NeonColors.Enemy, 6);
        }

        public override void OnSpawned()
        {
            base.OnSpawned();
            // Start faded, at a random point in the cycle so groups don't flicker together.
            phaseTime = Random.Range(SolidTime, Cycle);
        }

        protected override Color BaseColor()
        {
            return IsSolid ? NeonColors.Enemy : NeonColors.WithAlpha(NeonColors.Enemy, 0.22f);
        }

        protected override void Tick(float deltaTime)
        {
            bool wasSolid = IsSolid;
            phaseTime = (phaseTime + deltaTime) % Cycle;
            if (IsSolid != wasSolid)
            {
                outline.SetColor(BaseColor());
                if (IsSolid) GameAudio.Play(GameAudio.PhaseShift, 0.25f, 0.1f);
            }

            Vector2 toTarget = TargetPosition() - Position;
            Face(toTarget);
            transform.position = Position + (toTarget.normalized + Separation(1.2f)) * Speed * deltaTime;
        }
    }

}
