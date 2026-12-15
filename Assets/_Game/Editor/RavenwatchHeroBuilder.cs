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
            AddWarAxeToScene();
            var gear = CreateMerchantGear();
            var world = new SerializedObject(UnityEngine.Object.FindAnyObjectByType<WorldJourney>());
            AppendDefinitions(world.FindProperty("items"), gear);
            world.ApplyModifiedPropertiesWithoutUndo();
            AddMerchantDrops(gear);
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
            var bone = MaterialAt("Veilmarked Ivory", "#ded4b0");
            var ice = MaterialAt("Veilmarked Aether", "#82e4ff", "#82e4ff");
            var soul = MaterialAt("Veilmarked Soulfire", "#7ee6ad", "#7ee6ad");
            var cloth = MaterialAt("Veilmarked Slate Wool", "#394963");
            var suede = MaterialAt("Veilmarked Warm Suede", "#76513e");
            var thread = MaterialAt("Veilmarked Russet Thread", "#c89a64");
            var lapel = MaterialAt("Veilmarked Wool Edging", "#536580");
            var shadowCloth = MaterialAt("Veilmarked Wool Shadow", "#283548");
            var linen = MaterialAt("Kael Shirt Linen", "#c4b397");
            var skin = MaterialAt("Veilmarked Skin", "#bd896d");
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

            Part("Quilted undercoat", rig, new Vector3(0, 1.10f, -.02f), new Vector3(.67f, .59f, .43f), cloth, PrimitiveType.Capsule);
            Part("Linen collar", rig, new Vector3(0, 1.49f, .006f), new Vector3(.34f, .105f, .28f), linen, PrimitiveType.Sphere);
            Part("Neck", rig, new Vector3(0, 1.565f, .022f), new Vector3(.205f, .213f, .197f), skin, PrimitiveType.Capsule);
            var vestMesh = PanelMesh("Tailored Vest Panel", new[] {
                new Vector2(-.34f, -.43f), new Vector2(.34f, -.43f), new Vector2(.43f, .32f),
                new Vector2(.28f, .47f), new Vector2(0, .36f), new Vector2(-.28f, .47f), new Vector2(-.43f, .32f)
            });
            var chest = MeshPart("Travel vest", rig, new Vector3(0, 1.12f, .065f), new Vector3(.83f, .70f, .55f), vestMesh, cloth);
            var embroidery = Group("Vest embroidery", rig, new Vector3(0, 1.07f, .28f));
            for (int side = -1; side <= 1; side += 2)
            {
                Bar("Folded collar edge", embroidery, new Vector3(0, .235f, -.002f),
                    new Vector3(side * .145f, .392f, -.074f), .042f, lapel);
                for (int row = 0; row < 6; row++)
                {
                    float y = .015f + row * .047f;
                    Bar("Quilted running seam", embroidery, new Vector3(side * .065f, y, .002f),
                        new Vector3(side * .206f, y + .021f, -.035f), .013f, row % 2 == 0 ? lapel : shadowCloth);
                }
                Part("Strap rivet", embroidery, new Vector3(side * .224f, .207f, -.022f),
                    Vector3.one * .039f, gold, PrimitiveType.Sphere);
            }
            for (int i = 0; i < 5; i++)
            {
                float height = i * .052f;
                Bar("Waxed linen cross stitch", embroidery, new Vector3(-.04f, height, 0),
                    new Vector3(.04f, height + .029f, .003f), .017f, thread);
                Bar("Waxed linen return stitch", embroidery, new Vector3(.04f, height, 0),
                    new Vector3(-.04f, height + .029f, .005f), .017f, thread);
            }
            Bar("Left chest strap", rig, new Vector3(-.26f, 1.40f, .22f), new Vector3(-.14f, .94f, .29f), .063f, suede);
            Bar("Right chest strap", rig, new Vector3(.26f, 1.40f, .22f), new Vector3(.14f, .94f, .29f), .063f, suede);
            Bar("Left back seam", rig, new Vector3(-.23f, 1.40f, -.15f), new Vector3(-.15f, .99f, -.218f), .018f, thread);
            Bar("Right back seam", rig, new Vector3(.23f, 1.40f, -.15f), new Vector3(.15f, .99f, -.218f), .018f, thread);
            Part("Belt", rig, new Vector3(0, .89f, .04f), new Vector3(.67f, .085f, .46f), leather);
            MeshPart("Belt clasp", rig, new Vector3(.07f, .899f, .28f), new Vector3(.13f, .12f, .105f), crystal, gold);
            MeshPart("Field sash", rig, new Vector3(-.12f, .752f, .221f), new Vector3(.23f, .37f, .10f), shieldShape, crimson);
            var pouch = Group("Utility pouch", rig, new Vector3(.32f, .83f, -.01f));
            Part("Leather satchel", pouch, Vector3.zero, new Vector3(.21f, .25f, .22f), suede, PrimitiveType.Capsule);
            Part("Satchel flap", pouch, new Vector3(.014f, .064f, .079f), new Vector3(.18f, .123f, .10f), leather, PrimitiveType.Sphere);
            Part("Satchel button", pouch, new Vector3(.019f, .043f, .129f), Vector3.one * .042f, gold, PrimitiveType.Sphere);

            var leftLeg = Leg(-.19f);
            var rightLeg = Leg(.19f);
            var leftArm = Arm(-.39f);
            var rightArm = Arm(.39f);

            var knight = BuildBareHead(rig, HeroClass.Warrior, skin, MaterialAt("Veilmarked Dark Hair", "#392820"),
                MaterialAt("Veilmarked Warm Hair", "#664738"), gold);
            DetailWarrior(rig, knight);
            var mage = BuildBareHead(rig, HeroClass.Sorcerer, MaterialAt("Veilmarked Amber Skin", "#ce9273"),
                MaterialAt("Veilmarked Auburn Hair", "#68372c"), suede, ice);
            var necromancer = BuildBareHead(rig, HeroClass.Necromancer, MaterialAt("Veilmarked Ash Skin", "#a99b97"),
                MaterialAt("Veilmarked Ash Hair", "#746f79"), MaterialAt("Veilmarked Silver Hair", "#b8b2bc"), soul);

            var shield = Group("Shield mount", leftArm, new Vector3(-.118f, -.40f, .171f));
            shield.localRotation = Quaternion.Euler(7f, -31f, 8f);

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
            gear.ConfigureClassAppearance(knight.gameObject, mage.gameObject, necromancer.gameObject,
                shield, staffShaft, sickleBlade);
            ConfigureStarterArmor(gear, rig);
            BuildVeteranBody(rig, gear);
            mage.gameObject.SetActive(false);
            necromancer.gameObject.SetActive(false);
            staff.gameObject.SetActive(false);
            sickle.gameObject.SetActive(false);
            sword.gameObject.SetActive(false);

            Transform Leg(float side)
            {
                var leg = Group("Leg pivot", rig, new Vector3(side, .83f, 0));
                Part("Quilted thigh", leg, new Vector3(0, -.21f, 0), new Vector3(.245f, .48f, .24f), iron, PrimitiveType.Capsule);
                MeshPart("Stitched knee patch", leg, new Vector3(0, -.35f, .105f), new Vector3(.245f, .19f, .112f), square, suede);
                Part("Leg wrap", leg, new Vector3(0, -.535f, .015f), new Vector3(.22f, .30f, .24f), cloth, PrimitiveType.Capsule);
                for (int i = 0; i < 3; i++)
                    Bar("Leg wrap stitching", leg, new Vector3(-.082f, -.48f - i * .04f, .119f),
                        new Vector3(.083f, -.466f - i * .04f, .13f), .015f, thread);
                Part("Leather boot", leg, new Vector3(0, -.707f, .084f), new Vector3(.222f, .22f, .37f), leather, PrimitiveType.Sphere);
                Part("Boot toe seam", leg, new Vector3(0, -.712f, .20f), new Vector3(.224f, .114f, .17f), suede, PrimitiveType.Sphere);
                return leg;
            }

            Transform Arm(float side)
            {
                var arm = Group("Arm pivot", rig, new Vector3(side, 1.39f, 0));
                Part("Wool sleeve", arm, new Vector3(0, -.13f, 0), new Vector3(.255f, .387f, .262f), cloth, PrimitiveType.Capsule);
                for (int row = 0; row < 3; row++)
                {
                    var fold = Part("Sleeve pleat", arm, new Vector3(side * .013f, -.088f - row * .056f, .072f),
                        new Vector3(.192f - row * .014f, .044f, .093f), row == 1 ? shadowCloth : lapel, PrimitiveType.Sphere);
                    fold.transform.localRotation = Quaternion.Euler(0, 0, side * (13f - row * 8f));
                }
                MeshPart("Leather wrist wrap", arm, new Vector3(0, -.29f, .058f), new Vector3(.21f, .24f, .18f), square, suede);
                Bar("Wrist seam", arm, new Vector3(-.079f, -.284f, .131f), new Vector3(.079f, -.262f, .138f), .023f, thread);
                Part("Hand", arm, new Vector3(0, -.409f, .092f), new Vector3(.131f, .127f, .123f), skin, PrimitiveType.Sphere);
                for (int finger = 0; finger < 4; finger++)
                {
                    float x = side * (-.043f + finger * .028f);
                    Part("Curled finger", arm, new Vector3(x, -.461f + Mathf.Abs(finger - 1) * .007f, .121f),
                        new Vector3(.033f, .074f, .062f), skin, PrimitiveType.Sphere);
                }
                var thumb = Part("Thumb", arm, new Vector3(-side * .058f, -.414f, .135f),
                    new Vector3(.043f, .083f, .061f), skin, PrimitiveType.Sphere);
                thumb.transform.localRotation = Quaternion.Euler(0, 0, -side * 27f);
                return arm;
            }
        }

        private static Transform BuildBareHead(Transform rig, HeroClass hero, Material skin, Material hair,
            Material highlights, Material eyes)
        {
            var head = Group($"{hero} uncovered head", rig, new Vector3(0, 1.59f, .036f));
            var pupil = MaterialAt("Veilmarked Black Iron", "#303844");
            var eyeWhite = MaterialAt("Veilmarked Ivory", "#ded4b0");
            var lip = MaterialAt("Veilmarked Weathered Rose", "#7d4842");
            var cheek = MaterialAt("Veilmarked Warm Cheek", "#ad7057");
            MeshPart("Sculpted face", head, Vector3.zero, new Vector3(1.02f, 1.03f, 1.02f), KaelHeadMesh(), skin);
            Part("Temples and crown", head, new Vector3(0, .233f, -.051f),
                new Vector3(.355f, .194f, .331f), hair, PrimitiveType.Sphere);
            Part("Nape of hair", head, new Vector3(0, .133f, -.12f),
                new Vector3(.284f, .22f, .195f), hair, PrimitiveType.Sphere);
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                var lockPart = Part("Swept hair lock", head, new Vector3(Mathf.Lerp(-.121f, .127f, t),
                    .272f + .036f * Mathf.Sin(t * Mathf.PI), Mathf.Lerp(.064f, -.061f, t)),
                    new Vector3(.074f, .083f, .239f), i % 3 == 0 ? highlights : hair, PrimitiveType.Sphere);
                lockPart.transform.localRotation = Quaternion.Euler(7f + 20f * t, -28f + 17f * t, -8f - 18f * t);
            }

            var detail = Ornament();
            MeshPart("Nose bridge", head, new Vector3(0, .138f, .164f), new Vector3(.087f, .118f, .164f), detail, skin);
            Part("Nose tip", head, new Vector3(0, .112f, .203f), new Vector3(.068f, .049f, .054f), skin, PrimitiveType.Sphere);
            Part("Mouth", head, new Vector3(0, .065f, .153f), new Vector3(.093f, .021f, .037f), lip, PrimitiveType.Sphere);
            Part("Lower lip", head, new Vector3(0, .054f, .162f), new Vector3(.065f, .014f, .023f), cheek, PrimitiveType.Sphere);
            for (int side = -1; side <= 1; side += 2)
            {
                Part("Ear", head, new Vector3(side * .171f, .129f, .014f), new Vector3(.057f, .103f, .076f), skin, PrimitiveType.Sphere);
                Part("Inner ear", head, new Vector3(side * .181f, .129f, .043f), new Vector3(.036f, .062f, .019f), cheek, PrimitiveType.Sphere);
                Part("Eye socket", head, new Vector3(side * .073f, .177f, .145f), new Vector3(.082f, .045f, .039f), pupil, PrimitiveType.Sphere);
                Part("Eye", head, new Vector3(side * .072f, .176f, .169f), new Vector3(.061f, .025f, .019f), eyeWhite, PrimitiveType.Sphere);
                Part("Iris", head, new Vector3(side * .07f, .176f, .18f), new Vector3(.023f, .023f, .012f), eyes, PrimitiveType.Sphere);
                Part("Pupil", head, new Vector3(side * .07f, .176f, .185f), Vector3.one * .01f, pupil, PrimitiveType.Sphere);
                Bar("Brow", head, new Vector3(side * .035f, .205f, .171f), new Vector3(side * .112f, .216f, .151f), .025f, hair);
                if (hero == HeroClass.Necromancer)
                    Bar("Kohl eye line", head, new Vector3(side * .09f, .157f, .16f),
                        new Vector3(side * .127f, .133f, .145f), .018f, pupil);
                if (hero == HeroClass.Sorcerer)
                    Part("Auburn side lock", head, new Vector3(side * .148f, .093f, -.052f),
                        new Vector3(.112f, .251f, .196f), hair, PrimitiveType.Sphere);
            }
            if (hero == HeroClass.Warrior)
            {
                MeshPart("Short beard", head, new Vector3(0, .004f, .119f), new Vector3(.248f, .123f, .15f), detail, hair);
                Bar("Healed cheek scar", head, new Vector3(-.134f, .154f, .117f),
                    new Vector3(-.104f, .085f, .139f), .014f, cheek);
            }
            return head;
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
