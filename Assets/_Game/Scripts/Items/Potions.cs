using UnityEngine;

namespace DarkRealms
{
    public enum PotionKind { Life, Mana }
    internal enum PotionUseBlock { None, Defeated, Cooldown, Empty, Full }

    internal static class Potions
    {
        public const int StackLimit = 20;
        public const float Cooldown = 1.2f;

        public static string Name(PotionKind kind) => kind == PotionKind.Life ? "Life Potion" : "Mana Potion";
        public static Color LabelColor(PotionKind kind) => kind == PotionKind.Life
            ? new Color(1f, .62f, .61f)
            : new Color(.56f, .82f, 1f);
    }
}
