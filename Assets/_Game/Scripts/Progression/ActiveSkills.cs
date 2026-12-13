namespace DarkRealms
{
    public enum ActiveSkill
    {
        Empty, VeilBurst, VeilStep,
        Cleave, IronGuard, Rally, Warcry, ShieldBash, Whirlwind, Earthsplitter, LastStand, BloodRush, Execution,
        Ember, FrostRing, Blink, ArcaneWard, StormBolt, Firestorm, ColdSnap, ChainSpark, Meteor, AetherNova,
        GraveBolt, Siphon, BoneWard, GraveMist, SoulStep, Wither, BoneSpear, CorpseBloom, BlackHarvest, Requiem
    }

    public enum HeroClass { Warrior, Sorcerer, Necromancer }
    public enum SkillSlot { RightMouse, Q, W, E }

    public static class ActiveSkills
    {
        public const int SlotCount = 4;

        public static string Key(SkillSlot slot) => slot == SkillSlot.RightMouse ? "RMB" : slot.ToString();

        public static string Name(ActiveSkill skill) => skill switch
        {
            ActiveSkill.VeilBurst => "Veil Burst",
            ActiveSkill.VeilStep => "Veil Step",
            ActiveSkill.Empty => "Empty",
            _ => ClassSkills.Get(skill).Name
        };
    }
}
