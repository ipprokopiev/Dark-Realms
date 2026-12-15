using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;
using System.Linq;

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
        public WorldArea Area => seal.Area;
        public RavenwatchEnemy TreasureGuard => guards[0];
        private readonly HashSet<Vector2Int> visited = new();
        private readonly Dictionary<Vector2Int, Transform> models = new();
        private readonly List<(Vector2Int From, Vector2Int To, Transform Model)> passages = new();
        private readonly List<RavenwatchEnemy> hallEnemies = new();
        private Transform hallPopulation;
        private Transform buildParent;
        private WorldSite secretDoor, secretChest;
        private readonly List<Mesh> cutFloors = new();
        private bool passageOpen, chestOpened;
        public int MapRevision { get; private set; }
        public bool Visited(Vector2Int cell) => visited.Contains(cell);
        public int ExploredRooms => visited.Count;
        public int KnownRoomCount => Layout.Rooms.Count - (Visited(Layout.SecretRoom) ? 0 : 1);
        public int LivingEnemiesInHall(Vector3 position)
        {
            var cell = CellAt(position);
            return Layout.IsBattleHall(cell) && Visited(cell)
                ? hallEnemies.Count(enemy => enemy.Vitals.IsAlive && CellAt(enemy.transform.position) == cell)
                : -1;
        }
        public IEnumerable<WorldSite> SecretSites
        {
            get
            {
                if (secretDoor && secretDoor.gameObject.activeSelf && Visited(Layout.SecretEntrance))
                    yield return secretDoor;
                if (secretChest && secretChest.gameObject.activeSelf && Visited(Layout.SecretRoom))
                    yield return secretChest;
            }
        }
        public BossCombat Castellan => guards[1].GetComponent<BossCombat>();
        public int Remaining
        {
            get
            {
                int alive = 0;
                foreach (var guard in guards)
                    if (guard.isActiveAndEnabled && !guard.HasBeenDefeated && guard.Vitals.IsAlive)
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

        public void Prepare(int seed, DungeonDiscovery discovery = null)
        {
            if (Layout != null)
                return;
            Layout = DungeonLayout.Generate(seed, style);
            passageOpen = discovery?.passageOpen ?? false;
            chestOpened = discovery?.chestOpened ?? false;
            foreach (var room in discovery?.rooms ?? System.Array.Empty<Vector2Int>())
                if (Layout.Contains(room) && (room != Layout.SecretRoom || passageOpen))
                    visited.Add(room);
            visited.Add(Layout.Entrance);
            foreach (var cell in Layout.Rooms)
                BuildRoom(cell);

            BuildSecrets();
            RefreshFog();
            BakeNavigation();
            seal.transform.position = At(Layout.Vault) + Vector3.forward * 1.65f;
            seal.gameObject.SetActive(true);
            for (int i = 0; i < guards.Length; i++)
            {
                var room = i == 0 ? Layout.Rooms[2] : Layout.Vault;
                guards[i].transform.position = At(room) + new Vector3(.8f, .05f, .15f);
                guards[i].gameObject.SetActive(true);
            }
            RefreshGuardVisibility();
        }

        public Vector3 At(Vector2Int cell) => transform.position + DungeonLayout.Position(cell);

        internal void PopulateBattleHalls(IReadOnlyList<RavenwatchEnemy> templates, CombatEncounter encounter, LootRewards loot)
        {
            if (hallPopulation)
                return;
            hallPopulation = new GameObject("Battle hall enemies").transform;
            hallPopulation.SetParent(transform, false);
            hallPopulation.gameObject.SetActive(false);
            var available = loot.Rules.Where(reward => reward.Enemy && !reward.Enemy.GetComponent<BossCombat>())
                .GroupBy(LootRewards.EnemyKey).ToDictionary(group => group.Key, group => group.First().Enemy);
            for (int hall = 0; hall < Layout.BattleHalls.Count; hall++)
            {
                var room = Layout.BattleHalls[hall];
                string area = Area.ToString();
                var rule = (GameBalance.Settings.halls ?? System.Array.Empty<BalanceHall>())
                    .FirstOrDefault(entry => entry != null && entry.area == area && entry.index == hall);
                var lineup = new List<RavenwatchEnemy>();
                if (rule == null)
                {
                    for (int i = 0; i < BalanceProfile.DefaultHallCount(hall); i++)
                        lineup.Add(templates[(hall + i) % templates.Count]);
                }
                else
                {
                    foreach (var group in rule.enemies ?? System.Array.Empty<BalanceSpawn>())
                    {
                        if (group?.id == null || !available.TryGetValue(group.id, out var template))
                            continue;
                        int count = Mathf.Clamp(group.count, 0, BalanceProfile.HallCapacity - lineup.Count);
                        for (int i = 0; i < count; i++)
                            lineup.Add(template);
                    }
                }
                for (int i = 0; i < lineup.Count; i++)
                {
                    float angle = 2f * Mathf.PI * i / lineup.Count;
                    var offset = lineup.Count <= 7
                        ? new Vector3(Mathf.Cos(angle) * 3.2f, .05f, Mathf.Sin(angle) * 2.8f)
                        : new Vector3((i % 5 - 2) * 1.65f, .05f, (i / 5 - 2.5f) * 1.6f);
                    var target = At(room) + offset;
                    if (!NavMesh.SamplePosition(target, out var hit, .7f, NavMesh.AllAreas))
                        continue;
                    var original = lineup[i];
                    var enemy = Instantiate(original, hit.position, Quaternion.Euler(0, i * 57f, 0), hallPopulation);
                    enemy.name = original.name;
                    hallEnemies.Add(enemy);
                    encounter.RegisterDungeonEnemy(enemy);
                    loot.RegisterDungeonEnemy(enemy, original);
                }
            }
            hallPopulation.gameObject.SetActive(true);
            RefreshGuardVisibility();
        }

        internal DungeonDiscovery Record() => Layout == null ? null : new DungeonDiscovery
        {
            area = seal.Area, rooms = visited.ToArray(), passageOpen = passageOpen, chestOpened = chestOpened
        };

        internal bool Explore(Vector3 position)
        {
            RefreshGuardVisibility();
            var cell = CellAt(position);
            if (!Layout.Contains(cell) || (cell == Layout.SecretRoom && !passageOpen))
                return false;
            Vector3 offset = position - At(cell);
            Vector2 size = Layout.SizeOf(cell);
            if (Mathf.Abs(offset.x) > size.x * .5f || Mathf.Abs(offset.z) > size.y * .5f || !visited.Add(cell))
                return false;
            RefreshFog();
            return true;
        }

        private Vector2Int CellAt(Vector3 position)
        {
            var local = position - transform.position;
            return new Vector2Int(Mathf.RoundToInt(local.x / DungeonLayout.Spacing), Mathf.RoundToInt(local.z / DungeonLayout.Spacing));
        }

        public bool IsVisible(Vector3 position) => Layout != null && Visited(CellAt(position));

        internal bool OpenSecret(WorldSite site, PlayerMotor player)
        {
            if (site != secretDoor || passageOpen || !Visited(Layout.SecretEntrance))
                return false;
            passageOpen = true;
            secretDoor.gameObject.SetActive(false);
            var agents = guards.Concat(hallEnemies).Select(guard => guard.GetComponent<NavMeshAgent>())
                .Append(player.GetComponent<NavMeshAgent>())
                .Where(agent => agent.isActiveAndEnabled && agent.isOnNavMesh).ToArray();
            foreach (var agent in agents)
                agent.enabled = false;
            try
            {
                BakeNavigation();
            }
            finally
            {
                foreach (var agent in agents)
                    agent.enabled = true;
            }
            RefreshFog();
            return true;
        }

        internal bool ClaimSecret(WorldSite site, HeroInventory inventory, LootRewards loot, int seed, out bool empty)
        {
            empty = false;
            if (site != secretChest || chestOpened || !Visited(Layout.SecretRoom))
                return false;
            var item = loot.GenerateSecretReward(Area, TreasureGuard, seed);
            empty = item == null;
            if (!empty && !inventory.Store(item))
                return false;
            chestOpened = true;
            secretChest.gameObject.SetActive(false);
            return true;
        }

        public bool PassageVisible(Vector2Int a, Vector2Int b) =>
            (!Layout.IsSecretLink(a, b) || passageOpen) && (Visited(a) || Visited(b));

        private void RefreshFog()
        {
            foreach (var pair in models)
                SetVisible(pair.Value, Visited(pair.Key));
            foreach (var link in passages)
                SetVisible(link.Model, PassageVisible(link.From, link.To));
            SetVisible(seal.transform, Visited(Layout.Vault));
            RefreshGuardVisibility();
            MapRevision++;
        }

        private void RefreshGuardVisibility()
        {
            foreach (var guard in guards)
                guard.SetFogVisible(IsVisible(guard.transform.position));
            foreach (var enemy in hallEnemies)
                enemy.SetFogVisible(IsVisible(enemy.transform.position));
        }

        private static void SetVisible(Transform root, bool visible)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                renderer.forceRenderingOff = !visible;
            foreach (var light in root.GetComponentsInChildren<Light>(true))
                light.enabled = visible;
        }

        private void BakeNavigation()
        {
            var surface = GetComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << groundLayer) | 1;
            Physics.SyncTransforms();
            var previous = surface.navMeshData;
            surface.BuildNavMesh();
            if (previous)
                Destroy(previous);
        }

        public void ResetGuards()
        {
            if (Layout == null)
                return;
            foreach (var guard in guards.Concat(hallEnemies))
                if (guard.isActiveAndEnabled)
                    guard.ResetEnemy();
        }

        public void MarkCleared()
        {
            foreach (var guard in guards)
                if (guard.GetComponent<BossCombat>())
                    guard.gameObject.SetActive(false);
            seal.gameObject.SetActive(false);
        }

        private void BuildRoom(Vector2Int cell)
        {
            var room = new GameObject("Dungeon chamber").transform;
            room.SetParent(transform, false);
            models.Add(cell, room);
            buildParent = room;
            Vector3 center = DungeonLayout.Position(cell);
            Vector2 size = Layout.SizeOf(cell);
            float cut = Layout.CornerCut(cell);
            float opening = DungeonLayout.CorridorWidth;
            BuildFloor(center, size, cut);
            int tileCount = Layout.IsBattleHall(cell) ? 11 : cell == Layout.Vault ? 9 : 7;
            Vector2 pitch = size / tileCount;
            for (int x = -tileCount / 2; x <= tileCount / 2; x++)
            for (int z = -tileCount / 2; z <= tileCount / 2; z++)
            {
                var tile = new Vector3(x * pitch.x, .027f, z * pitch.y);
                if ((size.x * .5f - Mathf.Abs(tile.x) - pitch.x * .5f) +
                    (size.y * .5f - Mathf.Abs(tile.z) - pitch.y * .5f) < cut - .01f)
                    continue;
                var paving = (x * x + 3 * z * z + cell.x * cell.x + cell.y) % 13 == 0 ? trim : flagstone;
                Cube("Flagstone", center + tile, new Vector3(pitch.x - .06f, .048f, pitch.y - .06f), paving, -1);
            }

            foreach (var direction in Directions)
            {
                Vector3 normal = new(direction.x, 0, direction.y);
                Vector3 tangent = new(direction.y, 0, direction.x);
                bool open = Layout.Contains(cell + direction);
                float depth = Layout.Depth(cell, direction);
                float span = (direction.x != 0 ? size.y : size.x) - 2f * cut;
                Vector3 edge = center + normal * (depth * .5f) + Vector3.up * .74f;
                if (!open)
                    Wall(edge, tangent, span);
                else
                {
                    float flank = (span - opening) * .5f;
                    Wall(edge - tangent * ((opening + flank) * .5f), tangent, flank);
                    Wall(edge + tangent * ((opening + flank) * .5f), tangent, flank);
                    foreach (float hand in new[] { -1f, 1f })
                    {
                        Vector3 jamb = edge + hand * tangent * (opening * .5f + .11f);
                        Cube("Dressed doorway jamb", jamb, new Vector3(.26f, 1.47f, .26f), trim, -1);
                        Cube("Doorway impost", jamb + Vector3.up * .74f, new Vector3(.42f, .18f, .42f), flagstone, -1);
                    }
                    if (direction.x > 0 || direction.y > 0)
                    {
                        var passage = new GameObject("Dungeon passage").transform;
                        passage.SetParent(transform, false);
                        passages.Add((cell, cell + direction, passage));
                        buildParent = passage;
                        float neighborSide = Layout.Depth(cell + direction, direction);
                        Vector3 corridor = center + normal * (DungeonLayout.Spacing * .5f + (depth - neighborSide) * .25f);
                        float length = DungeonLayout.Spacing - (depth + neighborSide) * .5f + .28f;
                        Vector3 pavingSize = direction.x != 0 ? new Vector3(length, .36f, opening) : new Vector3(opening, .36f, length);
                        Cube("Passage", corridor + Vector3.down * .17f, pavingSize, floor, groundLayer);
                        for (int step = -1; step <= 1; step++)
                        {
                            Vector3 tread = corridor + normal * (step * length / 3f) + Vector3.up * .025f;
                            Vector3 treadSize = direction.x != 0
                                ? new Vector3(length / 3f - .04f, .035f, opening - .18f)
                                : new Vector3(opening - .18f, .035f, length / 3f - .04f);
                            Cube("Passage paving", tread, treadSize, flagstone, -1);
                        }
                        buildParent = room;
                    }
                }
            }

            DressChamber(center, size, cut, cell);
            if (Area is WorldArea.Crypt or WorldArea.Cellars or WorldArea.Ossuary)
            {
                AddActOneChamberDetails(center, size, cut, cell);
                ActOneAtmosphere.AddDust(room, center, size);
            }
            var light = new GameObject("Crypt lamp").AddComponent<Light>();
            light.transform.SetParent(room, false);
            light.transform.localPosition = center + new Vector3(-1.9f, 2f, -1.6f);
            light.type = LightType.Point;
            light.range = 9f;
            light.color = cell == Layout.Vault ? new Color(.41f, .85f, .78f) :
                style == 1 ? new Color(.48f, .74f, .94f) : style == 2 ? new Color(1f, .48f, .25f) : new Color(.91f, .66f, .36f);
            light.intensity = 5f;
        }

        private void BuildFloor(Vector3 center, Vector2 size, float cut)
        {
            var foundation = Cube("Crypt foundation", center + Vector3.down * .17f,
                new Vector3(size.x, .36f, size.y), floor, groundLayer);
            if (cut == 0f)
                return;
            foundation.GetComponent<MeshRenderer>().enabled = false;
            float x = size.x * .5f, z = size.y * .5f;
            var surface = new GameObject("Chamfered chamber floor");
            surface.transform.SetParent(buildParent, false);
            surface.transform.localPosition = center;
            var mesh = new Mesh { name = "Chamfered floor" };
            mesh.vertices = new[]
            {
                new Vector3(-x, .011f, -z + cut), new Vector3(-x, .011f, z - cut),
                new Vector3(-x + cut, .011f, z), new Vector3(x - cut, .011f, z),
                new Vector3(x, .011f, z - cut), new Vector3(x, .011f, -z + cut),
                new Vector3(x - cut, .011f, -z), new Vector3(-x + cut, .011f, -z)
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5, 0, 5, 6, 0, 6, 7 };
            mesh.RecalculateNormals();
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            surface.AddComponent<MeshRenderer>().sharedMaterial = floor;
            cutFloors.Add(mesh);
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                var middle = center + new Vector3(sx * (x - cut * .5f), .74f, sz * (z - cut * .5f));
                var wallSize = new Vector3(cut * Mathf.Sqrt(2) + .09f, 1.48f, .27f);
                var rotation = Quaternion.Euler(0, sx * sz * 45f, 0);
                Cube("Diagonal masonry", middle, wallSize, wall, 0).transform.localRotation = rotation;
                Cube("Diagonal coping", middle + Vector3.up * .74f,
                    new Vector3(wallSize.x, .13f, .34f), trim, -1).transform.localRotation = rotation;
            }
        }

        private void OnDestroy()
        {
            foreach (var mesh in cutFloors)
                Destroy(mesh);
        }

        private void BuildSecrets()
        {
            buildParent = models[Layout.SecretEntrance];
            var threshold = DungeonLayout.Position(Layout.SecretEntrance) +
                Vector3.forward * (Layout.SizeOf(Layout.SecretEntrance).y * .5f);
            secretDoor = CreateSecretSite("Loose masonry", threshold, SiteAction.SecretDoor);
            buildParent = secretDoor.transform;
            Cube("Sliding stone panel", new Vector3(0, .74f, 0),
                new Vector3(DungeonLayout.CorridorWidth, 1.48f, .36f), wall, 0);
            Cube("Loose stone latch", new Vector3(.65f, .74f, -.21f),
                new Vector3(.26f, .25f, .09f), trim, -1);
            secretDoor.gameObject.SetActive(!passageOpen);

            buildParent = models[Layout.SecretRoom];
            secretChest = CreateSecretSite("Hidden treasure chest", DungeonLayout.Position(Layout.SecretRoom) + Vector3.forward * 1.4f,
                SiteAction.SecretChest);
            buildParent = secretChest.transform;
            Cube("Chest body", Vector3.up * .28f, new Vector3(1.25f, .56f, .68f), wall, -1);
            Cube("Banded chest lid", Vector3.up * .62f, new Vector3(1.29f, .16f, .74f), trim, -1);
            Cube("Chest latch", new Vector3(0, .49f, -.37f), new Vector3(.20f, .23f, .072f), flagstone, -1);
            secretChest.gameObject.SetActive(!chestOpened);
        }

        private WorldSite CreateSecretSite(string label, Vector3 position, SiteAction action)
        {
            var node = new GameObject(label) { layer = LayerMask.NameToLayer("World Interaction") };
            node.transform.SetParent(buildParent, false);
            node.transform.localPosition = position;
            var collider = node.AddComponent<BoxCollider>();
            collider.center = Vector3.up * .65f;
            collider.size = new Vector3(1.3f, 1.3f, .75f);
            var site = node.AddComponent<WorldSite>();
            site.Configure(label, seal.Area, action, seal.Area);
            return site;
        }

        private void DressChamber(Vector3 center, Vector2 size, float cut, Vector2Int cell)
        {
            bool vault = cell == Layout.Vault;
            if (Layout.IsBattleHall(cell))
            {
                foreach (float hand in new[] { -1f, 1f })
                {
                    float x = hand * 4.55f;
                    Cube("Hall column foundation", center + new Vector3(x, .12f, 0),
                        new Vector3(.92f, .24f, .92f), trim, 0);
                    Cube("Hall column shaft", center + new Vector3(x, .96f, 0),
                        new Vector3(.59f, 1.65f, .59f), wall, 0);
                    Cube("Hall column capital", center + new Vector3(x, 1.82f, 0),
                        new Vector3(.86f, .19f, .86f), trim, -1);
                    Cube("Hall floor border", center + new Vector3(hand * 2f, .056f, 0),
                        new Vector3(.22f, .016f, 7.6f), trim, -1);
                }
            }
            float edgeX = size.x * .5f - .34f - cut * .5f;
            float edgeZ = size.y * .5f - .34f - cut * .5f;
            foreach (float x in new[] { -edgeX, edgeX })
            foreach (float z in new[] { -edgeZ, edgeZ })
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

            var lamp = center + new Vector3(-1.9f, 0, -1.6f);
            Cube("Lantern footing", lamp + Vector3.up * .135f, new Vector3(.45f, .27f, .45f), trim, -1);
            Cube("Lantern pedestal", lamp + Vector3.up * .48f, new Vector3(.24f, .66f, .24f), wall, -1);
            Cube("Lantern cage", lamp + Vector3.up * .86f, new Vector3(.28f, .26f, .28f), trim, -1);

            if (vault)
            {
                var relicDais = center + Vector3.forward * 1.65f;
                Cube("Reliquary mosaic border", relicDais + Vector3.up * .057f, new Vector3(2.6f, .02f, 2.35f), trim, -1);
                Cube("Reliquary mosaic center", relicDais + Vector3.up * .07f, new Vector3(2.28f, .02f, 2.03f), wall, -1);
            }
            else if (cell == Layout.Entrance)
            {
                for (int i = 0; i < 4; i++)
                    Cube("Threshold stone", center + new Vector3(0, .057f, -2.72f + i * .38f),
                        new Vector3(2.6f, .019f, .16f), trim, -1);
            }
            else
            {
                foreach (var direction in Directions)
                {
                    if (Layout.Contains(cell + direction))
                        continue;
                    var niche = center + new Vector3(direction.x, 0, direction.y) * (Layout.Depth(cell, direction) * .5f - .58f);
                    Vector3 furnishing = direction.x != 0 ? new Vector3(.76f, .46f, 1.57f) : new Vector3(1.57f, .46f, .76f);
                    Cube(style == 1 ? "Stone storage bench" : "Carved burial chest",
                        niche + Vector3.up * .23f, furnishing, wall, 0);
                    Cube("Carved stone lid", niche + Vector3.up * .51f,
                        new Vector3(furnishing.x + .12f, .12f, furnishing.z + .12f), trim, -1);
                    break;
                }
            }
        }

        private void AddActOneChamberDetails(Vector3 center, Vector2 size, float cut, Vector2Int cell)
        {
            if (Layout.IsBattleHall(cell) || cell == Layout.Vault)
            {
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * 45f;
                    var direction = Quaternion.Euler(0, angle, 0);
                    var tessera = Cube("Hall heraldic mosaic", center + direction * Vector3.forward * 1.38f + Vector3.up * .054f,
                        new Vector3(.33f, .013f, .53f), i % 2 == 0 ? trim : wall, -1);
                    tessera.transform.localRotation = direction;
                }
                return;
            }

            var corner = center + new Vector3(size.x * .5f - cut * .52f - .99f, 0,
                -size.y * .5f + cut * .52f + .94f);
            if (cell == Layout.SecretRoom)
            {
                Cube("Hidden hoard plinth", corner + Vector3.up * .16f, new Vector3(1.03f, .31f, .69f), wall, -1);
                for (int i = 0; i < 3; i++)
                    Cube("Weathered votive tablet", corner + new Vector3((i - 1) * .27f, .43f + .04f * i, .06f),
                        new Vector3(.18f, .22f + .08f * i, .12f), trim, -1).transform.localRotation = Quaternion.Euler(0, i * 19, 0);
            }
            else if (Area == WorldArea.Cellars)
            {
                Cube("Monastery shelf base", corner + Vector3.up * .12f, new Vector3(.84f, .24f, .46f), wall, -1);
                Cube("Monastery shelf top", corner + Vector3.up * .56f, new Vector3(.89f, .13f, .49f), trim, -1);
                for (int i = 0; i < 3; i++)
                    Cube("Wax-sealed monastery ledger", corner + new Vector3((i - 1) * .22f, .69f, 0),
                        new Vector3(.16f, .13f + i * .04f, .32f), i == 1 ? flagstone : wall, -1);
            }
            else if (Area == WorldArea.Ossuary)
            {
                Cube("Charred funeral bier", corner + Vector3.up * .17f, new Vector3(.73f, .31f, .94f), wall, -1);
                for (int i = 0; i < 4; i++)
                    Cube("Funeral offering", corner + new Vector3((i - 1.5f) * .15f, .36f, (i % 2 - .5f) * .32f),
                        new Vector3(.12f, .11f, .21f), i % 2 == 0 ? flagstone : trim, -1);
            }
            else
            {
                Cube("Watchstone shield rack", corner + Vector3.up * .31f, new Vector3(.81f, .57f, .18f), wall, -1);
                for (int i = 0; i < 2; i++)
                    Cube("Weathered raven shield", corner + new Vector3((i - .5f) * .34f, .44f, .12f),
                        new Vector3(.24f, .34f, .085f), trim, -1).transform.localRotation = Quaternion.Euler(-14, 0, i * 13 - 6);
            }
        }

        private void Wall(Vector3 edge, Vector3 tangent, float length)
        {
            Vector3 size = tangent.x != 0 ? new Vector3(length, 1.48f, .27f) : new Vector3(.27f, 1.48f, length);
            Cube("Crypt wall", edge, size, wall, 0);
            Cube("Coping", edge + Vector3.up * .71f, new Vector3(size.x + .06f, .13f, size.z + .06f), trim, -1);
            Cube("Wall plinth", edge - Vector3.up * .57f, new Vector3(size.x + .11f, .19f, size.z + .11f), trim, -1);
            int blocks = Mathf.Max(1, Mathf.RoundToInt(length / 1.15f));
            for (int index = 0; index < blocks; index++)
            {
                float span = length / blocks;
                var offset = tangent * (-length * .5f + (index + .5f) * span);
                Vector3 block = tangent.x != 0 ? new Vector3(span - .04f, .33f, .30f) : new Vector3(.30f, .33f, span - .04f);
                Cube("Raised ashlar course", edge + offset + Vector3.up * .29f, block, index % 4 == 0 ? trim : flagstone, -1);
            }
        }

        private GameObject Cube(string label, Vector3 center, Vector3 size, Material material, int layer)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = label;
            part.transform.SetParent(buildParent, false);
            part.transform.localPosition = center;
            part.transform.localScale = size;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (layer >= 0)
                part.layer = layer;
            else
                part.GetComponent<Collider>().enabled = false;
            return part;
        }
    }
}
