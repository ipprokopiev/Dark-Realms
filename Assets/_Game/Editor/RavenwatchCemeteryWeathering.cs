using UnityEditor;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private static void WeatherCemetery()
        {
            var cemetery = GameObject.Find("/Forsaken Cemetery").transform;
            if (cemetery.Find("Weathered cemetery grounds"))
                return;
            var district = Group("Weathered cemetery grounds", cemetery, Vector3.zero);
            var soil = MaterialAt("Cemetery Mottled Moorland", "#b1ab8d");
            var slate = MaterialAt("Cemetery Weathered Ashlar", "#68675a");
            var moss = MaterialAt("Cemetery Moss on Masonry", "#495139");
            var timber = MaterialAt("Cemetery Blackened Timber", "#3b3329");
            var grass = MaterialAt("Cemetery Dry Rushes", "#696746");
            var dark = MaterialAt("Cemetery Sedge", "#475039");
            Surface(soil, "Cemetery peat and moss", true, 6);
            Surface(slate, "Cemetery weathered limestone", false, 1);
            cemetery.Find("Territory floor").GetComponent<MeshRenderer>().sharedMaterial = soil;

            var random = new System.Random(8926);
            var stones = new[] { slate, slate, moss };
            for (int side = -1; side <= 1; side += 2)
            {
                for (int section = 0; section < 3; section++)
                {
                    var wall = Group("Broken cemetery boundary", district,
                        new Vector3(side * (35 + section * 3.2f), 0, -31 + section * 24));
                    wall.localRotation = Quaternion.Euler(0, side * (13 + section * 8), 0);
                    for (int course = 0; course < 3; course++)
                    for (int block = 0; block < 7 - course * 2; block++)
                    {
                        float y = .18f + course * .32f;
                        var rock = Part("Weathered wall stone", wall, new Vector3(0, y, (block - 3) * .68f + course * .22f),
                            new Vector3(.73f, .32f, .66f), stones[random.Next(stones.Length)]);
                        rock.transform.localRotation = Quaternion.Euler(-3 + random.Next(7), random.Next(-9, 10), 0);
                    }
                }
                for (int i = 0; i < 13; i++)
                {
                    float z = -51 + i * 8f;
                    var position = new Vector3(side * (46f + (float)random.NextDouble() * 2f - i % 3), 0, z);
                    var tree = Group("Moorland thorn", district, position);
                    tree.localRotation = Quaternion.Euler(0, random.Next(360), 0);
                    CreatureRod("Split thorn trunk", tree, Vector3.zero, new Vector3(.15f, 2.8f, .1f), .37f, timber);
                    for (int branch = 0; branch < 4; branch++)
                    {
                        float length = .8f + branch * .16f;
                        var tip = new Vector3((branch % 2 * 2 - 1) * length, 2.4f + branch * .32f, .27f * (branch - 1));
                        CreatureRod("Wind-bent branch", tree, new Vector3(.06f, 1.33f + branch * .21f, 0), tip, .13f, timber);
                        CreatureRod("Splintered twig", tree, tip * .83f + Vector3.up * .15f,
                            tip + new Vector3(.24f, .36f, -.15f), .056f, timber);
                    }
                }
            }

            var chapel = Group("Ruined chapel of the Lantern Keepers", district, new Vector3(15, 0, 40));
            for (int side = -1; side <= 1; side += 2)
            {
                Primitive("Chapel ruined nave wall", chapel, new Vector3(side * 3.95f, .87f, .78f),
                    new Vector3(.58f, 1.74f, 6.6f), slate, PrimitiveType.Cube, true);
                for (int i = 0; i < 4; i++)
                    Part("Ragged nave coping", chapel, new Vector3(side * 3.95f, 1.79f + i % 2 * .12f, -1.6f + i * 1.55f),
                        new Vector3(.65f, .18f + i % 2 * .16f, 1.29f), i % 2 == 0 ? moss : slate);
                for (int course = 0; course < 8; course++)
                    Part("Chapel portal voussoir", chapel, new Vector3(side * 1.88f, .24f + course * .43f, -2.72f),
                        new Vector3(.78f, .42f, .82f), course % 4 == 2 ? moss : slate);
            }
            for (int block = 0; block < 9; block++)
            {
                float angle = Mathf.PI * block / 8;
                var arch = Part("Broken chapel arch", chapel, new Vector3(Mathf.Cos(angle) * 1.88f,
                    3.19f + Mathf.Sin(angle) * 1.44f, -2.72f), new Vector3(.68f, .58f, .84f), slate);
                arch.transform.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg);
            }
            Part("Fallen altar", chapel, new Vector3(0, .28f, 2.7f), new Vector3(2.18f, .55f, .9f), moss);
            for (int tile = 0; tile < 15; tile++)
                Part("Broken chapel paving", chapel, new Vector3((tile % 3 - 1) * .99f, .041f, -1.65f + tile / 3 * .87f),
                    new Vector3(.91f, .053f, .79f), tile % 3 == 0 ? moss : slate);

            for (int i = 0; i < 100; i++)
            {
                float x = Mathf.Lerp(-47, 47, (float)random.NextDouble());
                float z = Mathf.Lerp(-55, 55, (float)random.NextDouble());
                if (Mathf.Abs(x) < 9f || (z > 34f && x > 8f && x < 22f))
                    continue;
                bool onLane = false;
                for (int lane = 0; lane < CemeteryLanes.Count && !onLane; lane++)
                for (int step = 0; step <= CemeteryLanes.Segments; step++)
                    if ((CemeteryLanes.Point(lane, (float)step / CemeteryLanes.Segments) - new Vector2(x, z)).sqrMagnitude < 4.5f)
                    {
                        onLane = true;
                        break;
                    }
                if (onLane)
                    continue;
                var clump = Group("Rubble and dry grass", district, new Vector3(x, 0, z));
                Part("Mossy fieldstone", clump, Vector3.up * .11f, new Vector3(.68f, .28f, .44f), stones[random.Next(stones.Length)],
                    PrimitiveType.Sphere).transform.localRotation = Quaternion.Euler(0, random.Next(360), 0);
                for (int blade = 0; blade < 4; blade++)
                {
                    float offset = (blade - 1.5f) * .14f;
                    CreatureRod("Dry rush", clump, new Vector3(offset, .01f, .22f),
                        new Vector3(offset * 1.8f, .28f + blade % 3 * .12f, .28f), .026f, blade % 2 == 0 ? grass : dark);
                }
            }
        }

        private static void Surface(Material material, string label, bool earth, int tiling)
        {
            string path = Materials + "/" + label + ".asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture)
            {
                const int size = 256;
                texture = new Texture2D(size, size, TextureFormat.RGB24, true)
                    { name = label, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
                var pixels = new Color[size * size];
                var random = new System.Random(earth ? 431 : 859);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float patch = Mathf.PerlinNoise(u * 8f + 1.3f, v * 8 + 4f);
                    float speckle = Mathf.PerlinNoise(u * 63f, v * 63f);
                    float grit = (float)random.NextDouble();
                    var low = earth ? new Color(.32f, .29f, .23f) : new Color(.35f, .35f, .31f);
                    var high = earth ? new Color(.42f, .48f, .29f) : new Color(.86f, .80f, .70f);
                    pixels[y * size + x] = Color.Lerp(low, high, Mathf.SmoothStep(0f, 1f, patch)) *
                        (.79f + speckle * .31f + grit * .18f);
                }
                texture.SetPixels(pixels);
                texture.Apply();
                AssetDatabase.CreateAsset(texture, path);
            }
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", Vector2.one * tiling);
            EditorUtility.SetDirty(material);
        }
    }
}
