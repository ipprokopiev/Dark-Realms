using System;
using UnityEngine;

namespace DarkRealms
{
    public enum HeroAttribute { Strength, Dexterity, Vitality, Intelligence }

    public sealed class HeroProgression : MonoBehaviour
    {
        [SerializeField] private ProgressionRules rules;
        private readonly int[] attributes = new int[4];
        public ProgressionRules Rules => rules;
        public int Level { get; private set; } = 1;
        public int Experience { get; private set; }
        public int ExperienceToLevel => rules.ExperienceCost(Level);
        public int AttributePoints { get; private set; }
        public int SkillPoints { get; private set; }
        public int VeilBurstRank { get; private set; } = 1;
        public event Action Changed;

        public void Configure(ProgressionRules source) => rules = source;
        public int Attribute(HeroAttribute attribute) => attributes[(int)attribute];

        public void Record(CampaignSave save)
        {
            save.level = Level;
            save.experience = Experience;
            save.attributePoints = AttributePoints;
            save.skillPoints = SkillPoints;
            save.veilBurstRank = VeilBurstRank;
            save.attributes = (int[])attributes.Clone();
        }

        public void Restore(CampaignSave save)
        {
            Level = Mathf.Clamp(save.level, 1, rules.LevelCap);
            Experience = Mathf.Clamp(save.experience, 0, Mathf.Max(0, ExperienceToLevel - 1));
            AttributePoints = Mathf.Clamp(save.attributePoints, 0, (Level - 1) * rules.AttributesPerLevel);
            SkillPoints = Mathf.Clamp(save.skillPoints, 0, (Level - 1) * rules.SkillPointsPerLevel);
            VeilBurstRank = Mathf.Clamp(save.veilBurstRank, 1, rules.MaxVeilBurstRank);
            for (int i = 0; i < attributes.Length; i++)
                attributes[i] = Mathf.Clamp(save.attributes[i], 0, (Level - 1) * rules.AttributesPerLevel);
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
