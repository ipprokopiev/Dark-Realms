using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        public static void RebuildVeteranBody()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var actor = UnityEngine.Object.FindAnyObjectByType<PlayerMotor>();
            BuildVeteranBody(actor.transform.Find("Pose"), actor.GetComponent<GearAppearance>());
            FitVeteranFieldGear(actor.transform.Find("Pose"), actor.GetComponent<GearAppearance>());
            RefineVeteranSurfaces(actor.transform.Find("Pose"));
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The veteran model could not be saved.");
        }

        private static void BuildVeteranBody(Transform rig, GearAppearance appearance)
        {
            if (rig.Find("Veteran field coat"))
                return;
            rig.Find("Warrior uncovered head").localScale = Vector3.one * .9f;
            var wool = MaterialAt("Veteran Indigo Twill", "#405369");
            var fold = MaterialAt("Veteran Deep Indigo", "#283248");
            var leather = MaterialAt("Veteran Oiled Leather", "#514035");
            var stitching = MaterialAt("Veteran Aged Stitch", "#8d795f");
            var brass = HeroMetal("Veteran Tarnished Bronze", "#ac8450", .32f);
            var iron = HeroMetal("Veteran Brushed Iron", "#64717a", .35f);
            var dark = HeroMetal("Veteran Blued Iron", "#36424b", .26f);
            var bodyParts = new List<GameObject>();
            var originalParts = new List<GameObject>();
            var coat = Group("Veteran field coat", rig, Vector3.zero);

            var torso = Profile("Veteran fitted torso", new (float, float, float, float)[]
            {
                (.75f,.265f,.152f,.005f), (.84f,.263f,.169f,.012f), (.95f,.265f,.173f,.017f),
                (1.09f,.285f,.195f,.016f), (1.23f,.332f,.208f,.02f), (1.38f,.348f,.19f,.003f),
                (1.47f,.263f,.139f,-.004f), (1.52f,.116f,.097f,.015f)
            });
            MeshPart("Fitted indigo gambeson", coat, Vector3.zero, Vector3.one, torso, wool);
            var collar = Profile("Veteran standing collar", new (float, float, float, float)[]
            {
                (1.46f,.156f,.121f,.013f), (1.52f,.148f,.115f,.013f), (1.56f,.127f,.104f,.016f)
            });
            MeshPart("Standing leather collar", coat, Vector3.zero, Vector3.one, collar, leather);
            for (int row = 0; row < 7; row++)
            for (int column = -2; column <= 2; column++)
            {
                float x = column * .082f;
                float y = .95f + row * .069f;
                float z = .212f - Mathf.Abs(column) * .014f;
                Bar("Gambeson diamond seam", coat, new Vector3(x - .041f, y, z),
                    new Vector3(x, y + .031f, z + .004f), .008f, stitching);
                Bar("Gambeson diamond seam", coat, new Vector3(x, y + .031f, z + .004f),
                    new Vector3(x + .041f, y, z), .008f, stitching);
            }
            Bar("Diagonal leather baldric", coat, new Vector3(-.25f, 1.43f, .163f),
                new Vector3(.21f, .90f, .207f), .066f, leather);
            Bar("Baldric stitched edge", coat, new Vector3(-.224f, 1.44f, .187f),
                new Vector3(.233f, .912f, .225f), .011f, stitching);
            var buckle = Part("Forged baldric buckle", coat, new Vector3(-.102f, 1.255f, .229f),
                new Vector3(.091f, .108f, .026f), brass, PrimitiveType.Cube);
            buckle.transform.localRotation = Quaternion.Euler(0, 0, 40);
            var waist = Profile("Veteran fitted belt", new (float, float, float, float)[]
            {
                (.835f,.283f,.184f,.012f), (.90f,.284f,.185f,.012f)
            });
            MeshPart("Heavy leather waist belt", coat, Vector3.zero, Vector3.one, waist, leather);
            Part("Square belt clasp", coat, new Vector3(.045f, .868f, .204f), new Vector3(.103f, .08f, .028f), brass);

            foreach (Transform child in rig)
            {
                if (child.name is "Quilted undercoat" or "Linen collar" or "Left chest strap" or "Right chest strap" or
                    "Left back seam" or "Right back seam" or "Belt" or "Belt clasp" or "Field sash" or "Utility pouch")
                    originalParts.Add(child.gameObject);
                if (child.name is not ("Arm pivot" or "Leg pivot"))
                    continue;
                bool arm = child.name == "Arm pivot";
                foreach (Transform original in child)
                    if (original.name is "Wool sleeve" or "Sleeve pleat" or "Leather wrist wrap" or "Wrist seam" or
                        "Quilted thigh" or "Stitched knee patch" or "Leg wrap" or "Leg wrap stitching" or "Leather boot" or "Boot toe seam")
                        originalParts.Add(original.gameObject);
                var limb = Group(arm ? "Veteran tailored sleeve" : "Veteran tailored trousers", child, Vector3.zero);
                bodyParts.Add(limb.gameObject);
                if (arm)
                {
                    var sleeve = Profile("Veteran tapered sleeve", new (float, float, float, float)[]
                    {
                        (-.40f,.075f,.079f,.058f), (-.28f,.097f,.101f,.044f), (-.17f,.103f,.105f,.012f),
                        (-.07f,.123f,.114f,0), (.046f,.109f,.102f,-.003f), (.083f,.057f,.069f,0)
                    });
                    MeshPart("Tailored wool sleeve", limb, Vector3.zero, Vector3.one, sleeve, fold);
                    var bracer = Profile("Veteran fitted bracer", new (float, float, float, float)[]
                    {
                        (-.401f,.088f,.094f,.055f), (-.365f,.094f,.101f,.053f), (-.258f,.105f,.116f,.047f)
                    });
                    MeshPart("Worn leather bracer", limb, Vector3.zero, Vector3.one, bracer, leather);
                    for (int i = 0; i < 3; i++)
                        Part("Bracer rivet", limb, new Vector3(0, -.28f - i * .041f, .164f), Vector3.one * .025f,
                            brass, PrimitiveType.Sphere);
                }
                else
                {
                    var trousers = Profile("Veteran tapered trousers", new (float, float, float, float)[]
                    {
                        (-.67f,.073f,.083f,.01f), (-.51f,.083f,.094f,.008f), (-.36f,.092f,.101f,.009f),
                        (-.20f,.105f,.113f,0), (-.04f,.129f,.126f,0), (.065f,.115f,.111f,0)
                    });
                    MeshPart("Tapered riding trousers", limb, Vector3.zero, Vector3.one, trousers, fold);
                    var skirt = MeshPart("Split indigo coat skirt", limb, new Vector3(0, -.085f, .019f), Vector3.one,
                        Profile("Veteran coat skirt panel", new (float, float, float, float)[]
                        {
                            (-.29f,.117f,.133f,.009f), (-.18f,.128f,.135f,.008f), (0,.145f,.14f,0), (.124f,.13f,.13f,0)
                        }), wool);
                    skirt.transform.localRotation = Quaternion.Euler(-7, 0, 0);
                    Bar("Coat skirt hem", limb, new Vector3(-.082f, -.34f, .155f),
                        new Vector3(.083f, -.34f, .155f), .017f, stitching);
                    var boots = Group("Veteran boots", child, Vector3.zero);
                    bodyParts.Add(boots.gameObject);
                    MeshPart("Leather boot", boots, Vector3.zero, Vector3.one, Profile("Veteran tall riding boot", new (float, float, float, float)[]
                    {
                        (-.821f,.078f,.16f,.097f), (-.797f,.087f,.169f,.096f), (-.743f,.087f,.157f,.083f),
                        (-.695f,.077f,.103f,.035f), (-.53f,.094f,.103f,.008f), (-.50f,.099f,.108f,.008f)
                    }), leather);
                    for (int i = 0; i < 2; i++)
                    {
                        float y = -.54f - i * .082f;
                        Bar("Boot strap", boots, new Vector3(-.065f, y, .111f),
                            new Vector3(.065f, y, .111f), .025f, fold);
                        Part("Boot buckle", boots, new Vector3(.038f, y, .13f), new Vector3(.037f, .036f, .018f), brass);
                    }
                }
            }

            appearance.ConfigureVeteran(bodyParts.ToArray(), originalParts.ToArray(), coat.gameObject,
                BuildVeteranArmor(false), BuildVeteranArmor(true));
            EditorUtility.SetDirty(appearance);
            FitVeteranFieldGear(rig, appearance);
            RefineVeteranSurfaces(rig);

            EquipmentModel BuildVeteranArmor(bool heavy)
            {
                string title = heavy ? "Veteran Ward Plate" : "Veteran Scale Harness";
                string path = EquipmentPrefabs + "/" + title + ".prefab";
                var loaded = AssetDatabase.LoadAssetAtPath<EquipmentModel>(path);
                if (loaded)
                    return loaded;
                var root = new GameObject(title).transform;
                var shell = heavy ? Profile("Veteran shaped steel cuirass", new (float, float, float, float)[]
                {
                    (.88f,.279f,.175f,.022f), (1.01f,.284f,.199f,.027f), (1.17f,.325f,.224f,.024f),
                    (1.30f,.354f,.225f,.014f), (1.41f,.349f,.196f,0), (1.485f,.243f,.14f,.014f),
                    (1.513f,.121f,.103f,.02f)
                }) : torso;
                MeshPart(heavy ? "Forged breastplate" : "Leather-backed scale vest", root, Vector3.zero,
                    heavy ? Vector3.one : new Vector3(1.075f, 1f, 1.10f), shell, heavy ? iron : leather);
                var scaleMesh = PanelMesh("Veteran forged scale", new[] {
                    new Vector2(-.45f,.48f),new Vector2(.45f,.48f),new Vector2(.40f,-.18f),
                    new Vector2(0,-.52f),new Vector2(-.4f,-.18f) });
                if (heavy)
                {
                    for (int row = 0; row < 3; row++)
                        MeshPart("Overlapping waist lame", root, new Vector3(0, .90f + row * .073f, .262f + .010f * row),
                            new Vector3(.55f + .019f * row, .113f, .097f), scaleMesh, row == 1 ? iron : dark);
                    Bar("Raised center ridge", root, new Vector3(0, 1.41f, .239f), new Vector3(0, 1.11f, .293f), .031f, dark);
                }
                else
                {
                    for (int row = 0; row < 7; row++)
                    for (int column = -3; column <= 3; column++)
                    {
                        float x = column * .083f + (row % 2 - .5f) * .027f;
                        float z = .237f - x * x * .87f;
                        var scale = MeshPart("Overlapping iron scale", root, new Vector3(x, 1.36f - row * .064f, z),
                            new Vector3(.097f, .102f, .065f), scaleMesh, (column + row) % 4 == 0 ? iron : dark);
                        scale.transform.localRotation = Quaternion.Euler(-12, column * 7f, 0);
                    }
                }
                foreach (float side in new[] { -1f, 1f })
                {
                    Bar("Harness edging", root, new Vector3(side * .229f, 1.445f, .19f),
                        new Vector3(side * .254f, .875f, .174f), .027f, heavy ? brass : leather);
                    for (int rivet = 0; rivet < 5; rivet++)
                        Part("Recessed armor rivet", root, new Vector3(side * .238f, .94f + rivet * .11f, .201f),
                            Vector3.one * .027f, brass, PrimitiveType.Sphere);
                }
                MeshPart("Harness waist belt", root, Vector3.zero, new Vector3(1.11f, 1f, 1.2f), waist, leather);
                Part("Harness buckle", root, new Vector3(0, .87f, .244f), new Vector3(.13f, .08f, .031f), brass);
                return SaveEquipmentPrefab(root, path, Array.Empty<MeshRenderer>(), Array.Empty<GameObject>());
            }
        }

        private static Mesh Profile(string name, (float, float, float, float)[] rings) =>
            CreatureMesh(name, geometry => geometry.Lathed(rings, 24, point => point), HeroMeshes);
    }
}
