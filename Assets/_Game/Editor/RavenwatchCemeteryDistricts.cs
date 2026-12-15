using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        public static void EnlargeCemetery()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            ExpandCemeteryDistricts();
            WindCemeteryLanes();
            WeatherCemetery();
            DressChapelForecourt();
            WeatherMausoleumAndLanes();
            BakeSurface(GameObject.Find("/Forsaken Cemetery"), "Forsaken Cemetery Navigation");
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.InvalidOperationException("The enlarged cemetery could not be saved.");
        }

        private static void ExpandCemeteryDistricts()
        {
            var cemetery = GameObject.Find("/Forsaken Cemetery").transform;
            if (cemetery.Find("Cemetery districts"))
                return;
            var ground = cemetery.Find("Territory floor");
            var size = WorldAreaSize.Ground(WorldArea.Cemetery);
            ground.localScale = new Vector3(size.x, ground.localScale.y, size.y);
            var grounds = Group("Cemetery districts", cemetery, Vector3.zero);
            var slate = MaterialAt("Valenor Weathered Stone", "#474e53");
            var stone = MaterialAt("Valenor Stone", "#687070");
            var moss = MaterialAt("Moss", "#4b5748");
            var bark = MaterialAt("Camp Wood", "#574135");
            var light = MaterialAt("Veil Light", "#8cebc8", "#8cebc8");
            var paving = AssetDatabase.LoadAssetAtPath<Material>(Materials + "/Forsaken Cemetery Paving.mat");
            var (sidePath, north, south) = WorldAreaSize.OuterPaths(WorldArea.Cemetery);
            for (int side = -1; side <= 1; side += 2)
            {
                Paving(side * sidePath, (north - south) * .5f, 3.2f, north + south + 3.2f);
                Paving(side * 23, -10, 12, 2.8f);
                Paving(side * 23, 16, 12, 2.8f);
                var quarter = Group(side < 0 ? "West family graves" : "East memorial garden", grounds, new Vector3(side * 23, 0, 0));
                for (int i = 0; i < 12; i++)
                {
                    float z = -24 + i / 3 * 11f + (i % 3) * .35f;
                    var grave = Group("Weathered burial plot", quarter, new Vector3((i % 3 - 1) * 2.12f, 0, z));
                    grave.localRotation = Quaternion.Euler(0, i % 4 * 5 - 8, 0);
                    Part("Grave base", grave, Vector3.up * .12f, new Vector3(1.13f, .22f, 1.65f), stone);
                    Part("Carved gravestone", grave, new Vector3(0, .56f, .53f),
                        new Vector3(.69f, .89f + (i % 3) * .18f, .22f), slate);
                    Part("Moss on stone", grave, new Vector3(-.25f, .24f, -.18f), new Vector3(.39f, .045f, .67f), moss);
                }
                for (int i = 0; i < 5; i++)
                {
                    var tree = Group("Bare cemetery yew", grounds, new Vector3(side * 33.4f, 0, -26 + i * 13f));
                    Part("Gnarled trunk", tree, Vector3.up * 1.38f, new Vector3(.53f, 1.39f, .54f), bark, PrimitiveType.Cylinder);
                    for (int branch = 0; branch < 3; branch++)
                        Part("Bare twisted branch", tree, new Vector3((branch - 1) * .45f, 2.39f + .33f * branch, 0),
                            new Vector3(.16f, .85f, .19f), bark, PrimitiveType.Cylinder)
                            .transform.localRotation = Quaternion.Euler(18 + i * 8, i * 28, (1 - branch) * 43);
                }
            }
            Paving(0, north, sidePath * 2 + 3.2f, 3.2f);
            Paving(0, -south, sidePath * 2 + 3.2f, 3.2f);
            Paving(0, 27, 4.1f, 14);
            Paving(0, -24, 4.1f, 12);

            var hall = Group("North mausoleum", grounds, new Vector3(0, 0, 29));
            for (int side = -1; side <= 1; side += 2)
            {
                Primitive("Mausoleum side wall", hall, new Vector3(side * 4.1f, 1.05f, 0),
                    new Vector3(.46f, 2.1f, 6), slate, PrimitiveType.Cube, true);
                Part("Masonry cap", hall, new Vector3(side * 4.1f, 2.14f, 0), new Vector3(.68f, .21f, 6.15f), stone);
                Part("Entry pier", hall, new Vector3(side * 2.6f, 1.34f, -3), new Vector3(.71f, 2.68f, .77f), stone);
                Part("Votive light", hall, new Vector3(side * 2.6f, 1.76f, -3.4f), new Vector3(.31f, .37f, .24f), light);
                AddDecorativePointLight(hall, new Vector3(side * 2.6f, 1.8f, -3.67f), "#9cd6cb");
            }
            Part("Mausoleum architrave", hall, new Vector3(0, 2.79f, -3), new Vector3(6.11f, .36f, .9f), slate);
            Part("Memorial sarcophagus", hall, new Vector3(0, .36f, 1.75f), new Vector3(1.9f, .71f, 1.19f), slate);
            Part("Sarcophagus lid", hall, new Vector3(0, .77f, 1.75f), new Vector3(2.07f, .17f, 1.36f), stone);
            WindCemeteryLanes();
            WeatherCemetery();
            DressChapelForecourt();
            WeatherMausoleumAndLanes();
            BakeSurface(cemetery.gameObject, "Forsaken Cemetery Navigation");

            void Paving(float x, float z, float w, float depth) => Part("Cemetery lane", grounds,
                new Vector3(x, .031f, z), new Vector3(w, .03f, depth), paving);
        }
    }
}
