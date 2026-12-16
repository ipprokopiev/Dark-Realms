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
            RavenwatchEnemy except = null, ActiveSkill source = ActiveSkill.Empty)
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
                        int hit = enemy.ReceiveHit(damage);
                        dealt += hit;
                        if (hit <= 0 || !enemy.Vitals.IsAlive)
                            continue;
                        enemy.ApplyCondition(source);
                        if (slows)
                            enemy.Slow(2.4f);
                    }
            }
        }

        internal RavenwatchEnemy FindNearbyThreat(Vector3 origin, float radius, LayerMask obstacles)
        {
            RavenwatchEnemy closest = null;
            float distanceLimit = radius * radius;
            Consider(enemies);
            Consider(additional);
            Consider(reinforcements);
            return closest;

            void Consider(IReadOnlyList<RavenwatchEnemy> group)
            {
                for (int i = 0; i < group.Count; i++)
                {
                    var enemy = group[i];
                    if (!enemy || !enemy.IsEngagingHero)
                        continue;
                    var position = enemy.transform.position;
                    var offset = position - origin;
                    if (Mathf.Abs(offset.y) > 1f)
                        continue;
                    offset.y = 0;
                    float distance = offset.sqrMagnitude;
                    if (distance > distanceLimit || !CombatTargeting.CanReach(origin, position, radius, obstacles))
                        continue;
                    closest = enemy;
                    distanceLimit = distance;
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
