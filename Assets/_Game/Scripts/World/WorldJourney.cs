using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkRealms
{
    [DefaultExecutionOrder(100)]
    public sealed partial class WorldJourney : MonoBehaviour
    {
        private static readonly string[] MerchantItemIds =
        {
            "ravenwatch_arming_sword", "fallen_watchman_cleaver", "ravenwatch_war_axe", "valenor_scale_coat", "crypt_ward_plate",
            "ravenwatch_trail_boots", "ravenwatch_iron_pauldrons", "ravenwatch_road_cloak", "ravenwatch_guard_helmet",
            "ravenwatch_watch_shield", "ravenwatch_lamellar_gloves", "valenor_travel_belt", "watchstone_amulet",
            "ember_signet", "frostglass_ring", "ravenwatch_hunting_bow"
        };
        [SerializeField] private PlayerMotor player;
        [SerializeField] private CinemachineCamera cameraRig;
        [SerializeField] private Transform campArrival, roadArrival, cryptArrival, cryptReturn, throneArrival;
        [SerializeField] private WatchstoneRoute watchstone;
        [SerializeField] private CombatEncounter encounter;
        [SerializeField] private LootRewards loot;
        [SerializeField] private CryptDungeon crypt;
        [SerializeField] private RavenwatchEnemy queen;
        [SerializeField] private WorldSite testimony, chest;
        [SerializeField] private LootTable royalReward;
        [SerializeField] private RavenwatchQuest quest;
        [SerializeField] private ItemDefinition[] items;
        [SerializeField] private WorldSite[] sites;
        [SerializeField] private ExpeditionRoute[] expeditions;
        [SerializeField] private Transform goldenDustArrival, desertArrival;
        [SerializeField] private RavenwatchEnemy[] desertPatrol;
        [SerializeField] private Transform kingsArrival;
        [SerializeField] private CryptDungeon kingsTomb;
        [SerializeField] private LootTable kingsTreasure;
        [SerializeField] private Transform labyrinthArrival, empireArrival;
        [SerializeField] private WorldSite[] soulCrystals;
        [SerializeField] private RavenwatchEnemy[] crystalGuards;
        [SerializeField] private RavenwatchEnemy devourer;
        [SerializeField] private WorldSite sarethRecords;
        public int SarethStage { get; private set; }
        public bool InSareth => Area is WorldArea.GoldenDust or WorldArea.EndlessDesert or WorldArea.EternalKings
            or WorldArea.CrystalLabyrinth or WorldArea.BuriedEmpire;
        public string SarethObjective => SarethStage switch
        {
            0 => "Speak to the expedition archivist in Golden Dust.",
            1 => "Defeat the desert patrol and read the buried inscription.",
            2 => "Bring the inscription back to the archivist.",
            3 => "Enter the Tombs of the Eternal Kings, defeat their keeper and recover the royal treasure.",
            4 => "Enter the Crystal Labyrinth from the eastern desert and attune the Echo Crystal.",
            5 => "Defeat the guardian and attune the Memory Crystal.",
            6 => "Defeat the guardian and attune the Sovereign Crystal.",
            7 => "Enter the Buried Empire and defeat the Devourer of Souls.",
            8 => "Read the imperial records beyond the Devourer's arena.",
            _ => "Act II complete. The records reveal what the gods did to Sareth."
        };

        public void ConfigureSareth(Transform city, Transform desert, RavenwatchEnemy[] patrol, WorldSite[] passages)
        {
            goldenDustArrival = city;
            desertArrival = desert;
            desertPatrol = patrol;
            sites = sites.Concat(passages).ToArray();
        }
        public void ConfigureKingsTomb(Transform arrival, CryptDungeon dungeon, LootTable reward, WorldSite[] passages)
        {
            kingsArrival = arrival;
            kingsTomb = dungeon;
            kingsTreasure = reward;
            sites = sites.Concat(passages).ToArray();
            items = items.Concat(reward.Items).Distinct().ToArray();
        }

        public void ConfigureSarethFinale(Transform labyrinth, Transform empire, WorldSite[] crystals,
            RavenwatchEnemy[] guardians, RavenwatchEnemy boss, WorldSite records, WorldSite[] passages)
        {
            labyrinthArrival = labyrinth;
            empireArrival = empire;
            soulCrystals = crystals;
            crystalGuards = guardians;
            devourer = boss;
            sarethRecords = records;
            sites = sites.Concat(passages).Append(records).Concat(crystals).ToArray();
        }
        private HeroInventory inventory;
        private HeroProgression progression;
        private PlayerCombat combat;
        private CampaignSaveStore store;
        private bool dirty;
        private bool resettingActs;
        internal const float CemeterySight = 12f;
        private GameObject cemeteryShroud;
        private Material cemeteryShroudMaterial;
        internal bool InSight(Vector3 point) => Area != WorldArea.Cemetery ||
            CombatTargeting.InRange(player.transform.position, point, CemeterySight);
        public bool CanResetActProgress => GameBalance.Settings.showActReset && store != null && !resettingActs;
        private readonly Dictionary<WorldArea, DungeonDiscovery> discoveries = new();
        private float saveAfter, noticeUntil, previousTimeScale;
        public WorldArea Area { get; private set; }
        public QuestStage Stage { get; private set; }
        public RavenwatchQuest Quest => quest;
        public CryptDungeon Crypt => crypt;
        public int Seed { get; private set; }
        public IReadOnlyList<WorldSite> MapSites => sites;
        public IEnumerable<WorldSite> InteractableSites
        {
            get
            {
                foreach (var site in sites)
                    yield return site;
                if (VisibleDungeon)
                    foreach (var site in VisibleDungeon.SecretSites)
                        yield return site;
            }
        }
        public string Notice { get; private set; }
        public bool Talking { get; private set; }
        public WorldSite Merchant { get; private set; }
        internal IReadOnlyList<ItemRoll> MerchantEquipment { get; private set; }
        public bool ReadingTestimony { get; private set; }
        public SoulDecision Decision { get; private set; }
        public bool RoyalRewardClaimed { get; private set; }
        public int MissionFlags { get; private set; }
        public bool MissionDone(int index) => (MissionFlags & (1 << index)) != 0;
        public ExpeditionRoute Expedition => RouteFor(Area);
        public CryptDungeon VisibleDungeon => Area == WorldArea.Crypt ? crypt : Area == WorldArea.EternalKings ? kingsTomb :
            Expedition is { } route && Area == route.Interior ? route.Dungeon : null;
        public BossCombat ActiveBoss => Area switch
        {
            WorldArea.Crypt => crypt.Castellan,
            WorldArea.Throne => queen.GetComponent<BossCombat>(),
            WorldArea.BuriedEmpire => devourer.GetComponent<BossCombat>(),
            _ => VisibleDungeon ? VisibleDungeon.Castellan : null
        };

        public void Configure(PlayerMotor actor, CinemachineCamera rig, Transform camp, Transform road,
            Transform cryptEntrance, Transform returnFromCrypt, WatchstoneRoute route, CombatEncounter battle,
            LootRewards rewards, CryptDungeon dungeon, RavenwatchQuest mission, ItemDefinition[] catalog,
            WorldSite[] markers, Transform throne, RavenwatchEnemy finalBoss, WorldSite finalRecord,
            WorldSite royalChest, LootTable reward)
        {
            player = actor;
            cameraRig = rig;
            campArrival = camp;
            roadArrival = road;
            cryptArrival = cryptEntrance;
            cryptReturn = returnFromCrypt;
            watchstone = route;
            encounter = battle;
            loot = rewards;
            crypt = dungeon;
            quest = mission;
            items = catalog;
            sites = markers;
            throneArrival = throne;
            queen = finalBoss;
            testimony = finalRecord;
            chest = royalChest;
            royalReward = reward;
        }

        public void ConfigureExpeditions(ExpeditionRoute[] routes) => expeditions = routes;

        private void Awake() => GameBalance.Reload(items);

        internal event Action<bool> CampaignReady;

        private void Start()
        {
            ActOneAtmosphere.AddOutdoors();
            inventory = player.GetComponent<HeroInventory>();
            progression = player.GetComponent<HeroProgression>();
            combat = player.GetComponent<PlayerCombat>();
            MerchantEquipment = MerchantItemIds.Select(id => Array.Find(items, item => item.Id == id))
                .Where(item => item).Select(item => new ItemRoll(item, ItemRarity.Common, null, default)).ToArray();
            queen.GetComponent<CombatVitals>().Died += QueenDefeated;
            if (devourer)
                devourer.GetComponent<CombatVitals>().Died += DevourerDefeated;
            string directory = Environment.GetEnvironmentVariable("DARK_REALMS_SAVE_DIR");
            store = new CampaignSaveStore(string.IsNullOrEmpty(directory) ? Application.persistentDataPath : directory);
            var save = store.Load();
            Seed = save?.seed ?? new System.Random().Next();
            if (save == null)
                Arrive(WorldArea.Camp, campArrival);
            else
            {
                progression.Restore(save);
                inventory.Restore(save.items, items);
                inventory.RestorePotions(save.lifePotions, save.manaPotions);
                inventory.RestoreGold(save.gold);
                Stage = save.quest;
                Decision = Enum.IsDefined(typeof(SoulDecision), save.decision) ? save.decision : SoulDecision.None;
                RoyalRewardClaimed = save.royalRewardClaimed;
                MissionFlags = save.expeditionMissions & 511;
                SarethStage = Mathf.Clamp(save.sarethStage, 0, 9);
                if (devourer && SarethStage >= 8)
                    devourer.gameObject.SetActive(false);
                foreach (var discovery in save.discoveries ?? System.Array.Empty<DungeonDiscovery>())
                    if (discovery != null)
                        discoveries[discovery.area] = discovery;
                if (Stage >= QuestStage.ReadTestimony)
                    queen.gameObject.SetActive(false);
                var area = IsUnlocked(save.area) ? save.area : WorldArea.Camp;
                if (!Arrive(area, Arrival(area)))
                    Arrive(WorldArea.Camp, campArrival);
                combat.Vitals.Restore();
            }
            if (sarethRecords)
                sarethRecords.gameObject.SetActive(SarethStage >= 8);
            progression.Changed += MarkDirty;
            inventory.Changed += MarkDirty;
            CampaignReady?.Invoke(save != null);
            Debug.Log($"Ravenwatch: world checkpoint ready ({Area}).", this);
        }

        private void OnDestroy()
        {
            if (cemeteryShroudMaterial)
                Destroy(cemeteryShroudMaterial);
            CloseDialogue();
            if (progression)
                progression.Changed -= MarkDirty;
            if (inventory)
                inventory.Changed -= MarkDirty;
            if (queen)
                queen.GetComponent<CombatVitals>().Died -= QueenDefeated;
            if (devourer)
                devourer.GetComponent<CombatVitals>().Died -= DevourerDefeated;
        }

        private void OnApplicationQuit()
        {
            if (dirty)
                SaveNow();
        }

        private void Update()
        {
            if (resettingActs)
                return;
            UpdateCemeteryShroud();
            if (VisibleDungeon is { } dungeon && dungeon.Explore(player.transform.position))
                SaveDiscovery(dungeon);
            for (int i = 0; i < expeditions.Length; i++)
                if (Area == expeditions[i].Exterior && expeditions[i].PatrolCleared)
                    CompleteMission(i * ExpeditionMissions.ExpeditionSize + 1, 45);
            if (Area == WorldArea.Outskirts && Stage == QuestStage.ClearWatchstone && watchstone.Reached && encounter.Remaining == 0)
            {
                Advance(QuestStage.ExploreCrypt);
                Notify("The Watchstone opens the crypt.");
            }
            if (dirty && Time.unscaledTime >= saveAfter)
                SaveNow();
            if (Time.unscaledTime >= noticeUntil)
                Notice = null;
        }

        public bool IsSiteVisible(WorldSite site) => site && site.Area == Area &&
            InSight(site.transform.position) &&
            (!VisibleDungeon || VisibleDungeon.IsVisible(site.transform.position));

        private void UpdateCemeteryShroud()
        {
            if (Area != WorldArea.Cemetery)
            {
                if (cemeteryShroud)
                    cemeteryShroud.SetActive(false);
                return;
            }
            var camera = Camera.main;
            if (!camera)
                return;
            if (!cemeteryShroud)
            {
                var shader = Resources.Load<Shader>("Cemetery Shroud");
                if (!shader)
                    return;
                cemeteryShroudMaterial = new Material(shader);
                cemeteryShroud = GameObject.CreatePrimitive(PrimitiveType.Quad);
                cemeteryShroud.name = "Cemetery fog of war";
                cemeteryShroud.transform.SetParent(transform, false);
                cemeteryShroud.GetComponent<Collider>().enabled = false;
                var renderer = cemeteryShroud.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = cemeteryShroudMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                cemeteryShroud.transform.rotation = Quaternion.Euler(90, 0, 0);
                cemeteryShroud.transform.localScale = Vector3.one * 115f;
            }
            cemeteryShroud.SetActive(true);
            var hero = player.transform.position;
            cemeteryShroud.transform.position = hero + Vector3.up * 5.2f;
            var direction = camera.transform.forward;
            var slope = direction / Mathf.Max(.1f, -direction.y);
            cemeteryShroudMaterial.SetVector("_Hero", new Vector4(hero.x, hero.y, hero.z, CemeterySight));
            cemeteryShroudMaterial.SetVector("_Slope", slope);
        }

        public bool InReach(WorldSite site) => IsSiteVisible(site) &&
            CombatTargeting.InRange(player.transform.position, site.transform.position, 2f);

        public bool Interact(WorldSite site)
        {
            if (!combat.Vitals.IsAlive || !InReach(site))
                return false;
            switch (site.Action)
            {
                case SiteAction.AttuneSoulCrystal:
                    int crystal = Array.IndexOf(soulCrystals, site);
                    if (crystal < 0 || SarethStage != 4 + crystal)
                    {
                        Notify(SarethObjective);
                        return false;
                    }
                    if (crystalGuards[crystal].GetComponent<CombatVitals>().IsAlive)
                    {
                        Notify("Defeat the guardian before attuning this crystal.");
                        return false;
                    }
                    SarethStage++;
                    MarkDirty();
                    Notify(SarethObjective);
                    return true;
                case SiteAction.ReadSarethRecords:
                    if (SarethStage != 8 || site != sarethRecords)
                        return false;
                    SarethStage = 9;
                    progression.GrantExperience(350);
                    MarkDirty();
                    Notify("The records show that the gods destroyed Sareth when its people tried to escape their rule.");
                    return true;
                case SiteAction.ClaimKingsTreasure:
                    if (SarethStage != 3 || !kingsTomb || kingsTomb.Area != Area)
                        return false;
                    if (kingsTomb.Castellan.Vitals.IsAlive)
                    {
                        Notify("Defeat the keeper before opening the royal sarcophagus.");
                        return false;
                    }
                    var treasure = kingsTreasure.Generate(new System.Random(Seed ^ 0x4B19));
                    if (!inventory.Store(treasure))
                    {
                        Notify("Make room in your inventory.");
                        return false;
                    }
                    SarethStage = 4;
                    kingsTomb.MarkCleared();
                    progression.GrantExperience(220);
                    MarkDirty();
                    Notify($"Recovered {treasure.DisplayName}. The royal seal opens the Crystal Labyrinth.");
                    return true;
                case SiteAction.SarethContact:
                    if (SarethStage == 0)
                    {
                        SarethStage = 1;
                        MarkDirty();
                        Notify("The archivist needs a rubbing of the buried inscription.");
                    }
                    else if (SarethStage == 2)
                    {
                        SarethStage = 3;
                        progression.GrantExperience(160);
                        MarkDirty();
                        Notify("The names describe the Devourer. The inscription reveals a way into the Tombs of the Eternal Kings.");
                    }
                    else
                        Notify(SarethObjective);
                    return true;
                case SiteAction.SarethInscription:
                    if (SarethStage != 1)
                        return false;
                    if (desertPatrol.Any(enemy => !enemy.HasBeenDefeated))
                    {
                        Notify("Defeat the desert patrol before examining the inscription.");
                        return true;
                    }
                    SarethStage = 2;
                    MarkDirty();
                    Notify("A single voice is carved beneath a thousand names. Return to Golden Dust.");
                    return true;
                case SiteAction.SecretDoor:
                    if (!VisibleDungeon || !VisibleDungeon.OpenSecret(site, player))
                        return false;
                    SaveDiscovery(VisibleDungeon);
                    Notify("A hidden passage opens.");
                    return true;
                case SiteAction.SecretChest:
                    if (!VisibleDungeon || !VisibleDungeon.ClaimSecret(site, inventory, loot, Seed ^ ((int)Area * 713), out bool empty))
                    {
                        Notify("Make room in your inventory.");
                        return false;
                    }
                    SaveDiscovery(VisibleDungeon);
                    Notify(empty ? "The hidden chest is empty." : "Recovered the hidden treasure.");
                    return true;
                case SiteAction.Talk:
                    if (MissionDone(3) && MissionDone(7))
                        CompleteMission(ExpeditionMissions.Debrief, 150);
                    OpenDialogue(false);
                    return true;
                case SiteAction.Trade:
                    OpenDialogue(false, site);
                    return true;
                case SiteAction.Travel:
                    return Travel(site.Destination);
                case SiteAction.ClaimSeal:
                    if (Stage != QuestStage.ExploreCrypt)
                        return false;
                    if (crypt.Remaining > 0)
                    {
                        Notify("Defeat the crypt guardians first.");
                        return false;
                    }
                    Advance(QuestStage.ReturnSeal);
                    crypt.MarkCleared();
                    Notify("Ravenwatch Seal recovered.");
                    return true;
                case SiteAction.Testimony:
                    if (Stage < QuestStage.ReadTestimony)
                        return false;
                    OpenDialogue(true);
                    return true;
                case SiteAction.ClaimRegalia:
                    return ClaimRoyalReward();
                case SiteAction.BreakWard:
                    var boss = ActiveBoss;
                    if (!boss || !boss.BreakWard(site))
                        return false;
                    Notify(boss.WardsRemaining > 0 ? "Soul Ward released." : "Elara's protection falls.");
                    return true;
                case SiteAction.ExpeditionRelic:
                    int index = System.Array.FindIndex(expeditions, route => route.Relic == site);
                    if (index < 0 || expeditions[index].Dungeon.Remaining != 0)
                    {
                        Notify("Defeat the guardians before claiming the relic.");
                        return false;
                    }
                    CompleteMission(index * ExpeditionMissions.ExpeditionSize + 3, 110);
                    expeditions[index].Dungeon.MarkCleared();
                    return true;
                default:
                    return false;
            }
        }

        public bool Travel(WorldArea area)
        {
            if (!IsUnlocked(area))
            {
                Notify(area == WorldArea.CrystalLabyrinth ? "Recover the royal treasure to open the Crystal Labyrinth." :
                    area == WorldArea.BuriedEmpire ? "Attune all three soul crystals to open the Buried Empire." :
                    area == WorldArea.EternalKings ? "Bring the inscription to the archivist to open the kings' tombs." :
                    area == WorldArea.GoldenDust ? "Finish Elara's testimony before travelling to Sareth." :
                    area == WorldArea.EndlessDesert ? "Speak to the expedition archivist first." :
                    area == WorldArea.Throne ? "Bring Kael the Ravenwatch Seal first." :
                    RouteFor(area) != null ? "Speak to Kael and clear the patrol to open the passage." :
                    "The crypt is sealed. Follow Kael's orders at the Watchstone.");
                return false;
            }
            var arrival = Area == WorldArea.Crypt && area == WorldArea.Outskirts ? cryptReturn : Arrival(area);
            if (!Arrive(area, arrival))
                return false;
            int expedition = System.Array.FindIndex(expeditions, route => route.Contains(area));
            if (expedition >= 0)
                CompleteMission(expedition * ExpeditionMissions.ExpeditionSize + (area == expeditions[expedition].Exterior ? 0 : 2), 25);
            MarkDirty();
            return true;
        }

        private bool IsUnlocked(WorldArea area) => area switch
        {
            WorldArea.Crypt => Stage >= QuestStage.ExploreCrypt,
            WorldArea.Throne => Stage >= QuestStage.ConfrontQueen,
            WorldArea.GoldenDust => goldenDustArrival && Stage == QuestStage.Finale,
            WorldArea.EndlessDesert => desertArrival && Stage == QuestStage.Finale && SarethStage >= 1,
            WorldArea.EternalKings => kingsArrival && Stage == QuestStage.Finale && SarethStage >= 3,
            WorldArea.CrystalLabyrinth => labyrinthArrival && Stage == QuestStage.Finale && SarethStage >= 4,
            WorldArea.BuriedEmpire => empireArrival && Stage == QuestStage.Finale && SarethStage >= 7,
            _ => IsExpeditionUnlocked(area)
        };

        private bool IsExpeditionUnlocked(WorldArea area)
        {
            int index = System.Array.FindIndex(expeditions, route => route.Contains(area));
            return index < 0 || (Stage >= QuestStage.ClearWatchstone &&
                (area == expeditions[index].Exterior || MissionDone(index * ExpeditionMissions.ExpeditionSize + 1)));
        }

        private bool Arrive(WorldArea area, Transform arrival)
        {
            if (area == WorldArea.Crypt)
            {
                crypt.Prepare(Seed, discoveries.TryGetValue(area, out var savedCrypt) ? savedCrypt : null);
                crypt.PopulateBattleHalls(HallTemplates(area), encounter, loot);
                if (Stage >= QuestStage.ReturnSeal)
                    crypt.MarkCleared();
            }
            if (area == WorldArea.Throne)
            {
                testimony.gameObject.SetActive(Stage >= QuestStage.ReadTestimony);
                chest.gameObject.SetActive(Stage >= QuestStage.ReadTestimony && !RoyalRewardClaimed);
            }
            if (area == WorldArea.EternalKings)
            {
                kingsTomb.Prepare(Seed ^ 0x4B19, discoveries.TryGetValue(area, out var savedTomb) ? savedTomb : null);
                kingsTomb.PopulateBattleHalls(HallTemplates(area), encounter, loot);
                if (SarethStage >= 4)
                    kingsTomb.MarkCleared();
            }
            for (int i = 0; i < expeditions.Length; i++)
            {
                var route = expeditions[i];
                if (area != route.Interior)
                    continue;
                route.Dungeon.Prepare(Seed ^ (11321 * (i + 1)), discoveries.TryGetValue(area, out var savedDungeon) ? savedDungeon : null);
                route.Dungeon.PopulateBattleHalls(HallTemplates(area), encounter, loot);
                if (MissionDone(i * ExpeditionMissions.ExpeditionSize + 3))
                    route.Dungeon.MarkCleared();
            }
            Vector3 previous = player.transform.position;
            if (!player.ChangeCheckpoint(arrival.position))
            {
                Debug.LogError($"Ravenwatch: checkpoint for {area} is outside the NavMesh.", this);
                return false;
            }
            combat.CancelAttack();
            combat.ResetCounter();
            cameraRig.OnTargetObjectWarped(player.transform, player.transform.position - previous);
            Area = area;
            return true;
        }

        public void ConfirmDialogue()
        {
            if (!Talking || Merchant)
                return;
            if (ReadingTestimony && Stage == QuestStage.ReadTestimony)
            {
                Resolve(SoulDecision.Release);
                return;
            }
            if (Stage == QuestStage.MeetKael)
                Advance(QuestStage.ClearWatchstone);
            else if (Stage == QuestStage.ReturnSeal)
            {
                Advance(QuestStage.ConfrontQueen);
                progression.GrantExperience(quest.RewardExperience);
                combat.Vitals.Restore();
                Notify($"Royal passage opened  ·  +{quest.RewardExperience} XP");
            }
            CloseDialogue();
        }

        public void CloseDialogue()
        {
            if (!Talking)
                return;
            Talking = false;
            Merchant = null;
            ReadingTestimony = false;
            Time.timeScale = previousTimeScale;
        }

        public void RestartArea()
        {
            combat.RecoverAtCheckpoint();
            if (Area == WorldArea.Outskirts)
            {
                encounter.ResetEnemies();
                watchstone.ResetDiscovery();
            }
            else if (Area == WorldArea.Crypt)
                crypt.ResetGuards();
            else if (Area == WorldArea.EternalKings)
                kingsTomb.ResetGuards();
            else if (Area == WorldArea.CrystalLabyrinth)
                foreach (var guard in crystalGuards)
                    guard.ResetEnemy();
            else if (Area == WorldArea.BuriedEmpire && SarethStage == 7)
                devourer.ResetEnemy();
            else if (Area == WorldArea.Throne && Stage == QuestStage.ConfrontQueen)
                queen.ResetEnemy();
            else if (Area == WorldArea.EndlessDesert)
                foreach (var enemy in desertPatrol)
                    enemy.ResetEnemy();
            else if (Expedition is { } route)
            {
                if (Area == route.Interior)
                    route.Dungeon.ResetGuards();
                else
                    foreach (var patrol in route.Patrol)
                        patrol.ResetEnemy();
            }
            loot.Clear();
        }

        private Transform Arrival(WorldArea area) => area switch
        {
            WorldArea.Crypt => cryptArrival,
            WorldArea.Throne => throneArrival,
            WorldArea.Outskirts => roadArrival,
            WorldArea.GoldenDust => goldenDustArrival,
            WorldArea.EndlessDesert => desertArrival,
            WorldArea.EternalKings => kingsArrival,
            WorldArea.CrystalLabyrinth => labyrinthArrival,
            WorldArea.BuriedEmpire => empireArrival,
            _ => RouteFor(area) is { } route ? (area == route.Exterior ? route.ExteriorArrival : route.InteriorArrival) : campArrival
        };

        public IReadOnlyList<RavenwatchEnemy> HallTemplates(WorldArea area) =>
            area == WorldArea.EternalKings ? desertPatrol : RouteFor(area)?.Patrol ?? encounter.Guardians;

        private ExpeditionRoute RouteFor(WorldArea area) => System.Array.Find(expeditions, route => route.Contains(area));

        private void CompleteMission(int index, int experience)
        {
            if (MissionDone(index))
                return;
            MissionFlags |= 1 << index;
            progression.GrantExperience(experience);
            MarkDirty();
            Notify($"{ExpeditionMissions.Titles[index]} complete · +{experience} XP");
        }

        public void PreserveSouls()
        {
            if (Talking && ReadingTestimony && Stage == QuestStage.ReadTestimony)
                Resolve(SoulDecision.Preserve);
        }

        private bool CanTrade => Talking && Merchant && InReach(Merchant) && combat.Vitals.IsAlive;

        public bool SellToMerchant(ItemRoll item) => CanTrade && inventory.Sell(item);

        internal PurchaseResult BuyFromMerchant(ItemRoll offer) => CanTrade && MerchantEquipment.Contains(offer)
            ? inventory.Buy(offer) : PurchaseResult.Unavailable;

        internal PurchaseResult BuyFromMerchant(PotionKind kind) =>
            CanTrade ? inventory.Buy(kind) : PurchaseResult.Unavailable;

        private void OpenDialogue(bool reading, WorldSite merchant = null)
        {
            if (Talking)
                return;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            ReadingTestimony = reading;
            Merchant = merchant;
            Talking = true;
        }

        private void Resolve(SoulDecision decision)
        {
            Decision = decision;
            Advance(QuestStage.Finale);
            Notify("ACT I COMPLETE  ·  THE FORGOTTEN LANDS");
        }

        private void DevourerDefeated()
        {
            if (Area != WorldArea.BuriedEmpire || SarethStage != 7)
                return;
            SarethStage = 8;
            sarethRecords.gameObject.SetActive(true);
            MarkDirty();
            Notify(SarethObjective);
        }

        private void QueenDefeated()
        {
            if (Stage != QuestStage.ConfrontQueen)
                return;
            Advance(QuestStage.ReadTestimony);
            testimony.gameObject.SetActive(true);
            chest.gameObject.SetActive(!RoyalRewardClaimed);
            Notify("Queen Elara has fallen. Read her testimony.");
        }

        private bool ClaimRoyalReward()
        {
            if (RoyalRewardClaimed || Stage < QuestStage.ReadTestimony)
                return false;
            var item = royalReward.Generate(new System.Random(Seed ^ 39183));
            if (!inventory.Store(item))
            {
                Notify("Make room in your inventory for Elara's Elegy.");
                return false;
            }
            RoyalRewardClaimed = true;
            chest.gameObject.SetActive(false);
            Notify($"Recovered {item.DisplayName}.");
            return true;
        }

        private void Advance(QuestStage stage)
        {
            Stage = stage;
            MarkDirty();
        }

        private void Notify(string message)
        {
            Notice = message;
            noticeUntil = Time.unscaledTime + 4f;
        }

        private void MarkDirty()
        {
            dirty = true;
            saveAfter = Time.unscaledTime + .45f;
        }

        private void SaveDiscovery(CryptDungeon dungeon)
        {
            discoveries[Area] = dungeon.Record();
            MarkDirty();
        }

        public bool ResetActProgress()
        {
            if (!CanResetActProgress)
                return false;
            if (!WriteCheckpoint(resetActs: true))
                return false;
            resettingActs = true;
            SceneManager.LoadSceneAsync(gameObject.scene.name);
            return true;
        }

        private void SaveNow() => WriteCheckpoint(resetActs: false);

        internal bool PrepareForUpdate() => !resettingActs && (!dirty || WriteCheckpoint(false));

        private bool WriteCheckpoint(bool resetActs)
        {
            try
            {
                var state = new CampaignSave
                {
                    area = resetActs ? WorldArea.Camp : Area, quest = resetActs ? QuestStage.MeetKael : Stage,
                    decision = resetActs ? SoulDecision.None : Decision, seed = Seed, items = inventory.Record(),
                    royalRewardClaimed = !resetActs && RoyalRewardClaimed, expeditionMissions = resetActs ? 0 : MissionFlags,
                    lifePotions = inventory.PotionCount(PotionKind.Life), manaPotions = inventory.PotionCount(PotionKind.Mana),
                    gold = inventory.Gold, discoveries = resetActs ? Array.Empty<DungeonDiscovery>() : discoveries.Values.ToArray(),
                    sarethStage = resetActs ? 0 : SarethStage
                };
                progression.Record(state);
                store.Write(state);
                dirty = false;
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Notify("Checkpoint could not be saved.");
                saveAfter = Time.unscaledTime + 30f;
                Debug.LogWarning($"Ravenwatch save: {exception.Message}", this);
                return false;
            }
        }
    }
}
