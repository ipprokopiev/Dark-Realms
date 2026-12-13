using UnityEngine;

namespace DarkRealms
{
    public sealed class EquipmentModel : MonoBehaviour
    {
        [SerializeField] private MeshRenderer[] surfaces;
        [SerializeField] private GameObject[] tierDetails;

        public void Configure(MeshRenderer[] paintedSurfaces, GameObject[] details)
        {
            surfaces = paintedSurfaces;
            tierDetails = details;
        }

        public void Apply(ItemDefinition item)
        {
            foreach (var surface in surfaces)
                surface.sharedMaterial = item.Material;
            for (int i = 0; i < tierDetails.Length; i++)
                tierDetails[i].SetActive(i < item.ModelTier);
        }
    }
}
