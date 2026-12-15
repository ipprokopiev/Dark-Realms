using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DarkRealms
{
    public sealed partial class WorldJourney
    {
        internal (Transform Target, string Label) MissionWaypoint()
        {
            if (Expedition is { } route)
            {
                if (MissionDone(System.Array.IndexOf(expeditions, route) * ExpeditionMissions.ExpeditionSize + 3))
                    return TravelWaypoint(WorldArea.Camp);
                if (Area == route.Exterior)
                {
                    if (!route.PatrolCleared)
                        return EnemyWaypoint(route.Patrol);
                    return TravelWaypoint(route.Interior);
                }
                return IsAlive(route.Guards[1]) ? (route.Guards[1].transform, route.Guards[1].name) : SiteWaypoint(route.Relic);
            }

            if (Stage == QuestStage.Finale)
            {
                return SarethStage switch
                {
                    0 => Area == WorldArea.GoldenDust ? FindSite(SiteAction.SarethContact) : TravelWaypoint(WorldArea.GoldenDust),
                    1 => Area != WorldArea.EndlessDesert ? TravelWaypoint(WorldArea.EndlessDesert) :
                        desertPatrol.Any(enemy => !enemy.HasBeenDefeated && IsAlive(enemy))
                            ? EnemyWaypoint(desertPatrol.Where(enemy => !enemy.HasBeenDefeated))
                            : FindSite(SiteAction.SarethInscription),
                    2 => Area == WorldArea.GoldenDust ? FindSite(SiteAction.SarethContact) : TravelWaypoint(WorldArea.GoldenDust),
                    3 => Area != WorldArea.EternalKings ? TravelWaypoint(WorldArea.EternalKings) :
                        BossWaypoint(FindSite(SiteAction.ClaimKingsTreasure)),
                    >= 4 and <= 6 => Area != WorldArea.CrystalLabyrinth ? TravelWaypoint(WorldArea.CrystalLabyrinth) :
                        IsAlive(crystalGuards[SarethStage - 4])
                            ? (crystalGuards[SarethStage - 4].transform, crystalGuards[SarethStage - 4].name)
                            : SiteWaypoint(soulCrystals[SarethStage - 4]),
                    7 => Area == WorldArea.BuriedEmpire ? BossWaypoint(default) : TravelWaypoint(WorldArea.BuriedEmpire),
                    8 => Area == WorldArea.BuriedEmpire ? SiteWaypoint(sarethRecords) : TravelWaypoint(WorldArea.BuriedEmpire),
                    _ => default
                };
            }

            return Stage switch
            {
                QuestStage.MeetKael or QuestStage.ReturnSeal => Area == WorldArea.Camp
                    ? FindSite(SiteAction.Talk) : TravelWaypoint(WorldArea.Camp),
                QuestStage.ClearWatchstone => Area != WorldArea.Outskirts ? TravelWaypoint(WorldArea.Outskirts) :
                    !watchstone.Reached ? (watchstone.Landmark, "Watchstone") : EnemyWaypoint(encounter.Guardians),
                QuestStage.ExploreCrypt => Area == WorldArea.Crypt
                    ? BossWaypoint(FindSite(SiteAction.ClaimSeal)) : TravelWaypoint(WorldArea.Crypt),
                QuestStage.ConfrontQueen => Area == WorldArea.Throne
                    ? ActiveBoss.WardsRemaining > 0 ? FindSite(SiteAction.BreakWard) : BossWaypoint(default)
                    : TravelWaypoint(WorldArea.Throne),
                QuestStage.ReadTestimony => Area == WorldArea.Throne ? SiteWaypoint(testimony) : TravelWaypoint(WorldArea.Throne),
                _ => default
            };
        }

        private static bool IsAlive(RavenwatchEnemy enemy) => enemy && enemy.isActiveAndEnabled && enemy.Vitals && enemy.Vitals.IsAlive;

        private (Transform, string) EnemyWaypoint(IEnumerable<RavenwatchEnemy> enemies)
        {
            var enemy = enemies.Where(IsAlive).OrderBy(entry => (entry.transform.position - player.transform.position).sqrMagnitude)
                .FirstOrDefault();
            return enemy ? (enemy.transform, enemy.name) : default;
        }

        private (Transform, string) BossWaypoint((Transform, string) fallback)
        {
            var boss = ActiveBoss;
            return boss && boss.Vitals && boss.Vitals.IsAlive ? (boss.transform, boss.Title) : fallback;
        }

        private static (Transform, string) SiteWaypoint(WorldSite site) => site ? (site.transform, site.Label) : default;

        private (Transform, string) FindSite(SiteAction action) => SiteWaypoint(sites.FirstOrDefault(site =>
            site && site.Area == Area && site.Action == action && site.gameObject.activeInHierarchy));

        private (Transform, string) TravelWaypoint(WorldArea destination)
        {
            var queue = new Queue<(WorldArea Area, WorldSite First)>();
            var visited = new HashSet<WorldArea> { Area };
            queue.Enqueue((Area, null));
            while (queue.TryDequeue(out var current))
            {
                foreach (var site in sites)
                {
                    if (!site || !site.gameObject.activeInHierarchy || site.Area != current.Area ||
                        site.Action != SiteAction.Travel || !IsUnlocked(site.Destination) || !visited.Add(site.Destination))
                        continue;
                    var first = current.First ? current.First : site;
                    if (site.Destination == destination)
                        return SiteWaypoint(first);
                    queue.Enqueue((site.Destination, first));
                }
            }
            return default;
        }
    }
}
