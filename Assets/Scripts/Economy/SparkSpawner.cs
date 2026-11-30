using System.Collections.Generic;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Drops Sparks when enemies die and reuses the pickups. Big values come out as a
    /// few larger gems so the screen never floods.
    /// </summary>
    public class SparkSpawner : MonoBehaviour
    {
        private static SparkSpawner _instance;

        public static SparkSpawner Instance { get { return _instance; } }

        private const int MaxGemsPerDrop = 6;

        private readonly List<SparkPickup> pickups = new List<SparkPickup>();

        /// <summary>Sparks currently lying in the arena.</summary>
        public int ActiveCount
        {
            get
            {
                int count = 0;
                foreach (SparkPickup pickup in pickups)
                    if (pickup.IsActive) count++;
                return count;
            }
        }

        public IReadOnlyList<SparkPickup> All { get { return pickups; } }

        private void Awake()
        {
            _instance = this;
            for (int i = 0; i < 40; i++) Create();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void OnEnable()
        {
            Enemy.enemyKilled += OnEnemyKilled;
        }

        private void OnDisable()
        {
            Enemy.enemyKilled -= OnEnemyKilled;
        }

        /// <summary>Collects every Spark on the field at once, e.g. when a sector ends.</summary>
        public void CollectAll()
        {
            foreach (SparkPickup pickup in pickups)
                if (pickup.IsActive) pickup.Collect();
        }

        /// <summary>Drops value Sparks at a point, split into up to MaxGemsPerDrop gems.</summary>
        public void Drop(Vector2 position, int value)
        {
            if (value <= 0) return;

            int gems = Mathf.Clamp(value, 1, MaxGemsPerDrop);
            int perGem = value / gems;
            int remainder = value - perGem * gems;

            for (int i = 0; i < gems; i++)
            {
                int gemValue = perGem + (i < remainder ? 1 : 0);
                Vector2 scatter = Random.insideUnitCircle.normalized * Random.Range(2f, 5f);
                Get().Launch(position, gemValue, scatter);
            }
        }

        private void OnEnemyKilled(Enemy enemy)
        {
            Drop(enemy.Position, enemy.sparkValue);
        }

        private SparkPickup Get()
        {
            foreach (SparkPickup pickup in pickups)
                if (!pickup.IsActive) return pickup;
            return Create();
        }

        private SparkPickup Create()
        {
            GameObject pickupObject = new GameObject("Spark");
            pickupObject.transform.SetParent(transform, false);
            SparkPickup pickup = pickupObject.AddComponent<SparkPickup>();
            pickupObject.SetActive(false);
            pickups.Add(pickup);
            return pickup;
        }
    }

}
