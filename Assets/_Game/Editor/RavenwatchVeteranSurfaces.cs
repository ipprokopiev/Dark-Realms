using UnityEditor;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private static void RefineVeteranSurfaces(Transform rig)
        {
            var head = rig.Find("Warrior uncovered head");
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Art/Veteran Surface.shader");
            var skin = Surface("Skin", "#af7962", 3);
            var hair = Surface("Dark Hair", "#392c29", 4);
            var beard = Surface("Beard", "#48342d", 4);
            var wool = Surface("Indigo Wool", "#394960", 0);
            var dark = Surface("Charcoal Wool", "#36333a", 0);
            var leather = Surface("Weathered Leather", "#65473a", 1);
            var bright = Surface("Brushed Steel", "#89959f", 2);
            var iron = Surface("Blued Steel", "#56626b", 2);
            var bronze = Surface("Tarnished Bronze", "#a5804c", 2);
            RefitTrailBoots();
            if (head.Find("Veteran combed scalp"))
                return;

            var face = head.Find("Sculpted face");
            face.GetComponent<MeshRenderer>().sharedMaterial = skin;
            face.GetComponent<MeshFilter>().sharedMesh = CreatureMesh("Veteran Defined Face", geometry =>
                geometry.Lathed(new (float, float, float, float)[]
                {
                    (-.05f,.065f,.08f,.041f),(-.016f,.119f,.112f,.034f),(.04f,.148f,.126f,.022f),
                    (.084f,.161f,.132f,.014f),(.13f,.164f,.139f,.008f),(.168f,.158f,.143f,.006f),
                    (.196f,.159f,.143f,-.002f),(.231f,.154f,.137f,-.013f),
                    (.277f,.13f,.115f,-.023f),(.315f,.079f,.081f,-.032f),(.335f,.022f,.032f,-.034f)
                }, 44, point =>
                {
                    float front = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.075f,.15f,point.z));
                    float cheek = Mathf.Exp(-Mathf.Pow((Mathf.Abs(point.x)-.105f)/.047f,2) -
                        Mathf.Pow((point.y-.13f)/.047f,2));
                    point.z += front * cheek * .015f;
                    return point;
                }), HeroMeshes);
            MeshPart("Veteran combed scalp", head, Vector3.zero, Vector3.one,
                CreatureMesh("Veteran Continuous Hair", geometry => geometry.Lathed(new (float, float, float, float)[]
                {
                    (.126f,.149f,.134f,-.029f),(.174f,.17f,.146f,-.025f),(.224f,.174f,.155f,-.019f),
                    (.264f,.164f,.153f,-.015f),(.301f,.144f,.137f,-.022f),(.331f,.108f,.108f,-.034f),
                    (.35f,.047f,.067f,-.038f)
                }, 48, point =>
                {
                    float front = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.037f,.12f,point.z));
                    point.y += Mathf.Max(0,.27f-point.y) * front * .86f;
                    point.y += .012f * Mathf.Sin(point.x * 49f - point.z * 19f) * front;
                    return point;
                }), HeroMeshes), hair);
            foreach (Transform part in head)
            {
                if (part.name is "Temples and crown" or "Nape of hair" or "Swept hair lock" or "Healed cheek scar")
                    part.gameObject.SetActive(false);
                if (part.name is "Eye socket" or "Eye" or "Iris" or "Pupil")
                    part.localScale = Vector3.Scale(part.localScale, new Vector3(.94f, .73f, .87f));
                if (part.name == "Brow")
                    part.localScale = new Vector3(part.localScale.x * .72f, part.localScale.y, part.localScale.z * .72f);
            }
            var details = head.Find("Veteran face details");
            details.Find("Squared beard").GetComponent<MeshRenderer>().sharedMaterial = beard;
            foreach (Transform part in details)
                if (part.name is "Beard strand" or "Tapered sideburn" or "Temple hair strand")
                    part.gameObject.SetActive(false);
            for (int side = -1; side <= 1; side += 2)
            {
                Bar("Lower eyelid", head, new Vector3(side * .044f, .167f, .174f),
                    new Vector3(side * .099f, .167f, .167f), .009f, skin);
                var sideburn = Part("Blended sideburn", details, new Vector3(side * .143f, .096f, .093f),
                    new Vector3(.035f, .112f, .039f), beard, PrimitiveType.Sphere);
                sideburn.transform.localRotation = Quaternion.Euler(12, 0, side * 9f);
            }

            foreach (Transform limb in rig)
            {
                var trousers = limb.Find("Veteran tailored trousers");
                if (!trousers)
                    continue;
                float side = Mathf.Sign(limb.localPosition.x);
                var leg = trousers.Find("Tapered riding trousers");
                leg.GetComponent<MeshFilter>().sharedMesh = CreatureMesh("Veteran Anatomical Trouser Leg", geometry =>
                    geometry.Lathed(new (float, float, float, float)[]
                    {
                        (-.65f,.067f,.077f,.011f),(-.54f,.079f,.094f,.001f),(-.45f,.085f,.105f,-.017f),
                        (-.36f,.084f,.103f,.032f),(-.30f,.088f,.10f,.025f),(-.22f,.103f,.113f,.009f),
                        (-.08f,.122f,.125f,-.006f),(.064f,.123f,.114f,0)
                    }, 32, point =>
                    {
                        point.x += .011f * Mathf.Sin((point.y + .65f) * 4);
                        point.z += Mathf.Cos(point.y * 45f + point.x * 19f) * .007f *
                            Mathf.Exp(-Mathf.Pow((point.y + .37f) / .16f, 2));
                        return point;
                    }), HeroMeshes);
                Bar("Trouser outer seam", trousers, new Vector3(side * .115f, -.06f, .052f),
                    new Vector3(side * .081f, -.48f, .031f), .009f, dark);
                var boots = limb.Find("Veteran boots");
                var boot = boots.Find("Leather boot");
                boot.GetComponent<MeshFilter>().sharedMesh = CreatureMesh("Veteran Anatomical Riding Boot", geometry =>
                    geometry.Lathed(new (float, float, float, float)[]
                    {
                        (-.829f,.077f,.166f,.088f),(-.815f,.079f,.171f,.091f),(-.787f,.08f,.172f,.088f),
                        (-.753f,.074f,.154f,.073f),(-.71f,.068f,.107f,.029f),(-.668f,.064f,.086f,.006f),
                        (-.588f,.079f,.091f,-.007f),(-.513f,.091f,.107f,-.003f),(-.488f,.095f,.109f,-.004f)
                    }, 32, point => point), HeroMeshes);
                foreach (Transform part in boots)
                    if (part.name is "Boot strap" or "Boot buckle")
                        part.localPosition += Vector3.forward * -.014f;
                Bar("Boot outer stitching", boots, new Vector3(side * .087f, -.507f, .024f),
                    new Vector3(side * .065f, -.718f, .065f), .01f, leather);
            }
            foreach (var renderer in rig.GetComponentsInChildren<MeshRenderer>(true))
                Dress(renderer);
            foreach (string title in new[] { "Veteran Scale Harness", "Veteran Ward Plate" })
            {
                string path = EquipmentPrefabs + "/" + title + ".prefab";
                var prefab = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (var renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
                        Dress(renderer);
                    PrefabUtility.SaveAsPrefabAsset(prefab, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(prefab); }
            }

            void RefitTrailBoots()
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Settings + "/Ravenwatch Trail Boots.asset");
                if (!item || !item.Model || item.Model.transform.Find("Fitted trail boot"))
                    return;
                string path = AssetDatabase.GetAssetPath(item.Model);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    for (int i = root.transform.childCount - 1; i >= 0; i--)
                        Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                    var boot = Profile("Fitted Trail Boot", new (float, float, float, float)[]
                    {
                        (-.208f,.081f,.176f,.039f),(-.193f,.082f,.178f,.041f),(-.164f,.083f,.170f,.038f),
                        (-.122f,.076f,.151f,.029f),(-.079f,.071f,.098f,-.020f),
                        (-.016f,.070f,.086f,-.047f),(.063f,.084f,.10f,-.054f),(.131f,.100f,.110f,-.054f)
                    });
                    MeshPart("Fitted trail boot", root.transform, Vector3.zero, Vector3.one, boot, leather);
                    for (int i = 0; i < 2; i++)
                    {
                        float y = .095f - i * .048f;
                        Bar("Leather boot strap", root.transform, new Vector3(-.072f, y, .056f),
                            new Vector3(.076f, y, .056f), .019f, dark);
                        Part("Small boot buckle", root.transform, new Vector3(.042f, y, .075f),
                            new Vector3(.036f, .030f, .014f), bronze);
                    }
                    root.GetComponent<EquipmentModel>().Configure(System.Array.Empty<MeshRenderer>(), System.Array.Empty<GameObject>());
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }

            void Dress(MeshRenderer renderer)
            {
                var material = renderer.sharedMaterial;
                if (!material)
                    return;
                renderer.sharedMaterial = material.name switch
                {
                    "Veteran Indigo Twill" => wool,
                    "Veteran Deep Indigo" or "Veteran Charcoal Wool" => dark,
                    "Veteran Oiled Leather" or "Veteran Mantle Facing" => leather,
                    "Veteran Brushed Iron" => bright,
                    "Veteran Blued Iron" => iron,
                    "Veteran Tarnished Bronze" => bronze,
                    _ => material
                };
            }
            Material Surface(string label, string tint, float kind)
            {
                string path = Materials + "/Veteran Textured " + label + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material)
                    return material;
                material = new Material(shader);
                material.SetColor("_BaseColor", Html(tint));
                material.SetFloat("_SurfaceKind", kind);
                AssetDatabase.CreateAsset(material, path);
                return material;
            }
        }
    }
}
