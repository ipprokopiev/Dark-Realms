using UnityEngine;

namespace DarkRealms
{
    internal static class CombatTargeting
    {
        public const float MeleeArc = 116f;
        private static readonly float MeleeArcCosine = Mathf.Cos(MeleeArc * .5f * Mathf.Deg2Rad);

        public static bool InMeleeArc(Vector3 origin, Vector3 forward, Vector3 point)
        {
            var offset = point - origin;
            offset.y = 0f;
            return Vector3.Dot(forward, offset) >= offset.magnitude * MeleeArcCosine;
        }

        public static bool InRange(Vector3 from, Vector3 to, float range)
        {
            Vector3 offset = to - from;
            offset.y = 0;
            return offset.sqrMagnitude <= range * range;
        }

        public static void Face(Transform actor, Vector3 point)
        {
            var direction = point - actor.position;
            direction.y = 0;
            if (direction.sqrMagnitude > .001f)
                actor.rotation = Quaternion.LookRotation(direction);
        }

        public static bool CanReach(Vector3 from, Vector3 to, float range, LayerMask obstacles)
        {
            Vector3 height = Vector3.up * .74f;
            return InRange(from, to, range) &&
                !Physics.Linecast(from + height, to + height, obstacles, QueryTriggerInteraction.Ignore);
        }
    }
}
