using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DarkRealms
{
    public sealed class DungeonLayout
    {
        public const float Spacing = 15f;
        public const float RoomSide = 9.2f;
        public const float CorridorWidth = 3.4f;
        public const int BattleHallCount = 3;
        private readonly List<Vector2Int> rooms = new();
        public IReadOnlyList<Vector2Int> Rooms => rooms;
        public Vector2Int Entrance => rooms[0];
        public Vector2Int Vault => rooms[4];
        public Vector2Int SecretEntrance { get; private set; }
        public Vector2Int SecretRoom => SecretEntrance + Vector2Int.up;
        public IReadOnlyList<Vector2Int> BattleHalls { get; private set; }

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
            map.BattleHalls = new[] { new Vector2Int(-bend, 0), new Vector2Int(-bend * 2, 1), new Vector2Int(bend, 4) };
            map.AddChamber(new Vector2Int(style == 2 ? bend * 2 : 0, 5));
            map.SecretEntrance = map.rooms.OrderByDescending(cell => cell.y).ThenBy(cell => cell.x).First();
            map.AddChamber(map.SecretRoom);
            return map;
        }

        private void AddChamber(Vector2Int chamber)
        {
            if (!rooms.Contains(chamber))
                rooms.Add(chamber);
        }
        public bool Contains(Vector2Int cell) => rooms.Contains(cell);
        public Vector2 SizeOf(Vector2Int cell)
        {
            if (IsBattleHall(cell))
                return new Vector2(13.8f, 12.8f);
            if (cell == Vault)
                return new Vector2(11.4f, 10.6f);
            if (cell == Entrance || cell == SecretRoom)
                return new Vector2(10f, 8.4f);
            return (Mathf.Abs(cell.x * 17 + cell.y * 13) % 3) switch
            {
                0 => new Vector2(10.6f, 7.8f),
                1 => new Vector2(7.8f, 10.6f),
                _ => Vector2.one * RoomSide
            };
        }

        public bool IsBattleHall(Vector2Int cell) => BattleHalls.Contains(cell);

        public float CornerCut(Vector2Int cell) => cell == Vault || SizeOf(cell).x == SizeOf(cell).y ? 1.15f : 0f;
        public float Depth(Vector2Int cell, Vector2Int direction) => direction.x == 0 ? SizeOf(cell).y : SizeOf(cell).x;
        public bool IsSecretLink(Vector2Int a, Vector2Int b) =>
            (a == SecretEntrance && b == SecretRoom) || (b == SecretEntrance && a == SecretRoom);

        public static Vector3 Position(Vector2Int cell) => new(cell.x * Spacing, 0, cell.y * Spacing);
    }
}
