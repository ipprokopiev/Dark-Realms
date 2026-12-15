using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private const string ActOneDetailName = "Act I landmarks and stonework";

        public static void PolishActOne()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            DetailActOneLandmarks();
            DetailActOneEntrances();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The Act I detail pass could not be saved.");
        }

        private static void DetailActOneEntrances()
        {
            var camp = GameObject.Find("/Ravenwatch Camp");
            foreach (var light in camp.GetComponentsInChildren<Light>())
                if (light.type == LightType.Point && !light.GetComponent<LanternFlicker>())
                    light.gameObject.AddComponent<LanternFlicker>();

            var slate = MaterialAt("Valenor Weathered Stone", "#474e53");
            var bronze = MaterialAt("Royal Aged Gold", "#946e49");
            foreach (var site in UnityEngine.Object.FindObjectsByType<WorldSite>())
            {
                if (site.Action != SiteAction.Travel || site.Destination is not
                    (WorldArea.Crypt or WorldArea.Cellars or WorldArea.Ossuary or WorldArea.Throne))
                    continue;
                if (site.transform.Find("Entrance lanterns"))
                    continue;
                string tint = site.Destination switch
                {
                    WorldArea.Crypt => "#85e0c0",
                    WorldArea.Cellars => "#a0c9ff",
                    WorldArea.Ossuary => "#ff955b",
                    _ => "#c2aaff"
                };
                var glow = MaterialAt(site.Destination + " Entrance Glass", tint, tint);
                var entrance = Group("Entrance lanterns", site.transform, Vector3.zero);
                for (int side = -1; side <= 1; side += 2)
                {
                    var post = Group("Carved entrance post", entrance, new Vector3(side * 1.22f, 0, .18f));
                    Part("Stone plinth", post, Vector3.up * .12f, new Vector3(.56f, .24f, .56f), slate);
                    Part("Post shaft", post, Vector3.up * .66f, new Vector3(.32f, 1.03f, .35f), slate);
                    Part("Bronze collar", post, Vector3.up * 1.18f, new Vector3(.42f, .10f, .42f), bronze);
                    Part("Lantern glass", post, Vector3.up * 1.34f, new Vector3(.24f, .24f, .24f), glow);
                    Part("Lantern cap", post, Vector3.up * 1.48f, new Vector3(.39f, .08f, .39f), bronze);
                    AddDecorativePointLight(post, Vector3.up * 1.36f, tint);
                    post.GetComponentInChildren<Light>().gameObject.AddComponent<LanternFlicker>();
                }
            }
        }

        private static void DetailActOneLandmarks()
        {
            if (GameObject.Find("/Ravenwatch Camp").transform.Find(ActOneDetailName))
                return;
            var slate = MaterialAt("Valenor Weathered Stone", "#474e53");
            var stone = MaterialAt("Valenor Stone", "#687070");
            var dark = MaterialAt("Valenor Soot and Rust", "#342c2c");
            var moss = MaterialAt("Moss", "#4b5748");
            var wood = MaterialAt("Camp Wood", "#574135");
            var brass = MaterialAt("Royal Aged Gold", "#946e49");
            var blue = MaterialAt("Ravenwatch Banner Blue", "#31495e");
            var parchment = MaterialAt("Valenor Old Parchment", "#ae936b");
            var violet = MaterialAt("Royal Violet", "#bda2ff", "#bda2ff");
            var fire = MaterialAt("Ravenwatch Hearth Amber", "#ffa248", "#ff8029");

            var camp = District("Ravenwatch Camp");
            var board = Group("Expedition notice board", camp, new Vector3(8.7f, 0, 3.1f));
            board.localRotation = Quaternion.Euler(0, -18, 0);
            for (int side = -1; side <= 1; side += 2)
            {
                Part("Board post", board, new Vector3(side * 1.02f, .97f, .08f), new Vector3(.14f, 1.94f, .16f), wood);
                Part("Post socket", board, new Vector3(side * 1.02f, .12f, .08f), new Vector3(.37f, .24f, .37f), slate);
            }
            for (int plank = 0; plank < 5; plank++)
                Part("Weathered board slat", board, new Vector3(0, .86f + plank * .17f, 0), new Vector3(2.15f, .154f, .095f), wood);
            for (int sheet = 0; sheet < 3; sheet++)
            {
                var paper = Group("Pinned dispatch", board, new Vector3((sheet - 1) * .59f, 1.2f + sheet % 2 * .11f, -.06f));
                paper.localRotation = Quaternion.Euler(0, 0, sheet * 9 - 8);
                Part("Parchment", paper, Vector3.zero, new Vector3(.43f, .53f, .02f), parchment);
                for (int line = 0; line < 4; line++)
                    Part("Ink line", paper, new Vector3(0, .12f - line * .067f, -.015f),
                        new Vector3(.29f - line * .027f, .013f, .01f), dark);
            }
            Part("Shelter flashing", board, new Vector3(0, 1.91f, 0), new Vector3(2.49f, .11f, .60f), slate)
                .transform.localRotation = Quaternion.Euler(12, 0, 0);
            Brazier(board, new Vector3(-1.6f, 0, -.2f), fire);

            var road = District("Ravenwatch | Outskirts");
            var boundary = Group("Collapsed Valenor checkpoint", road, new Vector3(11.9f, 0, -7.5f));
            for (int course = 0; course < 5; course++)
            {
                for (int block = 0; block < 7 - course; block++)
                    Part("Broken boundary masonry", boundary, new Vector3(-2.2f + .68f * block + .26f * (course % 2), .21f + .39f * course, 0),
                        new Vector3(.64f, .37f, .68f), (course + block) % 4 == 0 ? moss : slate);
            }
            Part("Fallen road standard", boundary, new Vector3(-.6f, .36f, -.83f), new Vector3(.12f, 2.37f, .12f), wood)
                .transform.localRotation = Quaternion.Euler(0, 0, 74);
            Part("Ravenwatch standard scrap", boundary, new Vector3(.25f, .25f, -.85f),
                new Vector3(.71f, .04f, .38f), blue).transform.localRotation = Quaternion.Euler(0, 18, 0);

            var graveyard = District("Forsaken Cemetery");
            for (int i = 0; i < 5; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                var tomb = Group("Family tomb", graveyard, new Vector3(side * (14.4f + .65f * (i % 3)), 0, -12f + i * 6.4f));
                tomb.localRotation = Quaternion.Euler(0, 12 * (i - 2), 0);
                Part("Burial slab", tomb, Vector3.up * .19f, new Vector3(1.48f, .36f, 2.07f), slate);
                Part("Broken carved lid", tomb, new Vector3(.09f, .42f, -.07f), new Vector3(1.29f, .16f, 1.81f), stone);
                Part("Family marker", tomb, new Vector3(0, .72f, .79f), new Vector3(.82f, 1.11f, .2f), slate);
                Part("Memorial bronze tablet", tomb, new Vector3(0, .9f, .68f), new Vector3(.35f, .38f, .035f), brass);
                Part("Moss growth", tomb, new Vector3(.47f, .51f, -.54f), new Vector3(.31f, .045f, .49f), moss);
            }

            var village = District("Hollowbrook Village");
            var forge = Group("Abandoned blacksmith", village, new Vector3(13.2f, 0, -6.6f));
            Part("Furnace base", forge, new Vector3(0, .49f, .52f), new Vector3(2.12f, .97f, 1.64f), slate);
            Part("Furnace opening", forge, new Vector3(0, .59f, -.32f), new Vector3(.79f, .57f, .08f), dark);
            Part("Furnace chimney", forge, new Vector3(.51f, 1.43f, .62f), new Vector3(.78f, .94f, .83f), stone);
            Part("Anvil stand", forge, new Vector3(-1.39f, .28f, -.64f), new Vector3(.62f, .56f, .62f), wood);
            Part("Anvil heel", forge, new Vector3(-1.39f, .63f, -.64f), new Vector3(.71f, .15f, .38f), dark);
            Part("Anvil face", forge, new Vector3(-1.43f, .77f, -.64f), new Vector3(.83f, .13f, .34f), slate);
            for (int i = 0; i < 4; i++)
                Part("Scattered forge iron", forge, new Vector3(-.67f + i * .26f, .06f, -1.02f - i % 2 * .21f),
                    new Vector3(.29f, .07f, .10f), dark).transform.localRotation = Quaternion.Euler(0, i * 29, 0);

            var court = District("Royal Catacombs");
            Ring("Royal court bronze inlay", court, new Vector3(0, .086f, 2.6f), 5.94f, .13f, brass, 48);
            for (int side = -1; side <= 1; side += 2)
            {
                Brazier(court, new Vector3(side * 8.6f, 0, 6.1f), violet);
                Part("Mourning banner", court, new Vector3(side * 3.2f, 1.64f, 12.64f),
                    new Vector3(1.18f, 1.83f, .06f), blue);
                Part("Banner crossbar", court, new Vector3(side * 3.2f, 2.58f, 12.62f),
                    new Vector3(1.39f, .10f, .13f), brass);
                Part("Royal banner device", court, new Vector3(side * 3.2f, 1.85f, 12.59f),
                    new Vector3(.39f, .39f, .038f), brass).transform.localRotation = Quaternion.Euler(0, 0, 45);
            }

            Transform District(string name) => Group(ActOneDetailName, GameObject.Find("/" + name).transform, Vector3.zero);

            void Brazier(Transform parent, Vector3 position, Material glow)
            {
                var fixture = Group("Cast iron brazier", parent, position);
                Part("Brazier plinth", fixture, Vector3.up * .11f, new Vector3(.65f, .11f, .65f), slate, PrimitiveType.Cylinder);
                Part("Brazier shaft", fixture, Vector3.up * .47f, new Vector3(.22f, .31f, .22f), dark, PrimitiveType.Cylinder);
                Part("Brazier bowl", fixture, Vector3.up * .79f, new Vector3(.59f, .11f, .59f), brass, PrimitiveType.Cylinder);
                Part("Glowing coals", fixture, Vector3.up * .86f, new Vector3(.40f, .13f, .40f), glow, PrimitiveType.Sphere);
                AddDecorativePointLight(fixture, new Vector3(0, 1.12f, 0), glow == fire ? "#ffae6a" : "#c2aaff");
            }
        }
    }
}
