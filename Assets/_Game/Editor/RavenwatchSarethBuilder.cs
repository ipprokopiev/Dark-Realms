using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        public static void AddSarethOpening()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            BuildSareth(UnityEngine.Object.FindAnyObjectByType<WorldJourney>(),
                UnityEngine.Object.FindAnyObjectByType<CombatEncounter>(),
                UnityEngine.Object.FindAnyObjectByType<LootRewards>(), UnityEngine.Object.FindAnyObjectByType<PlayerMotor>());
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The Sareth opening could not be saved.");
        }

        private static void BuildSareth(WorldJourney world, CombatEncounter encounter, LootRewards loot, PlayerMotor player)
        {
            if (GameObject.Find("/City of Golden Dust"))
                return;
            var sand = MaterialAt("Sareth Sand", "#92734f");
            var stone = MaterialAt("Sareth Sandstone", "#c5a577");
            var shadow = MaterialAt("Sareth Oxide", "#795349");
            var teal = MaterialAt("Sareth Glazed Tile", "#3b827e");
            var cloth = MaterialAt("Sareth Linen", "#dfcda0");
            var glow = MaterialAt("Sareth Guide Light", "#f7ba6b", "#f7ba6b");
            var city = Territory(WorldArea.GoldenDust, "City of Golden Dust", sand);
            var desert = Territory(WorldArea.EndlessDesert, "The Endless Desert", sand);
            var camp = GameObject.Find("/Ravenwatch Camp").transform;
            var arrival = Group("Golden Dust arrival", city, new Vector3(0, .05f, -12));
            var trail = Group("Desert arrival", desert, new Vector3(0, .05f, -15));
            var passage = Site("Caravan to Sareth", camp, new Vector3(-13.8f, .05f, 4), WorldArea.Camp, SiteAction.Travel, WorldArea.GoldenDust);
            var returnCamp = Site("Caravan to Ravenwatch", city, new Vector3(0, .05f, -15), WorldArea.GoldenDust, SiteAction.Travel, WorldArea.Camp);
            var desertGate = Site("The Endless Desert", city, new Vector3(0, .05f, 14), WorldArea.GoldenDust, SiteAction.Travel, WorldArea.EndlessDesert);
            var returnCity = Site("City of Golden Dust", desert, new Vector3(0, .05f, -19), WorldArea.EndlessDesert, SiteAction.Travel, WorldArea.GoldenDust);
            var contact = Site("Expedition Archivist", city, new Vector3(-3.2f, .05f, 0), WorldArea.GoldenDust, SiteAction.SarethContact, WorldArea.GoldenDust);
            var inscription = Site("Buried Inscription", desert, new Vector3(0, .05f, 15), WorldArea.EndlessDesert, SiteAction.SarethInscription, WorldArea.EndlessDesert);

            Part("Archivist linen robe", contact.transform, Vector3.up * .74f, new Vector3(.65f, .73f, .46f), cloth, PrimitiveType.Capsule);
            Part("Archivist sash", contact.transform, new Vector3(0, .82f, -.23f), new Vector3(.51f, .13f, .09f), teal);
            Part("Archivist face", contact.transform, Vector3.up * 1.57f, new Vector3(.32f, .39f, .31f), shadow, PrimitiveType.Sphere);
            Part("Wrapped headdress", contact.transform, Vector3.up * 1.76f, new Vector3(.45f, .22f, .38f), cloth, PrimitiveType.Sphere);
            Part("Unearthed tablet", inscription.transform, new Vector3(0, .65f, .31f), new Vector3(1.35f, 1.3f, .21f), shadow)
                .transform.localRotation = Quaternion.Euler(12, 0, 0);
            for (int line = 0; line < 5; line++)
                Part("Inscription line", inscription.transform, new Vector3(0, .43f + line * .15f, .09f - line * .03f),
                    new Vector3(.78f - line * .04f, .027f, .026f), glow);

            for (int i = -7; i <= 7; i++)
                Part("Glazed avenue paving", city, new Vector3(0, .035f, i * 2f), new Vector3(5.3f, .065f, 1.92f),
                    i % 3 == 0 ? teal : stone);
            foreach (float hand in new[] { -1f, 1f })
            {
                for (int i = 0; i < 4; i++)
                {
                    float z = -10 + i * 6.4f;
                    var house = Group("Sandstone courtyard house", city, new Vector3(hand * (8.4f + i % 2), 0, z));
                    Primitive("House volume", house, Vector3.up * 1.3f, new Vector3(4.5f, 2.6f, 3.6f), stone, PrimitiveType.Cube, true);
                    Part("Roof parapet", house, Vector3.up * 2.68f, new Vector3(4.72f, .24f, 3.8f), shadow);
                    Part("Glazed doorway", house, new Vector3(0, .81f, -1.82f), new Vector3(.95f, 1.63f, .10f), teal);
                }
                for (int i = 0; i < 7; i++)
                {
                    float z = -15 + i * 4.9f;
                    float x = hand * (8.5f + i % 3 * 3.2f);
                    Part("Wind-carved dune", desert, new Vector3(x, -.29f, z),
                        new Vector3(5.9f, 1.13f + i % 2 * .7f, 3.65f), sand, PrimitiveType.Sphere);
                    Part("Half-buried pillar", desert, new Vector3(hand * 4.9f, .57f, z),
                        new Vector3(.74f, 1.28f, .76f), i % 2 == 0 ? stone : shadow)
                        .transform.localRotation = Quaternion.Euler(0, i * 19, -hand * 12);
                }
                Primitive("Excavation gate pier", desert, new Vector3(hand * 2.7f, 1.5f, 17.3f),
                    new Vector3(.94f, 3f, 1.05f), stone, PrimitiveType.Cube, true);
            }
            Part("Excavation gate lintel", desert, new Vector3(0, 2.95f, 17.3f), new Vector3(6.5f, .46f, .86f), shadow);
            BakeSurface(city.gameObject, "Golden Dust Navigation");
            BakeSurface(desert.gameObject, "Endless Desert Navigation");

            var feedback = encounter.GetComponentInChildren<CombatFeedback>();
            var vitals = player.GetComponent<CombatVitals>();
            var mummy = CreateProfile("Sareth Mummy Combat", 135, 0, 0, 0, 8, 24, 2.65f,
                CreateAttack("Sareth Mummy Strike", 21, 1.9f, 0, 0, .62f, .96f));
            var guard = CreateProfile("Sareth Sentinel Combat", 182, 0, 0, 0, 9, 25, 2.3f,
                CreateAttack("Sareth Sentinel Strike", 27, 2.3f, 0, 0, .78f, 1.15f));
            var patrol = Enumerable.Range(0, 5).Select(i =>
            {
                bool sentinel = i >= 3;
                var enemy = CreateEnemy(sentinel ? "Sareth Sentinel" : "Sareth Mummy", desert,
                    new Vector3((i % 3 - 1) * 2.65f, .05f, -4f + i * 3.2f), sentinel ? guard : mummy, vitals, feedback, sentinel);
                var rig = enemy.transform.Find("Enemy Pose");
                if (!sentinel)
                    for (int strip = 0; strip < 6; strip++)
                    {
                        var wrap = Part("Burial linen wrap", rig, new Vector3(0, .88f + strip * .092f, .033f),
                            new Vector3(.46f, .082f, .28f), cloth, PrimitiveType.Sphere);
                        wrap.transform.localRotation = Quaternion.Euler(0, 0, strip % 2 == 0 ? 9 : -8);
                    }
                return enemy;
            }).ToArray();
            var field = AssetDatabase.LoadAssetAtPath<LootTable>(Settings + "/Expedition Road Loot.asset");
            loot.AddWorldRewards(patrol.Select(enemy => new LootRewards.Reward { Enemy = enemy, Table = field, Experience = 45 }).ToArray());
            encounter.AddWorldEnemies(patrol);
            world.ConfigureSareth(arrival, trail, patrol, new[] { passage, returnCamp, desertGate, returnCity, contact, inscription });

            Transform Territory(WorldArea area, string title, Material ground)
            {
                var root = new GameObject(title).transform;
                root.position = Vector3.right * WorldAreaSize.SarethCenterX(area);
                Vector2 dimensions = WorldAreaSize.Ground(area);
                Primitive("Sareth ground", root, Vector3.down * .18f,
                    new Vector3(dimensions.x, .38f, dimensions.y), ground, PrimitiveType.Cube, true).layer = GroundLayer;
                return root;
            }

            WorldSite Site(string title, Transform parent, Vector3 position, WorldArea area, SiteAction action, WorldArea destination) =>
                CreateSite(title, parent, position, area, action, destination, glow);
        }
    }
}
