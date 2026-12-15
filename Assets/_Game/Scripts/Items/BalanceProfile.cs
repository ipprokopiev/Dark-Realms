using System;

namespace DarkRealms
{
    [Serializable]
    public sealed class BalanceProfile
    {
        public const string FileName = "DarkRealms.balance.json";
        public const string DefaultsFileName = "DarkRealms.balance.defaults.json";
        public int version = 1;
        public int normalDrop = 65, bossDrop = 90, potionDrop = -1;
        public int lifeRecovery = 35, manaRecovery = 40, xpPercent = 100, goldPerKill;
        public float potionCooldown = 1.2f, pickupRange = 2.2f;
        public float respawnSeconds = 60f, respawnDistance = 12f;
        public float attackClickRadius = 1.15f;
        public bool showActReset = true;
        public BalanceChest[] chests = Array.Empty<BalanceChest>();
        public BalanceHall[] halls = Array.Empty<BalanceHall>();
        public const int HallCapacity = 30;
        public static int DefaultHallCount(int hall) => 5 + hall;
        public BalanceItem[] items = Array.Empty<BalanceItem>();
        public BalanceEnemy[] enemies = Array.Empty<BalanceEnemy>();
        public BalanceHero[] heroes = Array.Empty<BalanceHero>();
        public BalanceSkill[] skills = Array.Empty<BalanceSkill>();

        public static string EnemyKey(string name, string table) => name + "|" + table;
    }

    [Serializable]
    public sealed class BalanceHall
    {
        public string area, name;
        public int index;
        public BalanceSpawn[] enemies = Array.Empty<BalanceSpawn>();
    }

    [Serializable]
    public sealed class BalanceSpawn
    {
        public string id;
        public int count;
    }

    [Serializable]
    public sealed class BalanceChest
    {
        public string id, name;
        public BalanceDrop[] drops = Array.Empty<BalanceDrop>();
    }

    [Serializable]
    public sealed class BalanceHero
    {
        public string id;
        public int health, mana, damage;
        public float speed;
    }

    [Serializable]
    public sealed class BalanceSkill
    {
        public string id, name, category;
        public int damage, mana;
        public float cooldown;
    }

    [Serializable]
    public sealed class BalanceItem
    {
        public string id, name, slot;
        public int damage, armor, health;
        public float regeneration;
    }

    [Serializable]
    public sealed class BalanceEnemy
    {
        public string id, name, table;
        public int experience, magicChance, rareChance, affixPower = 3;
        public int health = -1, damage = -1;
        public float speed = -1;
        public BalanceBossMove[] moves = Array.Empty<BalanceBossMove>();
        public BalanceDrop[] drops = Array.Empty<BalanceDrop>();
    }

    [Serializable]
    public sealed class BalanceBossMove
    {
        public string name;
        public int phase, damage;
        public float reach, size, windup, recovery;
    }

    [Serializable]
    public sealed class BalanceDrop
    {
        public string itemId;
        public int basisPoints;
    }
}
