using UnityEngine;

namespace DarkRealms
{
    public enum WorldArea { Camp, Outskirts, Crypt, Throne, Cemetery, Hollowbrook, Cellars, Ossuary, GoldenDust, EndlessDesert, EternalKings, CrystalLabyrinth, BuriedEmpire }
    public enum SiteAction { Talk, Travel, ClaimSeal, Testimony, ClaimRegalia, BreakWard, ExpeditionRelic, Trade, SecretDoor, SecretChest, SarethContact, SarethInscription, ClaimKingsTreasure, AttuneSoulCrystal, ReadSarethRecords }

    public sealed class WorldSite : MonoBehaviour
    {
        [field: SerializeField] public string Label { get; private set; }
        [field: SerializeField] public WorldArea Area { get; private set; }
        [field: SerializeField] public SiteAction Action { get; private set; }
        [field: SerializeField] public WorldArea Destination { get; private set; }

        public void Configure(string label, WorldArea area, SiteAction action, WorldArea destination)
        {
            Label = label;
            Area = area;
            Action = action;
            Destination = destination;
        }
    }
}
