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
            int health = gear.Health + progression.Attribute(HeroAttribute.Vitality) * rules.HealthPerVitality;
            int mana = intellect * rules.ManaPerIntelligence;
            MeleeDamage = profile.Primary.Damage + gear.Damage
                + progression.Attribute(HeroAttribute.Strength) * rules.DamagePerStrength;
            SkillDamage = profile.Skill.Damage + intellect + (progression.VeilBurstRank - 1) * rules.DamagePerSkillRank;
            MeleeRecoveryFactor = Mathf.Max(.55f, 1f -
                progression.Attribute(HeroAttribute.Dexterity) * rules.RecoveryPerDexterity);
            vitals.SetBonuses(health, mana, gear.Armor);
        }
    }
}
