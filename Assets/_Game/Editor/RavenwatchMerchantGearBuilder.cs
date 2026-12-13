using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private const string MerchantPortraits = HeroMeshes + "/Merchant Portraits";

        public static void UpdateMerchantEquipment()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var gear = CreateMerchantGear();
            var world = new SerializedObject(UnityEngine.Object.FindAnyObjectByType<WorldJourney>());
            AppendDefinitions(world.FindProperty("items"), gear);
            world.ApplyModifiedPropertiesWithoutUndo();
            AddMerchantDrops(gear);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The merchant equipment scene could not be saved.");
        }

        private static ItemDefinition[] CreateMerchantGear()
        {
            Directory.CreateDirectory(EquipmentPrefabs);
            Directory.CreateDirectory(MerchantPortraits);
            AssetDatabase.Refresh();
            var boots = CreateItem("ravenwatch_trail_boots", "Ravenwatch Trail Boots", EquipmentSlot.Boots,
                new Vector2Int(2, 2), new ItemBonuses { Armor = 1, Health = 6 },
                MaterialAt("Trail Boot Hide", "#695345"), Vector3.one);
            var shoulders = CreateItem("ravenwatch_iron_pauldrons", "Ravenwatch Iron Pauldrons", EquipmentSlot.Shoulders,
                new Vector2Int(2, 2), new ItemBonuses { Armor = 3 },
                HeroMetal("Ravenwatch Pewter", "#657a8b", .36f), Vector3.one);
            var cloak = CreateItem("ravenwatch_road_cloak", "Ravenwatch Road Cloak", EquipmentSlot.Cloak,
                new Vector2Int(2, 3), new ItemBonuses { Health = 8, LifeRegeneration = .4f },
                MaterialAt("Ravenwatch Green Wool", "#3b7c63"), Vector3.one);
            var helmet = CreateItem("ravenwatch_guard_helmet", "Ravenwatch Guard Helmet", EquipmentSlot.Helmet,
                new Vector2Int(2, 2), new ItemBonuses { Armor = 2, Health = 4 },
                HeroMetal("Ravenwatch Burnished Iron", "#899a9d", .39f), Vector3.one);
            var shield = CreateItem("ravenwatch_watch_shield", "Ravenwatch Watch Shield", EquipmentSlot.Shield,
                new Vector2Int(2, 3), new ItemBonuses { Armor = 4, Health = 7 },
                MaterialAt("Veilmarked Crimson", "#a53747"), Vector3.one);
            var gloves = CreateItem("ravenwatch_lamellar_gloves", "Lamellar Gloves", EquipmentSlot.Gloves,
                new Vector2Int(2, 2), new ItemBonuses { Armor = 2, Damage = 2 },
                HeroMetal("Ravenwatch Pewter", "#657a8b", .36f), Vector3.one);
            var belt = CreateItem("valenor_travel_belt", "Valenor Travel Belt", EquipmentSlot.Belt,
                new Vector2Int(2, 1), new ItemBonuses { Armor = 1, Health = 10 },
                MaterialAt("Valenor Belt Hide", "#65473a"), Vector3.one);
            var amulet = CreateItem("watchstone_amulet", "Watchstone Amulet", EquipmentSlot.Amulet,
                Vector2Int.one, new ItemBonuses { Health = 9, LifeRegeneration = .55f },
                MaterialAt("Watchstone Jade", "#62b19b"), Vector3.one);
            var ember = CreateItem("ember_signet", "Ember Signet", EquipmentSlot.Ring,
                Vector2Int.one, new ItemBonuses { Damage = 3, Health = 3 },
                MaterialAt("Ember Ruby", "#d9684c"), Vector3.one);
            var frost = CreateItem("frostglass_ring", "Frostglass Ring", EquipmentSlot.Ring,
                Vector2Int.one, new ItemBonuses { Armor = 2, Health = 5, LifeRegeneration = .15f },
                MaterialAt("Frostglass Sapphire", "#6ca9e3"), Vector3.one);
            var gear = new[] { boots, shoulders, cloak, helmet, shield, gloves, belt, amulet, ember, frost };
            foreach (var item in gear)
            {
                string path = EquipmentPrefabs + "/" + item.DisplayName + ".prefab";
                var model = AssetDatabase.LoadAssetAtPath<EquipmentModel>(path);
                if (!model)
                    model = BuildMerchantGearModel(item, path);
                var data = new SerializedObject(item);
                Field(data, nameof(ItemDefinition.Model)).objectReferenceValue = model;
                string portraitPath = MerchantPortraits + "/" + item.DisplayName + ".png";
                var portrait = AssetDatabase.LoadAssetAtPath<Texture2D>(portraitPath);
                if (!portrait && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                    portrait = RenderMerchantPortrait(item, model, portraitPath);
                Field(data, nameof(ItemDefinition.Portrait)).objectReferenceValue = portrait;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            return gear;
        }

        private static EquipmentModel BuildMerchantGearModel(ItemDefinition item, string path)
        {
            var root = new GameObject(item.DisplayName).transform;
            var material = item.Material;
            var trim = HeroMetal("Veilmarked Brass", "#d9ac60", .28f);
            var dark = MaterialAt("Veilmarked Black Iron", "#303844");
            switch (item.Slot)
            {
                case EquipmentSlot.Boots:
                    Part("Boot shaft", root, new Vector3(0, .034f, -.043f), new Vector3(.255f, .29f, .255f), material, PrimitiveType.Capsule);
                    Part("Turned cuff", root, new Vector3(0, .23f, -.043f), new Vector3(.284f, .046f, .28f), dark, PrimitiveType.Cylinder);
                    Part("Leather vamp", root, new Vector3(0, -.076f, .081f), new Vector3(.27f, .218f, .45f), material, PrimitiveType.Sphere);
                    Part("Reinforced toe", root, new Vector3(0, -.087f, .22f), new Vector3(.266f, .139f, .21f), dark, PrimitiveType.Sphere);
                    Part("Brass buckle", root, new Vector3(0, .06f, .101f), new Vector3(.081f, .073f, .039f), trim);
                    break;
                case EquipmentSlot.Shoulders:
                    Part("Riveted pauldron", root, new Vector3(0, .04f, 0), new Vector3(.465f, .29f, .47f), material, PrimitiveType.Sphere);
                    Part("Rolled edge", root, new Vector3(0, -.04f, .02f), new Vector3(.46f, .087f, .465f), trim, PrimitiveType.Sphere);
                    Part("Hinged lower plate", root, new Vector3(0, -.145f, .021f), new Vector3(.36f, .15f, .33f), dark, PrimitiveType.Sphere);
                    Part("Front rivet", root, new Vector3(0, .012f, .231f), Vector3.one * .079f, trim, PrimitiveType.Sphere);
                    break;
                case EquipmentSlot.Cloak:
                    MeshPart("Green wool cloak", root, new Vector3(0, 0, -.05f), new Vector3(1.13f, 1.12f, 1f),
                        CapeMesh("Merchant Cloak Folds", false), material);
                    MeshPart("Braid", root, new Vector3(0, 0, -.05f), new Vector3(1.13f, 1.12f, 1f),
                        CapeMesh("Merchant Cloak Braid", true), trim);
                    MeshPart("Ravenwatch clasp", root, new Vector3(0, -.24f, -.14f), new Vector3(.21f, .29f, .06f), Ornament(), trim);
                    break;
                case EquipmentSlot.Helmet:
                    Part("Rounded shell", root, new Vector3(0, .086f, -.017f), new Vector3(.47f, .52f, .46f), material, PrimitiveType.Sphere);
                    Part("Blacked face guard", root, new Vector3(0, -.041f, .12f), new Vector3(.345f, .32f, .32f), dark, PrimitiveType.Sphere);
                    Part("Brass brow", root, new Vector3(0, .102f, .179f), new Vector3(.43f, .065f, .19f), trim, PrimitiveType.Sphere);
                    MeshPart("Nasal guard", root, new Vector3(0, .017f, .272f), new Vector3(.10f, .24f, .11f), Ornament(), material);
                    Part("Crest", root, new Vector3(0, .335f, -.041f), new Vector3(.098f, .115f, .32f), dark, PrimitiveType.Sphere);
                    break;
                case EquipmentSlot.Shield:
                    BuildWatchShield(root, material, trim, dark);
                    break;
                case EquipmentSlot.Gloves:
                    Part("Gauntlet palm", root, new Vector3(0, -.024f, .014f),
                        new Vector3(.149f, .142f, .16f), dark, PrimitiveType.Sphere);
                    Part("Gauntlet cuff", root, new Vector3(0, .058f, 0), new Vector3(.18f, .085f, .175f), material, PrimitiveType.Cylinder);
                    for (int finger = 0; finger < 4; finger++)
                        Part("Knuckle plate", root, new Vector3(-.052f + finger * .035f, -.041f, .084f),
                            new Vector3(.032f, .079f, .031f), material, PrimitiveType.Sphere);
                    Part("Cuff rivet", root, new Vector3(0, .053f, .095f), Vector3.one * .047f, trim, PrimitiveType.Sphere);
                    break;
                case EquipmentSlot.Belt:
                    Part("Tooled leather belt", root, Vector3.zero, new Vector3(.71f, .052f, .48f), material, PrimitiveType.Cylinder);
                    Part("Square belt buckle", root, new Vector3(0, 0, .237f), new Vector3(.132f, .103f, .046f), trim);
                    Part("Buckle inset", root, new Vector3(0, 0, .262f), new Vector3(.087f, .063f, .009f), dark);
                    for (int stud = -3; stud <= 3; stud++)
                        if (stud != 0)
                            Part("Belt stud", root, new Vector3(stud * .076f, 0, .229f - Mathf.Abs(stud) * .014f),
                                Vector3.one * .032f, trim, PrimitiveType.Sphere);
                    break;
                case EquipmentSlot.Amulet:
                    Bar("Pendant chain left", root, new Vector3(-.116f, .156f, -.025f),
                        new Vector3(0, .012f, 0), .017f, trim);
                    Bar("Pendant chain right", root, new Vector3(.116f, .156f, -.025f),
                        new Vector3(0, .012f, 0), .017f, trim);
                    MeshPart("Amulet bezel", root, new Vector3(0, -.028f, 0), new Vector3(.125f, .151f, .07f), Ornament(), trim);
                    MeshPart("Watchstone pendant", root, new Vector3(0, -.028f, .036f),
                        new Vector3(.082f, .116f, .056f), Ornament(), material);
                    break;
                case EquipmentSlot.Ring:
                    var band = CreatureMesh("Jeweler Ring Band", mesh => mesh.Tube(Vector3.forward,
                        Enumerable.Range(0, 25).Select(i =>
                        {
                            float angle = i * 2f * Mathf.PI / 24f;
                            return (new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * .032f, .006f);
                        }).ToArray()), HeroMeshes);
                    MeshPart("Ring band", root, Vector3.zero, Vector3.one, band, trim);
                    Part("Ring setting", root, new Vector3(0, .032f, .004f), new Vector3(.035f, .024f, .024f), trim, PrimitiveType.Sphere);
                    MeshPart("Faceted ring stone", root, new Vector3(0, .038f, .016f),
                        new Vector3(.031f, .031f, .021f), Ornament(), material);
                    break;
            }
            return SaveEquipmentPrefab(root, path, Array.Empty<MeshRenderer>(), Array.Empty<GameObject>());
        }

        private static Texture2D RenderMerchantPortrait(ItemDefinition item, EquipmentModel model, string path)
        {
            var preview = new PreviewRenderUtility();
            var instance = preview.InstantiatePrefabInScene(model.gameObject);
            try
            {
                var renderers = instance.GetComponentsInChildren<MeshRenderer>();
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers)
                    bounds.Encapsulate(renderer.bounds);
                var camera = preview.camera;
                camera.orthographic = true;
                camera.orthographicSize = bounds.extents.magnitude * 1.08f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.07f, .09f, .10f, 1f);
                camera.transform.position = bounds.center + (item.Slot == EquipmentSlot.Cloak
                    ? new Vector3(.38f, .44f, -2.6f) : new Vector3(1.15f, .65f, 2.4f));
                camera.transform.LookAt(bounds.center);
                preview.lights[0].intensity = 1.45f;
                preview.ambientColor = new Color(.36f, .38f, .42f);
                preview.BeginStaticPreview(new Rect(0, 0, 192, 192));
                preview.Render(true);
                var texture = preview.EndStaticPreview();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            finally
            {
                preview.Cleanup();
            }
        }

        private static void AddMerchantDrops(ItemDefinition[] gear)
        {
            AppendDrops("Expedition Road Loot", gear.Where(item =>
                item.Slot is EquipmentSlot.Boots or EquipmentSlot.Cloak or EquipmentSlot.Shield or EquipmentSlot.Gloves or EquipmentSlot.Belt));
            AppendDrops("Expedition Vault Loot", gear.Where(item =>
                item.Slot is EquipmentSlot.Helmet or EquipmentSlot.Shoulders or EquipmentSlot.Amulet or EquipmentSlot.Ring));
        }

        private static void BuildWatchShield(Transform root, Material enamel, Material trim, Material iron)
        {
            var profile = PanelMesh("Watch Shield Outline", new[]
            {
                new Vector2(0, -.54f), new Vector2(.27f, -.34f), new Vector2(.46f, .03f),
                new Vector2(.49f, .32f), new Vector2(.26f, .46f), new Vector2(0, .51f),
                new Vector2(-.26f, .46f), new Vector2(-.49f, .32f), new Vector2(-.46f, .03f),
                new Vector2(-.27f, -.34f)
            });
            MeshPart("Forged shield body", root, Vector3.zero, new Vector3(.66f, .83f, .31f), profile, iron);
            MeshPart("Rolled brass rim", root, new Vector3(0, 0, .036f), new Vector3(.636f, .803f, .30f), profile, trim);
            MeshPart("Crimson face", root, new Vector3(0, 0, .081f), new Vector3(.558f, .714f, .235f), profile, enamel);
            MeshPart("Engraved watch emblem", root, new Vector3(0, .037f, .167f), new Vector3(.22f, .37f, .08f), Ornament(), trim);
            Part("Steel shield boss", root, new Vector3(0, .037f, .202f), new Vector3(.115f, .115f, .092f), iron, PrimitiveType.Sphere);
            for (int side = -1; side <= 1; side += 2)
            {
                Bar("Brass wing", root, new Vector3(0, .058f, .177f),
                    new Vector3(side * .134f, .183f, .153f), .031f, trim);
                for (int row = 0; row < 3; row++)
                    Part("Rim rivet", root, new Vector3(side * (.244f - row * .027f), .234f - row * .127f, .115f),
                        Vector3.one * .039f, iron, PrimitiveType.Sphere);
                Part("Leather arm strap", root, new Vector3(side * .108f, -.06f, -.088f),
                    new Vector3(.051f, .228f, .112f), MaterialAt("Veilmarked Leather", "#422d32"), PrimitiveType.Capsule);
            }
        }

        private static void AppendDrops(string tableName, System.Collections.Generic.IEnumerable<ItemDefinition> gear)
        {
            var table = AssetDatabase.LoadAssetAtPath<LootTable>(Settings + "/" + tableName + ".asset");
            var data = new SerializedObject(table);
            AppendDefinitions(Field(data, nameof(LootTable.Items)), gear);
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AppendDefinitions(SerializedProperty destination, System.Collections.Generic.IEnumerable<ItemDefinition> gear)
        {
            var existing = Enumerable.Range(0, destination.arraySize)
                .Select(index => destination.GetArrayElementAtIndex(index).objectReferenceValue).ToHashSet();
            foreach (var item in gear)
                if (existing.Add(item))
                {
                    int index = destination.arraySize;
                    destination.arraySize++;
                    destination.GetArrayElementAtIndex(index).objectReferenceValue = item;
                }
        }
    }
}
