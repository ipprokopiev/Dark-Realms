using UnityEngine;

namespace DarkRealms
{
    public sealed class ExpeditionItemCatalog : ScriptableObject
    {
        [SerializeField] private ItemDefinition[] items;
        public ItemDefinition[] Items => items;
        public void Configure(ItemDefinition[] entries) => items = entries;
    }
}
