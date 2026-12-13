using UnityEngine;

namespace DarkRealms
{
    public sealed class GearAppearance : MonoBehaviour
    {
        [SerializeField] private MeshRenderer weapon, armor;
        [SerializeField] private MeshRenderer mantle;
        [SerializeField] private Material scholar, soulkeeper;
        private HeroInventory inventory;
        private HeroProgression progression;
        private Material mantleBase;
        private Material weaponBase, armorBase;
        private Vector3 weaponSize, armorSize;

        public void Configure(MeshRenderer blade, MeshRenderer breastplate)
        {
            weapon = blade;
            armor = breastplate;
        }

        public void ConfigureClassMantles(MeshRenderer cape, Material arcane, Material grave)
        {
            mantle = cape;
            scholar = arcane;
            soulkeeper = grave;
        }

        private void Awake()
        {
            inventory = GetComponent<HeroInventory>();
            progression = GetComponent<HeroProgression>();
            weaponBase = weapon.sharedMaterial;
            armorBase = armor.sharedMaterial;
            weaponSize = weapon.transform.localScale;
            armorSize = armor.transform.localScale;
            inventory.Changed += Refresh;
            mantleBase = mantle.sharedMaterial;
            progression.Changed += RefreshMantle;
        }

        private void OnDestroy()
        {
            inventory.Changed -= Refresh;
            progression.Changed -= RefreshMantle;
        }

        private void RefreshMantle() => mantle.sharedMaterial = progression.Class switch
        {
            HeroClass.Sorcerer => scholar,
            HeroClass.Necromancer => soulkeeper,
            _ => mantleBase
        };

        private void Refresh()
        {
            Apply(weapon, inventory.Equipped(EquipmentSlot.Weapon), weaponBase, weaponSize);
            Apply(armor, inventory.Equipped(EquipmentSlot.Armor), armorBase, armorSize);
        }

        private static void Apply(MeshRenderer renderer, ItemRoll item, Material baseline, Vector3 size)
        {
            var definition = item?.Definition;
            renderer.sharedMaterial = definition ? definition.Material : baseline;
            renderer.transform.localScale = definition ? Vector3.Scale(size, definition.VisualScale) : size;
        }
    }
}
