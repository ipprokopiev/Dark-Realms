using System.Collections.Generic;
using UnityEngine;

namespace DarkRealms
{
    public sealed class CombatEncounter : MonoBehaviour
    {
        [SerializeField] private RavenwatchEnemy[] enemies;
        [SerializeField] private RavenwatchEnemy[] additional;
        private readonly List<RavenwatchEnemy> reinforcements = new();
        public IReadOnlyList<RavenwatchEnemy> Guardians => enemies;
        public int Total => enemies.Length;
        public int Remaining
        {
            get
            {
                int alive = 0;
                foreach (var enemy in enemies)
                    if (enemy.Vitals.IsAlive && !enemy.HasBeenDefeated)
                        alive++;
                return alive;
            }
        }

        public void Configure(RavenwatchEnemy[] guardians) => enemies = guardians;
        public void SetAdditional(RavenwatchEnemy[] guardians) => additional = guardians;
        internal void RegisterDungeonEnemy(RavenwatchEnemy enemy) => reinforcements.Add(enemy);
        public void AddWorldEnemies(RavenwatchEnemy[] creatures)
        {
            var combined = new List<RavenwatchEnemy>(additional);
            combined.AddRange(creatures);
            additional = combined.ToArray();
        }

        public int HitArea(Vector3 center, float radius, int damage, LayerMask obstacles, bool slows = false,
            RavenwatchEnemy except = null)
        {
            int dealt = 0;
            HitGroup(enemies);
            HitGroup(additional);
            HitGroup(reinforcements);
            return dealt;

            void HitGroup(IEnumerable<RavenwatchEnemy> group)
            {
                foreach (var enemy in group)
                    if (enemy != except && enemy.isActiveAndEnabled && enemy.Vitals.IsAlive && !enemy.HiddenByFog &&
                        CombatTargeting.CanReach(center, enemy.transform.position, radius, obstacles))
                    {
                        dealt += enemy.ReceiveHit(damage);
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
