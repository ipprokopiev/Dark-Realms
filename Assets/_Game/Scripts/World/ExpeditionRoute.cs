using System;
using UnityEngine;

namespace DarkRealms
{
    [Serializable]
    public sealed class ExpeditionRoute
    {
        public WorldArea Exterior, Interior;
        public string ExteriorName, InteriorName;
        public Transform ExteriorArrival, InteriorArrival;
        public CryptDungeon Dungeon;
        public RavenwatchEnemy[] Patrol, Guards;
        public WorldSite Relic;

        public bool Contains(WorldArea area) => area == Exterior || area == Interior;

        public bool PatrolCleared
        {
            get
            {
                foreach (var enemy in Patrol)
                    if (enemy.Vitals.IsAlive && !enemy.HasBeenDefeated)
                        return false;
                return true;
            }
        }
    }

    public static class ExpeditionMissions
    {
        public const int ExpeditionSize = 4;
        public const int Debrief = 8;
        public static readonly string[] Titles =
        {
            "The Unburied Road", "Lay the Cemetery to Rest", "Below the Monastery", "Break the Ossuary Bell",
            "The Silent Village", "Clear Hollowbrook", "Beneath the Village", "Quench the Ember Reliquary",
            "Report to Ravenwatch"
        };
        public static readonly string[] Objectives =
        {
            "Reach Forsaken Cemetery", "Defeat its patrol", "Enter Monastery Cellars", "Defeat Bellkeeper and take the bell",
            "Reach Hollowbrook Village", "Defeat its patrol", "Enter Hollowbrook Ossuary", "Defeat Ember Revenant and take the relic",
            "Return to Kael with both relics"
        };
    }
}
