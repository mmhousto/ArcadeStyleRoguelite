using System.Collections.Generic;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Upgrade effects that react to dashes and kills: Shockwave, Arc, Shatter, Overload
    /// and Mine Layer.
    /// Plasma Trail lives in PlasmaTrail; Seeker lives in CometController.
    /// </summary>
    public class CometAbilities : MonoBehaviour
    {
        // Separate lists: a Shockwave kill can trigger an Arc while the shockwave loop is running.
        private readonly List<Enemy> shockwaveBuffer = new List<Enemy>();
        private readonly List<Enemy> arcBuffer = new List<Enemy>();
        private readonly List<Fragment> fragments = new List<Fragment>();
        private readonly List<FriendlyMine> mines = new List<FriendlyMine>();
        private const float OverloadRadius = 6f;

        private CometStats Stats
        {
            get { return CometController.Instance != null ? CometController.Instance.Stats : null; }
        }

        private void OnEnable()
        {
            CometController.dashEnded += OnDashEnded;
            CometController.dashStarted += OnDashStarted;
            CometController.wallBounced += OnWallBounced;
            Enemy.enemyKilled += OnEnemyKilled;
            RunManager.comboChanged += OnComboChanged;
        }

        private void OnDisable()
        {
            CometController.dashEnded -= OnDashEnded;
            CometController.dashStarted -= OnDashStarted;
            CometController.wallBounced -= OnWallBounced;
            Enemy.enemyKilled -= OnEnemyKilled;
            RunManager.comboChanged -= OnComboChanged;
        }

        private void OnDashEnded(Vector2 position, int kills)
        {
            CometStats stats = Stats;
            if (stats == null || stats.shockwaveRadius <= 0f) return;

            EffectSpawner.Shockwave(position, stats.shockwaveRadius);
            ScreenShake.Add(0.2f);

            shockwaveBuffer.Clear();
            shockwaveBuffer.AddRange(Enemy.Active);
            foreach (Enemy enemy in shockwaveBuffer)
            {
                if (enemy.IsAlive && Geometry2D.CirclesOverlap(position, stats.shockwaveRadius, enemy.Position, enemy.Radius))
                    enemy.Damage(stats.shockwaveDamage, DamageSource.Shockwave);
            }
        }

        private void OnDashStarted()
        {
            CometStats stats = Stats;
            if (stats == null || stats.minesPerDash <= 0) return;

            Vector2 origin = CometController.Instance.Position;
            for (int i = 0; i < stats.minesPerDash; i++)
            {
                Vector2 offset = i == 0 ? Vector2.zero : Random.insideUnitCircle.normalized * 0.8f;
                GetMine().Place(origin + offset);
            }
        }

        /// <summary>Inferno Web evolution: every wall bounce erupts in a shockwave.</summary>
        private void OnWallBounced()
        {
            CometStats stats = Stats;
            if (stats == null || stats.bounceShockwaveRadius <= 0f) return;

            Vector2 origin = CometController.Instance.Position;
            EffectSpawner.Shockwave(origin, stats.bounceShockwaveRadius);
            var targets = new List<Enemy>();
            foreach (Enemy enemy in Enemy.Active)
            {
                if (enemy.IsAlive && Geometry2D.CirclesOverlap(origin, stats.bounceShockwaveRadius, enemy.Position, enemy.Radius))
                    targets.Add(enemy);
            }
            foreach (Enemy enemy in targets)
                enemy.Damage(stats.shockwaveDamage, DamageSource.Shockwave);
        }

        /// <summary>Overload upgrade: every N combo kills, zap everything nearby.</summary>
        private void OnComboChanged(int combo)
        {
            CometStats stats = Stats;
            if (stats == null || stats.overloadEvery <= 0 || combo <= 0 || combo % stats.overloadEvery != 0) return;

            Vector2 origin = CometController.Instance.Position;
            EffectSpawner.Shockwave(origin, OverloadRadius);
            ScreenShake.Add(0.35f);

            // Local list: the nova's kills raise the combo and can set off another nova mid-loop.
            var targets = new List<Enemy>();
            foreach (Enemy enemy in Enemy.Active)
            {
                if (enemy.IsAlive && (enemy.Position - origin).sqrMagnitude <= OverloadRadius * OverloadRadius)
                    targets.Add(enemy);
            }
            foreach (Enemy enemy in targets)
            {
                EffectSpawner.Lightning(origin, enemy.Position, NeonColors.Player);
                // Chain damage, so the nova can't set off more chains.
                enemy.Damage(1f, DamageSource.Chain);
            }
        }

        private FriendlyMine GetMine()
        {
            foreach (FriendlyMine mine in mines)
                if (!mine.IsActive) return mine;

            GameObject mineObject = new GameObject("Friendly Mine");
            mineObject.transform.SetParent(transform, false);
            FriendlyMine created = mineObject.AddComponent<FriendlyMine>();
            mineObject.SetActive(false);
            mines.Add(created);
            return created;
        }

        private void OnEnemyKilled(Enemy enemy)
        {
            CometStats stats = Stats;
            if (stats == null) return;

            // Only direct hits chain, so one kill can't cascade forever.
            bool direct = enemy.LastDamageSource == DamageSource.Dash || enemy.LastDamageSource == DamageSource.Shockwave;
            if (!direct) return;

            Vector2 origin = enemy.Position;
            if (stats.chainTargets > 0) Arc(origin, stats.chainTargets, stats.chainRange, enemy);
            if (stats.shatterFragments > 0) Shatter(origin, stats.shatterFragments);
        }

        private void Arc(Vector2 origin, int targets, float range, Enemy source)
        {
            arcBuffer.Clear();
            foreach (Enemy other in Enemy.Active)
            {
                if (other != source && other.IsAlive && (other.Position - origin).sqrMagnitude <= range * range)
                    arcBuffer.Add(other);
            }
            arcBuffer.Sort((a, b) => (a.Position - origin).sqrMagnitude.CompareTo((b.Position - origin).sqrMagnitude));

            for (int i = 0; i < targets && i < arcBuffer.Count; i++)
            {
                EffectSpawner.Lightning(origin, arcBuffer[i].Position, NeonColors.Player);
                arcBuffer[i].Damage(1f, DamageSource.Chain);
            }
        }

        private void Shatter(Vector2 origin, int count)
        {
            float start = Random.value * Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float angle = start + i * Mathf.PI * 2f / count;
                GetFragment().Launch(origin, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
            }
        }

        private Fragment GetFragment()
        {
            foreach (Fragment fragment in fragments)
            {
                if (!fragment.IsActive) return fragment;
            }

            GameObject fragmentObject = new GameObject("Fragment");
            fragmentObject.transform.SetParent(transform, false);
            Fragment created = fragmentObject.AddComponent<Fragment>();
            fragmentObject.SetActive(false);
            fragments.Add(created);
            return created;
        }
    }

}
