using UnityEngine;

namespace DarkRealms
{
    [CreateAssetMenu(menuName = "Dark Realms/Progression Rules")]
    public sealed class ProgressionRules : ScriptableObject
    {
        [field: SerializeField, Min(2)] public int LevelCap { get; private set; } = 20;
        [field: SerializeField, Min(1)] public int FirstLevelCost { get; private set; } = 65;
        [field: SerializeField, Min(0)] public int ExtraCostPerLevel { get; private set; } = 35;
        [field: SerializeField, Min(1)] public int AttributesPerLevel { get; private set; } = 5;
        [field: SerializeField, Min(1)] public int SkillPointsPerLevel { get; private set; } = 1;
        [field: SerializeField, Min(1)] public int MaxVeilBurstRank { get; private set; } = 5;
        [field: SerializeField, Min(1)] public int HealthPerVitality { get; private set; } = 5;
        [field: SerializeField, Min(0f)] public float BaseLifeRegeneration { get; private set; } = 1f;
        [field: SerializeField, Min(0f)] public float LifeRegenerationPerVitality { get; private set; } = .15f;
        [field: SerializeField, Min(0f)] public float LifeRegenerationDelay { get; private set; } = 5f;
        [field: SerializeField, Min(1)] public int ManaPerIntelligence { get; private set; } = 3;
        [field: SerializeField, Min(1)] public int DamagePerStrength { get; private set; } = 2;
        [field: SerializeField, Min(1)] public int DamagePerSkillRank { get; private set; } = 8;
        [field: SerializeField, Range(0, .1f)] public float RecoveryPerDexterity { get; private set; } = .025f;

        public int ExperienceCost(int level) => level >= LevelCap ? 0 : FirstLevelCost + (level - 1) * ExtraCostPerLevel;
    }
}
