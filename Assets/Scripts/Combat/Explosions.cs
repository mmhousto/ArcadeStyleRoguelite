using System.Collections.Generic;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Area blasts from Spike Mines and Mine Layer mines. Damages every enemy in the
    /// radius and, for enemy mines, a stopped comet too (dashing is always safe).
    /// </summary>
    public static class Explosions
    {
        /// <summary>Raised with the position whenever something explodes.</summary>
        public static event System.Action<Vector2> exploded;

        public static void Explode(Vector2 position, float radius, bool hurtsComet, Enemy source = null)
        {
            EffectSpawner.Explosion(position, radius, hurtsComet ? NeonColors.Danger : NeonColors.Player);
            ScreenShake.Add(0.25f);
            exploded?.Invoke(position);

            // A local copy each time: a blast can set off another mine, which explodes in turn.
            var targets = new List<Enemy>();
            foreach (Enemy enemy in Enemy.Active)
            {
                if (enemy != source && enemy.IsAlive && Geometry2D.CirclesOverlap(position, radius, enemy.Position, enemy.Radius))
                    targets.Add(enemy);
            }
            foreach (Enemy enemy in targets)
                enemy.Damage(1f, DamageSource.Explosion);

            CometController comet = CometController.Instance;
            if (hurtsComet && comet != null && Geometry2D.CirclesOverlap(position, radius, comet.Position, comet.Radius))
                comet.TryDamage("explosion");
        }
    }

}
