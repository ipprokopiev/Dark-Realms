using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        public static void RedesignRavenwatchCamp()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            DressCamp(GameObject.Find("/Ravenwatch Camp").transform);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.InvalidOperationException("The Ravenwatch camp scene could not be saved.");
        }

        private static void DressCamp(Transform camp)
        {
            if (camp.Find("Camp districts"))
                return;
            var districts = Group("Camp districts", camp, Vector3.zero);
            var stone = MaterialAt("Camp Stone", "#5a6265");
            var slate = MaterialAt("Ravenwatch Gate Slate", "#414754");
            var timber = MaterialAt("Camp Wood", "#574135");
            var plank = MaterialAt("Ravenwatch Split Oak", "#806048");
            var blue = MaterialAt("Ravenwatch Banner Blue", "#31495e");
            var green = MaterialAt("Ravenwatch Market Green", "#4e6250");
            var linen = MaterialAt("Camp Canvas", "#766d50");
            var brass = MaterialAt("Camp Gold", "#e7bb72", "#e7bb72");
            var ember = MaterialAt("Ravenwatch Hearth Amber", "#ffa248", "#ff8029");

            var gate = Group("Northern watch gate", districts, new Vector3(0, 0, 10.1f));
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 2.45f;
                Block("Gate pier", gate, new Vector3(x, 1.35f, 0), new Vector3(1.05f, 2.7f, 1.28f), slate, true);
                for (int course = 0; course < 5; course++)
                    Block("Pier ashlar", gate, new Vector3(x, .25f + course * .49f, 0),
                        new Vector3(1.16f, .43f, 1.4f), course % 2 == 0 ? stone : slate);
                Block("Pier cap", gate, new Vector3(x, 2.74f, 0), new Vector3(1.39f, .22f, 1.52f), stone);
                Banner(gate, new Vector3(x, 2.55f, -.77f), blue);
                Lantern(gate, new Vector3(side * 3.35f, 0, -1.35f));
            }
            Block("Gate lintel", gate, new Vector3(0, 2.94f, 0), new Vector3(5.96f, .28f, .85f), timber);
            for (int index = -3; index <= 3; index++)
                Block("Gate crenel", gate, new Vector3(index * .79f, 3.27f, 0), new Vector3(.43f, .43f, .75f), slate);

            var command = Group("Kael's command post", districts, new Vector3(4.05f, 0, 1.8f));
            Block("Campaign table", command, new Vector3(0, .66f, 0), new Vector3(1.75f, .16f, .89f), plank);
            Block("Table pedestal", command, new Vector3(0, .30f, 0), new Vector3(.99f, .60f, .54f), timber, true);
            Block("Campaign map", command, new Vector3(.12f, .756f, -.05f), new Vector3(.92f, .027f, .57f), linen);
            for (int index = 0; index < 3; index++)
                Block("Map pin", command, new Vector3(-.17f + index * .25f, .795f, index % 2 * .18f - .13f),
                    new Vector3(.057f, .053f, .057f), index == 1 ? blue : brass);
            Lantern(command, new Vector3(1.42f, 0, -.54f));
            Banner(command, new Vector3(1.25f, 2.18f, .65f), blue);
            Block("Standard pole", command, new Vector3(1.25f, 1.22f, .70f), new Vector3(.10f, 2.44f, .1f), timber);

            var market = Group("Mara's covered market", districts, new Vector3(-5.65f, 0, -1.55f));
            for (int side = -1; side <= 1; side += 2)
            {
                Block("Awning post", market, new Vector3(side * 1.17f, 1.12f, -.86f), new Vector3(.14f, 2.25f, .14f), timber, true);
                Block("Awning post", market, new Vector3(side * 1.17f, 1.22f, .85f), new Vector3(.14f, 2.45f, .14f), timber, true);
            }
            for (int strip = 0; strip < 7; strip++)
            {
                float x = (strip - 3) * .38f;
                var awning = Block("Stitched awning panel", market, new Vector3(x, 2.31f, 0),
                    new Vector3(.39f, .065f, 2.13f), strip % 2 == 0 ? green : linen);
                awning.transform.localRotation = Quaternion.Euler(-7, 0, 0);
                Block("Awning valance", market, new Vector3(x, 2.08f, -1.06f),
                    new Vector3(.39f, .21f, .06f), strip % 2 == 0 ? green : linen);
            }
            Block("Trading counter", market, new Vector3(-.24f, .41f, -.19f), new Vector3(1.47f, .82f, .59f), timber, true);
            Block("Counter boards", market, new Vector3(-.24f, .86f, -.19f), new Vector3(1.59f, .10f, .70f), plank);
            for (int bottle = 0; bottle < 3; bottle++)
                Part("Merchant flask", market, new Vector3(-.61f + bottle * .25f, 1f, -.25f),
                    new Vector3(.15f, .22f, .15f), bottle == 1 ? blue : green, PrimitiveType.Capsule);
            Lantern(market, new Vector3(-1.6f, 0, -1.03f));
            Crate(market, new Vector3(-1.36f, 0, .56f));
            Crate(market, new Vector3(-1.73f, 0, .92f));

            var hearth = Group("Council hearth", districts, new Vector3(0, 0, 2));
            for (int index = 0; index < 12; index++)
            {
                float angle = index * Mathf.PI / 6f;
                var rim = Block("Hearth rim", hearth, new Vector3(Mathf.Sin(angle) * .76f, .14f, Mathf.Cos(angle) * .76f),
                    new Vector3(.39f, .28f, .27f), index % 3 == 0 ? slate : stone);
                rim.transform.localRotation = Quaternion.Euler(0, index * 30, 0);
            }
            for (int index = -1; index <= 1; index++)
            {
                var log = Part("Charred hearth log", hearth, new Vector3(index * .14f, .24f, 0),
                    new Vector3(.13f, .44f, .13f), timber, PrimitiveType.Cylinder);
                log.transform.localRotation = Quaternion.Euler(78, index * 58, 0);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Block("Council bench", hearth, new Vector3(side * 1.74f, .43f, 0), new Vector3(.43f, .13f, 1.6f), plank);
                foreach (float z in new[] { -.55f, .55f })
                    Block("Bench support", hearth, new Vector3(side * 1.74f, .21f, z), new Vector3(.34f, .42f, .24f), slate);
            }
            Lantern(districts, new Vector3(-2.2f, 0, -6.9f));
            Lantern(districts, new Vector3(2.2f, 0, -6.9f));
            for (int side = -1; side <= 1; side += 2)
            {
                var stores = Group("Supply cache", districts, new Vector3(side * 8.6f, 0, -6.2f));
                Crate(stores, Vector3.zero);
                Crate(stores, new Vector3(.82f, 0, .18f));
                foreach (float z in new[] { -12f, 2f, 12f })
                    Lantern(districts, new Vector3(side * 17.1f, 0, z));
            }

            BakeSurface(camp.gameObject, "Camp Navigation");

            GameObject Block(string label, Transform root, Vector3 at, Vector3 size, Material material, bool solid = false) =>
                Primitive(label, root, at, size, material, PrimitiveType.Cube, solid);

            void Lantern(Transform root, Vector3 at)
            {
                var fixture = Group("Watch lantern", root, at);
                Block("Lantern stone foot", fixture, new Vector3(0, .12f, 0), new Vector3(.33f, .24f, .33f), slate);
                Block("Lantern staff", fixture, new Vector3(0, .88f, 0), new Vector3(.10f, 1.55f, .10f), timber);
                Block("Lantern cage", fixture, new Vector3(0, 1.68f, 0), new Vector3(.27f, .32f, .27f), slate);
                Block("Glowing lantern panes", fixture, new Vector3(0, 1.69f, 0), new Vector3(.278f, .20f, .278f), ember);
                var light = Group("Lantern light", fixture, new Vector3(0, 1.9f, 0)).gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = Html("#ffc178");
                light.range = 4.1f;
                light.intensity = 4.5f;
            }

            void Banner(Transform root, Vector3 at, Material cloth)
            {
                var banner = Group("Ravenwatch standard", root, at);
                Block("Standard crossbar", banner, Vector3.zero, new Vector3(.96f, .068f, .07f), timber);
                Block("Dyed banner", banner, new Vector3(0, -.47f, 0), new Vector3(.72f, .96f, .045f), cloth);
                MeshPart("Gilded watch emblem", banner, new Vector3(0, -.39f, -.038f),
                    new Vector3(.34f, .46f, .035f), Ornament(), brass).transform.localRotation = Quaternion.Euler(0, 180f, 0);
                Block("Banner edging", banner, new Vector3(0, -.88f, -.029f), new Vector3(.73f, .038f, .02f), linen);
            }

            void Crate(Transform root, Vector3 at)
            {
                var crate = Group("Banded supply crate", root, at);
                Block("Crate timber", crate, new Vector3(0, .33f, 0), new Vector3(.72f, .66f, .60f), timber, true);
                for (int board = -1; board <= 1; board++)
                    Block("Crate lid board", crate, new Vector3(board * .24f, .68f, 0),
                        new Vector3(.224f, .055f, .62f), plank);
                Block("Crate iron brace", crate, new Vector3(0, .34f, -.31f), new Vector3(.61f, .096f, .035f), slate);
            }
        }
    }
}
