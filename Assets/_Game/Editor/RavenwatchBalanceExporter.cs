using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private static void ExportBalanceDefaults(string directory)
        {
            var scene = EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                var roots = scene.GetRootGameObjects();
                var world = roots.SelectMany(root => root.GetComponentsInChildren<WorldJourney>(true)).Single();
                var loot = roots.SelectMany(root => root.GetComponentsInChildren<LootRewards>(true)).Single();
                var catalog = new SerializedObject(world).FindProperty("items");
                var profile = new BalanceProfile();
                var player = roots.SelectMany(root => root.GetComponentsInChildren<PlayerMotor>(true)).Single();
                var heroProfile = player.GetComponent<CombatVitals>().Profile;
                var classes = Enum.GetValues(typeof(HeroClass)).Cast<HeroClass>().ToArray();
                profile.heroes = classes.Select(hero => HeroStats.Defaults(hero, heroProfile, player.DefaultSpeed)).ToArray();
                profile.skills = new[]
                {
                    new BalanceSkill { id = "VeilBurst", name = "Veil Burst", category = "Общи",
                        damage = heroProfile.Skill.Damage, mana = heroProfile.Skill.ManaCost, cooldown = heroProfile.Skill.Recovery },
                    new BalanceSkill { id = "VeilStep", name = "Veil Step", category = "Общи",
                        cooldown = player.GetComponent<PlayerCombat>().DefaultStepCooldown }
                }.Concat(classes.SelectMany(hero => Enumerable.Range(0, ClassSkills.PerClass).Select(index =>
                {
                    var skill = ClassSkills.At(hero, index);
                    var value = ClassSkills.Default(skill);
                    return new BalanceSkill { id = skill.ToString(), name = value.Name, category = hero.ToString(),
                        damage = ClassSkills.DealsDamage(value.Effect) ? value.Power : 0, mana = value.Mana,
                        cooldown = value.Cooldown };
                }))).ToArray();
                profile.items = Enumerable.Range(0, catalog.arraySize)
                    .Select(index => (ItemDefinition)catalog.GetArrayElementAtIndex(index).objectReferenceValue)
                    .OrderBy(item => item.DisplayName, StringComparer.OrdinalIgnoreCase)
                    .Select(item => new BalanceItem
                    {
                        id = item.Id, name = item.DisplayName, slot = item.Slot.ToString(),
                        damage = item.BaseBonuses.Damage, armor = item.BaseBonuses.Armor,
                        health = item.BaseBonuses.Health, regeneration = item.BaseBonuses.LifeRegeneration
                    }).ToArray();
                profile.enemies = loot.Rules.Select(CreateEnemyRule)
                    .GroupBy(rule => rule.id, StringComparer.Ordinal).Select(group => group.First())
                    .OrderBy(rule => rule.name, StringComparer.OrdinalIgnoreCase).ToArray();
                profile.chests = roots.SelectMany(root => root.GetComponentsInChildren<CryptDungeon>(true))
                    .OrderBy(dungeon => dungeon.Area).Select(dungeon => new BalanceChest
                    {
                        id = dungeon.Area.ToString(), name = dungeon.name,
                        drops = Distribute(loot.Rules.First(rule => rule.Enemy == dungeon.TreasureGuard).Table, 10000)
                    }).ToArray();
                profile.halls = profile.chests.SelectMany(chest => Enumerable.Range(0, DungeonLayout.BattleHallCount).Select(hall =>
                {
                    var templates = world.HallTemplates(Enum.Parse<WorldArea>(chest.id));
                    var groups = Enumerable.Range(0, BalanceProfile.DefaultHallCount(hall))
                        .Select(i => templates[(hall + i) % templates.Count])
                        .Select(enemy => LootRewards.EnemyKey(loot.Rules.First(rule => rule.Enemy == enemy)))
                        .GroupBy(id => id).Select(group => new BalanceSpawn { id = group.Key, count = group.Count() });
                    return new BalanceHall { area = chest.id, name = chest.name, index = hall, enemies = groups.ToArray() };
                })).ToArray();
                File.WriteAllText(Path.Combine(directory, BalanceProfile.DefaultsFileName), JsonUtility.ToJson(profile, true));

                BalanceEnemy CreateEnemyRule(LootRewards.Reward reward)
                {
                    var table = reward.Table;
                    string tableName = table ? table.name : "";
                    var rule = new BalanceEnemy
                    {
                        id = BalanceProfile.EnemyKey(reward.Enemy.name, tableName),
                        name = reward.Enemy.name, table = tableName, experience = reward.Experience
                    };
                    var combat = reward.Enemy.GetComponent<CombatVitals>().Profile;
                    rule.health = combat.Health;
                    rule.damage = combat.Primary.Damage;
                    rule.speed = combat.MoveSpeed;
                    if (reward.Enemy.TryGetComponent<BossCombat>(out var boss))
                        rule.moves = Enumerable.Range(1, 2).SelectMany(phase => boss.Definition.Moves(phase)
                            .Select(move => new BalanceBossMove
                            {
                                name = move.Name, phase = phase, damage = move.Damage, reach = move.Reach,
                                size = move.Size, windup = move.Windup, recovery = move.Recovery
                            })).ToArray();
                    if (!table || table.Items.Length == 0)
                        return rule;
                    rule.rareChance = table.RareChance;
                    rule.magicChance = table.MagicChance;
                    rule.affixPower = table.MaxAffixPower;
                    int total = (reward.Enemy.TryGetComponent<BossCombat>(out _) ? profile.bossDrop : profile.normalDrop) * 100;
                    rule.drops = Distribute(table, total);
                    return rule;
                }

                BalanceDrop[] Distribute(LootTable table, int total)
                {
                    if (!table || table.Items.Length == 0)
                        return Array.Empty<BalanceDrop>();
                    return table.Items.Select((item, index) => new BalanceDrop
                    {
                        itemId = item.Id, basisPoints = total / table.Items.Length + (index < total % table.Items.Length ? 1 : 0)
                    }).ToArray();
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
