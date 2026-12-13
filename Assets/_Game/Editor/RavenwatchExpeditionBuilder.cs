using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private static (ExpeditionRoute[] Routes, WorldSite[] Sites) CreateExpeditions(PlayerMotor player,
            CombatEncounter encounter, Transform camp)
        {
            var sites = new List<WorldSite>();
            var hero = player.GetComponent<CombatVitals>();
            var feedback = encounter.GetComponentInChildren<CombatFeedback>();
            var routes = new[]
            {
                Build(WorldArea.Cemetery, WorldArea.Cellars, "Forsaken Cemetery", "Monastery Cellars", -173f, -260f, 1,
                    "#515a50", "#a0c4c0", new[] { "Grave Warden", "Ash Hound", "Tomb Archer", "Penitent Monk", "Bellkeeper" }),
                Build(WorldArea.Hollowbrook, WorldArea.Ossuary, "Hollowbrook Village", "Hollowbrook Ossuary", 257f, 346f, 2,
                    "#665448", "#e7a477", new[] { "Blight Stalker", "Cinder Hound", "Hollow Marauder", "Cinder Acolyte", "Ember Revenant" })
            };
            return (routes, sites.ToArray());

            ExpeditionRoute Build(WorldArea exterior, WorldArea interior, string title, string dungeonTitle, float outsideX,
                float cryptX, int style, string ground, string fire, string[] creatures)
            {
                var land = new GameObject(title).transform;
                land.position = new Vector3(outsideX, 0, 0);
                var marker = MaterialAt(title + " Beacon", fire, fire);
                var stone = MaterialAt(title + " Stone", ground);
                var rock = MaterialAt(title + " Ashlar", style == 1 ? "#363d45" : "#4c3538");
                var tile = MaterialAt(title + " Paving", style == 1 ? "#596c71" : "#725d53");
                var slab = Primitive("Territory floor", land, Vector3.down * .19f,
                    new Vector3(26, .4f, 34), stone, PrimitiveType.Cube, true);
                slab.layer = GroundLayer;
                for (int z = -7; z <= 7; z++)
                {
                    for (int x = -1; x <= 1; x++)
                        Part("Road flagstones", land, new Vector3(x * 1.65f, .058f, z * 2.05f),
                            new Vector3(1.6f, .08f, 1.97f), tile);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * (style == 1 ? 6.7f + (z & 1) * 2 : 8.3f);
                        if (style == 1)
                        {
                            Primitive("Grave plinth", land, new Vector3(x, .18f, z * 2f),
                                new Vector3(1.35f, .36f, 1.63f), rock, PrimitiveType.Cube, true);
                            Part("Slanted headstone", land, new Vector3(x, .79f, z * 2f + .41f),
                                new Vector3(.82f, 1.2f, .19f), tile).transform.localRotation = Quaternion.Euler(0, 0, z * 2);
                        }
                        else if (z % 3 == 0)
                        {
                            Primitive("House ruin", land, new Vector3(x, .67f, z * 2f),
                                new Vector3(3.1f, 1.34f, 3.3f), rock, PrimitiveType.Cube, true);
                            var roof = Part("Charred gable", land, new Vector3(x, 1.74f, z * 2f),
                                new Vector3(2.34f, 2.34f, 3.17f), stone);
                            roof.transform.localRotation = Quaternion.Euler(0, 0, 45);
                        }
                    }
                }
                for (int side = -1; side <= 1; side += 2)
                    Part("Gate pier", land, new Vector3(side * 2, 1.15f, 12.5f),
                        new Vector3(.72f, 2.3f, .72f), rock);
                BakeSurface(land.gameObject, title + " Navigation");

                float campX = style == 1 ? -7.4f : 7.3f;
                Site(title, camp, new Vector3(campX, .03f, 8.05f), WorldArea.Camp, SiteAction.Travel, exterior);
                Site("Return to Ravenwatch", land, new Vector3(0, .04f, -14f), exterior, SiteAction.Travel, WorldArea.Camp);
                Site(dungeonTitle, land, new Vector3(0, .04f, 12.5f), exterior, SiteAction.Travel, interior);
                var arrival = Group("Road checkpoint", land, new Vector3(0, .05f, -11.2f));
                var patrol = new RavenwatchEnemy[3];
                for (int i = 0; i < patrol.Length; i++)
                    patrol[i] = MakeEnemy(i, land, new Vector3(i % 2 == 0 ? -3.1f + i : 3.25f, .05f, -3f + i * 5.2f));

                var root = new GameObject(dungeonTitle).transform;
                root.position = new Vector3(cryptX, 0, 0);
                var portals = new GameObject(dungeonTitle + " Actors").transform;
                portals.position = root.position;
                var innerArrival = Group("Dungeon checkpoint", portals, new Vector3(0, .05f, .3f));
                Site("Return to " + title, portals, new Vector3(0, .05f, -1.65f), interior, SiteAction.Travel, exterior);
                var relic = Site(style == 1 ? "Ossuary Bell" : "Ember Reliquary", portals, Vector3.zero,
                    interior, SiteAction.ExpeditionRelic, interior);
                relic.gameObject.SetActive(false);
                var guards = new[] { MakeEnemy(3, portals, Vector3.zero), MakeEnemy(4, portals, Vector3.zero) };
                var first = new[]
                {
                    new BossMove(style == 1 ? "Funeral Toll" : "Cinder Rift",
                        style == 1 ? BossShape.AroundCaster : BossShape.Lane, style == 1 ? 3.2f : 5.9f,
                        style == 1 ? 3.2f : 1.05f, 1f, .95f, 21 + style * 3),
                    new BossMove("Grave Mark", BossShape.AtTarget, 5.9f, 1.65f, .88f, .94f, 23 + style * 2)
                };
                var final = new[]
                {
                    new BossMove(style == 1 ? "Last Toll" : "Ashfall", BossShape.AtTarget, 6.1f, 2f, .86f, .94f, 30),
                    new BossMove("Broken Ground", BossShape.Lane, 5.8f, 1.33f, .95f, .87f, 32)
                };
                guards[1].gameObject.AddComponent<BossCombat>().Configure(
                    CreateBoss(creatures[4], "Guardian of the Relic", "The Relic Awakens", .5f, first, final),
                    hero, feedback, CombatObstacles, true);
                foreach (var guard in guards)
                    guard.gameObject.SetActive(false);
                var dungeon = root.gameObject.AddComponent<CryptDungeon>();
                dungeon.Configure(rock, tile, stone, tile, relic, guards, GroundLayer, style);
                return new ExpeditionRoute
                {
                    Exterior = exterior, Interior = interior, ExteriorName = title, InteriorName = dungeonTitle,
                    ExteriorArrival = arrival, InteriorArrival = innerArrival, Dungeon = dungeon, Patrol = patrol,
                    Guards = guards, Relic = relic
                };

                WorldSite Site(string name, Transform parent, Vector3 position, WorldArea area, SiteAction action, WorldArea target)
                {
                    var site = CreateSite(name, parent, position, area, action, target, marker);
                    sites.Add(site);
                    return site;
                }

                RavenwatchEnemy MakeEnemy(int index, Transform parent, Vector3 position)
                {
                    var labels = creatures[index];
                    float reach = index == 2 ? (style == 1 ? 6.4f : 2.55f) : 1.6f + index * .19f;
                    var profile = CreateProfile(labels + " Combat", index == 4 ? 205 + style * 30 : 56 + index * 12 + style * 5,
                        0, 0, 0, index == 4 ? 7f : 7.2f, 15, index == 1 ? 4.65f : 2.7f + index * .12f,
                        CreateAttack(labels + " Strike", 11 + style + index * 2, reach, 0, 0,
                            index == 1 ? .36f : .56f + index * .03f, .84f + index * .11f));
                    var enemy = CreateEnemy(labels, parent, position, profile, hero, feedback, index % 2 == 0);
                    var rig = enemy.transform.Find("Enemy Pose");
                    rig.localScale = index switch
                    {
                        1 => new Vector3(1.2f, .62f, 1.4f),
                        4 => Vector3.one * 1.35f,
                        _ => Vector3.one * (1f + index * .07f)
                    };
                    Part("Expedition insignia", rig, new Vector3(0, 1.35f, .25f),
                        new Vector3(.18f + index * .04f, .32f, .18f), marker, PrimitiveType.Sphere);
                    return enemy;
                }
            }
        }
    }
}
