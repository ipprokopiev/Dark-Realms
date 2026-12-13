using System;
using UnityEngine;
using Random = System.Random;

namespace DarkRealms
{
    [CreateAssetMenu(menuName = "Dark Realms/Loot Table")]
    public sealed class LootTable : ScriptableObject
    {
        [field: SerializeField] public ItemDefinition[] Items { get; private set; }
        [field: SerializeField, Range(0, 100)] public int RareChance { get; private set; } = 15;
        [field: SerializeField, Range(0, 100)] public int MagicChance { get; private set; } = 45;
        [field: SerializeField, Min(1)] public int MaxAffixPower { get; private set; } = 3;

        public ItemRoll Generate(Random random)
        {
            if (Items == null || Items.Length == 0)
                throw new InvalidOperationException($"{name} needs at least one item.");
            return RollRarity(Items[random.Next(Items.Length)], random, RareChance, MagicChance, MaxAffixPower);
        }

        internal static ItemRoll RollRarity(ItemDefinition item, Random random, int rareChance, int magicChance, int affixPower)
        {
            int roll = random.Next(100);
            if (roll >= rareChance + magicChance)
                return new ItemRoll(item, ItemRarity.Common, null, default);

            bool rare = roll < rareChance;
            int power = random.Next(1, affixPower + 1) * (rare ? 2 : 1);
            ItemRarity rarity = rare ? ItemRarity.Rare : ItemRarity.Magic;
            bool vigorous = random.Next(2) == 0;
            if (vigorous)
                return new ItemRoll(item, rarity, "Stalwart", new ItemBonuses { Health = power * 3 });
            return item.Slot == EquipmentSlot.Weapon
                ? new ItemRoll(item, rarity, "Keen", new ItemBonuses { Damage = power })
                : new ItemRoll(item, rarity, "Reinforced", new ItemBonuses { Armor = power });
        }
    }
}
