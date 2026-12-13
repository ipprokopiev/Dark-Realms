using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private static void ConfigureCastellan(RavenwatchEnemy castellan, CombatVitals hero, CombatFeedback feedback)
        {
            var definition = CreateBoss("The Crypt Castellan", "Keeper of the Gate", "The Broken Oath", .5f,
                new[]
                {
                    new BossMove("Rusted Cleave", BossShape.Lane, 4.7f, .9f, .87f, .95f, 23),
                    new BossMove("Tomb Bell", BossShape.AroundCaster, 2.95f, 2.95f, .9f, 1.03f, 26)
                },
                new[]
                {
                    new BossMove("Gravesplitter", BossShape.AtTarget, 5.2f, 1.42f, .78f, .93f, 25),
                    new BossMove("Broken Oath", BossShape.Lane, 5.1f, 1.05f, .76f, .95f, 29)
                });
            castellan.gameObject.AddComponent<BossCombat>().Configure(definition, hero, feedback, CombatObstacles, true);
            var rig = castellan.transform.Find("Enemy Pose");
            rig.localScale = Vector3.one * 1.31f;
            Part("Castellan's crest", rig, new Vector3(0, 1.93f, 0),
                new Vector3(.31f, .18f, .52f), MaterialAt("Royal Aged Gold", "#946e49"));
            var collider = castellan.GetComponent<CapsuleCollider>();
            collider.radius = .64f;
            collider.height = 2.5f;
            collider.center = Vector3.up * 1.18f;
        }

        private static (Transform Arrival, RavenwatchEnemy Queen, WorldSite Exit, WorldSite Record,
            WorldSite Chest, WorldSite[] Wards) CreateThrone(
            CombatVitals hero, CombatFeedback feedback)
        {
            var hall = new GameObject("Royal Catacombs").transform;
            hall.position = new Vector3(171f, 0f, 0f);
            var stone = MaterialAt("Royal Basalt", "#262837");
            var brick = MaterialAt("Royal Ashlar", "#454258");
            var tile = MaterialAt("Royal Blackglass", "#333848");
            var gold = MaterialAt("Royal Aged Gold", "#946e49");
            var violet = MaterialAt("Royal Violet", "#bda2ff", "#bda2ff");
            var azure = MaterialAt("Soullight", "#8cebd9", "#8cebd9");
            var cloth = MaterialAt("Elara Mourning", "#39283f");
            var silk = MaterialAt("Elara Mantle", "#63506c");
            var silver = MaterialAt("Elara Silver", "#b3a5bf");
            var slab = Primitive("Hall foundation", hall, new Vector3(0, -.18f, 0),
                new Vector3(23f, .38f, 27f), stone, PrimitiveType.Cube, true);
            slab.layer = GroundLayer;
            for (int z = -6; z <= 6; z++)
            for (int x = -5; x <= 5; x++)
            {
                var material = (x + z) % 3 == 0 ? tile : stone;
                Part("Hall slab", hall, new Vector3(x * 2f, .031f, z * 2f), new Vector3(1.94f, .05f, 1.94f), material);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int z = -10; z <= 10; z += 5)
                {
                    Primitive("Nave column", hall, new Vector3(side * 9.1f, 1.5f, z),
                        new Vector3(.94f, 1.5f, .94f), brick, PrimitiveType.Cylinder, true);
                    Part("Column plinth", hall, new Vector3(side * 9.1f, .19f, z), new Vector3(1.38f, .38f, 1.38f), tile);
                    Part("Column capital", hall, new Vector3(side * 9.1f, 3.02f, z), new Vector3(1.14f, .28f, 1.14f), gold);
                    Part("Pilgrim's lamp", hall, new Vector3(side * 8.75f, 1.08f, z),
                        new Vector3(.17f, .46f, .17f), azure, PrimitiveType.Sphere);
                }
                Primitive("Side wall", hall, new Vector3(side * 11.15f, 1f, 0),
                    new Vector3(.48f, 2f, 26f), brick, PrimitiveType.Cube, true);
                for (int i = 0; i < 12; i++)
                {
                    var inlay = Part("Veil inlay", hall, new Vector3(side * 2.8f, .068f, -10.8f + i * 1.85f),
                        new Vector3(.065f, .015f, 1.71f), gold);
                    inlay.transform.localRotation = Quaternion.Euler(0, side * 4f, 0);
                }
            }
            Primitive("Apse wall", hall, new Vector3(0, 1.05f, 13f),
                new Vector3(22.8f, 2.1f, .54f), brick, PrimitiveType.Cube, true);
            Primitive("Royal dais", hall, new Vector3(0, .27f, 9.4f),
                new Vector3(5.5f, .54f, 3.2f), brick, PrimitiveType.Cube, true);
            Part("Throne back", hall, new Vector3(0, 2.21f, 10.45f),
                new Vector3(1.96f, 3.45f, .55f), tile);
            Part("Throne seat", hall, new Vector3(0, 1.02f, 9.73f), new Vector3(1.82f, .55f, 1.55f), stone);
            var emblem = Part("Broken royal device", hall, new Vector3(0, 2.84f, 10.12f),
                new Vector3(.62f, .62f, .07f), violet);
            emblem.transform.localRotation = Quaternion.Euler(0, 0, 45f);
            Ring("Covenant inlay", hall, new Vector3(0, .077f, 2.6f), 5.55f, .045f, gold, 60);
            Ring("Inner sepulchre", hall, new Vector3(0, .078f, 2.6f), 4.86f, .036f, gold, 54);
            AddLight("Apse moonlight", new Vector3(0, 5.2f, 7.7f), Html("#c5afff"), 12f, 15f);
            AddLight("Soulfire, west", new Vector3(-7.3f, 2.5f, 1.4f), Html("#83eccf"), 8f, 8f);
            AddLight("Soulfire, east", new Vector3(7.3f, 2.5f, 1.4f), Html("#83eccf"), 8f, 8f);
            BakeSurface(hall.gameObject, "Royal Catacombs Navigation");

            var arrival = Group("Catacombs arrival", hall, new Vector3(0, .05f, -8.7f));
            var exit = CreateSite("Return to Ravenwatch", hall, new Vector3(0, .05f, -11.2f),
                WorldArea.Throne, SiteAction.Travel, WorldArea.Camp, azure);
            var record = CreateSite("Elara's Testimony", hall, new Vector3(0, .05f, 7.15f),
                WorldArea.Throne, SiteAction.Testimony, WorldArea.Throne, violet);
            record.gameObject.SetActive(false);
            var chest = CreateSite("Royal Reliquary", hall, new Vector3(-3.1f, .05f, 7.8f),
                WorldArea.Throne, SiteAction.ClaimRegalia, WorldArea.Throne, violet);
            Part("Reliquary base", chest.transform, Vector3.up * .32f, new Vector3(1.05f, .64f, .67f), brick);
            Part("Reliquary gilding", chest.transform, Vector3.up * .63f, new Vector3(1.1f, .14f, .71f), gold);
            chest.gameObject.SetActive(false);
            var profile = CreateProfile("Elara Combat", 390, 0, 0, 0, 12.6f, 24f, 2.6f,
                CreateAttack("Royal Rebuke", 20, 3.5f, 0, 0, .87f, .9f));
            var queen = CreateEnemy("Queen Elara", hall, new Vector3(0, .05f, 3.5f), profile, hero, feedback, false);
            BuildQueenRig(queen, cloth, silk, silver, gold, violet);
            var design = CreateBoss("Queen Elara, the Fallen Queen", "The Binding", "The Severing", .52f,
                new[]
                {
                    new BossMove("Soulbrand", BossShape.AtTarget, 13.2f, 2.05f, 1.03f, .93f, 23),
                    new BossMove("Royal Rebuke", BossShape.AroundCaster, 3.9f, 3.9f, .99f, .95f, 26),
                    new BossMove("Covenant Spear", BossShape.Lane, 12.5f, 1.15f, 1.06f, .9f, 27)
                },
                new[]
                {
                    new BossMove("Severing Brand", BossShape.AtTarget, 13.7f, 2.65f, .86f, .86f, 29),
                    new BossMove("Choir of the Bound", BossShape.AroundCaster, 4.85f, 4.85f, 1.03f, .88f, 33),
                    new BossMove("Splintered Covenant", BossShape.Lane, 13.25f, 1.62f, .93f, .88f, 32)
                });
            var boss = queen.gameObject.AddComponent<BossCombat>();
            boss.Configure(design, hero, feedback, CombatObstacles, true);
            var wards = new[] { CreateWard(-6.1f), CreateWard(6.1f) };
            boss.ConfigureWards(wards);
            return (arrival, queen, exit, record, chest, wards);

            WorldSite CreateWard(float x)
            {
                var ward = CreateSite("Release Soul Ward", hall, new Vector3(x, .05f, 3.4f),
                    WorldArea.Throne, SiteAction.BreakWard, WorldArea.Throne, azure);
                Part("Ward pedestal", ward.transform, Vector3.up * .32f, new Vector3(.84f, .62f, .84f),
                    brick, PrimitiveType.Cylinder);
                Part("Bound soul", ward.transform, Vector3.up * 1.13f, new Vector3(.41f, .81f, .41f),
                    violet, PrimitiveType.Sphere);
                Ring("Soul bonds", ward.transform, Vector3.up * .08f, .94f, .055f, violet, 32);
                ward.gameObject.SetActive(false);
                return ward;
            }

            void AddLight(string name, Vector3 position, Color color, float range, float intensity)
            {
                var light = Group(name, hall, position).gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = color;
                light.range = range;
                light.intensity = intensity;
            }
        }

        private static void BuildQueenRig(RavenwatchEnemy queen, Material cloth, Material silk, Material silver,
            Material gold, Material glow)
        {
            Object.DestroyImmediate(queen.transform.Find("Enemy Pose").gameObject);
            var rig = Group("Elara Rig", queen.transform, Vector3.zero);
            Part("Mourning robe", rig, new Vector3(0, .71f, 0), new Vector3(.89f, .73f, .58f),
                cloth, PrimitiveType.Capsule);
            Part("Funeral mantle", rig, new Vector3(0, 1.12f, -.26f), new Vector3(.97f, 1.76f, .19f), silk)
                .transform.localRotation = Quaternion.Euler(13, 0, 0);
            Part("Silver bodice", rig, new Vector3(0, 1.39f, .04f), new Vector3(.58f, .53f, .32f), silver);
            Part("Veiled face", rig, new Vector3(0, 1.94f, .02f), new Vector3(.4f, .5f, .4f), silk, PrimitiveType.Sphere);
            Part("Gaze", rig, new Vector3(0, 1.98f, .209f), new Vector3(.245f, .043f, .027f), glow);
            Part("Crown circlet", rig, new Vector3(0, 2.16f, .02f), new Vector3(.46f, .048f, .44f), gold, PrimitiveType.Cylinder);
            for (int i = -2; i <= 2; i++)
                Part("Crown tine", rig, new Vector3(i * .088f, 2.24f, .171f - Mathf.Abs(i) * .025f),
                    new Vector3(.046f, .225f - Mathf.Abs(i) * .037f, .052f), gold)
                    .transform.localRotation = Quaternion.Euler(-7, 0, i * -12f);
            var legs = new[] { Group("Left hem", rig, new Vector3(-.18f, .7f, 0)), Group("Right hem", rig, new Vector3(.18f, .7f, 0)) };
            foreach (var leg in legs)
                Part("Boot", leg, new Vector3(0, -.56f, .08f), new Vector3(.2f, .28f, .3f), silver);
            var arms = new[] { Arm(-.39f), Arm(.39f) };
            Part("Royal blade", arms[1], new Vector3(0, -.56f, .34f), new Vector3(.1f, .99f, .07f), glow)
                .transform.localRotation = Quaternion.Euler(-21, 0, -31);
            queen.GetComponent<LocomotionPose>().Configure(queen.GetComponent<NavMeshAgent>(), rig, legs[0], legs[1], arms[0], arms[1]);
            var capsule = queen.GetComponent<CapsuleCollider>();
            capsule.height = 2.43f;
            capsule.radius = .53f;
            capsule.center = Vector3.up * 1.17f;

            Transform Arm(float x)
            {
                var arm = Group("Silk sleeve", rig, new Vector3(x, 1.58f, 0));
                Part("Pauldron", arm, Vector3.zero, new Vector3(.34f, .28f, .34f), silver, PrimitiveType.Sphere);
                Part("Sleeve", arm, new Vector3(0, -.28f, .06f), new Vector3(.18f, .51f, .19f), silk);
                Part("Gauntlet", arm, new Vector3(0, -.54f, .09f), new Vector3(.145f, .21f, .18f), gold);
                return arm;
            }
        }

        private static BossDefinition CreateBoss(string name, string first, string last, float threshold,
            BossMove[] opening, BossMove[] final)
        {
            string path = Settings + "/" + name.Replace(",", "") + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<BossDefinition>(path);
            if (existing)
                return existing;
            var design = LoadOrCreate<BossDefinition>(path);
            design.Configure(name, first, last, threshold, opening, final);
            EditorUtility.SetDirty(design);
            return design;
        }
    }
}
