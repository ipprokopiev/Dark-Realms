namespace DarkRealms
{
    public enum ActiveSkill { Empty, VeilBurst, VeilStep }
    public enum SkillSlot { RightMouse, Q, W, E }

    public static class ActiveSkills
    {
        public const int SlotCount = 4;

        public static string Key(SkillSlot slot) => slot == SkillSlot.RightMouse ? "RMB" : slot.ToString();

        public static string Name(ActiveSkill skill) => skill switch
        {
            ActiveSkill.VeilBurst => "Veil Burst",
            ActiveSkill.VeilStep => "Veil Step",
            _ => "Empty"
        };
    }
}
