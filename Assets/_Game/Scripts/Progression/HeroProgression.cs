using System;
using UnityEngine;

namespace DarkRealms
{
    public enum HeroAttribute { Strength, Dexterity, Vitality, Intelligence }

    public sealed class HeroProgression : MonoBehaviour
    {
        [SerializeField] private ProgressionRules rules;
        private readonly int[] attributes = new int[4];
        private readonly ActiveSkill[] skillSlots = { ActiveSkill.VeilBurst, ActiveSkill.Empty, ActiveSkill.Empty, ActiveSkill.Empty };
        public ProgressionRules Rules => rules;
        public HeroClass Class { get; private set; }
        public int Level { get; private set; } = 1;
        public int Experience { get; private set; }
        public int ExperienceToLevel => rules.ExperienceCost(Level);
        public int AttributePoints { get; private set; }
        public int SkillPoints { get; private set; }
        public int VeilBurstRank { get; private set; } = 1;
        public event Action Changed;

        public void Configure(ProgressionRules source) => rules = source;
        public int Attribute(HeroAttribute attribute) => attributes[(int)attribute];
        public ActiveSkill SkillAt(SkillSlot slot) => skillSlots[(int)slot];

        // Two paths, each with five tiers. A node improves cooldown without gating base abilities.
        private int mastery;
        public bool Mastered(int index) => index >= 0 && index < ClassSkills.PerClass &&
            (mastery & (1 << index)) != 0;
        public bool CanMaster(int index) => index >= 0 && index < ClassSkills.PerClass &&
            !Mastered(index) && SkillPoints > 0 && (index < 2 || Mastered(index - 2)) &&
            ClassSkills.Available(ClassSkills.At(Class, index), Class, Level);

        public bool Master(int index)
        {
            if (!CanMaster(index))
                return false;
            mastery |= 1 << index;
            SkillPoints--;
            Changed?.Invoke();
            return true;
        }

        public float ClassCooldown(ActiveSkill skill)
        {
            int index = (int)skill - (int)ClassSkills.At(Class, 0);
            return ClassSkills.Get(skill).Cooldown * (Mastered(index) ? .85f : 1f);
        }

        public void AssignSkill(SkillSlot slot, ActiveSkill skill)
        {
            if (!ClassSkills.Available(skill, Class, Level))
                return;
            int position = (int)slot;
            if (skillSlots[position] == skill)
                return;
            int previous = skill == ActiveSkill.Empty ? -1 : Array.IndexOf(skillSlots, skill);
            if (previous >= 0)
                skillSlots[previous] = skillSlots[position];
            skillSlots[position] = skill;
            Changed?.Invoke();
        }

        public bool ChooseClass(HeroClass hero)
        {
            if ((int)hero < 0 || (int)hero > 2 || Class == hero)
                return false;
            for (int i = 0; i < ClassSkills.PerClass; i++)
                if (Mastered(i))
                    SkillPoints++;
            mastery = 0;
            Class = hero;
            Array.Clear(skillSlots, 0, skillSlots.Length);
            skillSlots[0] = ClassSkills.At(hero, 0);
            skillSlots[1] = ClassSkills.At(hero, 1);
            skillSlots[2] = ActiveSkill.VeilStep;
            Changed?.Invoke();
            return true;
        }

        public void Record(CampaignSave save)
        {
            save.level = Level;
            save.experience = Experience;
            save.attributePoints = AttributePoints;
            save.skillPoints = SkillPoints;
            save.veilBurstRank = VeilBurstRank;
            save.attributes = (int[])attributes.Clone();
            save.skillSlots = (ActiveSkill[])skillSlots.Clone();
            save.heroClass = Class;
            save.mastery = mastery;
        }

        public void Restore(CampaignSave save)
        {
            Level = Mathf.Clamp(save.level, 1, rules.LevelCap);
            Class = (int)save.heroClass >= 0 && (int)save.heroClass <= 2 ? save.heroClass : HeroClass.Warrior;
            Experience = Mathf.Clamp(save.experience, 0, Mathf.Max(0, ExperienceToLevel - 1));
            AttributePoints = Mathf.Clamp(save.attributePoints, 0, (Level - 1) * rules.AttributesPerLevel);
            SkillPoints = Mathf.Clamp(save.skillPoints, 0, (Level - 1) * rules.SkillPointsPerLevel);
            VeilBurstRank = Mathf.Clamp(save.veilBurstRank, 1, rules.MaxVeilBurstRank);
            mastery = 0;
            int budget = Mathf.Max(0, (Level - 1) * rules.SkillPointsPerLevel - (VeilBurstRank - 1));
            for (int i = 0; i < ClassSkills.PerClass && budget > 0; i++)
                if ((save.mastery & (1 << i)) != 0 && (i < 2 || Mastered(i - 2)) &&
                    ClassSkills.Available(ClassSkills.At(Class, i), Class, Level))
                {
                    mastery |= 1 << i;
                    budget--;
                }
            SkillPoints = Mathf.Min(budget, SkillPoints);
            for (int i = 0; i < attributes.Length; i++)
                attributes[i] = Mathf.Clamp(save.attributes[i], 0, (Level - 1) * rules.AttributesPerLevel);
            Array.Clear(skillSlots, 0, skillSlots.Length);
            if (save.skillSlots == null || save.skillSlots.Length != skillSlots.Length)
                skillSlots[0] = ActiveSkill.VeilBurst;
            else
                for (int i = 0; i < save.skillSlots.Length; i++)
                {
                    var skill = save.skillSlots[i];
                    if (skill != ActiveSkill.Empty && ClassSkills.Available(skill, Class, Level) &&
                        !Array.Exists(skillSlots, existing => existing == skill))
                        skillSlots[i] = skill;
                }
            Changed?.Invoke();
        }

        public void GrantExperience(int amount)
        {
            if (amount <= 0 || ExperienceToLevel == 0)
                return;

            long available = (long)Experience + amount;
            while (ExperienceToLevel > 0 && available >= ExperienceToLevel)
            {
                available -= ExperienceToLevel;
                Level++;
                AttributePoints += rules.AttributesPerLevel;
                SkillPoints += rules.SkillPointsPerLevel;
            }
            Experience = ExperienceToLevel > 0 ? (int)available : 0;
            Changed?.Invoke();
        }

        public bool SpendAttribute(HeroAttribute attribute)
        {
            int index = (int)attribute;
            if (AttributePoints == 0 || index < 0 || index >= attributes.Length)
                return false;
            attributes[index]++;
            AttributePoints--;
            Changed?.Invoke();
            return true;
        }

        public bool TrainVeilBurst()
        {
            if (SkillPoints == 0 || VeilBurstRank >= rules.MaxVeilBurstRank)
                return false;
            VeilBurstRank++;
            SkillPoints--;
            Changed?.Invoke();
            return true;
        }
    }
}
