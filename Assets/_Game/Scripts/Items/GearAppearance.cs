using UnityEngine;

namespace DarkRealms
{
    public sealed class GearAppearance : MonoBehaviour
    {
        [SerializeField] private MeshRenderer weapon, armor;
        private HeroInventory inventory;
        private Material weaponBase, armorBase;
        private Vector3 weaponSize, armorSize;

        public void Configure(MeshRenderer blade, MeshRenderer breastplate)
        {
            weapon = blade;
            armor = breastplate;
        }

        private void Awake()
        {
            inventory = GetComponent<HeroInventory>();
            weaponBase = weapon.sharedMaterial;
            armorBase = armor.sharedMaterial;
            weaponSize = weapon.transform.localScale;
            armorSize = armor.transform.localScale;
            inventory.Changed += Refresh;
        }

        private void OnDestroy() => inventory.Changed -= Refresh;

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
