using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DarkRealms
{
    internal enum PurchaseResult { Bought, NoGold, NoSpace, Unavailable }

    public sealed class HeroInventory : MonoBehaviour
    {
        public sealed class Entry
        {
            public ItemRoll Item { get; }
            public Vector2Int Position { get; }
            public Entry(ItemRoll item, Vector2Int position)
            {
                Item = item;
                Position = position;
            }
        }

        [SerializeField] private Vector2Int grid = new(16, 8);
        private readonly List<Entry> entries = new();
        private readonly ItemRoll[] gear = new ItemRoll[Enum.GetValues(typeof(EquipmentSlot)).Length];
        private readonly int[] potions = new int[2];
        public IReadOnlyList<Entry> Entries => entries;
        public Vector2Int Grid => grid;
        public int Gold { get; private set; }
        public ItemRoll Equipped(EquipmentSlot slot) => gear[(int)slot];
        public ItemBonuses Bonuses
        {
            get
            {
                ItemBonuses total = default;
                foreach (var item in gear)
                    if (item != null)
                        total += item.Bonuses;
                return total + SetBonuses();
            }
        }

        public int Pieces(RelicSet family, ItemRoll replacement = null)
        {
            if (family == RelicSet.None)
                return 0;
            int count = 0;
            for (int i = 0; i < gear.Length; i++)
            {
                var item = replacement != null && (int)replacement.Definition.Slot == i ? replacement : gear[i];
                if (item != null && item.Set == family)
                    count++;
            }
            return count;
        }

        public ItemBonuses SetBonuses(ItemRoll replacement = null)
        {
            int watch = Pieces(RelicSet.Ravenwatch, replacement);
            int dust = Pieces(RelicSet.Sareth, replacement);
            return new ItemBonuses
            {
                Health = watch >= 2 ? 18 : 0,
                Armor = watch >= 3 ? 4 : 0,
                Damage = dust >= 2 ? 5 : 0,
                LifeRegeneration = dust >= 3 ? 1f : 0f
            };
        }

        public const int RuneCost = 25, GemCost = 15, SetCost = 80, LegendaryCost = 140;
        public bool Owns(ItemRoll item) => item != null &&
            (Array.IndexOf(gear, item) >= 0 || entries.Any(entry => entry.Item == item));

        public bool Socket(ItemRoll item, Inlay stone)
        {
            bool rune = stone is Inlay.Fang or Inlay.Aegis;
            if (!rune && stone is not (Inlay.Ruby or Inlay.Emerald or Inlay.Sapphire))
                return false;
            int price = rune ? RuneCost : GemCost;
            if (!Owns(item) || Gold < price || (rune ? item.Rune : item.Gem) == stone)
                return false;
            Gold -= price;
            item.RestoreSockets(rune ? stone : item.Rune, rune ? item.Gem : stone);
            Changed?.Invoke();
            return true;
        }

        public bool Forge(ItemRoll item, ItemRarity quality)
        {
            if (!Owns(item) || item.Rarity is ItemRarity.Set or ItemRarity.Legendary)
                return false;
            int price = quality == ItemRarity.Set ? SetCost : LegendaryCost;
            if (Gold < price || quality is not (ItemRarity.Legendary or ItemRarity.Set) ||
                (quality == ItemRarity.Set && ItemRoll.Family(item.Definition.Slot) == RelicSet.None))
                return false;
            Gold -= price;
            item.Promote(quality);
            Changed?.Invoke();
            return true;
        }
        public event Action Changed;

        internal void RestoreGold(int gold) => Gold = Mathf.Max(0, gold);

        internal void GrantGold(int amount)
        {
            if (amount <= 0)
                return;
            Gold += Math.Min(amount, int.MaxValue - Gold);
            Changed?.Invoke();
        }

        internal bool Sell(ItemRoll item)
        {
            var entry = entries.Find(candidate => candidate.Item == item);
            if (entry == null || Gold > int.MaxValue - item.SalePrice)
                return false;
            entries.Remove(entry);
            Gold += item.SalePrice;
            Changed?.Invoke();
            return true;
        }

        internal PurchaseResult Buy(ItemRoll offer)
        {
            int price = offer.PurchasePrice;
            if (Gold < price)
                return PurchaseResult.NoGold;
            if (!FindSpace(offer.Definition.Size, null, out var position))
                return PurchaseResult.NoSpace;
            var item = new ItemRoll(offer.Definition, offer.Rarity, offer.Prefix, offer.Affix);
            entries.Add(new Entry(item, position));
            Gold -= price;
            Changed?.Invoke();
            return PurchaseResult.Bought;
        }

        internal PurchaseResult Buy(PotionKind kind)
        {
            int price = Potions.PurchasePrice(kind);
            if (Gold < price)
                return PurchaseResult.NoGold;
            if (!CanStorePotion(kind))
                return PurchaseResult.NoSpace;
            potions[(int)kind]++;
            Gold -= price;
            Changed?.Invoke();
            return PurchaseResult.Bought;
        }

        public int PotionCount(PotionKind kind) => potions[(int)kind];
        public bool CanStorePotion(PotionKind kind) => PotionCount(kind) < Potions.StackLimit;

        public bool StorePotion(PotionKind kind)
        {
            if (!CanStorePotion(kind))
                return false;
            potions[(int)kind]++;
            Changed?.Invoke();
            return true;
        }

        public bool ConsumePotion(PotionKind kind)
        {
            if (PotionCount(kind) == 0)
                return false;
            potions[(int)kind]--;
            Changed?.Invoke();
            return true;
        }

        public void RestorePotions(int life, int mana)
        {
            potions[(int)PotionKind.Life] = Mathf.Clamp(life, 0, Potions.StackLimit);
            potions[(int)PotionKind.Mana] = Mathf.Clamp(mana, 0, Potions.StackLimit);
            Changed?.Invoke();
        }

        public SavedItem[] Record()
        {
            var items = new List<SavedItem>();
            foreach (var entry in entries)
                items.Add(new SavedItem(entry.Item, entry.Position, false));
            for (int i = 0; i < gear.Length; i++)
                if (gear[i] != null)
                    items.Add(new SavedItem(gear[i], default, true) { equippedSlot = (EquipmentSlot)i });
            return items.ToArray();
        }

        public void Restore(SavedItem[] items, ItemDefinition[] catalog)
        {
            entries.Clear();
            Array.Clear(gear, 0, gear.Length);
            foreach (var record in items)
            {
                if (record == null || !Enum.IsDefined(typeof(ItemRarity), record.rarity))
                    continue;
                var definition = Array.Find(catalog, item => item.Id == record.id);
                if (!definition)
                    continue;
                var item = new ItemRoll(definition, record.rarity, record.prefix, record.affix);
                item.RestoreSockets(record.rune, record.gem);
                int slot = (int)(FitsSlot(item, record.equippedSlot) ? record.equippedSlot : PreferredSlot(item));
                if (record.equipped && gear[slot] == null)
                {
                    gear[slot] = item;
                    continue;
                }
                var cell = record.position;
                if (Fits(new RectInt(cell, definition.Size), null) || FindSpace(definition.Size, null, out cell))
                    entries.Add(new Entry(item, cell));
            }
            Changed?.Invoke();
        }

        public bool Store(ItemRoll item)
        {
            if (!TryFindStorage(item, out var position))
                return false;
            entries.Add(new Entry(item, position));
            Changed?.Invoke();
            return true;
        }

        public bool CanStore(ItemRoll item) => TryFindStorage(item, out _);

        public bool Sort()
        {
            var ordered = entries
                .OrderByDescending(entry => entry.Item.Definition.Size.x * entry.Item.Definition.Size.y)
                .ThenBy(entry => entry.Item.Definition.Slot)
                .ThenByDescending(entry => entry.Item.Rarity)
                .ThenBy(entry => entry.Item.Definition.Id, StringComparer.Ordinal)
                .ThenBy(entry => entry.Position.y)
                .ThenBy(entry => entry.Position.x);
            var packed = new List<Entry>(entries.Count);
            foreach (var entry in ordered)
            {
                if (!FindSpace(entry.Item.Definition.Size, null, out var cell, packed))
                {
                    // A dense bag can fit in its current layout even if size-first packing fails.
                    packed = CompactExisting();
                    break;
                }
                packed.Add(cell == entry.Position ? entry : new Entry(entry.Item, cell));
            }

            if (packed.All(entries.Contains))
                return false;
            entries.Clear();
            entries.AddRange(packed);
            Changed?.Invoke();
            return true;
        }

        private List<Entry> CompactExisting()
        {
            var packed = entries.OrderBy(entry => entry.Position.y).ThenBy(entry => entry.Position.x).ToList();
            for (int i = 0; i < packed.Count; i++)
            {
                var entry = packed[i];
                if (FindSpace(entry.Item.Definition.Size, entry, out var cell, packed) && cell != entry.Position)
                    packed[i] = new Entry(entry.Item, cell);
            }
            return packed;
        }

        private bool TryFindStorage(ItemRoll item, out Vector2Int position)
        {
            position = default;
            return item != null && !entries.Exists(entry => entry.Item == item) && Array.IndexOf(gear, item) < 0 &&
                FindSpace(item.Definition.Size, null, out position);
        }

        public static bool FitsSlot(ItemRoll item, EquipmentSlot slot) => item != null &&
            (item.Definition.Slot == slot || (item.Definition.Slot == EquipmentSlot.Ring && slot == EquipmentSlot.SecondRing));

        public EquipmentSlot PreferredSlot(ItemRoll item)
        {
            int current = Array.IndexOf(gear, item);
            if (current >= 0)
                return (EquipmentSlot)current;
            return item.Definition.Slot == EquipmentSlot.Ring && Equipped(EquipmentSlot.Ring) != null &&
                Equipped(EquipmentSlot.SecondRing) == null ? EquipmentSlot.SecondRing : item.Definition.Slot;
        }

        public bool Equip(ItemRoll item) => item != null && Equip(item, PreferredSlot(item));

        public bool Equip(ItemRoll item, EquipmentSlot destination)
        {
            if (!FitsSlot(item, destination))
                return false;
            int slot = (int)destination;
            int current = Array.IndexOf(gear, item);
            if (current >= 0)
            {
                if (current == slot)
                    return true;
                gear[current] = gear[slot];
                gear[slot] = item;
                Changed?.Invoke();
                return true;
            }
            var selected = entries.Find(entry => entry.Item == item);
            if (selected == null)
                return false;
            var previous = gear[slot];
            if (!TryFindReplacementSpace(selected, previous, out var position))
                return false;
            if (previous != null)
                entries.Add(new Entry(previous, position));
            entries.Remove(selected);
            gear[slot] = item;
            Changed?.Invoke();
            return true;
        }

        public bool CanEquip(ItemRoll item, EquipmentSlot slot)
        {
            if (!FitsSlot(item, slot))
                return false;
            if (Array.IndexOf(gear, item) >= 0)
                return true;
            var selected = entries.Find(entry => entry.Item == item);
            return selected != null && TryFindReplacementSpace(selected, gear[(int)slot], out _);
        }

        public bool CanPlace(ItemRoll item, Vector2Int position)
        {
            if (item == null)
                return false;
            var selected = entries.Find(entry => entry.Item == item);
            return (selected != null || Array.IndexOf(gear, item) >= 0) &&
                Fits(new RectInt(position, item.Definition.Size), selected);
        }

        public bool Place(ItemRoll item, Vector2Int position)
        {
            if (!CanPlace(item, position))
                return false;
            int current = entries.FindIndex(entry => entry.Item == item);
            var destination = new Entry(item, position);
            if (current >= 0)
            {
                if (entries[current].Position == position)
                    return true;
                entries[current] = destination;
            }
            else
            {
                gear[Array.IndexOf(gear, item)] = null;
                entries.Add(destination);
            }
            Changed?.Invoke();
            return true;
        }

        private bool TryFindReplacementSpace(Entry selected, ItemRoll previous, out Vector2Int position)
        {
            position = selected.Position;
            return previous == null || Fits(new RectInt(position, previous.Definition.Size), selected) ||
                FindSpace(previous.Definition.Size, selected, out position);
        }

        public bool Remove(ItemRoll item)
        {
            var entry = entries.Find(value => value.Item == item);
            if (entry == null)
                return false;
            entries.Remove(entry);
            Changed?.Invoke();
            return true;
        }

        public bool Unequip(EquipmentSlot slot)
        {
            int index = (int)slot;
            var item = gear[index];
            if (item == null || !FindSpace(item.Definition.Size, null, out var position))
                return false;
            entries.Add(new Entry(item, position));
            gear[index] = null;
            Changed?.Invoke();
            return true;
        }

        private bool FindSpace(Vector2Int size, Entry ignore, out Vector2Int position, List<Entry> occupied = null)
        {
            position = default;
            if (size.x <= 0 || size.y <= 0)
                return false;
            for (int y = 0; y <= grid.y - size.y; y++)
            for (int x = 0; x <= grid.x - size.x; x++)
            {
                var area = new RectInt(new Vector2Int(x, y), size);
                if (!Fits(area, ignore, occupied))
                    continue;
                position = area.position;
                return true;
            }
            return false;
        }

        private bool Fits(RectInt area, Entry ignore, List<Entry> occupied = null) =>
            area.width > 0 && area.height > 0 && area.xMin >= 0 && area.yMin >= 0 &&
            area.xMax <= grid.x && area.yMax <= grid.y &&
            !(occupied ?? entries).Exists(entry => entry != ignore &&
                area.Overlaps(new RectInt(entry.Position, entry.Item.Definition.Size)));
    }
}
