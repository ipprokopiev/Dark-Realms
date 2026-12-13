using UnityEngine;

namespace DarkRealms
{
    [CreateAssetMenu(menuName = "Dark Realms/Combat Profile")]
    public sealed class CombatProfile : ScriptableObject
    {
        [field: SerializeField, Min(1)] public int Health { get; private set; } = 100;
        [field: SerializeField, Min(0)] public int Mana { get; private set; } = 60;
        [field: SerializeField, Min(0)] public float ManaPerSecond { get; private set; } = 5f;
        [field: SerializeField, Min(0)] public float ManaRecoveryDelay { get; private set; } = 2f;
        [field: SerializeField, Min(0)] public float DetectionRange { get; private set; } = 7f;
        [field: SerializeField, Min(0)] public float LeashRange { get; private set; } = 14f;
        [field: SerializeField, Min(.1f)] public float MoveSpeed { get; private set; } = 3.2f;
        [field: SerializeField] public AttackDefinition Primary { get; private set; }
        [field: SerializeField] public AttackDefinition Skill { get; private set; }
    }
}
