using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        public static void DetailActOneRegions()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            DressActOneRegions();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.InvalidOperationException("The detailed regions could not be saved.");
        }

        private static void DressActOneRegions()
        {
            var stone = MaterialAt("Valenor Stone", "#687070");
            var slate = MaterialAt("Valenor Weathered Stone", "#474e53");
            var wood = MaterialAt("Camp Wood", "#574135");
            var bronze = MaterialAt("Ravenwatch Split Oak", "#806048");
            var moss = MaterialAt("Moss", "#4b5748");
            var fire = MaterialAt("Ravenwatch Hearth Amber", "#ffa248", "#ff8029");
            var ward = MaterialAt("Veil Light", "#8cebc8", "#8cebc8");
            var violet = MaterialAt("Royal Violet", "#bda2ff", "#bda2ff");
            var road = District("Ravenwatch | Outskirts", "Road landmarks");
            if (road)
            {
                var shelter = Group("Abandoned patrol shelter", road, new Vector3(-12.4f, 0, -11.2f));
                for (int side = -1; side <= 1; side += 2)
                {
                    Pillar(shelter, new Vector3(side * 1.65f, 0, .8f), 4, slate, stone);
                    Pillar(shelter, new Vector3(side * 1.65f, 0, -.8f), 3, slate, stone);
                }
                for (int board = 0; board < 8; board++)
                {
                    var slat = Part("Weathered canopy board", shelter, new Vector3(-1.68f + board * .48f, 2.45f, .04f),
                        new Vector3(.43f, .12f, 2.3f), board % 3 == 0 ? bronze : wood);
                    slat.transform.localRotation = Quaternion.Euler(-14, 0, 0);
                }
                Part("Patrol bench", shelter, new Vector3(0, .47f, .62f), new Vector3(2.4f, .14f, .39f), wood);
                Part("Forgotten supply box", shelter, new Vector3(.9f, .24f, -.34f), new Vector3(.64f, .48f, .49f), bronze);
                for (int side = -1; side <= 1; side += 2)
                {
                    Lantern(road, new Vector3(side * 4.7f, 0, -15.8f), fire, "#ffa761");
                    Lantern(road, new Vector3(side * 4.4f, 0, 4.6f), fire, "#ffa761");
                    Lantern(road, new Vector3(side * 7.3f, 0, 16.3f), ward, "#8cebc8");
                }
                Memorial(road, new Vector3(21.3f, 0, 18.1f), ward);
                for (int i = 0; i < 16; i++)
                {
                    float side = i % 2 == 0 ? 1f : -1f;
                    var rubble = Part("Moss-covered boundary stone", road,
                        new Vector3(side * (6.2f + Mathf.Sin(i * 2.6f) * .8f), .095f, -8.5f + i * .91f),
                        new Vector3(.45f + i % 3 * .15f, .21f, .55f), i % 3 == 0 ? moss : slate);
                    rubble.transform.localRotation = Quaternion.Euler(0, i * 31, 0);
                }
            }

            var cemetery = District("Forsaken Cemetery", "Cemetery landmarks");
            if (cemetery)
            {
                Memorial(cemetery, new Vector3(-17f, 0, 3f), ward);
                for (int i = 0; i < 4; i++)
                {
                    float z = -9f + i * 5.2f;
                    Pillar(cemetery, new Vector3(11.9f, 0, z), 2, slate, stone);
                    Lantern(cemetery, new Vector3(-5.4f, 0, z), ward, "#96cad3");
                }
            }

            var village = District("Hollowbrook Village", "Village landmarks");
            if (village)
            {
                for (int i = 0; i < 3; i++)
                {
                    var ruin = Group("Burned homestead", village, new Vector3(i % 2 == 0 ? -13.1f : 13.1f, 0, -13f + i * 11f));
                    Part("Fallen cottage footing", ruin, new Vector3(0, .14f, 0), new Vector3(3.55f, .27f, 2.2f), slate);
                    for (int post = 0; post < 4; post++)
                    {
                        float y = .4f + post * .15f;
                        var beam = Part("Charred beam", ruin, new Vector3(-1.34f + post * .88f, y, .76f),
                            new Vector3(.19f, y * 2f, .24f), wood);
                        beam.transform.localRotation = Quaternion.Euler(post * 8, 0, 13 - post * 7);
                    }
                    Lantern(ruin, new Vector3(0, 0, -1.32f), fire, "#f39455");
                }
            }

            var throne = District("Royal Catacombs", "Royal procession");
            if (throne)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float z = -14f + i * 5.2f;
                        Lantern(throne, new Vector3(side * 13f, 0, z), violet, "#ad91ef");
                        Part("Royal sarcophagus", throne, new Vector3(side * 16.9f, .35f, z),
                            new Vector3(1.05f, .70f, 2.05f), slate);
                        Part("Sarcophagus lintel", throne, new Vector3(side * 16.9f, .76f, z),
                            new Vector3(1.19f, .18f, 2.17f), stone);
                    }
                }
            }
            DetailMara(GameObject.Find("/Ravenwatch Camp/Mara Voss, Merchant").transform);

            Transform District(string area, string label)
            {
                var root = GameObject.Find("/" + area).transform;
                return root.Find(label) ? null : Group(label, root, Vector3.zero);
            }

            void Pillar(Transform parent, Vector3 at, int courses, Material baseMaterial, Material trim)
            {
                for (int i = 0; i < courses; i++)
                    Part("Chipped masonry", parent, at + new Vector3(i % 2 * .06f, .26f + i * .51f, 0),
                        new Vector3(.71f - i * .03f, .49f, .72f), i % 2 == 0 ? baseMaterial : trim);
            }

            void Lantern(Transform parent, Vector3 at, Material glow, string tint)
            {
                var post = Group("Roadside lantern", parent, at);
                Part("Stone step", post, Vector3.up * .12f, new Vector3(.46f, .25f, .46f), slate);
                Part("Old lantern post", post, Vector3.up * .85f, new Vector3(.15f, 1.5f, .15f), wood);
                Part("Metal lantern foot", post, Vector3.up * 1.65f, new Vector3(.31f, .09f, .31f), slate);
                Part("Lantern glass", post, Vector3.up * 1.78f, new Vector3(.22f, .21f, .22f), glow);
                Part("Rain hood", post, Vector3.up * 1.91f, new Vector3(.32f, .10f, .32f), slate);
                var light = Group("Local lantern light", post, Vector3.up * 2.04f).gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = Html(tint);
                light.range = 4f;
                light.intensity = 4f;
            }

            void Memorial(Transform parent, Vector3 at, Material glow)
            {
                var shrine = Group("Weathered wayside memorial", parent, at);
                Part("Memorial stair", shrine, Vector3.up * .10f, new Vector3(2.7f, .22f, 1.85f), stone);
                Part("Memorial plinth", shrine, Vector3.up * .36f, new Vector3(2.2f, .44f, 1.4f), slate);
                Pillar(shrine, new Vector3(-.69f, .55f, .27f), 3, slate, stone);
                Pillar(shrine, new Vector3(.69f, .55f, .27f), 3, slate, stone);
                Part("Memorial lintel", shrine, Vector3.up * 2.19f, new Vector3(2.22f, .29f, .89f), moss);
                MeshPart("Carved remembrance rune", shrine, new Vector3(0, 1.21f, .27f), new Vector3(.45f, .66f, .11f), Ornament(), glow);
            }
        }

        private static void DetailMara(Transform site)
        {
            var torso = site.Find("Mara model/Merchant torso");
            var head = torso.Find("Merchant head");
            if (torso.Find("Tailored apron details"))
                return;
            var trim = MaterialAt("Mara Apron Trim", "#d0a570");
            var hide = MaterialAt("Veilmarked Leather", "#422d32");
            var silk = MaterialAt("Mara Juniper Scarf", "#859e8c");
            var hair = MaterialAt("Mara Chestnut Hair", "#513529");
            var skin = MaterialAt("Merchant Skin", "#a87154");
            var brass = HeroMetal("Veilmarked Brass", "#d9ac60", .28f);
            var seams = Group("Tailored apron details", torso, Vector3.zero);
            Part("Rolled scarf edge", seams, new Vector3(0, .53f, .115f), new Vector3(.30f, .11f, .15f), silk, PrimitiveType.Sphere);
            foreach (float side in new[] { -1f, 1f })
            {
                Bar("Apron suspender", seams, new Vector3(side * .18f, .49f, .126f),
                    new Vector3(side * .12f, .22f, .223f), .035f, hide);
                for (int stitch = 0; stitch < 6; stitch++)
                    Part("Apron stitch", seams, new Vector3(side * .163f, -.18f + stitch * .067f, .217f),
                        new Vector3(.012f, .026f, .012f), trim);
                Part("Temple hair", head, new Vector3(side * .116f, .025f, -.005f),
                    new Vector3(.09f, .17f, .135f), hair, PrimitiveType.Sphere);
                Part("Ear", head, new Vector3(side * .132f, -.021f, .03f),
                    new Vector3(.041f, .068f, .051f), skin, PrimitiveType.Sphere);
                Part("Brass earring", head, new Vector3(side * .145f, -.069f, .052f),
                    new Vector3(.022f, .030f, .022f), brass, PrimitiveType.Sphere);
                Bar("Eyebrow", head, new Vector3(side * .035f, .048f, .126f),
                    new Vector3(side * .082f, .053f, .114f), .014f, hair);
            }
            Part("Mouth", head, new Vector3(0, -.070f, .119f), new Vector3(.068f, .013f, .026f), hide, PrimitiveType.Sphere);
            Part("Braided hair", head, new Vector3(-.076f, -.106f, -.104f), new Vector3(.080f, .18f, .073f), hair, PrimitiveType.Capsule);
            Part("Apron waist strap", seams, new Vector3(0, -.13f, .222f), new Vector3(.43f, .051f, .032f), hide);
            Part("Merchant buckle", seams, new Vector3(.11f, -.13f, .248f), new Vector3(.066f, .069f, .018f), brass);
            Part("Belt purse", seams, new Vector3(-.221f, -.19f, .164f), new Vector3(.136f, .16f, .12f), hide, PrimitiveType.Capsule);
        }
    }
}
