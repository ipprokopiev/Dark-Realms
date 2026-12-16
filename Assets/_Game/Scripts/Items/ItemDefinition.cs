using System;
using UnityEngine;

namespace DarkRealms
{
    public enum EquipmentSlot { Weapon, Armor, Boots, Shoulders, Cloak, Helmet, Shield, Gloves, Belt, Amulet, Ring, SecondRing }
    public enum ItemRarity { Common, Magic, Rare, Legendary, Set }
    public enum RelicSet { None, Ravenwatch, Sareth }
    public enum Inlay { Empty, Fang, Aegis, Ruby, Emerald, Sapphire }

    [Serializable]
    public struct ItemBonuses
    {
        public int Damage, Health, Armor;
        public float LifeRegeneration;

        public static ItemBonuses operator +(ItemBonuses a, ItemBonuses b) => new()
        {
            Damage = a.Damage + b.Damage,
            Health = a.Health + b.Health,
            Armor = a.Armor + b.Armor,
            LifeRegeneration = a.LifeRegeneration + b.LifeRegeneration
        };
    }

    [CreateAssetMenu(menuName = "Dark Realms/Item")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [field: SerializeField] public string Id { get; private set; }
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: SerializeField] public EquipmentSlot Slot { get; private set; }
        [field: SerializeField] public Vector2Int Size { get; private set; } = Vector2Int.one;
        [field: SerializeField] public ItemBonuses BaseBonuses { get; private set; }
        [field: SerializeField] public Material Material { get; private set; }
        [field: SerializeField] public Vector3 VisualScale { get; private set; } = Vector3.one;
        [field: SerializeField] public EquipmentModel Model { get; private set; }
        [field: SerializeField] public int ModelTier { get; private set; }
        [field: SerializeField, Min(0)] public float BowRange { get; private set; }
        [field: SerializeField] public Texture2D Portrait { get; private set; }
    }

    public sealed class ItemRoll
    {
        public ItemDefinition Definition { get; }
        public ItemRarity Rarity { get; private set; }
        public Inlay Rune { get; private set; }
        public Inlay Gem { get; private set; }
        public RelicSet Set => Rarity == ItemRarity.Set ? Family(Definition.Slot) : RelicSet.None;
        public static RelicSet Family(EquipmentSlot slot) => slot switch
        {
            EquipmentSlot.Armor or EquipmentSlot.Helmet or EquipmentSlot.Shield => RelicSet.Ravenwatch,
            EquipmentSlot.Boots or EquipmentSlot.Shoulders or EquipmentSlot.Cloak => RelicSet.Sareth,
            _ => RelicSet.None
        };

        private readonly ItemBonuses original;
        private readonly string originalName;
        public string DisplayName => Rarity switch
        {
            ItemRarity.Legendary => LegendaryName + " · " + Definition.DisplayName,
            ItemRarity.Set => Set + " · " + Definition.DisplayName,
            _ => originalName
        };
        private string LegendaryName => Definition.Slot switch
        {
            EquipmentSlot.Weapon => "Emberfang",
            EquipmentSlot.Amulet or EquipmentSlot.Ring or EquipmentSlot.SecondRing => "Veilheart",
            _ => "Dawnkeeper"
        };
        public ItemBonuses Bonuses => original + QualityBonus + InlayBonus(Rune) + InlayBonus(Gem);
        private ItemBonuses QualityBonus => Rarity switch
        {
            ItemRarity.Set => new ItemBonuses { Health = 4 },
            ItemRarity.Legendary => Definition.Slot switch
            {
                EquipmentSlot.Weapon => new ItemBonuses { Damage = 8 },
                EquipmentSlot.Amulet or EquipmentSlot.Ring or EquipmentSlot.SecondRing =>
                    new ItemBonuses { Health = 8, LifeRegeneration = .6f },
                _ => new ItemBonuses { Armor = 3, Health = 9 }
            },
            _ => default
        };
        public static ItemBonuses InlayBonus(Inlay stone) => stone switch
        {
            Inlay.Fang => new ItemBonuses { Damage = 2 },
            Inlay.Aegis => new ItemBonuses { Armor = 1 },
            Inlay.Ruby => new ItemBonuses { Health = 6 },
            Inlay.Emerald => new ItemBonuses { LifeRegeneration = .25f },
            Inlay.Sapphire => new ItemBonuses { Damage = 1, Health = 2 },
            _ => default
        };

        internal void RestoreSockets(Inlay rune, Inlay gem)
        {
            Rune = rune is Inlay.Fang or Inlay.Aegis ? rune : Inlay.Empty;
            Gem = gem is Inlay.Ruby or Inlay.Emerald or Inlay.Sapphire ? gem : Inlay.Empty;
        }

        internal void Promote(ItemRarity quality) => Rarity = quality;
        public string Prefix { get; }
        public ItemBonuses Affix { get; }
        public int SalePrice => (1 + Mathf.Min(2, (int)Rarity)) *
            (8 + Mathf.Max(0, original.Damage) + 2 * Mathf.Max(0, original.Armor) +
             Mathf.Max(0, original.Health) / 2 + Mathf.RoundToInt(10f * Mathf.Max(0f, original.LifeRegeneration)));
        public int PurchasePrice => SalePrice + (SalePrice + 1) / 2;

        internal ItemRoll(ItemDefinition definition, ItemRarity rarity, string prefix, ItemBonuses bonus)
        {
            Definition = definition;
            Rarity = rarity;
            Prefix = prefix;
            Affix = bonus;
            original = GameBalance.BonusesFor(definition) + bonus;
            originalName = string.IsNullOrEmpty(prefix) ? definition.DisplayName : $"{prefix} {definition.DisplayName}";
        }
    }
}
