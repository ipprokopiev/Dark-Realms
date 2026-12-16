using System;
using System.IO;
using UnityEngine;

namespace DarkRealms
{
    [Serializable]
    public sealed class CampaignSave
    {
        public WorldArea area;
        public QuestStage quest;
        public SoulDecision decision;
        public bool royalRewardClaimed;
        public int seed;
        public int level, experience, attributePoints, skillPoints, veilBurstRank;
        public int[] attributes;
        public ActiveSkill[] skillSlots;
        public HeroClass heroClass;
        public int mastery;
        public int expeditionMissions;
        public int sarethStage;
        public int lifePotions, manaPotions, gold;
        public SavedItem[] items;
        public DungeonDiscovery[] discoveries;
    }

    [Serializable]
    public sealed class DungeonDiscovery
    {
        public WorldArea area;
        public Vector2Int[] rooms;
        public bool passageOpen, chestOpened;
    }

    [Serializable]
    public sealed class SavedItem
    {
        public string id, prefix;
        public ItemRarity rarity;
        public Inlay rune, gem;
        public ItemBonuses affix;
        public Vector2Int position;
        public bool equipped;
        public EquipmentSlot equippedSlot;

        public SavedItem(ItemRoll item, Vector2Int cell, bool wearing)
        {
            id = item.Definition.Id;
            prefix = item.Prefix;
            rarity = item.Rarity;
            rune = item.Rune;
            gem = item.Gem;
            affix = item.Affix;
            position = cell;
            equipped = wearing;
        }
    }

    public sealed class CampaignSaveStore
    {
        [Serializable]
        private sealed class Envelope
        {
            public int version;
            public CampaignSave campaign;
        }

        private readonly string path;
        public CampaignSaveStore(string folder) => path = Path.Combine(folder, "ravenwatch.json");

        public CampaignSave Load() => Read(path) ?? Read(path + ".bak");

        public void Write(CampaignSave campaign)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string staging = path + ".tmp";
            File.WriteAllText(staging, JsonUtility.ToJson(new Envelope { version = 1, campaign = campaign }, true));
            if (File.Exists(path))
                File.Replace(staging, path, Read(path) != null ? path + ".bak" : null);
            else
                File.Move(staging, path);
        }

        private static CampaignSave Read(string file)
        {
            try
            {
                if (!File.Exists(file))
                    return null;
                var data = JsonUtility.FromJson<Envelope>(File.ReadAllText(file));
                var campaign = data?.campaign;
                return data?.version == 1 && campaign != null && campaign.level >= 1 &&
                    campaign.attributes is { Length: 4 } && campaign.items != null &&
                    Enum.IsDefined(typeof(WorldArea), campaign.area) && Enum.IsDefined(typeof(QuestStage), campaign.quest)
                    ? campaign : null;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return null;
            }
        }
    }
}
