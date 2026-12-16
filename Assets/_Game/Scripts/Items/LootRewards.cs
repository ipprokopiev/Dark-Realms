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
        [SerializeField] private Material[] potionHighlights;
        public IReadOnlyList<Reward> Rules => rewards;
        public void AddWorldRewards(Reward[] sources)
        {
            var combined = new List<Reward>(rewards);
            combined.AddRange(sources);
            rewards = combined.ToArray();
        }
        public static string EnemyKey(Reward reward) =>
            BalanceProfile.EnemyKey(reward.Enemy.name, reward.Table ? reward.Table.name : "");
        [SerializeField] private HeroProgression progression;
        [SerializeField] private HeroInventory inventory;
        private readonly List<GroundLoot> drops = new();
        private readonly List<(CombatVitals Vitals, Action Handler)> handlers = new();
        private readonly Random random = new();
        public string Notice { get; private set; }
        private float hideNoticeAt;
        private int defeats, potionsDropped;

        public void Configure(HeroProgression hero, HeroInventory bag, Reward[] sources,
            GroundLoot lootTemplate, Material[] rarityMaterials)
        {
            progression = hero;
            inventory = bag;
            rewards = sources;
            template = lootTemplate;
            highlights = rarityMaterials;
        }

        public void ConfigurePotions(Material life, Material mana) => potionHighlights = new[] { life, mana };

        internal ItemRoll GenerateSecretReward(WorldArea area, RavenwatchEnemy guard, int seed)
        {
            string id = area.ToString();
            var rule = Array.Find(GameBalance.Settings.chests ?? Array.Empty<BalanceChest>(), chest => chest?.id == id);
            var random = new Random(seed);
            foreach (var reward in rewards)
                if (reward.Enemy == guard && reward.Table)
                    return rule == null ? reward.Table.Generate(random) : GameBalance.Roll(rule.drops, random,
                        reward.Table.RareChance, reward.Table.MagicChance, reward.Table.MaxAffixPower);
            return null;
        }

        private void Start()
        {
            foreach (var reward in rewards)
                RegisterReward(reward);
        }

        internal void RegisterDungeonEnemy(RavenwatchEnemy enemy, RavenwatchEnemy source)
        {
            foreach (var reward in rewards)
                if (reward.Enemy == source)
                {
                    var copy = reward;
                    copy.Enemy = enemy;
                    RegisterReward(copy);
                    return;
                }
        }

        private void RegisterReward(Reward reward)
        {
            var rule = GameBalance.EnemyRule(reward.Enemy.name, reward.Table);
            if (rule != null)
                reward.Enemy.ApplyBalance(rule);
            Action handler = () => Drop(reward);
            var vitals = reward.Enemy.GetComponent<CombatVitals>();
            handlers.Add((vitals, handler));
            vitals.Died += handler;
        }

        private void OnDestroy()
        {
            foreach (var source in handlers)
                if (source.Vitals)
                    source.Vitals.Died -= source.Handler;
        }

        private void Update()
        {
            if (Time.unscaledTime >= hideNoticeAt)
                Notice = null;
        }

        public bool CanReach(GroundLoot drop, Vector3 position) =>
            drop && drop.gameObject.activeSelf && CombatTargeting.InRange(position, drop.transform.position, GameBalance.Settings.pickupRange) &&
            !NavMesh.Raycast(position, drop.transform.position, out _, NavMesh.AllAreas);

        public GroundLoot NearestReachable(Vector3 position)
        {
            GroundLoot nearest = null;
            bool nearestCollectable = false;
            float distance = float.PositiveInfinity;
            foreach (var drop in drops)
            {
                if (!CanReach(drop, position))
                    continue;
                float candidate = (drop.transform.position - position).sqrMagnitude;
                bool collectable = drop.Potion is { } kind ? inventory.CanStorePotion(kind) : inventory.CanStore(drop.Item);
                if ((nearestCollectable && !collectable) || (nearestCollectable == collectable && candidate >= distance))
                    continue;
                nearest = drop;
                nearestCollectable = collectable;
                distance = candidate;
            }
            return nearest;
        }

        public bool TryPickup(GroundLoot drop, Vector3 position)
        {
            if (!CanReach(drop, position) || !drops.Contains(drop))
                return false;
            bool stored = drop.Potion is { } kind ? inventory.StorePotion(kind) : inventory.Store(drop.Item);
            if (!stored)
            {
                ShowNotice(drop.Potion.HasValue ? "Potion belt full" : "Inventory full");
                return false;
            }
            drops.Remove(drop);
            drop.gameObject.SetActive(false);
            Destroy(drop.gameObject);
            ShowNotice($"Picked up {drop.DisplayName}");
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
            defeats = potionsDropped = 0;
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
            var settings = GameBalance.Settings;
            var rule = GameBalance.EnemyRule(reward.Enemy.name, reward.Table);
            int experience = Mathf.RoundToInt(Mathf.Clamp(rule?.experience ?? reward.Experience, 0, 100000) * settings.xpPercent / 100f);
            progression.GrantExperience(experience);
            inventory.GrantGold(settings.goldPerKill);
            var item = rule != null ? GameBalance.Roll(rule, random) : DefaultDrop();
            if (item != null)
            {
                if (rule == null)
                {
                    bool boss = reward.Enemy.TryGetComponent<BossCombat>(out _);
                    bool elite = reward.Enemy.IsElite;
                    int roll = random.Next(100);
                    if (roll < (boss ? 40 : elite ? 15 : 3))
                        item.Promote(ItemRarity.Legendary);
                    else if (roll < (boss ? 80 : elite ? 40 : 10) &&
                             ItemRoll.Family(item.Definition.Slot) != RelicSet.None)
                        item.Promote(ItemRarity.Set);
                }
                Place(item, reward.Enemy.transform.position);
            }
            defeats++;
            if (settings.potionDrop < 0 ? defeats <= 2 || defeats % 2 == 0 : random.Next(100) < settings.potionDrop)
                PlacePotion(reward.Enemy.transform);
            ShowNotice(progression.Level > previous ? $"Level {progression.Level}  ·  Press I to spend points" :
                settings.goldPerKill > 0 ? $"+{experience} XP  ·  +{settings.goldPerKill} gold" :
                experience > 0 ? $"+{experience} XP" : "");

            ItemRoll DefaultDrop()
            {
                bool boss = reward.Enemy.TryGetComponent<BossCombat>(out _);
                int chance = boss ? settings.bossDrop : settings.normalDrop;
                return reward.Table && random.Next(100) < chance ? reward.Table.Generate(random) : null;
            }
        }

        private void PlacePotion(Transform enemy)
        {
            Vector3 position = enemy.position;
            for (int step = 0; step < 8; step++)
            {
                var offset = Quaternion.AngleAxis(step * 45f, Vector3.up) * enemy.right * 1.05f;
                if (!NavMesh.SamplePosition(position + offset, out var surface, .42f, NavMesh.AllAreas) ||
                    NavMesh.Raycast(position, surface.position, out _, NavMesh.AllAreas) ||
                    drops.Exists(drop => CombatTargeting.InRange(drop.transform.position, surface.position, .8f)))
                    continue;
                position = surface.position;
                break;
            }
            var kind = (potionsDropped++ % 2 == 0) ? PotionKind.Life : PotionKind.Mana;
            var potion = Instantiate(template, position, Quaternion.identity, transform);
            potion.AssignPotion(kind, potionHighlights[(int)kind]);
            drops.Add(potion);
        }

        private void Place(ItemRoll item, Vector3 position)
        {
            if (NavMesh.SamplePosition(position, out var surface, 1.25f, NavMesh.AllAreas))
                position = surface.position;
            var drop = Instantiate(template, position, Quaternion.identity, transform);
            drop.Assign(item, highlights[Mathf.Min((int)item.Rarity, highlights.Length - 1)]);
            drops.Add(drop);
        }

        private void ShowNotice(string value)
        {
            Notice = value;
            hideNoticeAt = Time.unscaledTime + 3.2f;
        }
    }
}
