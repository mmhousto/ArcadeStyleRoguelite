using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// A yellow Spark dropped by a defeated enemy. Scatters out, then gets pulled in when
    /// the comet comes close. Collected on touch. Fades away if left too long.
    /// </summary>
    public class SparkPickup : MonoBehaviour
    {
        private const float Radius = 0.22f;
        private const float Lifetime = 10f;
        private const float MagnetSpeed = 22f;

        private NeonShape shape;
        private Vector2 velocity;
        private float age;
        private float spin;

        public bool IsActive { get; private set; }
        public int Value { get; private set; }
        public Vector2 Position { get { return transform.position; } }

        private void Awake()
        {
            shape = NeonShape.Create(transform, "spark_pickup", Radius, ShapeFactory.RegularPolygon(Radius, 4, 90f), NeonColors.Pickup, 7, 0.06f);
        }

        public void Launch(Vector2 position, int value, Vector2 scatter)
        {
            transform.position = position;
            velocity = scatter;
            Value = value;
            age = 0f;
            spin = Random.Range(-180f, 180f);
            IsActive = true;
            gameObject.SetActive(true);
            shape.transform.localScale = Vector3.one * (value >= 5 ? 1.5f : 1f);
            shape.SetVisible(true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (age >= Lifetime)
            {
                Despawn();
                return;
            }

            CometController comet = CometController.Instance;
            Vector2 position = Position;

            if (comet != null && !comet.Health.IsDead)
            {
                Vector2 toComet = comet.Position - position;
                float distance = toComet.magnitude;

                if (distance <= comet.Radius + Radius + 0.15f)
                {
                    Collect();
                    return;
                }

                // Magnet: pulled in harder the closer it gets.
                float pull = comet.Stats.pickupRadius;
                if (distance < pull && age > 0.25f)
                    velocity = Vector2.Lerp(velocity, toComet / distance * MagnetSpeed, dt * 8f);
            }

            velocity *= Mathf.Exp(-2.5f * dt);
            transform.position = Arena.Clamp(position + velocity * dt, Radius);
            shape.transform.Rotate(0f, 0f, spin * dt);

            // Blink (or dim) during the last two seconds.
            float left = Lifetime - age;
            if (left < 2f)
            {
                if (GameSettings.ReduceFlashing) shape.SetColor(NeonColors.WithAlpha(NeonColors.Pickup, 0.4f));
                else shape.SetVisible(Mathf.Repeat(age * 8f, 1f) > 0.35f);
            }
            else
            {
                shape.SetColor(NeonColors.Pickup);
            }
        }

        /// <summary>Adds the Spark to the run and removes it.</summary>
        public void Collect()
        {
            if (!IsActive) return;
            if (RunManager.Instance != null) RunManager.Instance.AddSparks(Value);
            Despawn();
        }

        private void Despawn()
        {
            IsActive = false;
            gameObject.SetActive(false);
        }
    }

}
