using UnityEngine;

namespace DarkRealms
{
    [CreateAssetMenu(menuName = "Dark Realms/Movement Settings")]
    public sealed class MovementSettings : ScriptableObject
    {
        [field: SerializeField, Min(.1f)] public float Speed { get; private set; } = 5.2f;
        [field: SerializeField, Min(.1f)] public float Acceleration { get; private set; } = 32f;
        [field: SerializeField, Min(.1f)] public float TurnSpeed { get; private set; } = 540f;
        [field: SerializeField, Min(.01f)] public float ArrivalRadius { get; private set; } = .22f;
        [field: SerializeField, Min(.01f)] public float ProjectionRadius { get; private set; } = 1.5f;
    }
}
