using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DarkRealms
{
    internal static class GameBalance
    {
        private static readonly Dictionary<string, BalanceEnemy> Enemies = new(StringComparer.Ordinal);
        private static readonly Dictionary<string, ItemDefinition> Catalog = new(StringComparer.Ordinal);
        private static readonly Dictionary<string, ItemBonuses> Overrides = new(StringComparer.Ordinal);
        internal static BalanceProfile Settings { get; private set; } = new();
        internal static BalanceHero Hero(HeroClass hero) => Array.Find(Settings.heroes ?? Array.Empty<BalanceHero>(),
            entry => entry != null && entry.id == hero.ToString());
        internal static BalanceSkill Skill(ActiveSkill skill) => Array.Find(Settings.skills ?? Array.Empty<BalanceSkill>(),
            entry => entry != null && entry.id == skill.ToString());
        internal static int Mana(ActiveSkill skill, int fallback) => Mathf.Clamp(Skill(skill)?.mana ?? fallback, 0, 100000);
        internal static int Damage(ActiveSkill skill, int fallback) => Mathf.Clamp(Skill(skill)?.damage ?? fallback, 0, 10000);
        internal static float Cooldown(ActiveSkill skill, float fallback) => Bounded(Skill(skill)?.cooldown ?? fallback, 0, 60, fallback);

        internal static void Reload(ItemDefinition[] items)
        {
            Enemies.Clear();
            Catalog.Clear();
            Overrides.Clear();
            foreach (var item in items)
                if (item)
                    Catalog[item.Id] = item;

            var profile = new BalanceProfile();
            string path = Environment.GetEnvironmentVariable("DARK_REALMS_BALANCE_FILE");
            if (string.IsNullOrEmpty(path) && !Application.isEditor)
                path = Path.Combine(Path.GetDirectoryName(Application.dataPath), BalanceProfile.FileName);
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                try
                {
                    JsonUtility.FromJsonOverwrite(File.ReadAllText(path), profile);
                    if (profile.version != 1)
                        throw new ArgumentException($"Unsupported balance file version: {profile.version}");
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
                {
                    Debug.LogWarning($"Dark Realms: using default balance settings. {exception.Message}");
                    profile = new BalanceProfile();
                }
            }

            profile.normalDrop = Mathf.Clamp(profile.normalDrop, 0, 100);
            profile.bossDrop = Mathf.Clamp(profile.bossDrop, 0, 100);
            profile.potionDrop = Mathf.Clamp(profile.potionDrop, -1, 100);
            profile.lifeRecovery = Mathf.Clamp(profile.lifeRecovery, 1, 100);
            profile.manaRecovery = Mathf.Clamp(profile.manaRecovery, 1, 100);
            profile.xpPercent = Mathf.Clamp(profile.xpPercent, 0, 500);
            profile.goldPerKill = Mathf.Clamp(profile.goldPerKill, 0, 10000);
            profile.potionCooldown = Bounded(profile.potionCooldown, 0f, 60f, 1.2f);
            profile.pickupRange = Bounded(profile.pickupRange, .5f, 15f, 2.2f);
            profile.respawnSeconds = Bounded(profile.respawnSeconds, 0, 3600, 60);
            profile.respawnDistance = Bounded(profile.respawnDistance, 0, 100, 12);
            profile.attackClickRadius = Bounded(profile.attackClickRadius, 0, 4, 1.15f);
            Settings = profile;
            foreach (var item in profile.items ?? Array.Empty<BalanceItem>())
            {
                if (item == null || string.IsNullOrEmpty(item.id) || !Catalog.ContainsKey(item.id))
                    continue;
                Overrides[item.id] = new ItemBonuses
                {
                    Damage = Mathf.Clamp(item.damage, 0, 2000), Armor = Mathf.Clamp(item.armor, 0, 2000),
                    Health = Mathf.Clamp(item.health, 0, 2000), LifeRegeneration = Bounded(item.regeneration, 0, 100, 0)
                };
            }
            foreach (var enemy in profile.enemies ?? Array.Empty<BalanceEnemy>())
                if (enemy != null && !string.IsNullOrEmpty(enemy.id))
                    Enemies[enemy.id] = enemy;
        }

        internal static ItemBonuses BonusesFor(ItemDefinition item) =>
            Overrides.TryGetValue(item.Id, out var bonuses) ? bonuses : item.BaseBonuses;

        internal static BalanceEnemy EnemyRule(string name, LootTable table) =>
            Enemies.TryGetValue(BalanceProfile.EnemyKey(name, table ? table.name : ""), out var rule) ? rule : null;

        internal static ItemRoll Roll(BalanceEnemy rule, System.Random random) =>
            Roll(rule.drops, random, rule.rareChance, rule.magicChance, rule.affixPower);

        internal static ItemRoll Roll(BalanceDrop[] drops, System.Random random, int rareChance, int magicChance, int affixPower)
        {
            int choice = random.Next(10000);
            foreach (var drop in drops ?? Array.Empty<BalanceDrop>())
            {
                if (drop == null || string.IsNullOrEmpty(drop.itemId) || !Catalog.TryGetValue(drop.itemId, out var item))
                    continue;
                choice -= Mathf.Clamp(drop.basisPoints, 0, 10000);
                if (choice < 0)
                {
                    int rare = Mathf.Clamp(rareChance, 0, 100);
                    return LootTable.RollRarity(item, random, rare, Mathf.Clamp(magicChance, 0, 100 - rare),
                        Mathf.Clamp(affixPower, 1, 100));
                }
            }
            return null;
        }

        private static float Bounded(float number, float min, float max, float fallback) =>
            float.IsNaN(number) || float.IsInfinity(number) ? fallback : Mathf.Clamp(number, min, max);
    }
}
