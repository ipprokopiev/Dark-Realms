using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace DarkRealms
{
    [RequireComponent(typeof(NavMeshSurface))]
    public sealed class CryptDungeon : MonoBehaviour
    {
        private static readonly Vector2Int[] Directions = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };
        [SerializeField] private Material floor, flagstone, wall, trim;
        [SerializeField] private WorldSite seal;
        [SerializeField] private RavenwatchEnemy[] guards;
        [SerializeField] private int groundLayer;
        [SerializeField] private int style;
        public DungeonLayout Layout { get; private set; }
        public BossCombat Castellan => guards[1].GetComponent<BossCombat>();
        public int Remaining
        {
            get
            {
                int alive = 0;
                foreach (var guard in guards)
                    if (guard.isActiveAndEnabled && guard.Vitals.IsAlive)
                        alive++;
                return alive;
            }
        }

        public void Configure(Material foundation, Material tiles, Material masonry, Material banding,
            WorldSite relic, RavenwatchEnemy[] guardians, int layer, int layoutStyle = 0)
        {
            floor = foundation;
            flagstone = tiles;
            wall = masonry;
            trim = banding;
            seal = relic;
            guards = guardians;
            groundLayer = layer;
            style = layoutStyle;
        }

        public void Prepare(int seed)
        {
            if (Layout != null)
                return;
            Layout = DungeonLayout.Generate(seed, style);
            foreach (var cell in Layout.Rooms)
                BuildRoom(cell);

            var surface = GetComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            seal.transform.position = At(Layout.Vault) + Vector3.forward * 1.65f;
            seal.gameObject.SetActive(true);
            for (int i = 0; i < guards.Length; i++)
            {
                var room = i == 0 ? Layout.Rooms[2] : Layout.Vault;
                guards[i].transform.position = At(room) + new Vector3(.8f, .05f, .15f);
                guards[i].gameObject.SetActive(true);
            }
        }

        public Vector3 At(Vector2Int cell) => transform.position + DungeonLayout.Position(cell);

        public void ResetGuards()
        {
            if (Layout == null)
                return;
            foreach (var guard in guards)
                if (guard.isActiveAndEnabled)
                    guard.ResetEnemy();
        }

        public void MarkCleared()
        {
            foreach (var guard in guards)
                guard.gameObject.SetActive(false);
            seal.gameObject.SetActive(false);
        }

        private void BuildRoom(Vector2Int cell)
        {
            Vector3 center = DungeonLayout.Position(cell);
            float side = Layout.SideOf(cell);
            float opening = DungeonLayout.CorridorWidth;
            Cube("Crypt foundation", center + Vector3.down * .17f, new Vector3(side, .36f, side), floor, groundLayer);
            for (int x = -2; x <= 2; x++)
            for (int z = -2; z <= 2; z++)
            {
                var tile = new Vector3(x * 1.11f, .027f, z * 1.11f);
                Cube("Flagstone", center + tile, new Vector3(1.05f, .048f, 1.05f), flagstone, -1);
            }

            foreach (var direction in Directions)
            {
                Vector3 normal = new(direction.x, 0, direction.y);
                Vector3 tangent = new(direction.y, 0, direction.x);
                bool open = Layout.Contains(cell + direction);
                Vector3 edge = center + normal * (side * .5f) + Vector3.up * .74f;
                if (!open)
                    Wall(edge, tangent, side);
                else
                {
                    float flank = (side - opening) * .5f;
                    Wall(edge - tangent * ((opening + flank) * .5f), tangent, flank);
                    Wall(edge + tangent * ((opening + flank) * .5f), tangent, flank);
                    if (direction.x > 0 || direction.y > 0)
                    {
                        float neighborSide = Layout.SideOf(cell + direction);
                        Vector3 corridor = center + normal * (DungeonLayout.Spacing * .5f + (side - neighborSide) * .25f);
                        float length = DungeonLayout.Spacing - (side + neighborSide) * .5f + .28f;
                        Vector3 size = direction.x != 0 ? new Vector3(length, .36f, opening) : new Vector3(opening, .36f, length);
                        Cube("Passage", corridor + Vector3.down * .17f, size, floor, groundLayer);
                    }
                }
            }

            DressChamber(center, side, cell == Layout.Vault);
            var light = new GameObject("Crypt lamp").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.localPosition = center + new Vector3(-1.9f, 2f, -1.6f);
            light.type = LightType.Point;
            light.range = 7f;
            light.color = cell == Layout.Vault ? new Color(.41f, .85f, .78f) :
                style == 1 ? new Color(.48f, .74f, .94f) : style == 2 ? new Color(1f, .48f, .25f) : new Color(.91f, .66f, .36f);
            light.intensity = 5f;
        }

        private void DressChamber(Vector3 center, float side, bool vault)
        {
            float edge = side * .5f - .34f;
            foreach (float x in new[] { -edge, edge })
            foreach (float z in new[] { -edge, edge })
            {
                var corner = center + new Vector3(x, 0, z);
                Cube("Carved corner base", corner + Vector3.up * .13f, new Vector3(.54f, .26f, .54f), trim, -1);
                Cube("Masonry pilaster", corner + Vector3.up * .85f, new Vector3(.36f, 1.48f, .36f), wall, -1);
                Cube("Corner capital", corner + Vector3.up * 1.58f, new Vector3(.54f, .17f, .54f), trim, -1);
                if (style == 2 || vault)
                    Cube("Carved pilaster inset", corner + new Vector3(0, .79f, -Mathf.Sign(z) * .19f),
                        new Vector3(.16f, .63f, .035f), flagstone, -1);
            }

            if (style == 1 || vault)
            {
                for (int step = -2; step <= 2; step++)
                {
                    Cube("Inlaid processional stones", center + new Vector3(-1.32f, .055f, step * .72f),
                        new Vector3(.17f, .012f, .56f), trim, -1);
                    Cube("Inlaid processional stones", center + new Vector3(1.32f, .055f, step * .72f),
                        new Vector3(.17f, .012f, .56f), trim, -1);
                }
            }
        }

        private void Wall(Vector3 edge, Vector3 tangent, float length)
        {
            Vector3 size = tangent.x != 0 ? new Vector3(length, 1.48f, .27f) : new Vector3(.27f, 1.48f, length);
            Cube("Crypt wall", edge, size, wall, 0);
            Cube("Coping", edge + Vector3.up * .71f, new Vector3(size.x + .06f, .13f, size.z + .06f), trim, -1);
        }

        private void Cube(string label, Vector3 center, Vector3 size, Material material, int layer)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = label;
            part.transform.SetParent(transform, false);
            part.transform.localPosition = center;
            part.transform.localScale = size;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (layer >= 0)
                part.layer = layer;
            else
                part.GetComponent<Collider>().enabled = false;
        }
    }
}
