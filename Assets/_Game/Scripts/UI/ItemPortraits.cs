using UnityEngine;
using UnityEngine.UIElements;
using Unity.Scripting.LifecycleManagement;

namespace DarkRealms
{
    [NoAutoStaticsCleanup]
    public static class ItemPortraits
    {
        private const float AtlasSize = 1254f;
        private const int StarterBlade = 19;
        private const int StarterArmor = 13;
        // Pixel bounds in the armory atlas, ordered left to right and top to bottom.
        // Tight rectangles keep narrow weapons tall in their inventory cells.
        private static readonly Rect[] regions =
        {
            new(100, 1009, 93, 233), new(346, 1007, 105, 243), new(583, 1007, 99, 241),
            new(830, 1007, 83, 233), new(1073, 1009, 81, 237),
            new(102, 764, 93, 235), new(328, 758, 113, 245), new(565, 760, 113, 243),
            new(812, 758, 119, 245), new(1067, 758, 105, 245),
            new(26, 515, 213, 237), new(272, 517, 219, 229), new(539, 513, 173, 235),
            new(774, 511, 185, 239), new(1003, 513, 221, 237),
            new(36, 259, 199, 245), new(284, 261, 195, 237), new(519, 261, 209, 243),
            new(764, 257, 207, 247), new(1077, 261, 83, 243),
            new(82, 11, 115, 239), new(274, 9, 215, 243), new(519, 7, 211, 245),
            new(802, 5, 131, 247), new(1003, 15, 225, 231)
        };
        private static readonly Sprite[] sprites = new Sprite[regions.Length];
        private static readonly Color[] gradeColors =
        {
            new(.86f, .87f, .88f), new(.82f, .92f, 1f), new(1f, .83f, .65f),
            new(.70f, 1f, .93f), new(1f, .93f, .68f)
        };
        private static Texture2D atlas;

        public static void Show(Image image, ItemDefinition item, EquipmentSlot slot)
        {
            if (item && item.Portrait)
            {
                image.sprite = null;
                image.image = item.Portrait;
                image.tintColor = Color.white;
                return;
            }
            image.image = null;
            if ((!item && slot != EquipmentSlot.Weapon) || (slot != EquipmentSlot.Weapon && slot != EquipmentSlot.Armor))
            {
                image.sprite = null;
                return;
            }
            int index = slot == EquipmentSlot.Weapon ? StarterBlade : StarterArmor;
            Color tint = Color.white;
            if (item)
            {
                var id = item.Id;
                if (!TryGetExpeditionPortrait(id, out index, out tint))
                {
                    index = id switch
                    {
                        "ravenwatch_arming_sword" => 0,
                        "fallen_watchman_cleaver" => 20,
                        "valenor_scale_coat" => 21,
                        "crypt_ward_plate" => 22,
                        "elara_elegy" => 23,
                        _ => slot == EquipmentSlot.Weapon ? StarterBlade : StarterArmor
                    };
                }
            }

            if (!atlas)
                atlas = Resources.Load<Texture2D>("Inventory/Ravenwatch Armory");
            if (atlas && !sprites[index])
            {
                var region = regions[index];
                var scale = new Vector2(atlas.width / AtlasSize, atlas.height / AtlasSize);
                var area = new Rect(Vector2.Scale(region.position, scale), Vector2.Scale(region.size, scale));
                sprites[index] = Sprite.Create(atlas, area, new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
            }
            image.sprite = sprites[index];
            image.tintColor = tint;
        }

        private static bool TryGetExpeditionPortrait(string id, out int index, out Color tint)
        {
            index = 0;
            tint = Color.white;
            if (string.IsNullOrEmpty(id) || !id.StartsWith("expedition_", System.StringComparison.Ordinal))
                return false;
            var parts = id.Split('_');
            if (parts.Length != 3 || !int.TryParse(parts[1], out int family) || family < 0 || family > 18 ||
                !int.TryParse(parts[2], out int grade) || grade < 0 || grade >= gradeColors.Length)
                return false;
            index = family;
            tint = gradeColors[grade];
            return true;
        }
    }
}
