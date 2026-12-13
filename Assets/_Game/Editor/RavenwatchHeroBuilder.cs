using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private const string HeroMeshes = Root + "/Art/Veilmarked";

        public static void UpdateHeroVisual()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerMotor>();
            var oldRig = player.transform.Find("Pose");
            BuildHeroVisual(player.gameObject, player.GetComponent<NavMeshAgent>());
            if (oldRig)
                UnityEngine.Object.DestroyImmediate(oldRig.gameObject);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The updated hero scene could not be saved.");
        }

        private static void BuildHeroVisual(GameObject actor, NavMeshAgent agent)
        {
            Directory.CreateDirectory(HeroMeshes);
            AssetDatabase.Refresh();

            var steel = HeroMetal("Veilmarked Steel", "#667a8e", .38f);
            var edge = HeroMetal("Veilmarked Bright Steel", "#bfccd4", .5f);
            var gold = HeroMetal("Veilmarked Brass", "#d9ac60", .28f);
            var iron = MaterialAt("Veilmarked Black Iron", "#303844");
            var leather = MaterialAt("Veilmarked Leather", "#422d32");
            var crimson = MaterialAt("Veilmarked Crimson", "#a53747");
            var blue = MaterialAt("Veilmarked Azure", "#315caa");
            var green = MaterialAt("Veilmarked Malachite", "#1a6963");
            var bone = MaterialAt("Veilmarked Ivory", "#ded4b0");
            var ice = MaterialAt("Veilmarked Aether", "#82e4ff", "#82e4ff");
            var soul = MaterialAt("Veilmarked Soulfire", "#7ee6ad", "#7ee6ad");
            var rig = Group("Pose", actor.transform, Vector3.zero);

            var square = PanelMesh("Faceted Plate", new[] {
                new Vector2(-.28f, -.26f), new Vector2(.28f, -.26f), new Vector2(.43f, .22f),
                new Vector2(.28f, .44f), new Vector2(-.28f, .44f), new Vector2(-.43f, .22f)
            });
            var shieldShape = PanelMesh("Kite Profile", new[] {
                new Vector2(0, -.54f), new Vector2(.32f, -.22f), new Vector2(.48f, .39f),
                new Vector2(0, .51f), new Vector2(-.48f, .39f), new Vector2(-.32f, -.22f)
            });
            var crystal = PanelMesh("Crystal Profile", new[] {
                new Vector2(0, -.54f), new Vector2(.39f, -.12f), new Vector2(.26f, .28f),
                new Vector2(0, .54f), new Vector2(-.26f, .28f), new Vector2(-.39f, -.12f)
            });
            var bladeShape = PanelMesh("Sword Profile", new[] {
                new Vector2(0, -.69f), new Vector2(.43f, -.39f), new Vector2(.50f, .51f),
                new Vector2(-.50f, .51f), new Vector2(-.43f, -.39f)
            });
            var sickleShape = SickleMesh();

            Part("Quilted undercoat", rig, new Vector3(0, 1.10f, 0), new Vector3(.68f, .70f, .43f), iron, PrimitiveType.Capsule);
            var chest = MeshPart("Breastplate", rig, new Vector3(0, 1.11f, .09f), new Vector3(.83f, .83f, .69f), square, steel);
            MeshPart("Gilded chest crest", rig, new Vector3(0, 1.28f, .31f), new Vector3(.19f, .22f, .14f), crystal, gold);
            Bar("Left chest strap", rig, new Vector3(-.25f, 1.39f, .28f), new Vector3(-.13f, .95f, .32f), .045f, leather);
            Bar("Right chest strap", rig, new Vector3(.25f, 1.39f, .28f), new Vector3(.13f, .95f, .32f), .045f, leather);
            Part("Belt", rig, new Vector3(0, .89f, .04f), new Vector3(.69f, .10f, .49f), leather);
            MeshPart("Belt clasp", rig, new Vector3(0, .90f, .31f), new Vector3(.22f, .18f, .15f), crystal, gold);
            MeshPart("Armored fauld", rig, new Vector3(0, .69f, .22f), new Vector3(.46f, .42f, .34f), shieldShape, iron);

            var mantlePivot = Group("Mantle pivot", rig, new Vector3(0, 1.47f, -.23f));
            var cape = MeshPart("Folded mantle", mantlePivot, Vector3.zero, Vector3.one, CapeMesh("Folded Mantle", false), crimson);
            MeshPart("Mantle braid", mantlePivot, Vector3.zero, Vector3.one, CapeMesh("Mantle Braid", true), gold);
            var emblem = Group("Covenant embroidery", mantlePivot, new Vector3(0, -.44f, -.159f));
            MeshPart("Golden sigil", emblem, Vector3.zero, new Vector3(.28f, .37f, .075f), crystal, gold);
            MeshPart("Inset sigil", emblem, new Vector3(0, .01f, -.028f), new Vector3(.17f, .24f, .044f), crystal, iron);
            Bar("Sigil seam", emblem, new Vector3(-.051f, -.051f, -.047f), new Vector3(.044f, .078f, -.047f), .023f, gold);

            var leftLeg = Leg(-.19f);
            var rightLeg = Leg(.19f);
            var leftArm = Arm(-.39f);
            var rightArm = Arm(.39f);

            var knight = Group("Warrior helm", rig, new Vector3(0, 1.63f, .005f));
            Part("Steel helmet", knight, new Vector3(0, .08f, 0), new Vector3(.46f, .55f, .44f), steel, PrimitiveType.Sphere);
            MeshPart("Closed visor", knight, new Vector3(0, -.035f, .144f), new Vector3(.48f, .38f, .31f), square, iron);
            Bar("Visor slit", knight, new Vector3(-.15f, .053f, .237f), new Vector3(.15f, .053f, .237f), .033f, gold);
            MeshPart("Nasal guard", knight, new Vector3(0, .025f, .245f), new Vector3(.09f, .29f, .18f), crystal, edge);
            Part("Crimson comb", knight, new Vector3(0, .338f, -.068f), new Vector3(.105f, .14f, .36f), crimson, PrimitiveType.Sphere);

            var mage = Group("Sorcerer hood", rig, new Vector3(0, 1.65f, .015f));
            Part("Deep hood", mage, new Vector3(0, .09f, -.04f), new Vector3(.49f, .57f, .46f), blue, PrimitiveType.Sphere);
            Part("Hood shadow", mage, new Vector3(0, .012f, .109f), new Vector3(.37f, .40f, .25f), iron, PrimitiveType.Sphere);
            Part("Face", mage, new Vector3(0, -.035f, .184f), new Vector3(.24f, .27f, .15f),
                MaterialAt("Veilmarked Skin", "#bd896d"), PrimitiveType.Sphere);
            MeshPart("Aether diadem", mage, new Vector3(0, .161f, .196f), new Vector3(.15f, .22f, .17f), crystal, gold);
            MeshPart("Diadem gem", mage, new Vector3(0, .166f, .246f), new Vector3(.073f, .108f, .12f), crystal, ice);
            Part("Azure collar", mage, new Vector3(0, -.20f, -.035f), new Vector3(.61f, .17f, .49f), blue, PrimitiveType.Sphere);

            var necromancer = Group("Necromancer mask", rig, new Vector3(0, 1.65f, .015f));
            Part("Malachite cowl", necromancer, new Vector3(0, .077f, -.05f), new Vector3(.46f, .55f, .43f), green, PrimitiveType.Sphere);
            MeshPart("Ivory death mask", necromancer, new Vector3(0, .012f, .166f), new Vector3(.43f, .42f, .25f), shieldShape, bone);
            foreach (float side in new[] { -1f, 1f })
            {
                Part("Dark eye socket", necromancer, new Vector3(side * .075f, .075f, .24f), new Vector3(.095f, .063f, .04f), iron);
                Part("Soul eye", necromancer, new Vector3(side * .074f, .075f, .263f), new Vector3(.043f, .026f, .026f), soul);
                Bar("Bone collar", necromancer, new Vector3(side * .29f, -.31f, .03f),
                    new Vector3(side * .31f, -.016f, -.09f), .082f, bone);
            }

            var shield = Group("Kite Shield", leftArm, new Vector3(-.15f, -.31f, .16f));
            shield.localRotation = Quaternion.Euler(7f, -31f, 8f);
            MeshPart("Kite gilding", shield, Vector3.zero, new Vector3(.60f, .77f, .27f), shieldShape, gold);
            MeshPart("Kite enamel", shield, new Vector3(0, .005f, .047f), new Vector3(.50f, .66f, .20f), shieldShape, crimson);
            MeshPart("Shield sigil", shield, new Vector3(0, .016f, .106f), new Vector3(.20f, .33f, .15f), crystal, gold);
            Part("Shield boss", shield, new Vector3(0, .035f, .15f), new Vector3(.09f, .09f, .08f), edge, PrimitiveType.Sphere);

            var sword = Group("Longsword", rightArm, new Vector3(.025f, -.425f, .14f));
            sword.localRotation = Quaternion.Euler(-14f, 0, -23f);
            var blade = MeshPart("Blade", sword, new Vector3(0, -.49f, 0), new Vector3(.17f, .77f, .30f), bladeShape, edge);
            Bar("Sword fuller", sword, new Vector3(0, -.188f, .092f), new Vector3(0, -.80f, .071f), .019f, steel);
            Bar("Crossguard", sword, new Vector3(-.174f, -.10f, -.016f), new Vector3(.174f, -.10f, .016f), .065f, gold);
            Part("Wrapped sword grip", sword, new Vector3(0, .025f, 0), new Vector3(.075f, .095f, .075f), leather, PrimitiveType.Cylinder);
            Part("Sword pommel", sword, new Vector3(0, .132f, 0), Vector3.one * .104f, gold, PrimitiveType.Sphere);

            var staff = Group("Aether Staff", rightArm, new Vector3(.05f, -.42f, .13f));
            staff.localRotation = Quaternion.Euler(-10f, 0f, 12f);
            var staffShaft = Part("Staff shaft", staff, Vector3.zero, new Vector3(.064f, .69f, .064f), leather, PrimitiveType.Cylinder)
                .GetComponent<MeshRenderer>();
            Part("Staff collar", staff, Vector3.up * .675f, new Vector3(.18f, .072f, .18f), gold, PrimitiveType.Cylinder);
            MeshPart("Aether crystal", staff, Vector3.up * .873f, new Vector3(.32f, .41f, .47f), crystal, ice);
            foreach (float side in new[] { -1f, 1f })
                Bar("Staff crystal fork", staff, new Vector3(side * .055f, .63f, 0),
                    new Vector3(side * .17f, .94f, .025f), .043f, gold);

            var sickle = Group("Soul Sickle", rightArm, new Vector3(.026f, -.40f, .15f));
            sickle.localRotation = Quaternion.Euler(-17f, -2f, -21f);
            Part("Sickle haft", sickle, new Vector3(0, -.15f, 0), new Vector3(.085f, .37f, .085f), iron, PrimitiveType.Cylinder);
            Part("Bone haft cap", sickle, Vector3.up * .238f, new Vector3(.12f, .17f, .12f), bone, PrimitiveType.Capsule);
            var sickleBlade = MeshPart("Sickle edge", sickle, new Vector3(.19f, -.49f, 0),
                new Vector3(.58f, .56f, .061f), sickleShape, bone);
            MeshPart("Bound soul", sickle, new Vector3(.016f, -.435f, .03f), new Vector3(.14f, .18f, .19f), crystal, soul);

            actor.GetComponent<LocomotionPose>().Configure(agent, rig, leftLeg, rightLeg, leftArm, rightArm);
            var gear = actor.GetComponent<GearAppearance>();
            gear.Configure(blade, chest);
            gear.ConfigureClassMantles(cape, blue, green);
            gear.ConfigureClassOutfits(knight.gameObject, mage.gameObject, necromancer.gameObject,
                shield.gameObject, staffShaft, sickleBlade);
            ConfigureStarterArmor(gear, rig);
            mage.gameObject.SetActive(false);
            necromancer.gameObject.SetActive(false);
            staff.gameObject.SetActive(false);
            sickle.gameObject.SetActive(false);

            Transform Leg(float side)
            {
                var leg = Group("Leg pivot", rig, new Vector3(side, .83f, 0));
                Part("Quilted thigh", leg, new Vector3(0, -.21f, 0), new Vector3(.245f, .48f, .24f), iron, PrimitiveType.Capsule);
                MeshPart("Knee cap", leg, new Vector3(0, -.34f, .11f), new Vector3(.32f, .23f, .23f), square, steel);
                MeshPart("Greave", leg, new Vector3(0, -.56f, .09f), new Vector3(.28f, .36f, .27f), square, steel);
                Part("Leather boot", leg, new Vector3(0, -.707f, .084f), new Vector3(.222f, .22f, .37f), leather, PrimitiveType.Sphere);
                Part("Steel toe", leg, new Vector3(0, -.713f, .20f), new Vector3(.224f, .118f, .17f), edge, PrimitiveType.Sphere);
                return leg;
            }

            Transform Arm(float side)
            {
                var arm = Group("Arm pivot", rig, new Vector3(side, 1.39f, 0));
                Part("Sleeve", arm, new Vector3(0, -.16f, 0), new Vector3(.23f, .41f, .22f), leather, PrimitiveType.Capsule);
                Part("Rounded pauldron", arm, new Vector3(0, .006f, 0), new Vector3(.34f, .25f, .46f), steel, PrimitiveType.Sphere);
                Part("Pauldron rim", arm, new Vector3(0, -.065f, 0), new Vector3(.34f, .09f, .444f), gold, PrimitiveType.Sphere);
                MeshPart("Layered vambrace", arm, new Vector3(0, -.277f, .052f), new Vector3(.25f, .29f, .28f), square, iron);
                Part("Gauntlet", arm, new Vector3(0, -.415f, .062f), new Vector3(.16f, .16f, .17f), steel, PrimitiveType.Sphere);
                return arm;
            }
        }

        private static Material HeroMetal(string name, string color, float shine)
        {
            var material = MaterialAt(name, color);
            material.SetFloat("_Metallic", .26f);
            material.SetFloat("_Smoothness", shine);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static MeshRenderer MeshPart(string name, Transform parent, Vector3 point, Vector3 size, Mesh mesh, Material material)
        {
            var node = Group(name, parent, point);
            node.localScale = size;
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static void Bar(string name, Transform parent, Vector3 from, Vector3 to, float size, Material material)
        {
            var delta = to - from;
            var bar = Part(name, parent, (from + to) * .5f, new Vector3(size, delta.magnitude, size), material);
            bar.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta);
        }

        private static Mesh PanelMesh(string name, Vector2[] outline)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % outline.Length];
                var frontA = new Vector3(a.x * .78f, a.y * .83f, .34f);
                var frontB = new Vector3(b.x * .78f, b.y * .83f, .34f);
                var rimA = new Vector3(a.x, a.y, .03f);
                var rimB = new Vector3(b.x, b.y, .03f);
                AddFace(vertices, triangles, new Vector3(0, 0, .44f), frontA, frontB);
                AddQuad(vertices, triangles, frontA, rimA, rimB, frontB);
                var backA = new Vector3(a.x * .88f, a.y * .90f, -.19f);
                var backB = new Vector3(b.x * .88f, b.y * .90f, -.19f);
                AddQuad(vertices, triangles, rimA, backA, backB, rimB);
                AddFace(vertices, triangles, new Vector3(0, 0, -.19f), backB, backA);
            }
            return SaveHeroMesh(name, vertices, triangles);
        }

        private static Vector3 CapePoint(float x, float t)
        {
            float spread = Mathf.Lerp(.32f, .49f, t);
            float arch = .07f * x * x;
            float drape = -.26f * t + Mathf.Cos(x * 13f) * Mathf.Lerp(.028f, .072f, t);
            float hem = Mathf.Sin(15f * x) * .038f * t * t * t;
            return new Vector3(x * spread, -1.14f * t - arch + hem, drape);
        }

        private static Mesh CapeMesh(string name, bool braid)
        {
            const int columns = 24, rows = 12;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
            {
                if (braid && x != 0 && x != columns - 1 && y != rows - 1)
                    continue;
                float a = Mathf.Lerp(-1f, 1f, x / (float)columns), b = Mathf.Lerp(-1f, 1f, (x + 1f) / columns);
                float top = y / (float)rows, bottom = (y + 1f) / rows;
                if (braid && x == 0)
                    b = a + .055f;
                if (braid && x == columns - 1)
                    a = b - .055f;
                if (braid && y == rows - 1)
                    top = bottom - .025f;
                var offset = braid ? Vector3.back * .012f : Vector3.zero;
                var tl = CapePoint(a, top) + offset;
                var tr = CapePoint(b, top) + offset;
                var br = CapePoint(b, bottom) + offset;
                var bl = CapePoint(a, bottom) + offset;
                AddQuad(vertices, triangles, tl, tr, br, bl);
                AddQuad(vertices, triangles, bl, br, tr, tl);
            }
            return SaveHeroMesh(name, vertices, triangles);
        }

        private static Mesh SickleMesh()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            const int segments = 16;
            for (int i = 0; i < segments; i++)
            {
                Vector3 outerA = Curve(i, false), outerB = Curve(i + 1, false);
                Vector3 innerA = Curve(i, true), innerB = Curve(i + 1, true);
                AddQuad(vertices, triangles, outerA, innerA, innerB, outerB);
                AddQuad(vertices, triangles, outerB, innerB, innerA, outerA);
            }
            return SaveHeroMesh("Curved Sickle", vertices, triangles);

            static Vector3 Curve(int segment, bool inside)
            {
                float t = segment / (float)segments;
                float angle = Mathf.Lerp(160f, 332f, t) * Mathf.Deg2Rad;
                float radius = inside ? .52f - Mathf.Sin(t * Mathf.PI) * .24f : .52f;
                return new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, inside ? .28f : -.06f);
            }
        }

        private static void AddFace(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }

        private static void AddQuad(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            AddFace(vertices, triangles, a, b, c);
            AddFace(vertices, triangles, a, c, d);
        }

        private static Mesh SaveHeroMesh(string name, List<Vector3> vertices, List<int> triangles)
        {
            string path = HeroMeshes + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool exists = mesh != null;
            if (!exists)
                mesh = new Mesh { name = name };
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (exists)
                EditorUtility.SetDirty(mesh);
            else
                AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
