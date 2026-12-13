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
