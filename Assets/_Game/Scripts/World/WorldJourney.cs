using System;
using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEngine;

namespace DarkRealms
{
    [DefaultExecutionOrder(100)]
    public sealed class WorldJourney : MonoBehaviour
    {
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
        private HeroInventory inventory;
        private HeroProgression progression;
        private PlayerCombat combat;
        private CampaignSaveStore store;
        private bool dirty;
        private float saveAfter, noticeUntil, previousTimeScale;
        public WorldArea Area { get; private set; }
        public QuestStage Stage { get; private set; }
        public RavenwatchQuest Quest => quest;
        public CryptDungeon Crypt => crypt;
        public int Seed { get; private set; }
        public IReadOnlyList<WorldSite> MapSites => sites;
        public string Notice { get; private set; }
        public bool Talking { get; private set; }
        public bool ReadingTestimony { get; private set; }
        public SoulDecision Decision { get; private set; }
        public bool RoyalRewardClaimed { get; private set; }
        public BossCombat ActiveBoss => Area switch
        {
            WorldArea.Crypt => crypt.Castellan,
            WorldArea.Throne => queen.GetComponent<BossCombat>(),
            _ => null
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

        private void Start()
        {
            inventory = player.GetComponent<HeroInventory>();
            progression = player.GetComponent<HeroProgression>();
            combat = player.GetComponent<PlayerCombat>();
            queen.GetComponent<CombatVitals>().Died += QueenDefeated;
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
                Stage = save.quest;
                Decision = Enum.IsDefined(typeof(SoulDecision), save.decision) ? save.decision : SoulDecision.None;
                RoyalRewardClaimed = save.royalRewardClaimed;
                if (Stage >= QuestStage.ReadTestimony)
                    queen.gameObject.SetActive(false);
                var area = IsUnlocked(save.area) ? save.area : WorldArea.Camp;
                if (!Arrive(area, Arrival(area)))
                    Arrive(WorldArea.Camp, campArrival);
                combat.Vitals.Restore();
            }
            progression.Changed += MarkDirty;
            inventory.Changed += MarkDirty;
            Debug.Log($"Ravenwatch: world checkpoint ready ({Area}).", this);
        }

        private void OnDestroy()
        {
            CloseDialogue();
            if (progression)
                progression.Changed -= MarkDirty;
            if (inventory)
                inventory.Changed -= MarkDirty;
            if (queen)
                queen.GetComponent<CombatVitals>().Died -= QueenDefeated;
        }

        private void OnApplicationQuit()
        {
            if (dirty)
                SaveNow();
        }

        private void Update()
        {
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

        public bool InReach(WorldSite site) => site && site.Area == Area &&
            CombatTargeting.InRange(player.transform.position, site.transform.position, 2f);

        public bool Interact(WorldSite site)
        {
            if (!combat.Vitals.IsAlive || !InReach(site))
                return false;
            switch (site.Action)
            {
                case SiteAction.Talk:
                    OpenDialogue(false);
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
                default:
                    return false;
            }
        }

        public bool Travel(WorldArea area)
        {
            if (!IsUnlocked(area))
            {
                Notify(area == WorldArea.Throne ? "Bring Kael the Ravenwatch Seal first." :
                    "The crypt is sealed. Follow Kael's orders at the Watchstone.");
                return false;
            }
            var arrival = Area == WorldArea.Crypt && area == WorldArea.Outskirts ? cryptReturn : Arrival(area);
            if (!Arrive(area, arrival))
                return false;
            MarkDirty();
            return true;
        }

        private bool IsUnlocked(WorldArea area) => area switch
        {
            WorldArea.Crypt => Stage >= QuestStage.ExploreCrypt,
            WorldArea.Throne => Stage >= QuestStage.ConfrontQueen,
            _ => true
        };

        private bool Arrive(WorldArea area, Transform arrival)
        {
            if (area == WorldArea.Crypt)
            {
                crypt.Prepare(Seed);
                if (Stage >= QuestStage.ReturnSeal)
                    crypt.MarkCleared();
            }
            if (area == WorldArea.Throne)
            {
                testimony.gameObject.SetActive(Stage >= QuestStage.ReadTestimony);
                chest.gameObject.SetActive(Stage >= QuestStage.ReadTestimony && !RoyalRewardClaimed);
            }
            Vector3 previous = player.transform.position;
            if (!player.ChangeCheckpoint(arrival.position))
            {
                Debug.LogError($"Ravenwatch: checkpoint for {area} is outside the NavMesh.", this);
                return false;
            }
            combat.CancelAttack();
            cameraRig.OnTargetObjectWarped(player.transform, player.transform.position - previous);
            Area = area;
            return true;
        }

        public void ConfirmDialogue()
        {
            if (!Talking)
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
            else if (Area == WorldArea.Throne && Stage == QuestStage.ConfrontQueen)
                queen.ResetEnemy();
            loot.Clear();
        }

        private Transform Arrival(WorldArea area) => area switch
        {
            WorldArea.Crypt => cryptArrival,
            WorldArea.Throne => throneArrival,
            WorldArea.Outskirts => roadArrival,
            _ => campArrival
        };

        public void PreserveSouls()
        {
            if (Talking && ReadingTestimony && Stage == QuestStage.ReadTestimony)
                Resolve(SoulDecision.Preserve);
        }

        private void OpenDialogue(bool reading)
        {
            if (Talking)
                return;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            ReadingTestimony = reading;
            Talking = true;
        }

        private void Resolve(SoulDecision decision)
        {
            Decision = decision;
            Advance(QuestStage.Finale);
            Notify("ACT I COMPLETE  ·  THE FORGOTTEN LANDS");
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

        private void SaveNow()
        {
            try
            {
                var state = new CampaignSave
                {
                    area = Area, quest = Stage, decision = Decision, seed = Seed, items = inventory.Record(),
                    royalRewardClaimed = RoyalRewardClaimed
                };
                progression.Record(state);
                store.Write(state);
                dirty = false;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Notify("Checkpoint could not be saved.");
                saveAfter = Time.unscaledTime + 30f;
                Debug.LogWarning($"Ravenwatch save: {exception.Message}", this);
            }
        }
    }
}
