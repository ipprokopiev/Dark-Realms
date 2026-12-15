using UnityEngine;

namespace DarkRealms
{
    [RequireComponent(typeof(HeroProgression), typeof(HeroInventory), typeof(CombatVitals))]
    public sealed class HeroStats : MonoBehaviour
    {
        private HeroProgression progression;
        private HeroInventory inventory;
        private CombatVitals vitals;
        private PlayerMotor motor;
        public static BalanceHero Defaults(HeroClass hero, CombatProfile profile, float speed) => new()
        {
            id = hero.ToString(), speed = speed,
            health = profile.Health - (hero == HeroClass.Sorcerer ? 30 : hero == HeroClass.Necromancer ? 15 : 0),
            mana = profile.Mana + (hero == HeroClass.Sorcerer ? 42 : hero == HeroClass.Necromancer ? 27 : 0),
            damage = profile.Primary.Damage - (hero == HeroClass.Warrior ? 0 : 8)
        };
        public int MeleeDamage { get; private set; }
        public int SkillDamage { get; private set; }
        public float MeleeRecoveryFactor { get; private set; } = 1f;
        public int Armor => inventory.Bonuses.Armor;
        public float BowRange => inventory.Equipped(EquipmentSlot.Weapon)?.Definition.BowRange ?? 0;
        public float PrimaryRange => BowRange > 0 ? BowRange : progression.Class switch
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
            motor = GetComponent<PlayerMotor>();
            progression.Changed += Refresh;
            inventory.Changed += Refresh;
            Refresh();
        }

        private void Start()
        {
            Refresh();
            if (GameBalance.Hero(progression.Class) != null)
                vitals.Restore();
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
            var baseline = GameBalance.Hero(progression.Class) ?? Defaults(progression.Class, profile, motor.DefaultSpeed);
            int health = Mathf.Clamp(baseline.health, 1, 100000) - profile.Health + gear.Health + vitality * rules.HealthPerVitality;
            int mana = Mathf.Clamp(baseline.mana, 0, 100000) - profile.Mana + intellect * rules.ManaPerIntelligence;
            MeleeDamage = Mathf.Clamp(baseline.damage, 0, 10000) + gear.Damage
                + progression.Attribute(HeroAttribute.Strength) * rules.DamagePerStrength;
            if (progression.Class != HeroClass.Warrior)
                MeleeDamage = Mathf.Max(0, MeleeDamage + intellect);
            SkillDamage = GameBalance.Damage(ActiveSkill.VeilBurst, profile.Skill.Damage) + intellect +
                (progression.VeilBurstRank - 1) * rules.DamagePerSkillRank;
            motor.ApplySpeed(float.IsNaN(baseline.speed) ? motor.DefaultSpeed : baseline.speed);
            MeleeRecoveryFactor = Mathf.Max(.55f, 1f -
                progression.Attribute(HeroAttribute.Dexterity) * rules.RecoveryPerDexterity);
            float regeneration = rules.BaseLifeRegeneration + vitality * rules.LifeRegenerationPerVitality + gear.LifeRegeneration;
            vitals.SetBonuses(health, mana, gear.Armor, regeneration, rules.LifeRegenerationDelay);
        }
    }
}
