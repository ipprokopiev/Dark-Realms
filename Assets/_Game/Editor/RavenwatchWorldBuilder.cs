using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private static (Transform Camp, Transform Road, Transform Crypt, Transform Return,
            WorldSite[] Sites, CryptDungeon Dungeon, RavenwatchEnemy[] Guards,
            Transform Throne, RavenwatchEnemy Queen, WorldSite Testimony, WorldSite Chest) CreateZones(PlayerMotor player,
            CombatEncounter encounter)
        {
            var camp = new GameObject("Ravenwatch Camp").transform;
            camp.position = new Vector3(-82f, 0f, 0f);
            var landing = Group("Camp arrival", camp, new Vector3(0, .05f, -5.3f));
            var masonry = MaterialAt("Camp Stone", "#5a6265");
            var wood = MaterialAt("Camp Wood", "#574135");
            var canvas = MaterialAt("Camp Canvas", "#766d50");
            var earth = MaterialAt("Camp Earth", "#474a3b");
            var warm = MaterialAt("Camp Gold", "#e7bb72", "#e7bb72");
            var teal = MaterialAt("Portal Teal", "#7ee3ca", "#7ee3ca");
            var floor = Primitive("Camp clearing", camp, new Vector3(0, -.2f, 0),
                new Vector3(23f, .4f, 24f), earth, PrimitiveType.Cube, true);
            floor.layer = GroundLayer;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int p = -9; p <= 9; p++)
                {
                    if (p % 4 == 0)
                        continue;
                    Primitive("Palisade", camp, new Vector3(side * 10.1f, 1.04f, p),
                        new Vector3(.43f, 2.08f, .83f), wood, PrimitiveType.Cube, true);
                }
                var shelter = Group("Field shelter", camp, new Vector3(side * 6.3f, 0, 3.7f));
                Primitive("Tent", shelter, new Vector3(0, .84f, 0),
                    new Vector3(3.2f, 1.68f, 3.2f), canvas, PrimitiveType.Cube, true);
                var roof = Part("Tent canopy", shelter, new Vector3(0, 1.72f, 0),
                    new Vector3(2.42f, 2.42f, 3.42f), canvas);
                roof.transform.localRotation = Quaternion.Euler(0, 0, 45f);
                for (int i = 0; i < 7; i++)
                    Part("Road cobble", camp, new Vector3(side * 1.3f, .035f, i * 2.2f - 6.6f),
                        new Vector3(2.4f, .07f, 1.99f), masonry);
            }
            Part("Council fire pit", camp, new Vector3(0, .12f, 2f), new Vector3(1.33f, .12f, 1.33f),
                masonry, PrimitiveType.Cylinder);
            Part("Embers", camp, new Vector3(0, .28f, 2f), new Vector3(.48f, .24f, .48f), warm, PrimitiveType.Sphere);
            var light = Group("Campfire", camp, new Vector3(0, 1.2f, 2f)).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Html("#ffc16d");
            light.range = 9f;
            light.intensity = 11f;
            BakeSurface(camp.gameObject, "Camp Navigation");

            var captain = CreateSite("Kael Draven", camp, new Vector3(2.65f, .03f, .8f), WorldArea.Camp,
                SiteAction.Talk, WorldArea.Camp, warm);
            var coat = MaterialAt("Kael Mantle", "#5d3938");
            Part("Kael's coat", captain.transform, Vector3.up * .86f, new Vector3(.58f, .74f, .51f),
                coat, PrimitiveType.Capsule);
            Part("Kael's head", captain.transform, Vector3.up * 1.61f, new Vector3(.38f, .46f, .37f),
                MaterialAt("Ironborn Skin", "#c49271"), PrimitiveType.Sphere);
            Part("Kael's mail", captain.transform, new Vector3(0, 1.18f, .075f),
                new Vector3(.52f, .53f, .37f), masonry);
            var roadGate = CreateSite("Valenor Road", camp, new Vector3(0, .03f, 8.65f), WorldArea.Camp,
                SiteAction.Travel, WorldArea.Outskirts, teal);
            var royalGate = CreateSite("Royal Catacombs", camp, new Vector3(7.7f, .03f, -2.15f), WorldArea.Camp,
                SiteAction.Travel, WorldArea.Throne, MaterialAt("Royal Violet", "#bda2ff", "#bda2ff"));

            var lanes = new GameObject("Ravenwatch passages").transform;
            var road = Group("Road arrival", lanes, new Vector3(0, .05f, -11.9f));
            var campGate = CreateSite("Ravenwatch Camp", lanes, new Vector3(0, .05f, -16.9f), WorldArea.Outskirts,
                SiteAction.Travel, WorldArea.Camp, teal);
            var cryptGate = CreateSite("Watchstone Crypt", lanes, new Vector3(5.1f, .05f, 14.35f), WorldArea.Outskirts,
                SiteAction.Travel, WorldArea.Crypt, teal);
            var roadReturn = Group("Road return", lanes, new Vector3(5.1f, .05f, 12.5f));
            var crypt = new GameObject("Watchstone Crypt").transform;
            crypt.position = new Vector3(92f, 0f, 0f);
            var cryptSites = new GameObject("Crypt passages").transform;
            cryptSites.position = crypt.position;
            var cryptArrival = Group("Crypt arrival", cryptSites, new Vector3(0, .05f, .3f));
            var cryptExit = CreateSite("Return to Valenor", cryptSites, new Vector3(0, .05f, -1.65f), WorldArea.Crypt,
                SiteAction.Travel, WorldArea.Outskirts, teal);
            var seal = CreateSite("Ravenwatch Seal", cryptSites, Vector3.zero, WorldArea.Crypt,
                SiteAction.ClaimSeal, WorldArea.Crypt, warm);
            seal.gameObject.SetActive(false);
            var feedback = encounter.GetComponentInChildren<CombatFeedback>();
            var hero = player.GetComponent<CombatVitals>();
            var grave = UnityEditor.AssetDatabase.LoadAssetAtPath<CombatProfile>(Settings + "/Restless Dead.asset");
            var knight = CreateProfile("Castellan Combat", 190, 0, 0, 0, 6.6f, 10.1f, 2.45f,
                CreateAttack("Gatekeeper's Cut", 21, 2.4f, 0, 0, .7f, .85f));
            var guards = new[]
            {
                CreateEnemy("Crypt Sentry", cryptSites, Vector3.zero, grave, hero, feedback, false),
                CreateEnemy("Crypt Castellan", cryptSites, Vector3.zero, knight, hero, feedback, true)
            };
            ConfigureCastellan(guards[1], hero, feedback);
            foreach (var guard in guards)
                guard.gameObject.SetActive(false);
            var throne = CreateThrone(hero, feedback);
            encounter.SetAdditional(new[] { guards[0], guards[1], throne.Queen });

            var dungeon = crypt.gameObject.AddComponent<CryptDungeon>();
            dungeon.Configure(MaterialAt("Crypt Foundation", "#262a35"), MaterialAt("Crypt Flagstone", "#464b55"),
                MaterialAt("Crypt Masonry", "#333742"), MaterialAt("Crypt Coping", "#5a5964"), seal, guards, GroundLayer);
            return (landing, road, cryptArrival, roadReturn,
                new[] { captain, roadGate, campGate, cryptGate, cryptExit, seal, royalGate, throne.Exit, throne.Record, throne.Chest,
                    throne.Wards[0], throne.Wards[1] },
                dungeon, guards, throne.Arrival, throne.Queen, throne.Record, throne.Chest);
        }

        private static WorldSite CreateSite(string title, Transform parent, Vector3 position, WorldArea area,
            SiteAction action, WorldArea destination, Material glow)
        {
            var marker = Group(title, parent, position);
            marker.gameObject.layer = SiteLayer;
            var bounds = marker.gameObject.AddComponent<CapsuleCollider>();
            bounds.radius = .64f;
            bounds.center = Vector3.up * .74f;
            bounds.height = 1.66f;
            Ring("Interaction halo", marker, Vector3.up * .09f, .66f, .064f, glow, 30);
            if (action != SiteAction.Talk)
            {
                var prism = Part("Beacon", marker, Vector3.up * .73f,
                    new Vector3(.28f, .66f, .28f), glow);
                prism.transform.localRotation = Quaternion.Euler(0f, 45f, 34f);
            }
            var site = marker.gameObject.AddComponent<WorldSite>();
            site.Configure(title, area, action, destination);
            return site;
        }
    }
}
