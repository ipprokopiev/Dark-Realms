using UnityEngine;

namespace DarkRealms
{
    public sealed class GroundLoot : MonoBehaviour
    {
        [SerializeField] private MeshRenderer gem;
        [SerializeField] private LineRenderer ring;
        public ItemRoll Item { get; private set; }

        public void Configure(MeshRenderer body, LineRenderer border)
        {
            gem = body;
            ring = border;
        }

        public void Assign(ItemRoll item, Material highlight)
        {
            Item = item;
            gem.sharedMaterial = highlight;
            ring.sharedMaterial = highlight;
            gameObject.SetActive(true);
        }

        private void Update() => gem.transform.Rotate(Vector3.up, 85f * Time.deltaTime, Space.World);
    }
}
