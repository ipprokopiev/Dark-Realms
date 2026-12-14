using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private const string KingsTombName = "Tombs of the Eternal Kings";

        public static void AddKingsTomb()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            BuildKingsTomb(UnityEngine.Object.FindAnyObjectByType<WorldJourney>(),
                UnityEngine.Object.FindAnyObjectByType<CombatEncounter>(),
                UnityEngine.Object.FindAnyObjectByType<LootRewards>(), UnityEngine.Object.FindAnyObjectByType<PlayerMotor>());
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The kings' tomb could not be saved.");
        }

        private static void BuildKingsTomb(WorldJourney world, CombatEncounter encounter, LootRewards loot, PlayerMotor player)
        {
            if (GameObject.Find("/" + KingsTombName))
                return;
            var desert = GameObject.Find("/The Endless Desert").transform;
            var root = new GameObject(KingsTombName).transform;
            root.position = Vector3.right * 650f;
            var actors = new GameObject(KingsTombName + " Actors").transform;
            actors.position = root.position;

            var stone = MaterialAt("Kings Tomb Sandstone", "#8b684e");
            var ashlar = MaterialAt("Kings Tomb Ashlar", "#503c37");
            var paving = MaterialAt("Kings Tomb Paving", "#a38a6b");
            var glaze = MaterialAt("Kings Tomb Glaze", "#3c7774");
            var gold = MaterialAt("Kings Tomb Gold", "#d4a554");
            var beacon = MaterialAt("Kings Tomb Flame", "#ffc381", "#ffc381");
            const WorldArea tomb = WorldArea.EternalKings;
            var entrance = CreateSite(KingsTombName, desert, new Vector3(0, .05f, 19.5f), WorldArea.EndlessDesert,
                SiteAction.Travel, tomb, beacon);
            var arrival = Group("Tomb checkpoint", actors, new Vector3(0, .05f, .3f));
            var exit = CreateSite("Return to The Endless Desert", actors, new Vector3(0, .05f, -1.65f), tomb,
                SiteAction.Travel, WorldArea.EndlessDesert, beacon);
            var sarcophagus = CreateSite("Royal Sarcophagus", actors, Vector3.zero, tomb,
                SiteAction.ClaimKingsTreasure, tomb, beacon);
            Part("Sarcophagus base", sarcophagus.transform, new Vector3(0, .23f, 0), new Vector3(1.05f, .45f, 1.65f), stone);
            Part("Glazed lid", sarcophagus.transform, new Vector3(0, .49f, 0), new Vector3(1f, .18f, 1.55f), glaze);
            Part("Royal seal", sarcophagus.transform, new Vector3(0, .61f, 0), new Vector3(.35f, .045f, .35f), gold, PrimitiveType.Cylinder);
            sarcophagus.gameObject.SetActive(false);

            var hero = player.GetComponent<CombatVitals>();
            var feedback = encounter.GetComponentInChildren<CombatFeedback>();
            const string wardenName = "Royal Tomb Warden";
            const string keeperName = "Keeper of the Eternal Kings";
            var warden = CreateEnemy(wardenName, actors, Vector3.zero, CreateProfile(wardenName + " Combat",
                164, 0, 0, 0, 8, 24, 2.8f, CreateAttack(wardenName + " Strike", 24, 1.95f, 0, 0, .58f, 1)),
                hero, feedback, false);
            var keeper = CreateEnemy(keeperName, actors, Vector3.zero, CreateProfile(keeperName + " Combat",
                315, 0, 0, 0, 9, 25, 2.65f, CreateAttack(keeperName + " Strike", 28, 2.25f, 0, 0, .7f, 1.1f)),
                hero, feedback, true);
            var pose = keeper.transform.Find("Enemy Pose");
            pose.localScale *= 1.2f;
            Part("Keeper crown", pose, new Vector3(0, 1.88f, 0), new Vector3(.43f, .08f, .38f), gold, PrimitiveType.Cylinder);
            keeper.gameObject.AddComponent<BossCombat>().Configure(CreateBoss(keeperName, "Royal Vigil", "Wrath of the Kings", .5f,
                new[]
                {
                    new BossMove("Sandstone Cleave", BossShape.Lane, 6f, 1.15f, 1.08f, .9f, 32),
                    new BossMove("Burial Seal", BossShape.AtTarget, 6.2f, 1.65f, 1f, .92f, 29)
                },
                new[]
                {
                    new BossMove("Kings' Judgment", BossShape.AroundCaster, 3.35f, 3.35f, 1.05f, .95f, 39),
                    new BossMove("Shattered Dynasty", BossShape.AtTarget, 6.4f, 2.1f, .92f, .88f, 36)
                }), hero, feedback, CombatObstacles, true);
            var guards = new[] { warden, keeper };
            foreach (var guard in guards)
                guard.gameObject.SetActive(false);
            var dungeon = root.gameObject.AddComponent<CryptDungeon>();
            dungeon.Configure(ashlar, paving, stone, glaze, sarcophagus, guards, GroundLayer, 2);

            var guardDrops = AssetDatabase.LoadAssetAtPath<LootTable>(Settings + "/Expedition Vault Loot.asset");
            var axe = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Settings + "/Ravenwatch War Axe.asset");
            if (!axe)
                axe = CreateWarAxe();
            var royalAxe = CreateItem("sareth_kingguard_axe", "Sareth Kingsguard Axe", EquipmentSlot.Weapon,
                new Vector2Int(2, 3), new ItemBonuses { Damage = 19, Armor = 2, Health = 8 }, gold, Vector3.one);
            var item = new SerializedObject(royalAxe);
            Field(item, nameof(ItemDefinition.Model)).objectReferenceValue = axe.Model;
            Field(item, nameof(ItemDefinition.Portrait)).objectReferenceValue = axe.Portrait;
            item.ApplyModifiedPropertiesWithoutUndo();
            var reward = CreateLootTable("Eternal Kings Treasure", 100, 0, royalAxe);
            loot.AddWorldRewards(new[]
            {
                new LootRewards.Reward { Enemy = warden, Table = guardDrops, Experience = 60 },
                new LootRewards.Reward { Enemy = keeper, Experience = 140 }
            });
            encounter.AddWorldEnemies(guards);
            world.ConfigureKingsTomb(arrival, dungeon, reward, new[] { entrance, exit, sarcophagus });
        }
    }
}
