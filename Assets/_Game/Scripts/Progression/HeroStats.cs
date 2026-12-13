using UnityEngine;

namespace DarkRealms
{
    [RequireComponent(typeof(HeroProgression), typeof(HeroInventory), typeof(CombatVitals))]
    public sealed class HeroStats : MonoBehaviour
    {
        private HeroProgression progression;
        private HeroInventory inventory;
        private CombatVitals vitals;
        public int MeleeDamage { get; private set; }
        public int SkillDamage { get; private set; }
        public float MeleeRecoveryFactor { get; private set; } = 1f;
        public int Armor => inventory.Bonuses.Armor;
        public float PrimaryRange => progression.Class switch
        {
            HeroClass.Sorcerer => 8.3f,
            HeroClass.Necromancer => 6.7f,
            _ => vitals.Profile.Primary.Range
        };

        private void Awake()
        {
            progression = GetComponent<HeroProgression>();
            inventory = GetComponent<HeroInventory>();
            vitals = GetComponent<CombatVitals>();
            progression.Changed += Refresh;
            inventory.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            progression.Changed -= Refresh;
            inventory.Changed -= Refresh;
        }

        private void Refresh()
        {
            var rules = progression.Rules;
            var gear = inventory.Bonuses;
            var profile = vitals.Profile;
            int intellect = progression.Attribute(HeroAttribute.Intelligence);
            int vitality = progression.Attribute(HeroAttribute.Vitality);
            int health = gear.Health + vitality * rules.HealthPerVitality
                - (progression.Class == HeroClass.Sorcerer ? 30 : progression.Class == HeroClass.Necromancer ? 15 : 0);
            int mana = intellect * rules.ManaPerIntelligence
                + (progression.Class == HeroClass.Sorcerer ? 42 : progression.Class == HeroClass.Necromancer ? 27 : 0);
            MeleeDamage = profile.Primary.Damage + gear.Damage
                + progression.Attribute(HeroAttribute.Strength) * rules.DamagePerStrength;
            if (progression.Class != HeroClass.Warrior)
                MeleeDamage = Mathf.Max(1, MeleeDamage - 8 + intellect);
            SkillDamage = profile.Skill.Damage + intellect + (progression.VeilBurstRank - 1) * rules.DamagePerSkillRank;
            MeleeRecoveryFactor = Mathf.Max(.55f, 1f -
                progression.Attribute(HeroAttribute.Dexterity) * rules.RecoveryPerDexterity);
            float regeneration = rules.BaseLifeRegeneration + vitality * rules.LifeRegenerationPerVitality + gear.LifeRegeneration;
            vitals.SetBonuses(health, mana, gear.Armor, regeneration, rules.LifeRegenerationDelay);
        }
    }
}
