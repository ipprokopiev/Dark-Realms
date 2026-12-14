using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private const string LabyrinthName = "The Crystal Labyrinth";
        private const string EmpireName = "The Buried Empire";

        public static void AddSarethFinale()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            BuildSarethFinale(UnityEngine.Object.FindAnyObjectByType<WorldJourney>(),
                UnityEngine.Object.FindAnyObjectByType<CombatEncounter>(),
                UnityEngine.Object.FindAnyObjectByType<LootRewards>(), UnityEngine.Object.FindAnyObjectByType<PlayerMotor>());
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The Sareth finale could not be saved.");
        }

        private static void BuildSarethFinale(WorldJourney world, CombatEncounter encounter, LootRewards loot, PlayerMotor player)
        {
            if (GameObject.Find("/" + LabyrinthName))
                return;
            const WorldArea maze = WorldArea.CrystalLabyrinth;
            const WorldArea empire = WorldArea.BuriedEmpire;
            var desert = GameObject.Find("/The Endless Desert").transform;
            var dark = MaterialAt("Sareth Obsidian", "#383647");
            var stone = MaterialAt("Sareth Vault Stone", "#64534e");
            var brass = MaterialAt("Sareth Imperial Brass", "#b99359");
            var crystal = MaterialAt("Sareth Soul Crystal", "#68e5da", "#317b7b");
            var soul = MaterialAt("Sareth Devoured Soul", "#bca2ff", "#794bcb");
            var labyrinth = Territory(LabyrinthName, maze);
            var arena = Territory(EmpireName, empire);
            var mazeArrival = Group("Labyrinth checkpoint", labyrinth, new Vector3(0, .05f, -19));
            var arenaArrival = Group("Imperial checkpoint", arena, new Vector3(0, .05f, -17));
            var passages = new[]
            {
                Site(LabyrinthName, desert, new Vector3(16f, .05f, 18f), WorldArea.EndlessDesert, SiteAction.Travel, maze),
                Site("Return to The Endless Desert", labyrinth, new Vector3(0, .05f, -21), maze, SiteAction.Travel, WorldArea.EndlessDesert),
                Site(EmpireName, labyrinth, new Vector3(0, .05f, 20), maze, SiteAction.Travel, empire),
                Site("Return to the Crystal Labyrinth", arena, new Vector3(0, .05f, -19), empire, SiteAction.Travel, maze)
            };
            foreach (float side in new[] { -1f, 1f })
            {
                Wall(labyrinth, side * 16.4f, 0, 1, 45);
                Wall(arena, side * 16.4f, 0, 1, 41);
                for (int i = 0; i < 6; i++)
                {
                    Spire(labyrinth, new Vector3(side * (13.5f - i % 2), 0, -17 + i * 6.7f), crystal);
                    Spire(arena, new Vector3(side * 12.8f, 0, -14 + i * 5.3f), soul);
                }
            }
            Wall(labyrinth, -4.4f, -9, 23.8f, 1);
            Wall(labyrinth, 4.4f, 7, 23.8f, 1);
            Ring("Imperial arena inlay", arena, new Vector3(0, .04f, 1.5f), 8.6f, .1f, brass, 48);
            Ring("Soul well inlay", arena, new Vector3(0, .04f, 1.5f), 4.8f, .075f, soul, 40);
            Part("Imperial architrave", arena, new Vector3(0, 2.8f, 17.5f), new Vector3(8, .38f, 1), brass);
            Wall(arena, -3.8f, 17.5f, .85f, .95f);
            Wall(arena, 3.8f, 17.5f, .85f, .95f);
            BakeSurface(labyrinth.gameObject, "Crystal Labyrinth Navigation");
            BakeSurface(arena.gameObject, "Buried Empire Navigation");

            var hero = player.GetComponent<CombatVitals>();
            var feedback = encounter.GetComponentInChildren<CombatFeedback>();
            var crystalSites = new WorldSite[3];
            var guards = new RavenwatchEnemy[3];
            var vaultLoot = AssetDatabase.LoadAssetAtPath<LootTable>(Settings + "/Expedition Vault Loot.asset");
            var rewards = new LootRewards.Reward[4];
            var chambers = new[]
            {
                ("Echo Crystal", "Echo Golem", new Vector3(-8, .05f, -14)),
                ("Memory Crystal", "Memory Sentinel", new Vector3(8, .05f, -1)),
                ("Sovereign Crystal", "Sovereign Golem", new Vector3(-8, .05f, 14))
            };
            for (int i = 0; i < chambers.Length; i++)
            {
                var (label, guardian, position) = chambers[i];
                var site = Site(label, labyrinth, position, maze, SiteAction.AttuneSoulCrystal, maze);
                crystalSites[i] = site;
                Spire(site.transform, Vector3.zero, crystal);
                guards[i] = CreateEnemy(guardian, labyrinth, position + Vector3.right * 2.5f,
                    CreateProfile(guardian + " Combat", 155 + 30 * i, 0, 0, 0, 8, 14, 2.4f + .2f * i,
                        CreateAttack(guardian + " Strike", 23 + 3 * i, 2.1f, 0, 0, .69f, 1.05f)), hero, feedback, true);
                Spire(guards[i].transform.Find("Enemy Pose"), new Vector3(0, .72f, .23f), soul, .38f);
                rewards[i] = new LootRewards.Reward { Enemy = guards[i], Table = vaultLoot, Experience = 75 };
            }

            const string bossName = "The Devourer of Souls";
            var devourer = CreateEnemy(bossName, arena, new Vector3(0, .05f, 3f),
                CreateProfile(bossName + " Combat", 520, 0, 0, 0, 12, 24, 2.85f,
                    CreateAttack("Hollow Grasp", 29, 2.8f, 0, 0, .69f, 1f)), hero, feedback, true);
            var rig = devourer.transform.Find("Enemy Pose");
            rig.localScale *= 1.48f;
            for (int i = 0; i < 5; i++)
            {
                float angle = i * Mathf.PI * .4f;
                var shard = Part("Trapped soul", rig, new Vector3(Mathf.Sin(angle) * .59f, 1.4f + .1f * (i % 2), Mathf.Cos(angle) * .44f),
                    new Vector3(.16f, .37f, .15f), soul, PrimitiveType.Sphere);
                shard.transform.localRotation = Quaternion.Euler(22, i * 72, -20);
            }
            devourer.gameObject.AddComponent<BossCombat>().Configure(
                CreateBoss(bossName, "Choir of the Buried", "Hunger Unbound", .48f,
                    new[]
                    {
                        new BossMove("Soul Current", BossShape.Lane, 12, 1.35f, 1.22f, 1.05f, 37),
                        new BossMove("Imperial Dirge", BossShape.AroundCaster, 4.5f, 4.5f, 1.13f, 1.12f, 39)
                    },
                    new[]
                    {
                        new BossMove("Soul Collapse", BossShape.AtTarget, 12, 2.85f, .97f, .92f, 48),
                        new BossMove("Hunger Unbound", BossShape.AroundCaster, 5.6f, 5.6f, 1.05f, .94f, 51),
                        new BossMove("Last Soul Current", BossShape.Lane, 13, 1.75f, .95f, .88f, 46)
                    }), hero, feedback, CombatObstacles, true);
            rewards[3] = new LootRewards.Reward { Enemy = devourer, Table = vaultLoot, Experience = 300 };
            var enemies = new[] { guards[0], guards[1], guards[2], devourer };
            encounter.AddWorldEnemies(enemies);
            loot.AddWorldRewards(rewards);

            var records = Site("Imperial Records", arena, new Vector3(0, .05f, 17.4f), empire, SiteAction.ReadSarethRecords, empire);
            Part("Imperial archive lectern", records.transform, Vector3.up * .39f, new Vector3(1.3f, .77f, .77f), dark);
            Part("Engraved archive tablet", records.transform, Vector3.up * .86f, new Vector3(1.18f, .1f, .74f), brass)
                .transform.localRotation = Quaternion.Euler(12, 0, 0);
            records.gameObject.SetActive(false);
            world.ConfigureSarethFinale(mazeArrival, arenaArrival, crystalSites, guards, devourer, records, passages);
            DressSarethFinale(labyrinth, arena);

            Transform Territory(string title, WorldArea area)
            {
                var territory = new GameObject(title).transform;
                territory.position = Vector3.right * WorldAreaSize.SarethCenterX(area);
                Vector2 dimensions = WorldAreaSize.Ground(area);
                Primitive("Buried floor", territory, Vector3.down * .18f,
                    new Vector3(dimensions.x, .38f, dimensions.y), stone, PrimitiveType.Cube, true).layer = GroundLayer;
                return territory;
            }

            void Wall(Transform parent, float x, float z, float width, float depth)
            {
                Primitive("Imperial ashlar", parent, new Vector3(x, 1.24f, z),
                    new Vector3(width, 2.48f, depth), dark, PrimitiveType.Cube, true);
                Part("Imperial wall cap", parent, new Vector3(x, 2.5f, z),
                    new Vector3(width + .05f, .14f, depth + .05f), brass);
            }

            void Spire(Transform parent, Vector3 position, Material glow, float scale = 1f)
            {
                Part("Crystal socket", parent, position + Vector3.up * (.15f * scale),
                    new Vector3(.8f, .15f, .8f) * scale, dark, PrimitiveType.Cylinder);
                Part("Faceted soul crystal", parent, position + Vector3.up * (.82f * scale),
                    new Vector3(.51f, 1.03f, .51f) * scale, glow).transform.localRotation = Quaternion.Euler(21, 41, -18);
            }

            WorldSite Site(string title, Transform parent, Vector3 position, WorldArea area, SiteAction action, WorldArea destination) =>
                CreateSite(title, parent, position, area, action, destination, crystal);
        }
    }
}
