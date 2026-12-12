using UnityEditor;
using UnityEngine;
using static DarkRealms.Editor.RavenwatchSceneBuilder;
using Random = System.Random;

namespace DarkRealms.Editor
{
    internal sealed class RavenwatchEnvironment
    {
        internal delegate GameObject Shape(string name, Transform parent, Vector3 position, Vector3 size,
            Material material, PrimitiveType type, bool solid);

        private readonly Random random = new(2419);
        private readonly Shape shape;
        private readonly Material earth, mortar, stone, darkStone, rock, wood, pine, needles, iron, flame, rune;
        private readonly Material[] paving, grass;
        private readonly Mesh cone;

        internal RavenwatchEnvironment(System.Func<string, string, string, Material> material, Shape primitive)
        {
            shape = primitive;
            earth = material("Forest Glade", "#2d3831", null);
            mortar = material("Paving Mortar", "#31363b", null);
            stone = material("Valenor Stone", "#687070", null);
            darkStone = material("Valenor Weathered Stone", "#474e53", null);
            rock = material("Slate", "#364049", null);
            wood = material("Charred Wood", "#392e2a", null);
            pine = material("Black Pine", "#263e3a", null);
            needles = material("Last Green", "#425348", null);
            iron = material("Ravenwatch Iron", "#3c4148", null);
            flame = material("Ember", "#ffc268", "#ffc268");
            rune = material("Veil Light", "#8cebc8", "#8cebc8");
            paving = new[]
            {
                material("Paving Gray", "#626869", null), material("Paving Ash", "#565d60", null),
                material("Paving Moss", "#575f53", null), material("Paving Blue", "#4b565f", null)
            };
            grass = new[]
            {
                material("Heather", "#414438", null), material("Moss", "#4b5748", null),
                material("Dry Grass", "#655b45", null)
            };
            cone = CreateCone();
        }

        internal Transform Build(Transform root, int groundLayer)
        {
            var terrain = Group("Terrain", root, Vector3.zero);
            Box("Walkable glade", terrain, 0, -.55f, 0, 40f, 1f, 43f, earth, true).layer = groundLayer;
            Box("Processional road", terrain, 0, -.08f, .5f, 7.8f, .18f, 37f, mortar, true).layer = groundLayer;
            Box("Watchstone court", terrain, 0, -.08f, 12.5f, 16f, .18f, 11f, mortar, true).layer = groundLayer;
            Box("Ravenwatch forecourt", terrain, 0, -.08f, -12.6f, 14f, .18f, 9.6f, mortar, true).layer = groundLayer;
            Pave(terrain);

            var architecture = Group("Ruined masonry", root, Vector3.zero);
            Arch(architecture, 0, -16.9f);
            Arch(architecture, 0, 7.5f);
            Wall(architecture, -6.2f, -8.7f, 7, 90);
            Wall(architecture, 6.2f, -8.7f, 6, 90);
            Wall(architecture, -8.5f, 11.6f, 7, 90);
            Wall(architecture, 8.5f, 11.6f, 7, 90);
            Wall(architecture, -4.1f, 18.2f, 5, 0);
            Wall(architecture, 4.1f, 18.2f, 5, 0);
            Cistern(architecture);
            Tombs(architecture);
            Brazier(architecture, -3.2f, -11.8f);
            Brazier(architecture, 3.2f, -11.8f);
            Brazier(architecture, -3.2f, 5.9f);
            Brazier(architecture, 3.2f, 5.9f);

            var forest = Group("Forest and shale", root, Vector3.zero);
            Forest(forest);
            return Watchstone(architecture);
        }

        private void Pave(Transform root)
        {
            var tiles = Group("Broken flagstones", root, Vector3.zero);
            for (int z = -17; z <= 18; z++)
            {
                int extent = z switch { >= 8 => 6, <= -9 => 5, _ => 3 };
                for (int x = -extent; x <= extent; x++)
                {
                    if (Mathf.Abs(x) == extent && random.NextDouble() < .24)
                        continue;
                    float center = x * 1.21f + (z % 2 == 0 ? .13f : -.13f);
                    var tile = Box("Flagstone", tiles, center, .021f, z, Range(1.05f, 1.18f),
                        Range(.055f, .09f), Range(.87f, .97f), paving[random.Next(paving.Length)]);
                    tile.transform.localRotation = Quaternion.Euler(0, Range(-2f, 2f), 0);
                }
            }
        }

        private void Arch(Transform root, float x, float z)
        {
            var arch = Group("Broken pointed arch", root, new Vector3(x, 0, z));
            for (int side = -1; side <= 1; side += 2)
            {
                float foot = side * 2.45f;
                Box("Pier base", arch, foot, .19f, 0, 1.23f, .38f, 1.34f, darkStone);
                Box("Pier core", arch, foot, 1.25f, 0, 1.04f, 2.5f, 1.08f, stone, true);
                for (int row = 0; row < 5; row++)
                    Box("Pier course", arch, foot, .31f + row * .43f, 0, 1.12f, .36f, 1.16f,
                        row % 3 == 0 ? darkStone : stone);
                Box("Pier capital", arch, foot, 2.48f, 0, 1.33f, .24f, 1.28f, darkStone);

                int voussoirs = side < 0 ? 5 : 4;
                for (int i = 0; i < voussoirs; i++)
                {
                    float t = i / 5f;
                    var block = Box("Voussoir", arch, foot - side * t * 1.67f, 2.79f + t * 2.08f, 0,
                        .65f, .54f, 1.01f, i % 2 == 0 ? stone : darkStone);
                    block.transform.localRotation = Quaternion.Euler(0, 0, side * (19 + t * 29));
                }
            }
        }

        private void Wall(Transform root, float x, float z, int count, float angle)
        {
            var wall = Group("Broken curtain wall", root, new Vector3(x, 0, z));
            wall.localRotation = Quaternion.Euler(0, angle, 0);
            Box("Wall foundation", wall, 0, .35f, 0, count * .86f, .7f, .79f, darkStone, true);
            for (int i = 0; i < count; i++)
            {
                float dx = (i - (count - 1) * .5f) * .86f;
                int height = random.Next(2, 5);
                for (int row = 0; row < height; row++)
                {
                    var brick = Box("Ashlar", wall, dx + (row % 2) * .16f, .42f + row * .36f, 0,
                        .82f, .34f, Range(.75f, .9f), random.Next(2) == 0 ? stone : darkStone);
                    brick.transform.localRotation = Quaternion.Euler(0, Range(-8f, 8f), Range(-3f, 3f));
                }
            }
        }

        private void Cistern(Transform root)
        {
            var cistern = Group("Collapsed cistern", root, new Vector3(0, 0, -.8f));
            Solid("Cistern foundation", cistern, new Vector3(0, .24f, 0), new Vector3(4.5f, .25f, 4.5f),
                darkStone, PrimitiveType.Cylinder, true);
            Solid("Stagnant water", cistern, new Vector3(0, .49f, 0), new Vector3(3.82f, .02f, 3.82f),
                pine, PrimitiveType.Cylinder);
            for (int i = 0; i < 13; i++)
            {
                float angle = i * 2f * Mathf.PI / 13;
                var curb = Box("Cistern coping", cistern, Mathf.Cos(angle) * 1.89f, Range(.53f, .73f),
                    Mathf.Sin(angle) * 1.89f, .48f, .49f, .89f, i % 2 == 0 ? stone : darkStone);
                curb.transform.localRotation = Quaternion.Euler(0, -angle * Mathf.Rad2Deg, 0);
            }
            Box("Fallen finial", cistern, .58f, .7f, .5f, 1.72f, .45f, .45f, darkStone)
                .transform.localRotation = Quaternion.Euler(0, 36, 12);
        }

        private void Tombs(Transform root)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 5; i++)
                {
                    var tomb = Group("Roadside grave", root,
                        new Vector3(side * Range(5f, 6.8f), 0, -5f + i * 1.95f));
                    tomb.localRotation = Quaternion.Euler(0, Range(-25, 30), 0);
                    Box("Grave slab", tomb, 0, .105f, .2f, .69f, .24f, 1.37f, darkStone, true);
                    Box("Broken headstone", tomb, 0, .57f, .67f, .63f, Range(.76f, 1.16f), .22f, stone)
                        .transform.localRotation = Quaternion.Euler(Range(-12, 12), 0, Range(-15, 15));
                }
            }
        }

        private void Brazier(Transform root, float x, float z)
        {
            var brazier = Group("Ravenwatch brazier", root, new Vector3(x, 0, z));
            Box("Brazier plinth", brazier, 0, .15f, 0, .76f, .3f, .76f, darkStone, true);
            Solid("Brazier stem", brazier, Vector3.up * .62f, new Vector3(.26f, .39f, .26f), iron, PrimitiveType.Cylinder);
            Solid("Iron dish", brazier, Vector3.up * 1.04f, new Vector3(.75f, .12f, .75f), iron, PrimitiveType.Cylinder);
            Cone("Embers", brazier, Vector3.up * 1.16f, new Vector3(.38f, .54f, .38f), flame);
            var glow = Group("Firelight", brazier, Vector3.up * 1.64f).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 6.7f;
            glow.intensity = 9f;
            glow.color = Html("#ffb663");
        }

        private Transform Watchstone(Transform root)
        {
            var watchstone = Group("The Watchstone", root, new Vector3(0, 0, 13.2f));
            Solid("Watchstone dais", watchstone, new Vector3(0, .1f, 0), new Vector3(2.4f, .14f, 2.4f),
                stone, PrimitiveType.Cylinder, true);
            Solid("Watchstone base", watchstone, new Vector3(0, .32f, 0), new Vector3(1.79f, .12f, 1.79f),
                darkStone, PrimitiveType.Cylinder);
            Box("Standing stone", watchstone, 0, 1.36f, 0, 1.13f, 2.28f, .54f, rock)
                .transform.localRotation = Quaternion.Euler(2f, -8f, 7f);
            var diamond = Box("Veil shard", watchstone, -.14f, 1.51f, -.34f, .52f, .52f, .082f, rune);
            diamond.transform.localRotation = Quaternion.Euler(0, -9f, 45f);
            Ring("Outer runic circle", watchstone, Vector3.up * .09f, 1.67f, .033f, rune, 48);
            Ring("Inner runic circle", watchstone, Vector3.up * .09f, 1.44f, .023f, rune, 48);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f * Mathf.Deg2Rad;
                var glyph = Box("Rune", watchstone, Mathf.Cos(angle) * 1.55f, .09f,
                    Mathf.Sin(angle) * 1.55f, .28f, .015f, .055f, rune);
                glyph.transform.localRotation = Quaternion.Euler(0, -angle * Mathf.Rad2Deg, 0);
            }
            var glow = Group("Veil glow", watchstone, new Vector3(0, 1.8f, -.65f)).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 8.8f;
            glow.intensity = 10f;
            glow.color = Html("#74f6c2");
            return watchstone;
        }

        private void Forest(Transform root)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 29; i++)
                {
                    float x = side * Range(8.7f, 19.3f);
                    if (side < 0 && i < 9)
                        x -= 1.8f;
                    float z = -21f + i * 1.54f + Range(-.6f, .6f);
                    var tree = Group("Blackwood pine", root, new Vector3(x, 0, z));
                    tree.localRotation = Quaternion.Euler(0, Range(0, 360), Range(-7f, 7f));
                    float scale = Range(.63f, 1.32f);
                    tree.localScale = Vector3.one * scale;
                    Solid("Trunk", tree, Vector3.up * 1.38f, new Vector3(.34f, 1.45f, .36f),
                        wood, PrimitiveType.Cylinder, true);
                    for (int level = 0; level < 3; level++)
                        Cone("Needles", tree, Vector3.up * (1.13f + level * 1.15f),
                            new Vector3(2.98f - level * .66f, 2.42f - level * .28f, 2.94f - level * .66f),
                            level == 2 ? needles : pine);
                }
            }
            for (int i = 0; i < 112; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * Range(4.5f, 19.7f);
                float z = Range(-20.4f, 20.7f);
                if (Mathf.Abs(x) < 8.1f && (z > 7f || z < -8f))
                    continue;
                float size = Range(.18f, .9f);
                var material = i % 3 == 0 ? rock : grass[random.Next(grass.Length)];
                var tuft = Box("Ground cover", root, x, .01f, z, size, size * Range(.21f, .62f), size * .82f, material);
                tuft.transform.localRotation = Quaternion.Euler(Range(-16, 16), Range(0, 360), Range(-11, 11));
            }
        }

        private static Mesh CreateCone()
        {
            const string path = "Assets/_Game/Art/Ravenwatch Low Poly Cone.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing)
                return existing;

            const int sides = 7;
            var vertices = new Vector3[sides * 6];
            var triangles = new int[vertices.Length];
            for (int i = 0; i < sides; i++)
            {
                var a = OnCircle(i);
                var b = OnCircle(i + 1);
                int j = i * 6;
                vertices[j] = a;
                vertices[j + 1] = Vector3.up;
                vertices[j + 2] = b;
                vertices[j + 3] = a;
                vertices[j + 4] = b;
                vertices[j + 5] = Vector3.zero;
            }

            for (int i = 0; i < triangles.Length; i++)
                triangles[i] = i;
            var mesh = new Mesh { name = "Ravenwatch Cone", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;

            static Vector3 OnCircle(int index)
            {
                float angle = index * Mathf.PI * 2f / sides;
                return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * .5f;
            }
        }

        private void Cone(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var item = Group(name, parent, position);
            item.localScale = scale;
            item.gameObject.AddComponent<MeshFilter>().sharedMesh = cone;
            item.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private GameObject Box(string name, Transform parent, float x, float y, float z, float w, float h,
            float d, Material material, bool solid = false) =>
            Solid(name, parent, new Vector3(x, y, z), new Vector3(w, h, d), material, PrimitiveType.Cube, solid);

        private GameObject Solid(string name, Transform parent, Vector3 position, Vector3 size, Material material,
            PrimitiveType type, bool solid = false) => shape(name, parent, position, size, material, type, solid);

        private float Range(float min, float max) => min + (max - min) * (float)random.NextDouble();
    }
}
