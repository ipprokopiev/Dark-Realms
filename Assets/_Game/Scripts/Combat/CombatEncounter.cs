using System.Collections.Generic;
using UnityEngine;

namespace DarkRealms
{
    public sealed class CombatEncounter : MonoBehaviour
    {
        [SerializeField] private RavenwatchEnemy[] enemies;
        [SerializeField] private RavenwatchEnemy[] additional;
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
        public void SetAdditional(RavenwatchEnemy[] guardians) => additional = guardians;

        public int HitArea(Vector3 center, float radius, int damage, LayerMask obstacles, bool slows = false)
        {
            int dealt = 0;
            HitGroup(enemies);
            HitGroup(additional);
            return dealt;

            void HitGroup(RavenwatchEnemy[] group)
            {
                foreach (var enemy in group)
                    if (enemy.isActiveAndEnabled && enemy.Vitals.IsAlive &&
                        CombatTargeting.CanReach(center, enemy.transform.position, radius, obstacles))
                    {
                        int before = enemy.Vitals.Health;
                        enemy.ReceiveHit(damage);
                        dealt += before - enemy.Vitals.Health;
                        if (slows)
                            enemy.Slow(2.4f);
                    }
            }
        }

        public void ResetEnemies()
        {
            foreach (var enemy in enemies)
                enemy.ResetEnemy();
        }
    }
}
