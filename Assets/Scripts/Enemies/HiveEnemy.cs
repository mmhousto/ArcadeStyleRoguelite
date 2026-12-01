using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Slow and tough. Releases a Drifter every few seconds until destroyed.
    /// </summary>
    public class HiveEnemy : Enemy
    {
        private const float SpawnInterval = 4f;
        private const int MaxChildren = 4;
        private const float Speed = 0.6f;

        private float spawnTimer;
        private int children;

        protected override void BuildVisuals()
        {
            enemyId = EnemyIds.Hive;
            radius = 0.75f;
            maxHealth = 3f;
            points = 400;
            sparkValue = 5;
            outline = NeonShape.Create(transform, "hive", radius * 1.05f, ShapeFactory.RegularPolygon(radius, 8, 22.5f), NeonColors.Enemy, 6);
        }

        public override void OnSpawned()
        {
            base.OnSpawned();
            spawnTimer = SpawnInterval * 0.5f;
            children = 0;
        }

        protected override void Tick(float deltaTime)
        {
            Vector2 toTarget = TargetPosition() - Position;
            transform.position = Position + (toTarget.normalized * 0.3f + Separation(2f)) * Speed * deltaTime;

            // Swells just before it releases a Drifter.
            float swell = spawnTimer < 0.5f ? 1f + (0.5f - spawnTimer) * 0.4f : 1f;
            outline.transform.localScale = Vector3.one * swell;

            spawnTimer -= deltaTime;
            if (spawnTimer > 0f) return;
            spawnTimer = SpawnInterval;

            if (children >= MaxChildren || EnemyFactory.Instance == null || Enemy.Active.Count >= PrototypeTuning.Instance.maxAliveEnemies) return;

            Vector2 offset = Random.insideUnitCircle.normalized * (radius + 0.6f);
            Enemy child = EnemyFactory.Instance.Spawn(EnemyIds.Drifter, Position + offset);
            if (child != null)
            {
                children++;
                EffectSpawner.Landing(Position + offset, 1f);
                GameAudio.Play(GameAudio.HiveSpawn, 0.4f, 0.1f);
            }
        }
    }

}
