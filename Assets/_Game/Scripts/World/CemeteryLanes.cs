using UnityEngine;

namespace DarkRealms
{
    public static class CemeteryLanes
    {
        public const int Segments = 68;
        public const int Count = 5;

        public static float Width(int lane, float t) =>
            (lane == 4 ? 3.8f : 3.2f) + .57f * Mathf.Sin(t * 11f + lane) + .28f * Mathf.Sin(t * 25f);

        public static Vector2 Point(int lane, float t)
        {
            float halfTurn = t * Mathf.PI;
            return lane switch
            {
                0 => new Vector2(-42 + 7f * Mathf.Sin(halfTurn * 3) + 2.5f * Mathf.Sin(halfTurn * 7), Mathf.Lerp(-49, 49, t)),
                1 => new Vector2(42 - 8f * Mathf.Sin(halfTurn * 2) + 1.8f * Mathf.Sin(halfTurn * 6), Mathf.Lerp(-49, 49, t)),
                2 => new Vector2(Mathf.Lerp(-42, 42, t), 49 + 3.9f * Mathf.Sin(halfTurn * 2) + 2.4f * Mathf.Sin(halfTurn * 5)),
                3 => new Vector2(Mathf.Lerp(-42, 42, t), -49 - 3.6f * Mathf.Sin(halfTurn * 2)),
                _ => new Vector2((7.2f * Mathf.Sin(halfTurn * 4) + 2.5f * Mathf.Sin(halfTurn * 9)) *
                    Mathf.Sin(halfTurn), Mathf.Lerp(-49, 49, t))
            };
        }
    }
}
