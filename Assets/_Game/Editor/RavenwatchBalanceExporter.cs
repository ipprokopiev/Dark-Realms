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
                    rule.drops = table.Items.Select((item, index) => new BalanceDrop
                    {
                        itemId = item.Id, basisPoints = total / table.Items.Length + (index < total % table.Items.Length ? 1 : 0)
                    }).ToArray();
                    return rule;
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
