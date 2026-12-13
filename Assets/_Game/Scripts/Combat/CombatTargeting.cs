using UnityEngine;

namespace DarkRealms
{
    internal static class CombatTargeting
    {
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
