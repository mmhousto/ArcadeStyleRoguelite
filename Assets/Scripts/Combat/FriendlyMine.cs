using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// A mine from the Mine Layer upgrade. Arms after a moment, then blows up when an
    /// enemy comes close (or when it times out). Never hurts the comet.
    /// </summary>
    public class FriendlyMine : MonoBehaviour
    {
        private const float ArmTime = 0.35f;
        private const float Lifetime = 6f;
        private const float TriggerRange = 1.4f;
        private const float BlastRadius = 2.2f;

        private NeonShape shape;
        private float age;

        public bool IsActive { get; private set; }

        private void Awake()
        {
            shape = NeonShape.Create(transform, "mine", 0.32f, ShapeFactory.RegularPolygon(0.32f, 8, 0f), NeonColors.Player, 6, 0.06f);
        }

        public void Place(Vector2 position)
        {
            transform.position = position;
            age = 0f;
            IsActive = true;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            age += Time.deltaTime;
            bool armed = age >= ArmTime;
            shape.SetColor(NeonColors.WithAlpha(NeonColors.Player, armed ? 1f : 0.4f));
            shape.transform.Rotate(0f, 0f, 90f * Time.deltaTime);

            if (!armed) return;

            bool triggered = age >= Lifetime;
            if (!triggered)
            {
                foreach (Enemy enemy in Enemy.Active)
                {
                    if (enemy.IsAlive && Geometry2D.CirclesOverlap(transform.position, TriggerRange, enemy.Position, enemy.Radius))
                    {
                        triggered = true;
                        break;
                    }
                }
            }

            if (triggered)
            {
                // Deactivate first: the blast can trigger kill effects that reuse this mine.
                IsActive = false;
                gameObject.SetActive(false);
                Explosions.Explode(transform.position, BlastRadius, false);
            }
        }
    }

}
