using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = System.Random;

namespace DarkRealms
{
    public sealed class LootRewards : MonoBehaviour
    {
        [Serializable]
        public struct Reward
        {
            public RavenwatchEnemy Enemy;
            public int Experience;
            public LootTable Table;
        }

        [SerializeField] private Reward[] rewards;
        [SerializeField] private GroundLoot template;
        [SerializeField] private Material[] highlights;
        [SerializeField, Min(.1f)] private float pickupRange = 2.2f;
        [SerializeField] private HeroProgression progression;
        [SerializeField] private HeroInventory inventory;
        private readonly List<GroundLoot> drops = new();
        private readonly List<Action> handlers = new();
        private readonly Random random = new();
        public string Notice { get; private set; }
        private float hideNoticeAt;

        public void Configure(HeroProgression hero, HeroInventory bag, Reward[] sources,
            GroundLoot lootTemplate, Material[] rarityMaterials)
        {
            progression = hero;
            inventory = bag;
            rewards = sources;
            template = lootTemplate;
            highlights = rarityMaterials;
        }

        private void Start()
        {
            foreach (var reward in rewards)
            {
                Action handler = () => Drop(reward);
                handlers.Add(handler);
                reward.Enemy.GetComponent<CombatVitals>().Died += handler;
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < handlers.Count; i++)
                if (rewards[i].Enemy)
                    rewards[i].Enemy.GetComponent<CombatVitals>().Died -= handlers[i];
        }

        private void Update()
        {
            if (Time.unscaledTime >= hideNoticeAt)
                Notice = null;
        }

        public bool CanReach(GroundLoot drop, Vector3 position) =>
            drop && drop.gameObject.activeSelf && CombatTargeting.InRange(position, drop.transform.position, pickupRange) &&
            !NavMesh.Raycast(position, drop.transform.position, out _, NavMesh.AllAreas);

        public GroundLoot NearestReachable(Vector3 position)
        {
            GroundLoot nearest = null;
            float distance = float.PositiveInfinity;
            foreach (var drop in drops)
            {
                if (!drop)
                    continue;
                float candidate = (drop.transform.position - position).sqrMagnitude;
                if (candidate >= distance || !CanReach(drop, position))
                    continue;
                nearest = drop;
                distance = candidate;
            }
            return nearest;
        }

        public bool TryPickup(GroundLoot drop, Vector3 position)
        {
            if (!CanReach(drop, position) || !drops.Contains(drop))
                return false;
            if (!inventory.Store(drop.Item))
            {
                ShowNotice("Inventory full");
                return false;
            }
            drops.Remove(drop);
            drop.gameObject.SetActive(false);
            Destroy(drop.gameObject);
            ShowNotice($"Picked up {drop.Item.DisplayName}");
            return true;
        }

        public void Clear()
        {
            foreach (var drop in drops)
            {
                drop.gameObject.SetActive(false);
                Destroy(drop.gameObject);
            }
            drops.Clear();
            Notice = null;
        }

        public bool DropFromInventory(ItemRoll item, Transform hero)
        {
            for (int step = 0; step < 8; step++)
            {
                var forward = Quaternion.AngleAxis(step * 45f, Vector3.up) * hero.forward;
                if (!NavMesh.SamplePosition(hero.position + forward * 1.1f, out var hit, .55f, NavMesh.AllAreas)
                    || drops.Exists(drop => CombatTargeting.InRange(drop.transform.position, hit.position, .8f)))
                    continue;
                if (!inventory.Remove(item))
                    return false;
                Place(item, hit.position);
                ShowNotice($"Dropped {item.DisplayName}");
                return true;
            }
            return false;
        }

        private void Drop(Reward reward)
        {
            int previous = progression.Level;
            progression.GrantExperience(reward.Experience);
            if (reward.Table)
            {
                var item = reward.Table.Generate(random);
                Place(item, reward.Enemy.transform.position);
            }
            ShowNotice(progression.Level > previous ? $"Level {progression.Level}  ·  Press I to spend points" :
                $"+{reward.Experience} XP");
        }

        private void Place(ItemRoll item, Vector3 position)
        {
            if (NavMesh.SamplePosition(position, out var surface, 1.25f, NavMesh.AllAreas))
                position = surface.position;
            var drop = Instantiate(template, position, Quaternion.identity, transform);
            drop.Assign(item, highlights[(int)item.Rarity]);
            drops.Add(drop);
        }

        private void ShowNotice(string value)
        {
            Notice = value;
            hideNoticeAt = Time.unscaledTime + 3.2f;
        }
    }
}
