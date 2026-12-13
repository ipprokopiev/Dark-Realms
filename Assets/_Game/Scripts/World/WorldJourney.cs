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
        [SerializeField] private Transform campArrival, roadArrival, cryptArrival, cryptReturn;
        [SerializeField] private WatchstoneRoute watchstone;
        [SerializeField] private CombatEncounter encounter;
        [SerializeField] private LootRewards loot;
        [SerializeField] private CryptDungeon crypt;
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

        public void Configure(PlayerMotor actor, CinemachineCamera rig, Transform camp, Transform road,
            Transform cryptEntrance, Transform returnFromCrypt, WatchstoneRoute route, CombatEncounter battle,
            LootRewards rewards, CryptDungeon dungeon, RavenwatchQuest mission, ItemDefinition[] catalog,
            WorldSite[] markers)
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
        }

        private void Start()
        {
            inventory = player.GetComponent<HeroInventory>();
            progression = player.GetComponent<HeroProgression>();
            combat = player.GetComponent<PlayerCombat>();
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
                var area = save.area == WorldArea.Crypt && Stage < QuestStage.ExploreCrypt ? WorldArea.Camp : save.area;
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
                    if (!Talking)
                    {
                        previousTimeScale = Time.timeScale;
                        Time.timeScale = 0f;
                        Talking = true;
                    }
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
                    Notify("Ravenwatch Seal recovered.");
                    return true;
                default:
                    return false;
            }
        }

        public bool Travel(WorldArea area)
        {
            if (area == WorldArea.Crypt && Stage < QuestStage.ExploreCrypt)
            {
                Notify("The crypt is sealed. Follow Kael's orders at the Watchstone.");
                return false;
            }
            var arrival = Area == WorldArea.Crypt && area == WorldArea.Outskirts ? cryptReturn : Arrival(area);
            if (!Arrive(area, arrival))
                return false;
            MarkDirty();
            return true;
        }

        private bool Arrive(WorldArea area, Transform arrival)
        {
            if (area == WorldArea.Crypt)
                crypt.Prepare(Seed);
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
            if (Stage == QuestStage.MeetKael)
                Advance(QuestStage.ClearWatchstone);
            else if (Stage == QuestStage.ReturnSeal)
            {
                Advance(QuestStage.Complete);
                progression.GrantExperience(quest.RewardExperience);
                Notify($"Quest complete  ·  +{quest.RewardExperience} XP");
            }
            CloseDialogue();
        }

        public void CloseDialogue()
        {
            if (!Talking)
                return;
            Talking = false;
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
            loot.Clear();
        }

        private Transform Arrival(WorldArea area) => area switch
        {
            WorldArea.Crypt => cryptArrival,
            WorldArea.Outskirts => roadArrival,
            _ => campArrival
        };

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
                var state = new CampaignSave { area = Area, quest = Stage, seed = Seed, items = inventory.Record() };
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
