using UnityEngine;
using System.Collections.Generic;

namespace DarkRealms
{
    public sealed class GearAppearance : MonoBehaviour
    {
        [SerializeField] private MeshRenderer weapon, armor;
        [SerializeField] private MeshRenderer[] casterWeapons = System.Array.Empty<MeshRenderer>();
        [SerializeField] private GameObject[] bareHeads = System.Array.Empty<GameObject>();
        [SerializeField] private Transform shieldMount;
        [SerializeField] private GameObject[] starterArmorDetails = System.Array.Empty<GameObject>();
        [SerializeField] private GameObject[] veteranBody = System.Array.Empty<GameObject>();
        [SerializeField] private GameObject[] commonBody = System.Array.Empty<GameObject>();
        [SerializeField] private GameObject veteranCoat;
        [SerializeField] private GameObject veteranMantle;
        [SerializeField] private EquipmentModel veteranScale, veteranPlate;
        private HeroInventory inventory;
        private HeroProgression progression;
        private PaintTarget[] weapons;
        private PaintTarget plate;
        private EquipmentModel equippedWeaponModel, equippedArmorModel;
        private ItemDefinition shownWeapon, shownArmor;
        private EquipmentModel shownArmorTemplate;
        private readonly List<AccessoryMount> accessories = new();
        private readonly List<GameObject> warriorPadding = new();

        private sealed class AccessoryMount
        {
            public readonly EquipmentSlot Slot;
            public readonly Transform Parent;
            public readonly Vector3 Offset;
            private readonly GameObject[] starterParts;
            private ItemDefinition shown;
            private EquipmentModel model;

            public AccessoryMount(EquipmentSlot slot, Transform parent, Vector3 offset, params GameObject[] parts)
            {
                Slot = slot;
                Parent = parent;
                Offset = offset;
                starterParts = parts;
            }

            public void Refresh(ItemDefinition item)
            {
                if (shown == item)
                    return;
                model = ReplaceModel(model, item, Parent, Offset, Quaternion.identity);
                shown = item;
                foreach (var part in starterParts)
                    if (part)
                        part.SetActive(!model);
            }
        }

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

        public void ConfigureClassAppearance(GameObject knight, GameObject mage, GameObject necromancer,
            Transform guard, MeshRenderer staff, MeshRenderer sickle)
        {
            bareHeads = new[] { knight, mage, necromancer };
            casterWeapons = new[] { staff, sickle };
            shieldMount = guard;
        }

        public void ConfigureArmorDetails(GameObject[] details) => starterArmorDetails = details;
        public void ConfigureVeteranMantle(GameObject mantle) => veteranMantle = mantle;

        public void ConfigureVeteran(GameObject[] body, GameObject[] originals, GameObject coat,
            EquipmentModel scale, EquipmentModel plateModel)
        {
            veteranBody = body;
            commonBody = originals;
            veteranCoat = coat;
            veteranScale = scale;
            veteranPlate = plateModel;
        }

        private void Awake()
        {
            inventory = GetComponent<HeroInventory>();
            progression = GetComponent<HeroProgression>();
            weapons = new PaintTarget[casterWeapons.Length + 1];
            weapons[0] = new PaintTarget(weapon, bareHeads.Length == 0 ? weapon.transform : weapon.transform.parent);
            for (int i = 0; i < casterWeapons.Length; i++)
                weapons[i + 1] = new PaintTarget(casterWeapons[i], casterWeapons[i].transform.parent);
            plate = new PaintTarget(armor, armor.transform);
            var rig = armor.transform.parent;
            accessories.Add(new AccessoryMount(EquipmentSlot.Helmet, rig, new Vector3(0, 1.69f, .02f)));
            accessories.Add(new AccessoryMount(EquipmentSlot.Cloak, rig, new Vector3(0, 1.47f, -.29f)));
            if (shieldMount)
                accessories.Add(new AccessoryMount(EquipmentSlot.Shield, shieldMount, Vector3.zero));
            accessories.Add(new AccessoryMount(EquipmentSlot.Belt, rig, new Vector3(0, .89f, .05f)));
            accessories.Add(new AccessoryMount(EquipmentSlot.Amulet, rig, new Vector3(0, 1.31f, .39f)));
            foreach (Transform limb in rig)
            {
                if (limb.name == "Leg pivot")
                    accessories.Add(new AccessoryMount(EquipmentSlot.Boots, limb, new Vector3(0, -.62f, .05f),
                        limb.Find("Leather boot")?.gameObject, limb.Find("Boot toe seam")?.gameObject));
                if (limb.name == "Arm pivot")
                {
                    var padding = limb.Find("Warrior padded shoulder");
                    if (padding)
                        warriorPadding.Add(padding.gameObject);
                    accessories.Add(new AccessoryMount(EquipmentSlot.Shoulders, limb, Vector3.zero));
                    accessories.Add(new AccessoryMount(EquipmentSlot.Gloves, limb, new Vector3(0, -.39f, .09f)));
                    var ring = limb.localPosition.x < 0f ? EquipmentSlot.Ring : EquipmentSlot.SecondRing;
                    accessories.Add(new AccessoryMount(ring, limb, new Vector3(0, -.445f, .148f)));
                }
            }
            inventory.Changed += Refresh;
            progression.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            inventory.Changed -= Refresh;
            progression.Changed -= Refresh;
        }

        private void RefreshClass()
        {
            var helmet = inventory.Equipped(EquipmentSlot.Helmet)?.Definition;
            bool veteran = progression.Class == HeroClass.Warrior && veteranCoat;
            bool showPadding = !veteran && progression.Class == HeroClass.Warrior && inventory.Equipped(EquipmentSlot.Shoulders) == null &&
                inventory.Equipped(EquipmentSlot.Armor) == null;
            foreach (var padding in warriorPadding)
                padding.SetActive(showPadding);
            foreach (var part in veteranBody)
                part.SetActive(veteran && (part.name != "Veteran boots" || inventory.Equipped(EquipmentSlot.Boots) == null));
            foreach (var part in commonBody)
                part.SetActive(!veteran);
            if (veteranMantle)
                veteranMantle.SetActive(veteran && inventory.Equipped(EquipmentSlot.Cloak) == null &&
                    inventory.Equipped(EquipmentSlot.Shoulders) == null);
            if (veteranCoat)
            {
                veteranCoat.SetActive(veteran && !equippedArmorModel);
                armor.enabled = !veteran && !equippedArmorModel;
                foreach (var detail in starterArmorDetails)
                    detail.SetActive(!veteran && !equippedArmorModel);
            }
            for (int i = 0; i < bareHeads.Length; i++)
                bareHeads[i].SetActive((!helmet || !helmet.Model) && i == (int)progression.Class);
            for (int i = 0; i < weapons.Length; i++)
                weapons[i].Renderer.transform.parent.gameObject.SetActive(shownWeapon && !equippedWeaponModel &&
                    (i == (int)progression.Class || bareHeads.Length == 0));
        }

        private void Refresh()
        {
            var weaponItem = inventory.Equipped(EquipmentSlot.Weapon)?.Definition;
            var armorItem = inventory.Equipped(EquipmentSlot.Armor)?.Definition;
            var armorTemplate = armorItem ? armorItem.Model : null;
            if (armorItem && progression.Class == HeroClass.Warrior)
                armorTemplate = armorItem.Id switch
                {
                    "valenor_scale_coat" when veteranScale => veteranScale,
                    "crypt_ward_plate" when veteranPlate => veteranPlate,
                    _ => armorTemplate
                };
            var hand = weapon.transform.parent;
            if (weaponItem != shownWeapon)
            {
                equippedWeaponModel = ReplaceModel(equippedWeaponModel, weaponItem, hand.parent,
                    hand.localPosition, hand.localRotation);
                shownWeapon = weaponItem;
                if (!equippedWeaponModel)
                    foreach (var target in weapons)
                        Apply(target, weaponItem);
            }
            if (armorItem != shownArmor || armorTemplate != shownArmorTemplate)
            {
                equippedArmorModel = ReplaceModel(equippedArmorModel, armorItem, armor.transform.parent,
                    Vector3.zero, Quaternion.identity, armorTemplate);
                shownArmor = armorItem;
                shownArmorTemplate = armorTemplate;
                armor.enabled = !equippedArmorModel;
                foreach (var detail in starterArmorDetails)
                    detail.SetActive(!equippedArmorModel);
                if (!equippedArmorModel)
                    Apply(plate, armorItem);
            }
            foreach (var mount in accessories)
                mount.Refresh(inventory.Equipped(mount.Slot)?.Definition);
            RefreshClass();
        }

        private static EquipmentModel ReplaceModel(EquipmentModel current, ItemDefinition item,
            Transform mount, Vector3 position, Quaternion rotation, EquipmentModel template = null)
        {
            if (current)
            {
                current.gameObject.SetActive(false);
                Destroy(current.gameObject);
            }
            if (!item || !item.Model)
                return null;
            var model = Instantiate(template ? template : item.Model, mount, false);
            model.name = item.DisplayName;
            model.transform.SetLocalPositionAndRotation(position, rotation);
            model.Apply(item);
            return model;
        }

        private static void Apply(PaintTarget target, ItemDefinition item)
        {
            target.Renderer.sharedMaterial = item ? item.Material : target.Material;
            target.Shape.localScale = item ? Vector3.Scale(target.Size, item.VisualScale) : target.Size;
        }
    }
}
