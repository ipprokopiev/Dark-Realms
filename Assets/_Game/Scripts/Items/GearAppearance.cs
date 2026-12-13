using UnityEngine;

namespace DarkRealms
{
    public sealed class GearAppearance : MonoBehaviour
    {
        [SerializeField] private MeshRenderer weapon, armor;
        [SerializeField] private MeshRenderer mantle;
        [SerializeField] private Material scholar, soulkeeper;
        [SerializeField] private MeshRenderer[] casterWeapons = System.Array.Empty<MeshRenderer>();
        [SerializeField] private GameObject[] classOutfits = System.Array.Empty<GameObject>();
        [SerializeField] private GameObject shield;
        private HeroInventory inventory;
        private HeroProgression progression;
        private Material mantleBase;
        private PaintTarget[] weapons;
        private PaintTarget plate;

        private readonly struct PaintTarget
        {
            public readonly MeshRenderer Renderer;
            public readonly Material Material;
            public readonly Transform Shape;
            public readonly Vector3 Size;

            public PaintTarget(MeshRenderer renderer, Transform shape)
            {
                Renderer = renderer;
                Material = renderer.sharedMaterial;
                Shape = shape;
                Size = shape.localScale;
            }
        }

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

        public void ConfigureClassOutfits(GameObject knight, GameObject mage, GameObject necromancer,
            GameObject guard, MeshRenderer staff, MeshRenderer sickle)
        {
            classOutfits = new[] { knight, mage, necromancer };
            casterWeapons = new[] { staff, sickle };
            shield = guard;
        }

        private void Awake()
        {
            inventory = GetComponent<HeroInventory>();
            progression = GetComponent<HeroProgression>();
            weapons = new PaintTarget[casterWeapons.Length + 1];
            weapons[0] = new PaintTarget(weapon, classOutfits.Length == 0 ? weapon.transform : weapon.transform.parent);
            for (int i = 0; i < casterWeapons.Length; i++)
                weapons[i + 1] = new PaintTarget(casterWeapons[i], casterWeapons[i].transform.parent);
            plate = new PaintTarget(armor, armor.transform);
            inventory.Changed += Refresh;
            mantleBase = mantle.sharedMaterial;
            progression.Changed += RefreshClass;
            RefreshClass();
        }

        private void OnDestroy()
        {
            inventory.Changed -= Refresh;
            progression.Changed -= RefreshClass;
        }

        private void RefreshClass()
        {
            mantle.sharedMaterial = progression.Class switch
            {
                HeroClass.Sorcerer => scholar,
                HeroClass.Necromancer => soulkeeper,
                _ => mantleBase
            };
            for (int i = 0; i < classOutfits.Length; i++)
                classOutfits[i].SetActive(i == (int)progression.Class);
            for (int i = 0; i < weapons.Length; i++)
                weapons[i].Renderer.transform.parent.gameObject.SetActive(i == (int)progression.Class || classOutfits.Length == 0);
            if (shield)
                shield.SetActive(progression.Class == HeroClass.Warrior);
        }

        private void Refresh()
        {
            var equipped = inventory.Equipped(EquipmentSlot.Weapon);
            foreach (var target in weapons)
                Apply(target, equipped);
            Apply(plate, inventory.Equipped(EquipmentSlot.Armor));
        }

        private static void Apply(PaintTarget target, ItemRoll item)
        {
            var definition = item?.Definition;
            target.Renderer.sharedMaterial = definition ? definition.Material : target.Material;
            target.Shape.localScale = definition ? Vector3.Scale(target.Size, definition.VisualScale) : target.Size;
        }
    }
}
