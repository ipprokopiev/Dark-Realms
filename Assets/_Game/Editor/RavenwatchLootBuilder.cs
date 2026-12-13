using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private static LootRewards CreateLoot(PlayerMotor player, CombatEncounter encounter, RavenwatchEnemy[] guards,
            RavenwatchEnemy queen, ExpeditionRoute[] routes, Transform parent, out ItemDefinition[] catalog, out LootTable royalReward)
        {
            var blueSteel = MaterialAt("Pale Valenor Steel", "#99b7c1");
            var copper = MaterialAt("Watchman Copper", "#be784c");
            var slate = MaterialAt("Ravenwatch Flint", "#535b82");
            var verdigris = MaterialAt("Crypt Verdigris", "#477b70");
            var blade = CreateItem("ravenwatch_arming_sword", "Arming Sword", EquipmentSlot.Weapon,
                new Vector2Int(1, 3), new ItemBonuses { Damage = 7 }, blueSteel, new Vector3(1.3f, 1.23f, 1.1f));
            var cleaver = CreateItem("fallen_watchman_cleaver", "Watchman Cleaver", EquipmentSlot.Weapon,
                new Vector2Int(2, 2), new ItemBonuses { Damage = 10 }, copper, new Vector3(2f, .94f, 1.37f));
            var coat = CreateItem("valenor_scale_coat", "Scale Coat", EquipmentSlot.Armor,
                new Vector2Int(2, 2), new ItemBonuses { Armor = 3, Health = 10 }, slate, new Vector3(1.05f, 1.15f, 1.1f));
            var plate = CreateItem("crypt_ward_plate", "Crypt Ward Plate", EquipmentSlot.Armor,
                new Vector2Int(2, 3), new ItemBonuses { Armor = 5, Health = 14 }, verdigris, new Vector3(1.15f, 1.18f, 1.2f));
            var royal = CreateItem("elara_elegy", "Elara's Elegy", EquipmentSlot.Weapon,
                new Vector2Int(2, 3), new ItemBonuses { Damage = 17, Health = 12 },
                MaterialAt("Elegy Moonsteel", "#aa9bd0"), new Vector3(1.7f, 1.4f, 1.16f));
            var supplies = GenerateExpeditionItems();
            catalog = new[] { blade, cleaver, coat, plate, royal }.Concat(supplies).ToArray();
            AssignEquipmentModels(catalog);
            ApplyLifeRegeneration(catalog);
            var merchantGear = CreateMerchantGear();
            var axe = CreateWarAxe();
            catalog = catalog.Concat(merchantGear).Append(axe).ToArray();

            var weapons = CreateLootTable("Crypt Weapons", 10, 52, blade);
            var armor = CreateLootTable("Crypt Armor", 12, 55, coat);
            var elite = CreateLootTable("Watchman Relics", 65, 35, cleaver, plate);
            royalReward = CreateLootTable("Elara's Legacy", 100, 0, royal);
            var rarity = new[]
            {
                MaterialAt("Common Loot", "#dfd4b8", "#dfd4b8"),
                MaterialAt("Magic Loot", "#79bfff", "#79bfff"),
                MaterialAt("Rare Loot", "#ffd877", "#ffd877")
            };
            var root = Group("Loot Rewards", parent, Vector3.zero);
            var template = Group("Ground Loot Template", root, Vector3.zero);
            template.gameObject.layer = LootLayer;
            var collider = template.gameObject.AddComponent<SphereCollider>();
            collider.center = Vector3.up * .39f;
            collider.radius = .70f;
            var gem = Part("Loot Gem", template, Vector3.up * .39f, Vector3.one * .27f, rarity[0]);
            gem.transform.localRotation = Quaternion.Euler(35f, 0, 45f);
            Ring("Loot Border", template, Vector3.up * .09f, .44f, .04f, rarity[0], 24);
            var drop = template.gameObject.AddComponent<GroundLoot>();
            drop.Configure(gem.GetComponent<MeshRenderer>(), template.GetComponentInChildren<LineRenderer>());
            template.gameObject.SetActive(false);
            var loot = root.gameObject.AddComponent<LootRewards>();
            ConfigurePotionDrops(loot, drop);
            var rewards = new List<LootRewards.Reward>
            {
                new LootRewards.Reward { Enemy = encounter.Guardians[0], Experience = 35, Table = weapons },
                new LootRewards.Reward { Enemy = encounter.Guardians[1], Experience = 35, Table = armor },
                new LootRewards.Reward { Enemy = encounter.Guardians[2], Experience = 65, Table = elite },
                new LootRewards.Reward { Enemy = guards[0], Experience = 40, Table = weapons },
                new LootRewards.Reward { Enemy = guards[1], Experience = 80, Table = elite },
                new LootRewards.Reward { Enemy = queen, Experience = 160 }
            };
            var field = CreateLootTable("Expedition Road Loot", 14, 53,
                supplies.Where((_, index) => index % 5 <= 1).ToArray());
            var crypt = CreateLootTable("Expedition Vault Loot", 38, 60,
                supplies.Where((_, index) => index % 5 >= 2).ToArray());
            AddMerchantDrops(merchantGear);
            AppendDrops("Expedition Road Loot", new[] { axe });
            foreach (var route in routes)
            {
                foreach (var enemy in route.Patrol)
                    rewards.Add(new LootRewards.Reward { Enemy = enemy, Experience = 40, Table = field });
                for (int i = 0; i < route.Guards.Length; i++)
                    rewards.Add(new LootRewards.Reward
                    {
                        Enemy = route.Guards[i], Experience = i == 0 ? 55 : 120, Table = i == 0 ? field : crypt
                    });
            }
            loot.Configure(player.GetComponent<HeroProgression>(), player.GetComponent<HeroInventory>(), rewards.ToArray(), drop, rarity);
            return loot;
        }

        public static void UpdatePotionDrops()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var loot = Object.FindAnyObjectByType<LootRewards>();
            var template = loot.GetComponentInChildren<GroundLoot>(true);
            var previous = template.transform.Find("Potion bottle");
            if (previous)
                Object.DestroyImmediate(previous.gameObject);
            ConfigurePotionDrops(loot, template);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.InvalidOperationException("The potion loot scene could not be saved.");
        }

        private static void ConfigurePotionDrops(LootRewards loot, GroundLoot template)
        {
            var life = MaterialAt("Life Potion Glass", "#ee6f72", "#ee6f72");
            var mana = MaterialAt("Mana Potion Glass", "#64bcf9", "#64bcf9");
            var bottle = Group("Potion bottle", template.transform, Vector3.up * .32f);
            var liquid = Part("Potion glass", bottle, Vector3.zero, new Vector3(.35f, .20f, .35f), life, PrimitiveType.Capsule);
            var copper = MaterialAt("Watchman Copper", "#be784c");
            var leather = MaterialAt("Veilmarked Leather", "#422d32");
            Part("Bottle neck", bottle, Vector3.up * .19f, new Vector3(.15f, .068f, .15f), copper, PrimitiveType.Cylinder);
            Part("Cork stopper", bottle, Vector3.up * .266f, new Vector3(.116f, .042f, .116f), leather, PrimitiveType.Cylinder);
            Part("Bottle band", bottle, Vector3.down * .035f, new Vector3(.354f, .036f, .354f), copper, PrimitiveType.Cylinder);
            template.ConfigureBottle(bottle.gameObject, liquid.GetComponent<MeshRenderer>());
            loot.ConfigurePotions(life, mana);
            bottle.gameObject.SetActive(false);
            EditorUtility.SetDirty(template);
            EditorUtility.SetDirty(loot);
        }

        private static ItemDefinition CreateItem(string id, string name, EquipmentSlot slot, Vector2Int size,
            ItemBonuses bonuses, Material material, Vector3 scale)
        {
            string path = Settings + "/" + name + ".asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (item)
                return item;
            item = LoadOrCreate<ItemDefinition>(path);
            SetItem(item, id, name, slot, size, bonuses, material, scale);
            return item;
        }

        public static void UpdateRecoveryItems()
        {
            EditorSceneManager.OpenScene(ScenePath);
            ApplyLifeRegeneration(ReadSceneCatalog());
            AssetDatabase.SaveAssets();
        }

        private static void ApplyLifeRegeneration(ItemDefinition[] catalog)
        {
            foreach (var item in catalog)
            {
                if (item.Slot != EquipmentSlot.Weapon && item.Slot != EquipmentSlot.Armor)
                    continue;
                var data = new SerializedObject(item);
                var bonus = Field(data, nameof(ItemDefinition.BaseBonuses)).FindPropertyRelative(nameof(ItemBonuses.LifeRegeneration));
                bonus.floatValue = RecoveryBonus(item.Id);
                data.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static float RecoveryBonus(string id)
        {
            switch (id)
            {
                case "valenor_scale_coat": return .6f;
                case "crypt_ward_plate": return .9f;
                case "elara_elegy": return .4f;
            }
            var parts = id.Split('_');
            if (parts.Length != 3 || parts[0] != "expedition" ||
                !int.TryParse(parts[1], out int family) || !int.TryParse(parts[2], out int tier))
                return 0f;
            return family switch
            {
                5 => .2f + .05f * tier,               // Ritual daggers
                10 or 15 => .3f + .1f * tier,         // Coats and hauberks
                16 or 18 => .4f + .15f * tier,        // Scale vests and pilgrim mantles
                _ => 0f
            };
        }

        private static void SetItem(ItemDefinition item, string id, string name, EquipmentSlot slot, Vector2Int size,
            ItemBonuses bonuses, Material material, Vector3 scale)
        {
            var data = new SerializedObject(item);
            Field(data, nameof(ItemDefinition.Id)).stringValue = id;
            Field(data, nameof(ItemDefinition.DisplayName)).stringValue = name;
            Field(data, nameof(ItemDefinition.Slot)).enumValueIndex = (int)slot;
            Field(data, nameof(ItemDefinition.Size)).vector2IntValue = size;
            var stats = Field(data, nameof(ItemDefinition.BaseBonuses));
            stats.FindPropertyRelative(nameof(ItemBonuses.Damage)).intValue = bonuses.Damage;
            stats.FindPropertyRelative(nameof(ItemBonuses.Health)).intValue = bonuses.Health;
            stats.FindPropertyRelative(nameof(ItemBonuses.Armor)).intValue = bonuses.Armor;
            stats.FindPropertyRelative(nameof(ItemBonuses.LifeRegeneration)).floatValue = bonuses.LifeRegeneration;
            Field(data, nameof(ItemDefinition.Material)).objectReferenceValue = material;
            Field(data, nameof(ItemDefinition.VisualScale)).vector3Value = scale;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static ItemDefinition[] GenerateExpeditionItems()
        {
            string path = Settings + "/Expedition Armory.asset";
            var record = LoadOrCreate<ExpeditionItemCatalog>(path);
            if (record.Items is { Length: 95 })
                return record.Items;
            string[] families =
            {
                "Arming Sword", "Longsword", "Falchion", "Shortsword", "Estoc", "Ritual Dagger", "Bastard Sword",
                "Grave Cleaver", "Watch Blade", "Sepulchral Edge", "Coat", "Mail", "Brigandine", "Cuirass",
                "Lamellar", "Hauberk", "Scale Vest", "Warden Plate", "Pilgrim Mantle"
            };
            string[] schools = { "Pilgrim's", "Militia", "Ravenwatch", "Cryptforged", "Royal" };
            var metal = new[]
            {
                MaterialAt("Pilgrim Iron", "#777d7c"), MaterialAt("Militia Steel", "#767f9c"),
                MaterialAt("Ravenwatch Bronze", "#ab7351"), MaterialAt("Cryptforged Alloy", "#668e83"),
                MaterialAt("Royal Temper", "#b6a47b")
            };
            var results = new List<ItemDefinition>(95);
            for (int family = 0; family < families.Length; family++)
            for (int grade = 0; grade < schools.Length; grade++)
            {
                string label = $"{schools[grade]} {families[family]}";
                bool weapon = family < 10;
                var item = ScriptableObject.CreateInstance<ItemDefinition>();
                item.name = label;
                AssetDatabase.AddObjectToAsset(item, record);
                var size = new Vector2Int(weapon && (family % 3 != 0) ? 1 : 2, family % 3 == 0 ? 2 : 3);
                var bonus = weapon
                    ? new ItemBonuses { Damage = 3 + family % 5 + grade * 3, Health = family % 2 * grade }
                    : new ItemBonuses { Armor = 1 + grade + family % 3, Health = 6 + family % 5 * 2 + grade * 4 };
                SetItem(item, $"expedition_{family}_{grade}", label, weapon ? EquipmentSlot.Weapon : EquipmentSlot.Armor,
                    size, bonus, metal[grade], new Vector3(1f + family % 5 * .12f, .95f + grade * .065f, 1f + grade * .075f));
                results.Add(item);
            }
            record.Configure(results.ToArray());
            EditorUtility.SetDirty(record);
            return record.Items;
        }

        private static LootTable CreateLootTable(string name, int rare, int magic, params ItemDefinition[] items)
        {
            string path = Settings + "/" + name + ".asset";
            var table = AssetDatabase.LoadAssetAtPath<LootTable>(path);
            if (table)
                return table;
            table = LoadOrCreate<LootTable>(path);
            var data = new SerializedObject(table);
            var content = Field(data, nameof(LootTable.Items));
            content.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
                content.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            Field(data, nameof(LootTable.RareChance)).intValue = rare;
            Field(data, nameof(LootTable.MagicChance)).intValue = magic;
            data.ApplyModifiedPropertiesWithoutUndo();
            return table;
        }
    }
}
