using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkRealms
{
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

        [SerializeField] private Vector2Int grid = new(6, 4);
        private readonly List<Entry> entries = new();
        private readonly ItemRoll[] gear = new ItemRoll[2];
        public IReadOnlyList<Entry> Entries => entries;
        public Vector2Int Grid => grid;
        public ItemRoll Equipped(EquipmentSlot slot) => gear[(int)slot];
        public ItemBonuses Bonuses => (gear[0]?.Bonuses ?? default) + (gear[1]?.Bonuses ?? default);
        public event Action Changed;

        public bool Store(ItemRoll item)
        {
            if (item == null || entries.Exists(entry => entry.Item == item) || Array.IndexOf(gear, item) >= 0
                || !FindSpace(item.Definition.Size, null, out var position))
                return false;
            entries.Add(new Entry(item, position));
            Changed?.Invoke();
            return true;
        }

        public bool Equip(ItemRoll item)
        {
            var selected = entries.Find(entry => entry.Item == item);
            if (selected == null)
                return false;
            int slot = (int)item.Definition.Slot;
            var previous = gear[slot];
            if (previous != null)
            {
                if (!FindSpace(previous.Definition.Size, selected, out var position))
                    return false;
                entries.Add(new Entry(previous, position));
            }
            entries.Remove(selected);
            gear[slot] = item;
            Changed?.Invoke();
            return true;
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

        private bool FindSpace(Vector2Int size, Entry ignore, out Vector2Int position)
        {
            position = default;
            if (size.x <= 0 || size.y <= 0)
                return false;
            for (int y = 0; y <= grid.y - size.y; y++)
            for (int x = 0; x <= grid.x - size.x; x++)
            {
                var area = new RectInt(new Vector2Int(x, y), size);
                if (entries.Exists(entry => entry != ignore &&
                    area.Overlaps(new RectInt(entry.Position, entry.Item.Definition.Size))))
                    continue;
                position = area.position;
                return true;
            }
            return false;
        }
    }
}
