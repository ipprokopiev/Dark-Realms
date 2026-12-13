using System.Collections.Generic;
using UnityEngine;

namespace DarkRealms
{
    public sealed class CombatEncounter : MonoBehaviour
    {
        [SerializeField] private RavenwatchEnemy[] enemies;
        public IReadOnlyList<RavenwatchEnemy> Guardians => enemies;
        public int Total => enemies.Length;
        public int Remaining
        {
            get
            {
                int alive = 0;
                foreach (var enemy in enemies)
                    if (enemy.Vitals.IsAlive)
                        alive++;
                return alive;
            }
        }

        public void Configure(RavenwatchEnemy[] guardians) => enemies = guardians;

        public void HitArea(Vector3 center, float radius, int damage, LayerMask obstacles)
        {
            foreach (var enemy in enemies)
                if (enemy.Vitals.IsAlive && CombatTargeting.CanReach(center, enemy.transform.position, radius, obstacles))
                    enemy.ReceiveHit(damage);
        }

        public void ResetEnemies()
        {
            foreach (var enemy in enemies)
                enemy.ResetEnemy();
        }
    }
}
