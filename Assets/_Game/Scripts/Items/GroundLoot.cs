using UnityEngine;

namespace DarkRealms
{
    public sealed class GroundLoot : MonoBehaviour
    {
        [SerializeField] private MeshRenderer gem;
        [SerializeField] private LineRenderer ring;
        [SerializeField] private GameObject bottle;
        [SerializeField] private MeshRenderer liquid;
        public ItemRoll Item { get; private set; }
        public PotionKind? Potion { get; private set; }
        public string DisplayName => Potion is { } kind ? Potions.Name(kind) : Item.DisplayName;

        public void Configure(MeshRenderer body, LineRenderer border)
        {
            gem = body;
            ring = border;
        }

        public void ConfigureBottle(GameObject model, MeshRenderer filledGlass)
        {
            bottle = model;
            liquid = filledGlass;
        }

        public void Assign(ItemRoll item, Material highlight)
        {
            Item = item;
            gem.sharedMaterial = highlight;
            ring.sharedMaterial = highlight;
            MaterialPropertyBlock tint = null;
            if (item.Rarity is ItemRarity.Legendary or ItemRarity.Set)
            {
                var color = CharacterSheet.RarityColor(item.Rarity);
                tint = new MaterialPropertyBlock();
                tint.SetColor("_BaseColor", color);
                tint.SetColor("_Color", color);
                tint.SetColor("_EmissionColor", color * 1.5f);
            }
            gem.SetPropertyBlock(tint);
            ring.SetPropertyBlock(tint);
            gameObject.SetActive(true);
        }

        public void AssignPotion(PotionKind kind, Material highlight)
        {
            Potion = kind;
            gem.gameObject.SetActive(false);
            liquid.sharedMaterial = highlight;
            ring.sharedMaterial = highlight;
            bottle.SetActive(true);
            gameObject.SetActive(true);
        }

        private void Update()
        {
            var visual = Potion.HasValue ? bottle.transform : gem.transform;
            visual.Rotate(Vector3.up, 85f * Time.deltaTime, Space.World);
        }
    }
}
