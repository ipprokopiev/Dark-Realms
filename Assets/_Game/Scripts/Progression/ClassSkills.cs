namespace DarkRealms
{
    public enum SkillEffect { Blast, Pulse, Bolt, Slow, Drain, Ward, Heal, Step }

    public readonly struct ClassSkill
    {
        public readonly string Name;
        public readonly SkillEffect Effect;
        public readonly int Level, Mana, Power;
        public readonly float Range, Radius, Cooldown;

        public ClassSkill(string name, SkillEffect effect, int level, int mana, int power, float range, float radius, float cooldown)
        {
            Name = name;
            Effect = effect;
            Level = level;
            Mana = mana;
            Power = power;
            Range = range;
            Radius = radius;
            Cooldown = cooldown;
        }
    }

    public static class ClassSkills
    {
        public const int PerClass = 10;

        private static readonly ClassSkill[] skills =
        {
            new("Cleave",         SkillEffect.Pulse, 1,  10, 34,  0,   2.6f, .8f),
            new("Iron Guard",     SkillEffect.Ward,  1,  15,  2,  0,   1.4f, 5f),
            new("Rally",          SkillEffect.Heal,  2,  17, 26,  0,   1.8f, 5f),
            new("Warcry",         SkillEffect.Slow,  2,  15, 19,  5,   3.2f, 3f),
            new("Shield Bash",    SkillEffect.Bolt,  3,  14, 53,  4,    .7f, 1.4f),
            new("Whirlwind",      SkillEffect.Pulse, 4,  22, 56,  0,   3.8f, 2.2f),
            new("Earthsplitter",  SkillEffect.Blast, 5,  25, 68,  9,   2.3f, 2.8f),
            new("Last Stand",     SkillEffect.Ward,  6,  23,  4,  0,   2.2f, 9f),
            new("Blood Rush",     SkillEffect.Drain, 7,  23, 63,  6,   1.7f, 3f),
            new("Execution",      SkillEffect.Bolt,  8,  28, 99,  4,    .9f, 4f),
            new("Ember",          SkillEffect.Bolt,  1,   9, 36, 12,    .8f, .65f),
            new("Frost Ring",     SkillEffect.Slow,  1,  16, 23,  8,   2.7f, 2f),
            new("Blink",          SkillEffect.Step,  2,  12,  0,  7,    .7f, 2f),
            new("Arcane Ward",    SkillEffect.Ward,  2,  18,  2,  0,   1.8f, 5f),
            new("Storm Bolt",     SkillEffect.Bolt,  3,  18, 60, 14,    .9f, 1.6f),
            new("Firestorm",      SkillEffect.Blast, 4,  26, 68, 11,   3.3f, 3f),
            new("Cold Snap",      SkillEffect.Slow,  5,  22, 46, 10,   3.3f, 3.4f),
            new("Chain Spark",    SkillEffect.Blast, 6,  25, 65, 14,   2.3f, 2.2f),
            new("Meteor",         SkillEffect.Blast, 7,  36, 110, 12,  2.6f, 5f),
            new("Aether Nova",    SkillEffect.Pulse, 8,  33, 95,  0,   4.9f, 4f),
            new("Grave Bolt",     SkillEffect.Bolt,  1,   9, 33, 10,    .8f, .75f),
            new("Siphon",         SkillEffect.Drain, 1,  14, 25,  8,   1.3f, 2.2f),
            new("Bone Ward",      SkillEffect.Ward,  2,  18,  3,  0,   1.6f, 6f),
            new("Grave Mist",     SkillEffect.Slow,  2,  15, 22, 10,   3.1f, 2.8f),
            new("Soul Step",      SkillEffect.Step,  3,  11,  0,  6,    .9f, 1.8f),
            new("Wither",         SkillEffect.Slow,  4,  20, 43, 12,   2.35f, 3f),
            new("Bone Spear",     SkillEffect.Bolt,  5,  22, 77, 13,    .8f, 2.5f),
            new("Corpse Bloom",   SkillEffect.Blast, 6,  26, 72, 10,   3.6f, 3.5f),
            new("Black Harvest", SkillEffect.Drain, 7,  29, 61,  9,   3.5f, 4f),
            new("Requiem",        SkillEffect.Pulse, 8,  34, 98,  0,   4.5f, 5f)
        };

        public static string Name(HeroClass hero) => hero switch
        {
            HeroClass.Sorcerer => "Sorcerer",
            HeroClass.Necromancer => "Necromancer",
            _ => "Warrior"
        };

        public static ActiveSkill At(HeroClass hero, int index) => (ActiveSkill)(3 + (int)hero * PerClass + index);
        public static ClassSkill Default(ActiveSkill skill) => skills[(int)skill - 3];
        public static bool DealsDamage(SkillEffect effect) => effect is not (SkillEffect.Heal or SkillEffect.Ward or SkillEffect.Step);
        public static ClassSkill Get(ActiveSkill skill)
        {
            var value = Default(skill);
            return new ClassSkill(value.Name, value.Effect, value.Level, GameBalance.Mana(skill, value.Mana),
                DealsDamage(value.Effect) ? GameBalance.Damage(skill, value.Power) : value.Power,
                value.Range, value.Radius, GameBalance.Cooldown(skill, value.Cooldown));
        }
        public static bool IsClassSkill(ActiveSkill skill) => (int)skill >= 3 && (int)skill < skills.Length + 3;
        public static bool Available(ActiveSkill skill, HeroClass hero, int level) =>
            (int)skill >= 0 && (int)skill <= 2 || IsClassSkill(skill) &&
            ((int)skill - 3) / PerClass == (int)hero && Get(skill).Level <= level;
    }
}
