using UnityEngine;

namespace DarkRealms
{
    [CreateAssetMenu(menuName = "Dark Realms/Attack")]
    public sealed class AttackDefinition : ScriptableObject
    {
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: SerializeField, Min(1)] public int Damage { get; private set; } = 20;
        [field: SerializeField, Min(.1f)] public float Range { get; private set; } = 2f;
        [field: SerializeField, Min(0)] public float Radius { get; private set; }
        [field: SerializeField, Min(0)] public int ManaCost { get; private set; }
        [field: SerializeField, Min(0)] public float Windup { get; private set; } = .2f;
        [field: SerializeField, Min(.05f)] public float Recovery { get; private set; } = .45f;
    }
}
