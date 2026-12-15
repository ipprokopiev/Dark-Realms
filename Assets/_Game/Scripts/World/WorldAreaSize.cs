using UnityEngine;

namespace DarkRealms
{
    public static class WorldAreaSize
    {
        public static Vector2 Ground(WorldArea area) => area switch
        {
            WorldArea.Camp => new Vector2(39f, 38f),
            WorldArea.Throne => new Vector2(39f, 37f),
            WorldArea.Cemetery => new Vector2(102f, 120f),
            WorldArea.Hollowbrook => new Vector2(46f, 56f),
            WorldArea.GoldenDust => new Vector2(40f, 38f),
            WorldArea.EndlessDesert => new Vector2(54f, 56f),
            WorldArea.CrystalLabyrinth => new Vector2(34f, 46f),
            WorldArea.BuriedEmpire => new Vector2(34f, 42f),
            _ => new Vector2(66f, 69f)
        };
        public static float SarethCenterX(WorldArea area) => area switch
        {
            WorldArea.GoldenDust => 450f,
            WorldArea.CrystalLabyrinth => 790f,
            WorldArea.BuriedEmpire => 880f,
            _ => 535f
        };

        public static float GroundOffsetZ(WorldArea area) => area == WorldArea.Throne ? -5f : 0f;

        public const float OuterPathWidth = 3.2f;

        public static (float Side, float North, float South) OuterPaths(WorldArea area) => area switch
        {
            WorldArea.Camp => (14.8f, 14f, 11f),
            WorldArea.Throne => (15f, 9.5f, 17.5f),
            WorldArea.Cemetery => (29f, 34f, 30f),
            WorldArea.Hollowbrook => (17f, 21f, 14.5f),
            _ => (25f, 27f, 22f)
        };
    }
}
