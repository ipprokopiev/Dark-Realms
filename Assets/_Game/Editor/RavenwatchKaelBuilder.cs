using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        public static void UpdateKaelVisual()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerMotor>();
            var kael = UnityEngine.Object.FindObjectsByType<WorldSite>(FindObjectsInactive.Include)
                .Single(site => site.Label == "Kael Draven");
            string[] oldNames = { "Kael's coat", "Kael's head", "Kael's mail", "Kael model" };
            foreach (string name in oldNames)
            {
                var part = kael.transform.Find(name);
                if (part)
                    UnityEngine.Object.DestroyImmediate(part.gameObject);
            }
            BuildKaelVisual(kael.transform, player.transform);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The updated Kael scene could not be saved.");
        }

        private static void BuildKaelVisual(Transform marker, Transform player)
        {
            var interaction = marker.GetComponent<CapsuleCollider>();
            interaction.center = Vector3.up * .92f;
            interaction.height = 1.90f;
            var blue = MaterialAt("Kael Field Coat", "#30445a");
            var brown = MaterialAt("Kael Mantle", "#5d3938");
            var border = MaterialAt("Kael Mantle Embroidery", "#bf8b58");
            var wool = MaterialAt("Kael Shirt Linen", "#c4b397");
            var leather = MaterialAt("Veilmarked Leather", "#422d32");
            var dark = MaterialAt("Veilmarked Black Iron", "#303844");
            var brass = HeroMetal("Veilmarked Brass", "#d9ac60", .28f);
            var steel = HeroMetal("Veilmarked Bright Steel", "#bfccd4", .5f);
            var skin = MaterialAt("Ironborn Skin", "#c49271");
            var hair = MaterialAt("Kael Ash Grey Hair", "#67615e");
            var silver = MaterialAt("Kael Grey Streak", "#b3aca2");
            var eye = MaterialAt("Kael Slate Eyes", "#3f5558");
            var ruby = MaterialAt("Kael Carnelian Brooch", "#a34e43");
            var panel = EquipmentMesh("Faceted Plate", new[] {
                new Vector2(-.28f, -.26f), new Vector2(.28f, -.26f), new Vector2(.43f, .22f),
                new Vector2(.28f, .44f), new Vector2(-.28f, .44f), new Vector2(-.43f, .22f)
            });
            var seal = Ornament();
            var figure = Group("Kael model", marker, Vector3.zero);
            figure.localRotation = Quaternion.Euler(0, -150f, 0);
            var torso = Group("Captain torso", figure, new Vector3(0, .84f, 0));
            var coat = EquipmentMesh("Kael Field Coat", new[] {
                new Vector2(-.49f, -.5f), new Vector2(.49f, -.5f), new Vector2(.41f, .26f),
                new Vector2(.29f, .56f), new Vector2(-.29f, .56f), new Vector2(-.41f, .26f)
            });

            // The coat is split at the front so the breeches and planted boots define the silhouette.
            foreach (float side in new[] { -1f, 1f })
            {
                Part("Wool breeches", figure, new Vector3(side * .15f, .52f, 0),
                    new Vector3(.235f, .56f, .24f), dark, PrimitiveType.Capsule);
                Part("Cavalry boot", figure, new Vector3(side * .163f, .22f, .015f),
                    new Vector3(.223f, .38f, .235f), leather, PrimitiveType.Capsule);
                Part("Boot toe", figure, new Vector3(side * .163f, .104f, .094f),
                    new Vector3(.224f, .154f, .366f), leather, PrimitiveType.Sphere);
                Part("Boot cuff", figure, new Vector3(side * .163f, .354f, .014f),
                    new Vector3(.234f, .065f, .253f), dark, PrimitiveType.Cylinder);
                Bar("Captain boot strap", figure, new Vector3(side * .163f - .088f, .264f, .123f),
                    new Vector3(side * .163f + .088f, .264f, .123f), .04f, brown);
                MeshPart("Boot buckle", figure, new Vector3(side * .159f, .266f, .151f),
                    new Vector3(.07f, .065f, .115f), seal, brass);
                var skirt = MeshPart("Captain coat skirt", torso, new Vector3(side * .165f, -.102f, .033f),
                    new Vector3(.365f, .52f, .53f), coat, blue);
                skirt.transform.localRotation = Quaternion.Euler(-6f, side * 19f, side * 7f);
                Bar("Coat stitching", torso, new Vector3(side * .072f, .041f, .232f),
                    new Vector3(side * .12f, -.355f, .222f), .021f, border);
            }

            Part("Padded jacket", torso, new Vector3(0, .29f, -.015f), new Vector3(.59f, .59f, .41f), blue, PrimitiveType.Capsule);
            MeshPart("Tailored chest", torso, new Vector3(0, .268f, .081f),
                new Vector3(.73f, .55f, .45f), coat, blue);
            Part("Folded linen scarf", torso, new Vector3(0, .596f, .042f),
                new Vector3(.35f, .16f, .32f), wool, PrimitiveType.Sphere);
            Bar("Left lapel", torso, new Vector3(-.25f, .50f, .22f), new Vector3(-.085f, .218f, .274f), .073f, brown);
            Bar("Right lapel", torso, new Vector3(.225f, .50f, .22f), new Vector3(.063f, .238f, .280f), .064f, brown);
            Bar("Cross-body harness", torso, new Vector3(.254f, .51f, .24f),
                new Vector3(-.264f, .037f, .258f), .083f, leather);
            MeshPart("Officer insignia", torso, new Vector3(-.182f, .373f, .285f),
                new Vector3(.15f, .19f, .18f), seal, brass);
            MeshPart("Carnelian clasp", torso, new Vector3(-.184f, .378f, .36f),
                new Vector3(.063f, .077f, .094f), seal, ruby);
            Part("Broad leather belt", torso, new Vector3(0, .038f, .03f),
                new Vector3(.66f, .088f, .485f), leather);
            MeshPart("Square belt buckle", torso, new Vector3(0, .038f, .287f),
                new Vector3(.153f, .10f, .164f), panel, brass);
            Part("Field pouch", torso, new Vector3(.313f, -.012f, -.026f),
                new Vector3(.177f, .233f, .21f), leather, PrimitiveType.Sphere);
            Part("Pouch clasp", torso, new Vector3(.316f, -.012f, .078f), Vector3.one * .042f, brass, PrimitiveType.Sphere);
            var mantle = Group("Half cloak", torso, new Vector3(0, .57f, -.14f));
            MeshPart("Asymmetric wool drape", mantle, Vector3.zero, Vector3.one, KaelMantleMesh(false), brown);
            MeshPart("Embroidered drape hem", mantle, Vector3.zero, Vector3.one, KaelMantleMesh(true), border);
            Part("Folded shoulder mantle", torso, new Vector3(-.229f, .513f, -.018f),
                new Vector3(.343f, .17f, .53f), brown, PrimitiveType.Sphere);
            MeshPart("Captain's pauldron", torso, new Vector3(.271f, .443f, .052f),
                new Vector3(.37f, .27f, .48f), panel, steel);

            Sleeve(-1f, new Vector3(-.33f, .51f, .006f), new Vector3(-.407f, .263f, .006f),
                new Vector3(-.397f, .037f, .114f));
            Sleeve(1f, new Vector3(.325f, .49f, .005f), new Vector3(.404f, .255f, .045f),
                new Vector3(.291f, .095f, .246f));

            var sheath = Group("Officer sword and scabbard", torso, new Vector3(-.362f, .008f, -.07f));
            sheath.localRotation = Quaternion.Euler(14f, 10f, -18f);
            Part("Leather scabbard", sheath, new Vector3(0, -.296f, 0),
                new Vector3(.112f, .653f, .086f), leather, PrimitiveType.Capsule);
            Part("Scabbard tip", sheath, new Vector3(0, -.598f, 0),
                new Vector3(.105f, .10f, .087f), brass, PrimitiveType.Capsule);
            Bar("Sword guard", sheath, new Vector3(-.111f, .063f, 0),
                new Vector3(.111f, .068f, 0), .044f, brass);
            Part("Bound sword grip", sheath, new Vector3(0, .131f, 0),
                new Vector3(.063f, .083f, .063f), dark, PrimitiveType.Cylinder);
            Part("Sword pommel", sheath, new Vector3(0, .214f, 0), Vector3.one * .09f, brass, PrimitiveType.Sphere);

            var head = Group("Captain head", torso, new Vector3(0, .678f, .017f));
            MeshPart("Sculpted face", head, Vector3.zero, Vector3.one, KaelHeadMesh(), skin);
            Part("Swept-back hair", head, new Vector3(0, .224f, -.047f),
                new Vector3(.361f, .235f, .326f), hair, PrimitiveType.Sphere);
            Part("Hair sweep", head, new Vector3(-.04f, .270f, .057f),
                new Vector3(.27f, .14f, .21f), silver, PrimitiveType.Sphere);
            for (int side = -1; side <= 1; side += 2)
            {
                Part("Ear", head, new Vector3(side * .169f, .124f, .019f),
                    new Vector3(.059f, .105f, .073f), skin, PrimitiveType.Sphere);
                Bar("Grey temple lock", head, new Vector3(side * .158f, .221f, .062f),
                    new Vector3(side * .147f, .101f, .088f), .045f, silver);
                Part("Eye socket", head, new Vector3(side * .069f, .183f, .149f),
                    new Vector3(.081f, .044f, .039f), hair, PrimitiveType.Sphere);
                Part("Eye", head, new Vector3(side * .068f, .181f, .170f),
                    new Vector3(.058f, .027f, .019f), wool, PrimitiveType.Sphere);
                Part("Iris", head, new Vector3(side * .066f, .181f, .181f),
                    new Vector3(.022f, .022f, .015f), eye, PrimitiveType.Sphere);
                Bar("Heavy brow", head, new Vector3(side * .029f, .21f, .175f),
                    new Vector3(side * .107f, .218f, .155f), .023f, hair);
                Bar("Moustache", head, new Vector3(side * .019f, .105f, .186f),
                    new Vector3(side * .088f, .086f, .168f), .029f, silver);
            }
            MeshPart("Nose bridge", head, new Vector3(0, .146f, .162f),
                new Vector3(.091f, .135f, .182f), seal, skin);
            MeshPart("Trimmed beard", head, new Vector3(0, .023f, .117f),
                new Vector3(.278f, .191f, .213f), seal, hair);
            Part("Grey chin streak", head, new Vector3(0, -.001f, .184f),
                new Vector3(.10f, .12f, .041f), silver, PrimitiveType.Sphere);
            var idle = marker.GetComponent<KaelIdle>();
            if (!idle)
                idle = marker.gameObject.AddComponent<KaelIdle>();
            idle.Configure(player, figure, torso, head);
            EditorUtility.SetDirty(idle);

            void Sleeve(float side, Vector3 shoulder, Vector3 elbow, Vector3 wrist)
            {
                CylinderBetween("Tailored sleeve", shoulder, elbow, .226f, blue);
                CylinderBetween("Forearm bracer", elbow, wrist, .164f, leather);
                Part("Elbow patch", torso, elbow, new Vector3(.211f, .182f, .204f), dark, PrimitiveType.Sphere);
                Part("Bare hand", torso, wrist - Vector3.up * .052f, new Vector3(.122f, .151f, .120f), skin, PrimitiveType.Sphere);
                Part("Thumb", torso, wrist - new Vector3(side * .047f, .027f, -.054f),
                    new Vector3(.062f, .074f, .071f), skin, PrimitiveType.Sphere);
                Bar("Wrist binding", torso, wrist + new Vector3(-.075f, .01f, .043f),
                    wrist + new Vector3(.075f, .01f, .043f), .037f, border);
            }

            void CylinderBetween(string name, Vector3 a, Vector3 b, float diameter, Material material)
            {
                var offset = b - a;
                var mesh = Part(name, torso, (a + b) * .5f,
                    new Vector3(diameter, offset.magnitude * .5f, diameter), material, PrimitiveType.Cylinder);
                mesh.transform.localRotation = Quaternion.FromToRotation(Vector3.up, offset);
            }
        }

        private static Mesh KaelHeadMesh()
        {
            const string name = "Kael Head";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(HeroMeshes + "/" + name + ".asset");
            if (existing)
                return existing;
            var rings = new (float Y, float Width, float Depth, float Z)[]
            {
                (-.05f, .073f, .088f, .033f), (0f, .13f, .116f, .025f),
                (.082f, .161f, .126f, .017f), (.159f, .171f, .14f, .012f),
                (.232f, .163f, .141f, -.014f), (.288f, .13f, .112f, -.022f),
                (.323f, .07f, .07f, -.025f)
            };
            const int sides = 18;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var ring in rings)
            for (int side = 0; side < sides; side++)
            {
                float angle = side * Mathf.PI * 2f / sides;
                vertices.Add(new Vector3(Mathf.Sin(angle) * ring.Width, ring.Y, ring.Z + Mathf.Cos(angle) * ring.Depth));
            }
            for (int row = 0; row < rings.Length - 1; row++)
            for (int side = 0; side < sides; side++)
            {
                int a = row * sides + side;
                int b = row * sides + (side + 1) % sides;
                triangles.AddRange(new[] { a, b, b + sides, a, b + sides, a + sides });
            }
            int bottom = vertices.Count;
            vertices.Add(new Vector3(0f, rings[0].Y, rings[0].Z));
            var cap = rings[^1];
            int top = vertices.Count;
            vertices.Add(new Vector3(0f, cap.Y, cap.Z));
            int lastRing = (rings.Length - 1) * sides;
            for (int side = 0; side < sides; side++)
            {
                int next = (side + 1) % sides;
                triangles.AddRange(new[] { bottom, next, side, top, lastRing + side, lastRing + next });
            }
            return SaveHeroMesh(name, vertices, triangles);
        }

        private static Mesh KaelMantleMesh(bool hem)
        {
            string name = hem ? "Kael Mantle Hem" : "Kael Half Mantle";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(HeroMeshes + "/" + name + ".asset");
            if (existing)
                return existing;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            const int rows = 12, columns = 18;
            for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
            {
                if (hem && row != rows - 1 && column != 0 && column != columns - 1)
                    continue;
                float left = column / (float)columns, right = (column + 1f) / columns;
                float high = row / (float)rows, low = (row + 1f) / rows;
                if (hem && row == rows - 1)
                    high = low - .032f;
                var a = Point(left, high);
                var b = Point(right, high);
                var c = Point(right, low);
                var d = Point(left, low);
                AddQuad(vertices, triangles, a, b, c, d);
                AddQuad(vertices, triangles, d, c, b, a);
            }
            return SaveHeroMesh(name, vertices, triangles);

            Vector3 Point(float across, float down)
            {
                float width = Mathf.Lerp(.49f, .64f, down);
                float x = Mathf.Lerp(-.38f, width - .38f, across) - down * .065f;
                float y = .036f - down * Mathf.Lerp(1.02f, .56f, across);
                float z = -.051f - down * .215f + Mathf.Cos(across * 20f) * (.02f + down * .041f);
                return new Vector3(x, y, z - (hem ? .012f : 0f));
            }
        }
    }
}
