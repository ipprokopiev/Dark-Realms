using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private const string EquipmentPrefabs = HeroMeshes + "/Equipment";
        private const string WarAxeId = "ravenwatch_war_axe";

        private static readonly (string Name, int Profile, float Length, float Width, float Guard)[] WeaponModels =
        {
            ("Arming Sword", 0, .67f, .14f, .28f), ("Longsword", 0, .95f, .15f, .42f),
            ("Falchion", 1, .73f, .22f, .19f), ("Shortsword", 2, .49f, .14f, .26f),
            ("Estoc", 3, .93f, .08f, .28f), ("Ritual Dagger", 2, .35f, .19f, .18f),
            ("Bastard Sword", 0, .86f, .22f, .45f), ("Grave Cleaver", 4, .66f, .31f, .12f),
            ("Watch Blade", 3, .73f, .13f, .36f), ("Sepulchral Edge", 1, .88f, .24f, .32f),
            ("Relic Arming Sword", 0, .77f, .16f, .32f), ("Watchman Cleaver", 4, .76f, .34f, .20f),
            ("Elara Elegy", 2, .93f, .26f, .45f)
        };

        private static readonly (string Name, int Profile, int Layers, float Width, float Length)[] ArmorModels =
        {
            ("Coat", 0, 0, .73f, .78f), ("Mail", 1, 0, .78f, .70f),
            ("Brigandine", 0, 2, .81f, .72f), ("Cuirass", 2, 0, .87f, .58f),
            ("Lamellar", 3, 3, .85f, .69f), ("Hauberk", 1, 0, .78f, .87f),
            ("Scale Vest", 3, 4, .79f, .63f), ("Warden Plate", 2, 2, .94f, .69f),
            ("Pilgrim Mantle", 4, 0, .93f, .88f), ("Valenor Scale Coat", 3, 4, .84f, .82f),
            ("Crypt Ward Plate", 2, 2, .98f, .75f)
        };

        public static void UpdateEquipmentVisuals()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            AssignEquipmentModels(ReadSceneCatalog());
            var hero = UnityEngine.Object.FindAnyObjectByType<GearAppearance>();
            ConfigureStarterArmor(hero, hero.transform.Find("Pose"));
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The equipment scene could not be saved.");
        }

        private static ItemDefinition[] ReadSceneCatalog()
        {
            var world = UnityEngine.Object.FindAnyObjectByType<WorldJourney>();
            var items = new SerializedObject(world).FindProperty("items");
            return Enumerable.Range(0, items.arraySize)
                .Select(index => (ItemDefinition)items.GetArrayElementAtIndex(index).objectReferenceValue).ToArray();
        }

        private static void ConfigureStarterArmor(GearAppearance gear, Transform rig)
        {
            string[] labels = { "Vest embroidery", "Left chest strap", "Right chest strap", "Field sash", "Belt", "Belt clasp", "Utility pouch" };
            gear.ConfigureArmorDetails(labels.Select(label => rig.Find(label).gameObject).ToArray());
            EditorUtility.SetDirty(gear);
        }

        private static void AssignEquipmentModels(ItemDefinition[] catalog)
        {
            Directory.CreateDirectory(EquipmentPrefabs);
            AssetDatabase.Refresh();
            var weapons = new EquipmentModel[WeaponModels.Length];
            var armors = new EquipmentModel[ArmorModels.Length];
            foreach (var item in catalog)
            {
                if (item.Slot != EquipmentSlot.Weapon && item.Slot != EquipmentSlot.Armor)
                    continue;
                if (item.Id == WarAxeId)
                    continue;
                var (index, tier) = EquipmentDesign(item.Id);
                bool weapon = item.Slot == EquipmentSlot.Weapon;
                var models = weapon ? weapons : armors;
                if (!models[index])
                    models[index] = weapon ? BuildWeapon(index) : BuildArmor(index);
                var data = new SerializedObject(item);
                Field(data, nameof(ItemDefinition.Model)).objectReferenceValue = models[index];
                Field(data, nameof(ItemDefinition.ModelTier)).intValue = tier;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static (int Index, int Tier) EquipmentDesign(string id)
        {
            switch (id)
            {
                case "ravenwatch_arming_sword": return (10, 0);
                case "fallen_watchman_cleaver": return (11, 2);
                case "elara_elegy": return (12, 4);
                case "valenor_scale_coat": return (9, 2);
                case "crypt_ward_plate": return (10, 3);
            }
            var parts = id.Split('_');
            if (parts.Length == 3 && parts[0] == "expedition" && int.TryParse(parts[1], out int kind) &&
                int.TryParse(parts[2], out int tier) && kind >= 0 && kind < 19 && tier >= 0 && tier < 5)
                return (kind < 10 ? kind : kind - 10, tier);
            throw new InvalidOperationException($"Equipment artwork is missing for '{id}'.");
        }

        private static void AddWarAxeToScene()
        {
            var axe = CreateWarAxe();
            var world = new SerializedObject(UnityEngine.Object.FindAnyObjectByType<WorldJourney>());
            AppendDefinitions(world.FindProperty("items"), new[] { axe });
            world.ApplyModifiedPropertiesWithoutUndo();
            AppendDrops("Expedition Road Loot", new[] { axe });
        }

        private static ItemDefinition CreateWarAxe()
        {
            Directory.CreateDirectory(EquipmentPrefabs);
            Directory.CreateDirectory(MerchantPortraits);
            AssetDatabase.Refresh();
            var steel = HeroMetal("Ravenwatch Axe Steel", "#9aaeb0", .43f);
            var item = CreateItem(WarAxeId, "Ravenwatch War Axe", EquipmentSlot.Weapon,
                new Vector2Int(2, 3), new ItemBonuses { Damage = 13 }, steel, Vector3.one);
            string path = EquipmentPrefabs + "/Ravenwatch War Axe.prefab";
            var model = AssetDatabase.LoadAssetAtPath<EquipmentModel>(path);
            if (!model)
            {
                var root = new GameObject(item.DisplayName).transform;
                var wood = MaterialAt("Camp Wood", "#574135");
                var grip = MaterialAt("Veilmarked Leather", "#422d32");
                var brass = HeroMetal("Veilmarked Brass", "#d9ac60", .28f);
                var edge = HeroMetal("Veilmarked Bright Steel", "#bfccd4", .5f);
                var dark = MaterialAt("Veilmarked Black Iron", "#303844");
                Part("Ash haft", root, new Vector3(0, -.345f, 0), new Vector3(.087f, .52f, .079f), wood, PrimitiveType.Cylinder);
                Part("Leather grip", root, new Vector3(0, .012f, 0), new Vector3(.10f, .124f, .099f), grip, PrimitiveType.Cylinder);
                for (int i = 0; i < 4; i++)
                    Part("Binding ring", root, new Vector3(0, .1f - .059f * i, 0),
                        new Vector3(.104f, .007f, .104f), brass, PrimitiveType.Cylinder);
                Part("Haft socket", root, new Vector3(0, -.618f, 0), new Vector3(.182f, .128f, .148f), dark, PrimitiveType.Cylinder);
                var bladeMesh = EquipmentMesh("War Axe Bearded Blade", new[] {
                    new Vector2(-.40f, -.19f), new Vector2(-.08f, -.24f), new Vector2(.13f, -.44f),
                    new Vector2(.41f, -.57f), new Vector2(.55f, -.31f), new Vector2(.57f, .06f),
                    new Vector2(.44f, .49f), new Vector2(.08f, .38f), new Vector2(-.43f, .18f)
                });
                var cuttingEdge = EquipmentMesh("War Axe Cutting Edge", new[] {
                    new Vector2(.32f, -.53f), new Vector2(.41f, -.57f), new Vector2(.55f, -.31f),
                    new Vector2(.57f, .06f), new Vector2(.44f, .49f), new Vector2(.37f, .459f),
                    new Vector2(.48f, .04f), new Vector2(.47f, -.27f)
                });
                var bladePosition = new Vector3(.235f, -.627f, 0);
                var bladeScale = new Vector3(.61f, .60f, .29f);
                var blade = MeshPart("Bearded axe head", root, bladePosition, bladeScale, bladeMesh, steel);
                MeshPart("Polished cutting edge", root, bladePosition, bladeScale + Vector3.forward * .026f, cuttingEdge, edge);
                foreach (float side in new[] { -1f, 1f })
                {
                    Part("Socket rivet", root, new Vector3(.019f, -.586f, side * .086f), Vector3.one * .057f, brass, PrimitiveType.Sphere);
                    MeshPart("Forged stamp", root, new Vector3(.191f, -.61f, side * .056f), new Vector3(.102f, .126f, .065f), Ornament(), dark);
                }
                model = SaveEquipmentPrefab(root, path, new[] { blade }, Array.Empty<GameObject>());
            }
            var data = new SerializedObject(item);
            Field(data, nameof(ItemDefinition.Model)).objectReferenceValue = model;
            string portraitPath = MerchantPortraits + "/Ravenwatch War Axe.png";
            var portrait = AssetDatabase.LoadAssetAtPath<Texture2D>(portraitPath);
            if (!portrait && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                portrait = RenderMerchantPortrait(item, model, portraitPath);
            Field(data, nameof(ItemDefinition.Portrait)).objectReferenceValue = portrait;
            data.ApplyModifiedPropertiesWithoutUndo();
            return item;
        }

        private static EquipmentModel BuildWeapon(int index)
        {
            var (name, profile, length, width, guardWidth) = WeaponModels[index];
            string path = EquipmentPrefabs + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing)
                return existing.GetComponent<EquipmentModel>();

            var iron = MaterialAt("Veilmarked Black Iron", "#303844");
            var gold = MaterialAt("Veilmarked Brass", "#d9ac60");
            var steel = MaterialAt("Veilmarked Bright Steel", "#bfccd4");
            var leather = MaterialAt("Veilmarked Leather", "#422d32");
            var gem = MaterialAt("Veilmarked Aether", "#82e4ff", "#82e4ff");
            var root = new GameObject(name).transform;
            var blade = MeshPart("Forged blade", root, new Vector3(0, -.10f - length * .41f, 0),
                new Vector3(width, length, .22f + width * .44f), WeaponProfile(profile), steel);
            float grip = index is 1 or 6 or 12 ? .22f : .155f;
            Part("Hide-wrapped grip", root, new Vector3(0, .011f, 0), new Vector3(.075f, grip * .5f, .075f),
                leather, PrimitiveType.Cylinder);
            MeshPart("Counterweight", root, new Vector3(0, grip * .5f + .068f, 0),
                new Vector3(.11f, .13f, .20f), Ornament(), profile == 4 ? iron : gold);
            var guardMaterial = profile == 4 ? iron : gold;
            float sweep = profile == 3 ? -.067f : profile == 2 ? .035f : -.021f;
            foreach (float side in new[] { -1f, 1f })
                Bar("Swept quillon", root, new Vector3(0, -.10f, 0),
                    new Vector3(side * guardWidth * .5f, -.10f + sweep, 0), .055f, guardMaterial);
            if (profile == 4)
                Part("Riveted collar", root, new Vector3(.045f, -.145f, 0), new Vector3(.18f, .079f, .11f), iron);
            else
                Bar("Blade fuller", root, new Vector3(0, -.15f, .105f),
                    new Vector3(profile == 1 ? .033f : 0f, -.11f - length * .68f, .093f), .015f, iron);

            var details = new GameObject[4];
            details[0] = Part("Grip ferrule", root, new Vector3(0, .045f, 0), new Vector3(.081f, .024f, .081f),
                gold, PrimitiveType.Cylinder);
            details[1] = MeshPart("Gilded guard badge", root, new Vector3(0, -.115f, .09f),
                new Vector3(.11f, .13f, .11f), Ornament(), gold).gameObject;
            details[2] = MeshPart("Runic inset", root, new Vector3(0, -.258f, .118f),
                new Vector3(.057f, .16f, .073f), Ornament(), gem).gameObject;
            details[3] = MeshPart("Pommel jewel", root, new Vector3(0, grip * .5f + .07f, .088f),
                new Vector3(.078f, .088f, .10f), Ornament(), gem).gameObject;
            return SaveEquipmentPrefab(root, path, new[] { blade }, details);
        }

        private static EquipmentModel BuildArmor(int index)
        {
            var (name, profile, layers, width, length) = ArmorModels[index];
            string path = EquipmentPrefabs + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing)
                return existing.GetComponent<EquipmentModel>();

            var iron = MaterialAt("Veilmarked Black Iron", "#303844");
            var gold = MaterialAt("Veilmarked Brass", "#d9ac60");
            var steel = MaterialAt("Veilmarked Bright Steel", "#bfccd4");
            var leather = MaterialAt("Veilmarked Leather", "#422d32");
            var jewel = MaterialAt("Veilmarked Soulfire", "#7ee6ad", "#7ee6ad");
            var root = new GameObject(name).transform;
            float center = 1.37f - length * .38f;
            var shell = ArmorProfile(profile);
            var surfaces = new List<MeshRenderer>
            {
                MeshPart("Chest and skirt", root, new Vector3(0, center, .078f), new Vector3(width, length, .65f), shell, steel)
            };
            Part("Waist binding", root, new Vector3(0, .89f, .05f), new Vector3(width * .86f, .066f, .48f), leather);
            var rim = Ornament();
            if (profile is 0 or 4)
            {
                Bar("Left stitched seam", root, new Vector3(-.25f, 1.41f, .30f), new Vector3(-.12f, .86f, .365f), .032f, leather);
                Bar("Right stitched seam", root, new Vector3(.25f, 1.41f, .30f), new Vector3(.12f, .86f, .365f), .032f, leather);
            }
            else if (profile == 1)
            {
                for (int row = 0; row < 5; row++)
                for (int column = -2; column <= 2; column++)
                    Part("Mail link", root, new Vector3(column * .087f + (row % 2) * .022f, 1.37f - row * .091f,
                        .379f - Mathf.Abs(column) * .018f), new Vector3(.053f, .041f, .029f), iron, PrimitiveType.Sphere);
            }
            else
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    var shoulder = MeshPart("Collar plate", root, new Vector3(side * width * .32f, 1.406f, .13f),
                        new Vector3(width * .36f, profile == 2 ? .31f : .23f, .49f), shell, steel);
                    shoulder.transform.localRotation = Quaternion.Euler(0, side * 16f, -side * 19f);
                    surfaces.Add(shoulder);
                }
            }

            for (int row = 0; row < layers; row++)
            {
                float height = profile == 2 ? .83f - row * .103f : 1.20f - row * .127f;
                for (int column = -1; column <= 1; column++)
                {
                    var segment = MeshPart("Overlapping armor segment", root,
                        new Vector3(column * width * .24f, height, .351f - Mathf.Abs(column) * .063f),
                        new Vector3(width * .31f, .21f, .29f), rim, row % 2 == 0 ? iron : steel);
                    segment.transform.localRotation = Quaternion.Euler(0, column * 15f, 0f);
                    if (row % 2 != 0)
                        surfaces.Add(segment);
                }
            }

            var details = new GameObject[4];
            details[0] = MeshPart("Stamped waist clasp", root, new Vector3(0, .89f, .36f),
                new Vector3(.17f, .124f, .10f), rim, gold).gameObject;
            details[1] = MeshPart("Engraved chest badge", root, new Vector3(0, 1.285f, .413f),
                new Vector3(.13f, .18f, .13f), rim, gold).gameObject;
            details[2] = MeshPart("Chest jewel", root, new Vector3(0, 1.286f, .475f),
                new Vector3(.063f, .085f, .09f), rim, jewel).gameObject;
            var gilding = Group("Gilded collar", root, Vector3.zero);
            foreach (float side in new[] { -1f, 1f })
                Bar("Collar edging", gilding, new Vector3(side * .08f, 1.35f, .397f),
                    new Vector3(side * .28f, 1.46f, .266f), .039f, gold);
            details[3] = gilding.gameObject;
            return SaveEquipmentPrefab(root, path, surfaces.ToArray(), details);
        }

        private static EquipmentModel SaveEquipmentPrefab(Transform root, string path, MeshRenderer[] surfaces, GameObject[] details)
        {
            try
            {
                foreach (var detail in details)
                    detail.SetActive(false);
                root.gameObject.AddComponent<EquipmentModel>().Configure(surfaces, details);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
                if (!prefab)
                    throw new InvalidOperationException($"Could not save equipment model '{path}'.");
                return prefab.GetComponent<EquipmentModel>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root.gameObject);
            }
        }

        private static Mesh Ornament() => EquipmentMesh("Crystal Profile",
            new[] { new Vector2(0, -.54f), new Vector2(.42f, -.03f), new Vector2(0, .54f), new Vector2(-.42f, -.03f) });

        private static Mesh WeaponProfile(int shape)
        {
            var outline = shape switch
            {
                1 => new[] { new Vector2(.27f, -.63f), new Vector2(.53f, -.38f), new Vector2(.34f, .51f),
                    new Vector2(-.37f, .51f), new Vector2(-.43f, -.37f) },
                2 => new[] { new Vector2(0, -.67f), new Vector2(.49f, -.11f), new Vector2(.27f, .5f),
                    new Vector2(-.27f, .5f), new Vector2(-.49f, -.11f) },
                3 => new[] { new Vector2(0, -.79f), new Vector2(.46f, .38f), new Vector2(.37f, .5f),
                    new Vector2(-.37f, .5f), new Vector2(-.46f, .38f) },
                4 => new[] { new Vector2(-.42f, -.48f), new Vector2(.48f, -.63f), new Vector2(.56f, -.29f),
                    new Vector2(.38f, .50f), new Vector2(-.32f, .50f) },
                _ => new[] { new Vector2(0, -.64f), new Vector2(.44f, -.38f), new Vector2(.50f, .5f),
                    new Vector2(-.50f, .5f), new Vector2(-.44f, -.38f) }
            };
            return EquipmentMesh($"Weapon Shape {shape}", outline);
        }

        private static Mesh ArmorProfile(int shape)
        {
            var outline = shape switch
            {
                1 => new[] { new Vector2(-.40f, -.53f), new Vector2(.4f, -.53f), new Vector2(.49f, .39f),
                    new Vector2(.25f, .54f), new Vector2(-.25f, .54f), new Vector2(-.49f, .39f) },
                2 => new[] { new Vector2(0f, -.52f), new Vector2(.36f, -.34f), new Vector2(.52f, .44f),
                    new Vector2(.28f, .59f), new Vector2(-.28f, .59f), new Vector2(-.52f, .44f), new Vector2(-.36f, -.34f) },
                3 => new[] { new Vector2(-.32f, -.42f), new Vector2(.32f, -.42f), new Vector2(.48f, .14f),
                    new Vector2(.33f, .53f), new Vector2(-.33f, .53f), new Vector2(-.48f, .14f) },
                4 => new[] { new Vector2(-.49f, -.46f), new Vector2(.48f, -.57f), new Vector2(.41f, .35f),
                    new Vector2(.21f, .56f), new Vector2(-.21f, .56f), new Vector2(-.41f, .35f) },
                _ => new[] { new Vector2(-.51f, -.58f), new Vector2(.51f, -.58f), new Vector2(.39f, .38f),
                    new Vector2(.23f, .54f), new Vector2(-.23f, .54f), new Vector2(-.39f, .38f) }
            };
            return EquipmentMesh($"Armor Shape {shape}", outline);
        }

        private static Mesh EquipmentMesh(string name, Vector2[] outline)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(HeroMeshes + "/" + name + ".asset");
            return mesh ? mesh : PanelMesh(name, outline);
        }
    }
}
