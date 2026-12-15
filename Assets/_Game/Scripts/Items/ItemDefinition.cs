using System;
using UnityEngine;

namespace DarkRealms
{
    public enum EquipmentSlot { Weapon, Armor, Boots, Shoulders, Cloak, Helmet, Shield, Gloves, Belt, Amulet, Ring, SecondRing }
    public enum ItemRarity { Common, Magic, Rare }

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
        public ItemRarity Rarity { get; }
        public ItemBonuses Bonuses { get; }
        public string DisplayName { get; }
        public string Prefix { get; }
        public ItemBonuses Affix { get; }
        public int SalePrice => (1 + (int)Rarity) *
            (8 + Mathf.Max(0, Bonuses.Damage) + 2 * Mathf.Max(0, Bonuses.Armor) +
             Mathf.Max(0, Bonuses.Health) / 2 + Mathf.RoundToInt(10f * Mathf.Max(0f, Bonuses.LifeRegeneration)));
        public int PurchasePrice => SalePrice + (SalePrice + 1) / 2;

        internal ItemRoll(ItemDefinition definition, ItemRarity rarity, string prefix, ItemBonuses bonus)
        {
            Definition = definition;
            Rarity = rarity;
            Prefix = prefix;
            Affix = bonus;
            Bonuses = GameBalance.BonusesFor(definition) + bonus;
            DisplayName = string.IsNullOrEmpty(prefix) ? definition.DisplayName : $"{prefix} {definition.DisplayName}";
        }
    }
}
