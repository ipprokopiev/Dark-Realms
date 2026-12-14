using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkRealms
{
    public sealed class DungeonLayout
    {
        public const float Spacing = 12f;
        public const float RoomSide = 9.2f;
        public const float CorridorWidth = 3.4f;
        private readonly List<Vector2Int> rooms = new();
        public IReadOnlyList<Vector2Int> Rooms => rooms;
        public Vector2Int Entrance => rooms[0];
        public Vector2Int Vault => rooms[4];

        public static DungeonLayout Generate(int seed, int style = 0)
        {
            var rng = new System.Random(seed);
            int bend = rng.Next(2) == 0 ? -1 : 1;
            bool upperBranch = rng.Next(2) != 0;
            var map = new DungeonLayout();
            map.rooms.Add(new Vector2Int(0, 0));
            map.rooms.Add(new Vector2Int(0, 1));
            map.rooms.Add(new Vector2Int(bend, 1));
            map.rooms.Add(new Vector2Int(bend, 2));
            // The vault always has a door from the previous chamber.
            map.rooms.Add(new Vector2Int(bend, 3));
            map.rooms.Add(new Vector2Int(-bend, upperBranch ? 2 : 1));
            if (upperBranch)
                map.rooms.Add(new Vector2Int(0, 2));
            if (rng.Next(2) == 0)
                map.rooms.Add(new Vector2Int(bend * 2, 2));
            if (style == 1)
            {
                map.AddChamber(new Vector2Int(0, 2));
                map.AddChamber(new Vector2Int(0, 3));
                map.AddChamber(new Vector2Int(0, 4));
            }
            else if (style == 2)
            {
                map.AddChamber(new Vector2Int(bend * 2, 1));
                map.AddChamber(new Vector2Int(bend * 3, 1));
                map.AddChamber(new Vector2Int(bend * 2, 3));
            }
            // Side routes extend the entrance and vault wings while keeping their checkpoints stable.
            map.AddChamber(new Vector2Int(-bend, 0));
            map.AddChamber(new Vector2Int(-bend * 2, 0));
            map.AddChamber(new Vector2Int(-bend * 2, 1));
            map.AddChamber(new Vector2Int(-bend * 2, 2));
            map.AddChamber(new Vector2Int(bend, 4));
            map.AddChamber(new Vector2Int(bend, 5));
            map.AddChamber(new Vector2Int(style == 2 ? bend * 2 : 0, 5));
            return map;
        }

        private void AddChamber(Vector2Int chamber)
        {
            if (!rooms.Contains(chamber))
                rooms.Add(chamber);
        }
        public bool Contains(Vector2Int cell) => rooms.Contains(cell);
        public float SideOf(Vector2Int cell) => cell == Vault ? 11.4f : cell == Entrance ? 10f : RoomSide;

        public static Vector3 Position(Vector2Int cell) => new(cell.x * Spacing, 0, cell.y * Spacing);
    }
}
