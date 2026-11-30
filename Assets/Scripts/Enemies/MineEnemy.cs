using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Spike Mine: drifts slowly and explodes when destroyed, damaging every enemy
    /// nearby, and the comet too if it's stopped close by. Hit it next to a crowd.
    /// </summary>
    public class MineEnemy : Enemy
    {
        public const float BlastRadius = 2.4f;

        private Vector2 drift;

        protected override void BuildVisuals()
        {
            enemyId = EnemyIds.Mine;
            radius = 0.5f;
            points = 150;
            sparkValue = 1;
            outline = NeonShape.Create(transform, "mine", radius * 1.1f, ShapeFactory.RegularPolygon(radius, 8, 0f), NeonColors.Enemy, 6);
        }

        public override void OnSpawned()
        {
            base.OnSpawned();
            drift = Random.insideUnitCircle.normalized * Random.Range(0.5f, 1.1f);
        }

        protected override void Tick(float deltaTime)
        {
            Vector2 next = Position + (drift + Separation(1.2f)) * deltaTime;
            Rect bounds = Arena.Bounds;
            if (next.x < bounds.xMin + radius || next.x > bounds.xMax - radius) drift.x = -drift.x;
            if (next.y < bounds.yMin + radius || next.y > bounds.yMax - radius) drift.y = -drift.y;
            transform.position = next;
            outline.transform.Rotate(0f, 0f, 45f * deltaTime);
        }

        protected override void OnDied()
        {
            Explosions.Explode(Position, BlastRadius, true, this);
        }
    }

}
