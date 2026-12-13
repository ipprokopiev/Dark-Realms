using UnityEngine;

namespace DarkRealms
{
    public enum PotionKind { Life, Mana }
    internal enum PotionUseBlock { None, Defeated, Cooldown, Empty, Full }

    internal static class Potions
    {
        public const int StackLimit = 20;
        public static float Cooldown => GameBalance.Settings.potionCooldown;
        public static int PurchasePrice(PotionKind kind) => kind == PotionKind.Life ? 6 : 7;

        public static int RecoveryPercent(PotionKind kind) => kind == PotionKind.Life
            ? GameBalance.Settings.lifeRecovery : GameBalance.Settings.manaRecovery;
        public static int RecoveryAmount(PotionKind kind, CombatVitals vitals)
        {
            int capacity = kind == PotionKind.Life ? vitals.MaxHealth : vitals.MaxMana;
            return Mathf.CeilToInt(capacity * (RecoveryPercent(kind) / 100f));
        }

        public static string Name(PotionKind kind) => kind == PotionKind.Life ? "Life Potion" : "Mana Potion";
        public static Color LabelColor(PotionKind kind) => kind == PotionKind.Life
            ? new Color(1f, .62f, .61f)
            : new Color(.56f, .82f, 1f);
    }
}
