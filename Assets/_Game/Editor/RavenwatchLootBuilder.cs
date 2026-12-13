using UnityEditor;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private static LootRewards CreateLoot(PlayerMotor player, CombatEncounter encounter, RavenwatchEnemy[] guards,
            RavenwatchEnemy queen, Transform parent, out ItemDefinition[] catalog, out LootTable royalReward)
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
            catalog = new[] { blade, cleaver, coat, plate, royal };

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
            collider.radius = .48f;
            var gem = Part("Loot Gem", template, Vector3.up * .39f, Vector3.one * .27f, rarity[0]);
            gem.transform.localRotation = Quaternion.Euler(35f, 0, 45f);
            Ring("Loot Border", template, Vector3.up * .09f, .44f, .04f, rarity[0], 24);
            var drop = template.gameObject.AddComponent<GroundLoot>();
            drop.Configure(gem.GetComponent<MeshRenderer>(), template.GetComponentInChildren<LineRenderer>());
            template.gameObject.SetActive(false);
            var loot = root.gameObject.AddComponent<LootRewards>();
            loot.Configure(player.GetComponent<HeroProgression>(), player.GetComponent<HeroInventory>(), new[]
            {
                new LootRewards.Reward { Enemy = encounter.Guardians[0], Experience = 35, Table = weapons },
                new LootRewards.Reward { Enemy = encounter.Guardians[1], Experience = 35, Table = armor },
                new LootRewards.Reward { Enemy = encounter.Guardians[2], Experience = 65, Table = elite },
                new LootRewards.Reward { Enemy = guards[0], Experience = 40, Table = weapons },
                new LootRewards.Reward { Enemy = guards[1], Experience = 80, Table = elite },
                new LootRewards.Reward { Enemy = queen, Experience = 160 }
            }, drop, rarity);
            return loot;
        }

        private static ItemDefinition CreateItem(string id, string name, EquipmentSlot slot, Vector2Int size,
            ItemBonuses bonuses, Material material, Vector3 scale)
        {
            string path = Settings + "/" + name + ".asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (item)
                return item;
            item = LoadOrCreate<ItemDefinition>(path);
            var data = new SerializedObject(item);
            Field(data, nameof(ItemDefinition.Id)).stringValue = id;
            Field(data, nameof(ItemDefinition.DisplayName)).stringValue = name;
            Field(data, nameof(ItemDefinition.Slot)).enumValueIndex = (int)slot;
            Field(data, nameof(ItemDefinition.Size)).vector2IntValue = size;
            var stats = Field(data, nameof(ItemDefinition.BaseBonuses));
            stats.FindPropertyRelative(nameof(ItemBonuses.Damage)).intValue = bonuses.Damage;
            stats.FindPropertyRelative(nameof(ItemBonuses.Health)).intValue = bonuses.Health;
            stats.FindPropertyRelative(nameof(ItemBonuses.Armor)).intValue = bonuses.Armor;
            Field(data, nameof(ItemDefinition.Material)).objectReferenceValue = material;
            Field(data, nameof(ItemDefinition.VisualScale)).vector3Value = scale;
            data.ApplyModifiedPropertiesWithoutUndo();
            return item;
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
