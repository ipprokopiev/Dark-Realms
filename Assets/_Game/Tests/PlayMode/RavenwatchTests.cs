using System.Collections;
using System.Linq;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using AtlasPopulationMode = UnityEngine.TextCore.Text.AtlasPopulationMode;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace DarkRealms.Tests
{
    public sealed class RavenwatchTests
    {
        private PlayerMotor player;
        private PlayerCombat combat;
        private Mouse mouse;
        private Keyboard keyboard;
        private string saveFolder, previousSaveFolder, balanceFile, previousBalanceFile;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
        private InputSettings.BackgroundBehavior previousBackgroundInput;

        private static IEnumerator LoadCampaign()
        {
            yield return SceneManager.LoadSceneAsync("RavenwatchOutskirts");
            var screen = Object.FindAnyObjectByType<CharacterSheet>();
            yield return Until(() => screen.MenuOpen);
            Assert.That(Time.timeScale, Is.Zero);
            var hud = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Assert.That(hud.Q<Button>("campaign-start"), Is.Not.Null);
            // Gameplay fixtures rely on the unmodified default shortcut layout.
            screen.Close();
        }

        [UnityTest]
        public IEnumerator HeroRosterAndMasteryRespectCampAndSkillPoints()
        {
            var world = Object.FindAnyObjectByType<WorldJourney>();
            Assert.That(world.Travel(WorldArea.Camp), Is.True);
            var hero = player.GetComponent<HeroProgression>();
            var sheet = Object.FindAnyObjectByType<CharacterSheet>();
            var hud = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return Until(() => sheet.MenuOpen);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return ClickButton(hud.Q<Button>("campaign-class"));
            yield return ClickButton(hud.Q<Button>("hero-Sorcerer"));
            Assert.That(hero.Class, Is.EqualTo(HeroClass.Warrior));
            yield return ClickButton(hud.Q<Button>("hero-confirm"));
            Assert.That(hero.Class, Is.EqualTo(HeroClass.Sorcerer));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(hero.Master(0), Is.False);
            hero.GrantExperience(hero.ExperienceToLevel);
            int points = hero.SkillPoints;
            Assert.That(hero.Master(2), Is.False);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.K));
            yield return Until(() => sheet.IsOpen);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return ClickButton(hud.Q<Button>("node-Ember"));
            yield return ClickButton(hud.Q<Button>("master-skill"));
            Assert.That(hero.Mastered(0), Is.True);
            Assert.That(hero.Master(0), Is.False);
            Assert.That(hero.SkillPoints, Is.EqualTo(points - 1));
            Assert.That(hero.ClassCooldown(ActiveSkill.Ember),
                Is.EqualTo(ClassSkills.Get(ActiveSkill.Ember).Cooldown * .85f).Within(.0001f));
            sheet.Close();
            var save = new CampaignSave();
            hero.Record(save);
            hero.Restore(JsonUtility.FromJson<CampaignSave>(JsonUtility.ToJson(save)));
            Assert.That(hero.Mastered(0), Is.True);
            Assert.That(hero.ChooseClass(HeroClass.Warrior), Is.True);
            Assert.That(hero.SkillPoints, Is.EqualTo(points));
            Assert.That(hero.Mastered(0), Is.False);
        }

        [UnitySetUp]
        public IEnumerator OpenPrototype()
        {
            previousSaveFolder = System.Environment.GetEnvironmentVariable("DARK_REALMS_SAVE_DIR");
            saveFolder = Path.Combine(Path.GetTempPath(), "RavenwatchTests-" + System.Guid.NewGuid().ToString("N"));
            System.Environment.SetEnvironmentVariable("DARK_REALMS_SAVE_DIR", saveFolder);
            previousBalanceFile = System.Environment.GetEnvironmentVariable("DARK_REALMS_BALANCE_FILE");
            Directory.CreateDirectory(saveFolder);
            balanceFile = Path.Combine(saveFolder, BalanceProfile.FileName);
            File.WriteAllText(balanceFile, JsonUtility.ToJson(new BalanceProfile { normalDrop = 100, bossDrop = 100 }));
            System.Environment.SetEnvironmentVariable("DARK_REALMS_BALANCE_FILE", balanceFile);
            yield return LoadCampaign();
            yield return null;
            player = Object.FindAnyObjectByType<PlayerMotor>();
            combat = player.GetComponent<PlayerCombat>();
            var world = Object.FindAnyObjectByType<WorldJourney>();
            Assert.That(world.Area, Is.EqualTo(WorldArea.Camp));
            Assert.That(world.Travel(WorldArea.Outskirts), Is.True);
            yield return null;
            var inputSettings = InputSystem.settings;
            previousEditorInput = inputSettings.editorInputBehaviorInPlayMode;
            previousBackgroundInput = inputSettings.backgroundBehavior;
            inputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            inputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [TearDown]
        public void RemoveVirtualDevices()
        {
            Object.FindAnyObjectByType<CharacterSheet>()?.Close();
            Object.FindAnyObjectByType<WorldJourney>()?.CloseDialogue();
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            InputSystem.settings.backgroundBehavior = previousBackgroundInput;
            System.Environment.SetEnvironmentVariable("DARK_REALMS_SAVE_DIR", previousSaveFolder);
            System.Environment.SetEnvironmentVariable("DARK_REALMS_BALANCE_FILE", previousBalanceFile);
            if (Directory.Exists(saveFolder))
            {
                foreach (string file in new[] { "ravenwatch.json", "ravenwatch.json.bak", "ravenwatch.json.tmp", BalanceProfile.FileName })
                    File.Delete(Path.Combine(saveFolder, file));
                Directory.Delete(saveFolder);
            }
        }

        [UnityTest]
        public IEnumerator BalanceFileControlsItemDropsStatsAndKillRewards()
        {
            var armorTable = Resources.FindObjectsOfTypeAll<LootTable>().Single(table => table.name == "Crypt Armor");
            string itemId = armorTable.Items[0].Id;
            var profile = new BalanceProfile
            {
                normalDrop = 0, potionDrop = 0, goldPerKill = 4, xpPercent = 200,
                heroes = new[] { new BalanceHero { id = "Warrior", health = 200, mana = 90, damage = 35, speed = 5 } },
                skills = new[] { new BalanceSkill { id = "VeilBurst", damage = 44, mana = 13, cooldown = 3 } },
                items = new[] { new BalanceItem { id = itemId, armor = 17, health = 31, regeneration = 1.5f } },
                enemies = new[]
                {
                    new BalanceEnemy
                    {
                        id = BalanceProfile.EnemyKey("Restless Dead", "Crypt Weapons"), experience = 6,
                        health = 123, damage = 17, speed = 4.5f,
                        drops = new[] { new BalanceDrop { itemId = itemId, basisPoints = 10000 } }
                    }
                }
            };
            File.WriteAllText(balanceFile, JsonUtility.ToJson(profile));
            yield return LoadCampaign();
            yield return null;
            var world = Object.FindAnyObjectByType<WorldJourney>();
            Assert.That(world.Travel(WorldArea.Outskirts), Is.True);
            var hero = Object.FindAnyObjectByType<PlayerCombat>();
            var heroStats = hero.GetComponent<HeroStats>();
            Assert.That(hero.Vitals.Health, Is.EqualTo(200));
            Assert.That(hero.Vitals.MaxMana, Is.EqualTo(90));
            Assert.That(heroStats.MeleeDamage, Is.EqualTo(35));
            Assert.That(heroStats.SkillDamage, Is.EqualTo(44));
            Assert.That(hero.GetComponent<NavMeshAgent>().speed, Is.EqualTo(5));
            float manaBeforeCast = hero.Vitals.Mana;
            Assert.That(hero.TryCast(hero.transform.position), Is.True);
            Assert.That(hero.Vitals.Mana, Is.EqualTo(manaBeforeCast - 13));
            Assert.That(hero.CooldownRemaining(ActiveSkill.VeilBurst), Is.EqualTo(3f + hero.Vitals.Profile.Skill.Windup).Within(.02f));
            var inventory = Object.FindAnyObjectByType<HeroInventory>();
            var progress = Object.FindAnyObjectByType<HeroProgression>();
            var west = WestGuardian();
            Assert.That(west.Vitals.MaxHealth, Is.EqualTo(123));
            Assert.That(west.Vitals.Health, Is.EqualTo(123));
            Assert.That(west.GetComponent<NavMeshAgent>().speed, Is.EqualTo(4.5f));
            west.ReceiveHit(west.Vitals.Health);

            var drop = Object.FindObjectsByType<GroundLoot>().Single();
            Assert.That(drop.Item?.Definition.Id, Is.EqualTo(itemId));
            Assert.That(drop.Item.Bonuses.Armor, Is.EqualTo(17));
            Assert.That(drop.Item.Bonuses.Health, Is.EqualTo(31));
            Assert.That(drop.Item.Bonuses.LifeRegeneration, Is.EqualTo(1.5f));
            Assert.That(progress.Experience, Is.EqualTo(12));
            Assert.That(inventory.Gold, Is.EqualTo(4));

            var east = Object.FindAnyObjectByType<CombatEncounter>().Guardians.Single(foe => foe.name == west.name && foe != west);
            east.ReceiveHit(east.Vitals.Health);
            Assert.That(Object.FindObjectsByType<GroundLoot>(), Has.Length.EqualTo(1));
            Assert.That(inventory.Gold, Is.EqualTo(8));
        }

        [UnityTest]
        public IEnumerator GamepadMovesAndOperatesTheInventoryWithoutAMouseClick()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                var sheet = Object.FindAnyObjectByType<CharacterSheet>();
                var navigation = Object.FindAnyObjectByType<ClickNavigation>();
                var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
                var inventory = player.GetComponent<HeroInventory>();
                var weapons = Resources.FindObjectsOfTypeAll<LootTable>().Single(table => table.name == "Crypt Weapons");
                var weapon = weapons.Generate(new System.Random(42));
                Assert.That(inventory.Store(weapon), Is.True);
                Vector3 start = player.transform.position;
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.up });
                yield return Until(() => Vector3.Distance(start, player.transform.position) > .3f, "Left stick moves the hero.");
                Assert.That(navigation.UsingGamepad, Is.True);

                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.Select));
                yield return Until(() => sheet.IsOpen, "View opens inventory.");
                var close = root.Q<Button>("close-sheet");
                var item = root.Q("inventory-board").Q<Button>();
                yield return Until(() => item.focusController.focusedElement == item, "Inventory focuses its first item.");
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.West));
                yield return Until(() => inventory.Equipped(EquipmentSlot.Weapon) == weapon, "X equips the focused weapon.");
                yield return Until(() => close.focusController.focusedElement == close, "Focus survives an equipment change.");
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.DpadDown));
                yield return Until(() => close.focusController.focusedElement is Button focused && focused != close,
                    "D-pad moves focus off the Close button.");
                close.Focus();
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.South));
                yield return Until(() => !sheet.IsOpen, "A activates the focused Close button.");

                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.Select));
                yield return Until(() => sheet.IsOpen);
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.East));
                yield return Until(() => !sheet.IsOpen);

                var world = Object.FindAnyObjectByType<WorldJourney>();
                Assert.That(world.Travel(WorldArea.Camp), Is.True);
                yield return null;
                var merchant = world.MapSites.Single(site => site.Action == SiteAction.Trade);
                Assert.That(player.GetComponent<NavMeshAgent>().Warp(merchant.transform.position), Is.True);
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.South));
                yield return Until(() => world.Merchant == merchant, "A opens the nearby merchant.");
                var buy = root.Q<Button>("merchant-buy-tab");
                yield return Until(() => buy.focusController.focusedElement == buy, "The Buy tab receives focus.");
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.East));
                yield return Until(() => !world.Talking);
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
            }
        }

        [UnityTest]
        public IEnumerator SarethOpeningFollowsTheFinaleAndPersistsTheInscriptionQuest()
        {
            var world = Object.FindAnyObjectByType<WorldJourney>();
            Assert.That(world.Travel(WorldArea.GoldenDust), Is.False);
            var store = new CampaignSaveStore(saveFolder);
            yield return Until(() => store.Load()?.area == WorldArea.Outskirts);
            store.Write(new CampaignSave
            {
                area = WorldArea.Camp, quest = QuestStage.Finale, seed = 42, level = 1,
                attributes = new int[4], items = System.Array.Empty<SavedItem>()
            });
            yield return LoadCampaign();
            yield return null;
            world = Object.FindAnyObjectByType<WorldJourney>();
            var agent = Object.FindAnyObjectByType<PlayerMotor>().GetComponent<NavMeshAgent>();
            var caravan = world.MapSites.Single(site => site.Destination == WorldArea.GoldenDust && site.Area == WorldArea.Camp);
            Assert.That(agent.Warp(caravan.transform.position), Is.True);
            Assert.That(world.Interact(caravan), Is.True);
            Assert.That(world.Area, Is.EqualTo(WorldArea.GoldenDust));
            Assert.That(world.Travel(WorldArea.EndlessDesert), Is.False);
            var contact = world.MapSites.Single(site => site.Action == SiteAction.SarethContact);
            Assert.That(agent.Warp(contact.transform.position), Is.True);
            Assert.That(world.Interact(contact), Is.True);
            Assert.That(world.Travel(WorldArea.EndlessDesert), Is.True);
            var inscription = world.MapSites.Single(site => site.Action == SiteAction.SarethInscription);
            Assert.That(agent.Warp(inscription.transform.position), Is.True);
            Assert.That(world.Interact(inscription), Is.True);
            Assert.That(world.SarethStage, Is.EqualTo(1));
            foreach (var enemy in Object.FindObjectsByType<RavenwatchEnemy>().Where(enemy => enemy.name.StartsWith("Sareth ")))
                enemy.ReceiveHit(enemy.Vitals.Health);
            Assert.That(world.Interact(inscription), Is.True);
            Assert.That(world.SarethStage, Is.EqualTo(2));
            Assert.That(world.Travel(WorldArea.EternalKings), Is.False);
            Assert.That(world.Travel(WorldArea.GoldenDust), Is.True);
            Assert.That(agent.Warp(contact.transform.position), Is.True);
            Assert.That(world.Interact(contact), Is.True);
            yield return Until(() => store.Load()?.sarethStage == 3);
            yield return LoadCampaign();
            yield return null;
            world = Object.FindAnyObjectByType<WorldJourney>();
            Assert.That(world.Area, Is.EqualTo(WorldArea.GoldenDust));
            Assert.That(world.SarethStage, Is.EqualTo(3));

            var actor = Object.FindAnyObjectByType<PlayerMotor>();
            agent = actor.GetComponent<NavMeshAgent>();
            Assert.That(world.Travel(WorldArea.EndlessDesert), Is.True);
            var entrance = world.MapSites.Single(site => site.Destination == WorldArea.EternalKings &&
                site.Action == SiteAction.Travel && site.Area == WorldArea.EndlessDesert);
            Assert.That(agent.Warp(entrance.transform.position), Is.True);
            Assert.That(world.Interact(entrance), Is.True);
            Assert.That(world.Area, Is.EqualTo(WorldArea.EternalKings));
            Assert.That(world.Travel(WorldArea.CrystalLabyrinth), Is.False);
            var sarcophagus = world.MapSites.Single(site => site.Action == SiteAction.ClaimKingsTreasure);
            Assert.That(agent.Warp(sarcophagus.transform.position), Is.True);
            yield return Until(() => world.VisibleDungeon.Visited(world.VisibleDungeon.Layout.Vault));
            Assert.That(world.Interact(sarcophagus), Is.False);
            var keeper = world.ActiveBoss.GetComponent<RavenwatchEnemy>();
            keeper.ReceiveHit(keeper.Vitals.Health);
            Assert.That(world.Interact(sarcophagus), Is.True);
            yield return Until(() => store.Load()?.sarethStage == 4);
            Assert.That(store.Load().items.Any(entry => entry.id == "sareth_kingguard_axe"), Is.True);

            yield return LoadCampaign();
            yield return null;
            world = Object.FindAnyObjectByType<WorldJourney>();
            Assert.That(world.Area, Is.EqualTo(WorldArea.EternalKings));
            Assert.That(world.SarethStage, Is.EqualTo(4));
            Assert.That(world.MapSites.Single(site => site.Action == SiteAction.ClaimKingsTreasure).gameObject.activeSelf, Is.False);
            actor = Object.FindAnyObjectByType<PlayerMotor>();
            agent = actor.GetComponent<NavMeshAgent>();
            Assert.That(world.Travel(WorldArea.EndlessDesert), Is.True);
            var labyrinth = world.MapSites.Single(site => site.Destination == WorldArea.CrystalLabyrinth &&
                site.Action == SiteAction.Travel && site.Area == WorldArea.EndlessDesert);
            Assert.That(agent.Warp(labyrinth.transform.position), Is.True);
            Assert.That(world.Interact(labyrinth), Is.True);
            Assert.That(world.Area, Is.EqualTo(WorldArea.CrystalLabyrinth));
            Assert.That(world.Travel(WorldArea.BuriedEmpire), Is.False);
            string[] guardianNames = { "Echo Golem", "Memory Sentinel", "Sovereign Golem" };
            var crystals = world.MapSites.Where(site => site.Action == SiteAction.AttuneSoulCrystal).ToArray();
            Assert.That(crystals, Has.Length.EqualTo(3));
            Assert.That(agent.Warp(crystals[1].transform.position), Is.True);
            Assert.That(world.Interact(crystals[1]), Is.False);
            for (int i = 0; i < crystals.Length; i++)
            {
                var path = new NavMeshPath();
                Assert.That(agent.CalculatePath(crystals[i].transform.position, path), Is.True);
                Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete));
                Assert.That(agent.Warp(crystals[i].transform.position), Is.True);
                Assert.That(world.Interact(crystals[i]), Is.False);
                var guardian = Object.FindObjectsByType<RavenwatchEnemy>().Single(enemy => enemy.name == guardianNames[i]);
                guardian.ReceiveHit(guardian.Vitals.Health);
                Assert.That(world.Interact(crystals[i]), Is.True);
                Assert.That(world.SarethStage, Is.EqualTo(5 + i));
                Assert.That(world.Interact(crystals[i]), Is.False);
            }
            var empire = world.MapSites.Single(site => site.Destination == WorldArea.BuriedEmpire && site.Action == SiteAction.Travel);
            Assert.That(agent.Warp(empire.transform.position), Is.True);
            Assert.That(world.Interact(empire), Is.True);
            var records = world.MapSites.Single(site => site.Action == SiteAction.ReadSarethRecords);
            Assert.That(records.gameObject.activeSelf, Is.False);
            Assert.That(world.ActiveBoss.Title, Is.EqualTo("The Devourer of Souls"));
            var devourer = world.ActiveBoss.GetComponent<RavenwatchEnemy>();
            Assert.That(agent.Warp(devourer.transform.position + Vector3.back * 3f), Is.True);
            devourer.ReceiveHit(devourer.Vitals.MaxHealth * 3 / 5);
            yield return Until(() => world.ActiveBoss.Phase == 2);
            devourer.ReceiveHit(devourer.Vitals.Health);
            yield return Until(() => store.Load()?.sarethStage == 8);

            yield return LoadCampaign();
            yield return null;
            world = Object.FindAnyObjectByType<WorldJourney>();
            Assert.That(world.Area, Is.EqualTo(WorldArea.BuriedEmpire));
            Assert.That(world.ActiveBoss.gameObject.activeSelf, Is.False);
            actor = Object.FindAnyObjectByType<PlayerMotor>();
            agent = actor.GetComponent<NavMeshAgent>();
            records = world.MapSites.Single(site => site.Action == SiteAction.ReadSarethRecords);
            Assert.That(agent.Warp(records.transform.position), Is.True);
            Assert.That(world.Interact(records), Is.True);
            Assert.That(world.Interact(records), Is.False);
            yield return Until(() => store.Load()?.sarethStage == 9);
            var table = Resources.FindObjectsOfTypeAll<LootTable>().Single(entry => entry.name == "Crypt Armor");
            var item = table.Generate(new System.Random(42));
            Assert.That(actor.GetComponent<HeroInventory>().Store(item), Is.True);
            int level = actor.GetComponent<HeroProgression>().Level;
            Assert.That(world.ResetActProgress(), Is.True);
            yield return Until(() => Object.FindAnyObjectByType<WorldJourney>() is { } current &&
                current != world && current.Area == WorldArea.Camp && current.Stage == QuestStage.MeetKael);
            var saved = store.Load();
            Assert.That(saved.sarethStage, Is.Zero);
            Assert.That(saved.expeditionMissions, Is.Zero);
            Assert.That(saved.discoveries, Is.Empty);
            Assert.That(saved.level, Is.EqualTo(level));
            Assert.That(saved.items.Any(entry => entry.id == item.Definition.Id), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DisablingActResetHidesTheButtonAndBlocksReset()
        {
            File.WriteAllText(balanceFile, JsonUtility.ToJson(new BalanceProfile { showActReset = false }));
            yield return LoadCampaign();
            yield return null;
            var world = Object.FindAnyObjectByType<WorldJourney>();
            var sheet = Object.FindAnyObjectByType<CharacterSheet>();
            sheet.Toggle();
            yield return null;
            var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Assert.That(root.Q<Button>("reset-acts").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(world.ResetActProgress(), Is.False);
            sheet.Close();
        }

        [UnityTest]
        public IEnumerator RegularEnemyWaitsForRespawnDelayAndPlayerDistance()
        {
            File.WriteAllText(balanceFile, JsonUtility.ToJson(new BalanceProfile
            {
                respawnSeconds = 2f, respawnDistance = 20f
            }));
            yield return LoadCampaign();
            yield return null;
            var world = Object.FindAnyObjectByType<WorldJourney>();
            Assert.That(world.Travel(WorldArea.Outskirts), Is.True);
            var actor = Object.FindAnyObjectByType<PlayerMotor>();
            var enemy = WestGuardian();
            var agent = actor.GetComponent<NavMeshAgent>();
            Assert.That(agent.Warp(enemy.transform.position + Vector3.back * 1.3f), Is.True);
            actor.GetComponent<CombatVitals>().Protect(20f);
            enemy.ReceiveHit(enemy.Vitals.Health);
            Assert.That(enemy.Vitals.IsAlive, Is.False);
            float previousScale = Time.timeScale;
            try
            {
                Time.timeScale = 3f;
                yield return new WaitForSeconds(2.5f);
                Assert.That(enemy.Vitals.IsAlive, Is.False);
                Assert.That(world.Travel(WorldArea.Camp), Is.True);
                yield return Until(() => enemy.Vitals.IsAlive);
                Assert.That(enemy.HasBeenDefeated, Is.True);
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator DiscoveredSecretPassageAndLootPersistThroughReload()
        {
            var store = new CampaignSaveStore(saveFolder);
            string itemId = Resources.FindObjectsOfTypeAll<LootTable>().Single(table => table.name == "Crypt Armor").Items[0].Id;
            File.WriteAllText(balanceFile, JsonUtility.ToJson(new BalanceProfile
            {
                chests = new[] { new BalanceChest { id = "Crypt",
                    drops = new[] { new BalanceDrop { itemId = itemId, basisPoints = 10000 } } } },
                halls = new[]
                {
                    new BalanceHall { area = "Crypt", index = 0, enemies = new[]
                        { new BalanceSpawn { id = BalanceProfile.EnemyKey("Ash Hound", "Expedition Road Loot"), count = 2 } } },
                    new BalanceHall { area = "Crypt", index = 1 }
                }
            }));
            yield return Until(() => store.Load()?.area == WorldArea.Outskirts);
            store.Write(new CampaignSave
            {
                area = WorldArea.Crypt, quest = QuestStage.ExploreCrypt, seed = 42, level = 1,
                attributes = new int[4], items = System.Array.Empty<SavedItem>()
            });
            yield return LoadCampaign();
            yield return null;
            var world = Object.FindAnyObjectByType<WorldJourney>();
            var dungeon = world.Crypt;
            var actor = Object.FindAnyObjectByType<PlayerMotor>();
            var agent = actor.GetComponent<NavMeshAgent>();
            Assert.That(dungeon.Visited(dungeon.Layout.Entrance), Is.True);
            Assert.That(dungeon.Visited(dungeon.Layout.SecretRoom), Is.False);
            Assert.That(world.InteractableSites.Any(site => site.Action == SiteAction.SecretDoor), Is.False);

            for (int hall = 0; hall < dungeon.Layout.BattleHalls.Count; hall++)
            {
                var hallCell = dungeon.Layout.BattleHalls[hall];
                Assert.That(dungeon.Layout.SizeOf(hallCell).x, Is.GreaterThan(DungeonLayout.RoomSide));
                Assert.That(agent.Warp(dungeon.At(hallCell)), Is.True);
                yield return Until(() => dungeon.Visited(hallCell));
                Assert.That(dungeon.LivingEnemiesInHall(actor.transform.position), Is.EqualTo(new[] { 2, 0, 7 }[hall]));
                if (hall == 0)
                    Assert.That(Object.FindObjectsByType<RavenwatchEnemy>().Count(enemy => enemy.name == "Ash Hound" &&
                        Vector3.Distance(enemy.transform.position, dungeon.At(hallCell)) < 6f), Is.EqualTo(2));
            }

            var room = dungeon.Layout.SecretEntrance;
            var approach = dungeon.At(room) + Vector3.forward * (dungeon.Layout.SizeOf(room).y * .5f - 1f);
            Assert.That(agent.Warp(approach), Is.True);
            yield return Until(() => dungeon.Visited(room));
            var door = world.InteractableSites.Single(site => site.Action == SiteAction.SecretDoor);
            Assert.That(actor.TryMove(dungeon.At(dungeon.Layout.SecretRoom), out _), Is.False);
            Assert.That(world.Interact(door), Is.True);
            Assert.That(actor.TryMove(dungeon.At(dungeon.Layout.SecretRoom), out _), Is.True);

            Assert.That(agent.Warp(dungeon.At(dungeon.Layout.SecretRoom)), Is.True);
            yield return Until(() => dungeon.Visited(dungeon.Layout.SecretRoom));
            var chest = world.InteractableSites.Single(site => site.Action == SiteAction.SecretChest);
            Assert.That(world.Interact(chest), Is.True);
            Assert.That(actor.GetComponent<HeroInventory>().Entries, Has.Count.EqualTo(1));
            Assert.That(actor.GetComponent<HeroInventory>().Entries[0].Item.Definition.Id, Is.EqualTo(itemId));
            yield return Until(() => store.Load()?.discoveries?.Any(state => state.chestOpened) == true);

            yield return LoadCampaign();
            yield return null;
            world = Object.FindAnyObjectByType<WorldJourney>();
            dungeon = world.Crypt;
            Assert.That(dungeon.Visited(dungeon.Layout.SecretRoom), Is.True);
            Assert.That(dungeon.PassageVisible(dungeon.Layout.SecretEntrance, dungeon.Layout.SecretRoom), Is.True);
            Assert.That(world.InteractableSites.Any(site => site.Action == SiteAction.SecretChest), Is.False);
        }

        [UnityTest]
        public IEnumerator ExpandedAreasConnectTheirOuterRoutesAndDungeonWings()
        {
            foreach (var (root, start, destination) in new[]
            {
                ("Ravenwatch | Outskirts", new Vector3(0, 0, -12), new Vector3(25, 0, 27)),
                ("Ravenwatch Camp", new Vector3(0, 0, -5), new Vector3(-15, 0, 14)),
                ("Royal Catacombs", new Vector3(0, 0, -9), new Vector3(15, 0, 9.5f)),
                ("Forsaken Cemetery", new Vector3(0, 0, -11), new Vector3(29, 0, 34)),
                ("Forsaken Cemetery", new Vector3(-42, 0, -49), new Vector3(42, 0, 49)),
                ("Hollowbrook Village", new Vector3(0, 0, -11), new Vector3(-17, 0, 21))
            })
            {
                var area = GameObject.Find("/" + root).transform;
                Assert.That(area.Find("Outer routes"), Is.Not.Null, root);
                VerifyPath(area.TransformPoint(start), area.TransformPoint(destination), root);
            }

            var dungeons = Object.FindObjectsByType<CryptDungeon>(FindObjectsSortMode.None);
            Assert.That(dungeons, Has.Length.EqualTo(4));
            foreach (var dungeon in dungeons)
            {
                dungeon.Prepare(42);
                Assert.That(dungeon.Layout.Rooms.Count, Is.GreaterThanOrEqualTo(13), dungeon.name);
                VerifyPath(dungeon.At(dungeon.Layout.Entrance), dungeon.At(dungeon.Layout.SecretEntrance), dungeon.name);
                Assert.That(dungeon.Visited(dungeon.Layout.SecretRoom), Is.False);
                Assert.That(dungeon.PassageVisible(dungeon.Layout.SecretEntrance, dungeon.Layout.SecretRoom), Is.False);
            }
            yield return null;

            static void VerifyPath(Vector3 start, Vector3 destination, string area)
            {
                Assert.That(NavMesh.SamplePosition(start, out var from, .8f, NavMesh.AllAreas), Is.True, area);
                Assert.That(NavMesh.SamplePosition(destination, out var to, .8f, NavMesh.AllAreas), Is.True, area);
                var path = new NavMeshPath();
                Assert.That(NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path), Is.True, area);
                Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete), area);
            }
        }

        [UnityTest]
        public IEnumerator MapZoomKeepsMarkersTransparentToClicks()
        {
            var hud = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            yield return Until(() => hud.Q("map-hero") != null);
            var map = hud.Q("world-map");
            foreach (var name in new[] { "map-hero", "map-loot", "map-target", "map-route" })
                Assert.That(map.Q(name).pickingMode, Is.EqualTo(PickingMode.Ignore), name);
            float width = map.worldBound.width;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.M));
            yield return Until(() => hud.Q<Label>("map-key").text.Contains("Shrink"));
            yield return null;
            Assert.That(map.worldBound.width, Is.GreaterThanOrEqualTo(width));
            Assert.That(map.worldBound.width, Is.LessThanOrEqualTo(width * 2f + .1f));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.M));
            yield return Until(() => hud.Q<Label>("map-key").text.Contains("Enlarge"));
            yield return null;
            Assert.That(map.worldBound.width, Is.EqualTo(width).Within(.1f));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        }

        [UnityTest]
        public IEnumerator HudInventoryAndJournalResolveToBakedTextOnStartup()
        {
            var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var life = root.Q<Label>("health-value");
            var font = life.resolvedStyle.unityFontDefinition.fontAsset;
            Assert.That(font, Is.Not.Null);
            Assert.That(font.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Static));
            Assert.That(font.HasCharacters("Ravenwatch 120 / 120 · ×2 ○ ✓"), Is.True);

            VerifyText(root.Q<Label>("world-place"));
            VerifyText(root.Q<Label>("world-objective"));
            VerifyText(root.Q<Label>("active-RightMouse"));
            var bar = root.Q("active-bar");
            Assert.That(bar.Query<VisualElement>(className: "skill-mark").ToList(), Has.Count.EqualTo(ActiveSkills.SlotCount));
            foreach (var binding in bar.Query<Label>(className: "skill-key").ToList())
                VerifyText(binding);
            Assert.That(root.Query<VisualElement>(className: "seal-glass").ToList(), Has.Count.EqualTo(2));
            foreach (var glass in root.Query<VisualElement>(className: "seal-glass").ToList())
                Assert.That(glass.pickingMode, Is.EqualTo(PickingMode.Ignore));
            VerifyText(root.Q<Button>("open-inventory"));

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.J));
            var journal = root.Q<Label>("mission-journal");
            yield return Until(() => journal.resolvedStyle.display == DisplayStyle.Flex);
            VerifyText(journal);
            Assert.That(journal.text, Does.Contain("○"));

            var (sheet, _) = OpenCharacterSheet();
            yield return Until(() => sheet.IsOpen);
            yield return null;
            VerifyText(root.Q<Label>("character-heading"));
            VerifyText(root.Q<Label>("inventory-capacity"));
            VerifyText(root.Q<Button>("close-sheet"));

            void VerifyText(TextElement element)
            {
                Assert.That(element, Is.Not.Null);
                Assert.That(element.text, Is.Not.Empty, element.name);
                Assert.That(element.resolvedStyle.unityTextGenerator, Is.EqualTo(TextGeneratorType.Standard), element.name);
                Assert.That(element.resolvedStyle.unityFontDefinition.fontAsset, Is.SameAs(font), element.name);
            }
        }

        [UnityTest]
        public IEnumerator MouseClickMovesTheHeroAndCameraFollows()
        {
            var spawn = player.transform.position;
            var camera = Camera.main;
            var cameraStart = camera.transform.position;
            var target = new Vector3(1f, 0f, -6.5f);
            yield return Click(target, MouseButton.Left);
            yield return Until(() => player.IsNavigating);
            Assert.That(GameObject.Find("Click Destination"), Is.Not.Null);
            yield return Until(() => Vector3.Distance(player.transform.position, target) < .45f);
            yield return Until(() => GameObject.Find("Click Destination") == null);
            Assert.That(Vector3.Distance(camera.transform.position, cameraStart), Is.GreaterThan(2f));
            player.ResetToSpawn();
            Assert.That(Vector3.Distance(player.transform.position, spawn), Is.LessThan(.15f));
        }

        [UnityTest]
        public IEnumerator WatchstoneIsReachableAroundCisternAndUpdatesHud()
        {
            var destination = new Vector3(0f, 0f, 11.6f);
            var path = new NavMeshPath();
            var agent = player.GetComponent<NavMeshAgent>();
            Assert.That(agent.CalculatePath(destination, path), Is.True);
            Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete));
            Assert.That(path.corners.Length, Is.GreaterThan(2));
            Assert.That(player.TryMove(destination, out _), Is.True);

            var route = Object.FindAnyObjectByType<WatchstoneRoute>();
            yield return Until(() => route.Reached);
            yield return null;
            var hud = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Assert.That(hud.Q<Label>("objective").text, Is.EqualTo("Watchstone discovered"));
            foreach (var enemy in Object.FindAnyObjectByType<CombatEncounter>().Guardians)
                enemy.ReceiveHit(enemy.Vitals.Health);
            yield return null;
            Assert.That(hud.Q<Label>("objective").text, Is.EqualTo("Watchstone secured"));
        }

        [UnityTest]
        public IEnumerator UnreachableClickDoesNotReplaceCurrentRoute()
        {
            Assert.That(player.TryMove(new Vector3(1f, 0f, -6.5f), out var validTarget), Is.True);
            Assert.That(player.TryMove(new Vector3(200f, 0f, 200f), out _), Is.False);
            yield return Until(() => Vector3.Distance(player.transform.position, validTarget) < .4f);
        }

        [UnityTest]
        public IEnumerator LeftClickPursuesAndDefeatsATarget()
        {
            var enemy = WestGuardian();
            yield return WarpToCourtyard();
            yield return Click(enemy.transform.position + Vector3.up, MouseButton.Left);
            Assert.That(combat.Target, Is.SameAs(enemy));
            yield return Until(() => !enemy.Vitals.IsAlive);
            Assert.That(enemy.GetComponent<Collider>().enabled, Is.False);
            Assert.That(Object.FindAnyObjectByType<CombatEncounter>().Remaining, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator DefeatingSelectedEnemyContinuesAgainstNearbyAttacker()
        {
            var encounter = Object.FindAnyObjectByType<CombatEncounter>();
            var first = WestGuardian();
            var distant = encounter.Guardians.Single(enemy => enemy.name == "Fallen Watchman");
            var nearby = encounter.Guardians.Single(enemy => enemy != first && enemy != distant);
            yield return WarpToCourtyard();
            var origin = player.transform.position;
            Assert.That(first.GetComponent<NavMeshAgent>().Warp(origin + new Vector3(-.6f, 0, 1.15f)), Is.True);
            Assert.That(nearby.GetComponent<NavMeshAgent>().Warp(origin + new Vector3(.7f, 0, 1.5f)), Is.True);
            first.ReceiveHit(first.Vitals.Health - 1);
            nearby.ReceiveHit(nearby.Vitals.Health - 1);
            yield return Click(first.transform.position + Vector3.up, MouseButton.Left);
            Assert.That(combat.Target, Is.SameAs(first));
            yield return Until(() => combat.Target == nearby);
            Assert.That(first.Vitals.IsAlive, Is.False);
            yield return Until(() => !nearby.Vitals.IsAlive);
            yield return null;
            Assert.That(combat.Target, Is.Null);
            Assert.That(distant.Vitals.IsAlive, Is.True);
        }

        [UnityTest]
        public IEnumerator HuntingBowAttacksSkeletonFromRange()
        {
            var definition = Resources.FindObjectsOfTypeAll<ItemDefinition>()
                .Single(item => item.Id == "ravenwatch_hunting_bow");
            var inventory = player.GetComponent<HeroInventory>();
            var table = Resources.FindObjectsOfTypeAll<LootTable>().Single(entry => entry.name == "Crypt Weapons");
            var saved = new SavedItem(table.Generate(new System.Random(5)), Vector2Int.zero, true)
                { id = definition.Id, rarity = ItemRarity.Common, affix = default, prefix = null };
            inventory.Restore(new[] { saved }, new[] { definition });
            Assert.That(inventory.Equipped(EquipmentSlot.Weapon)?.Definition, Is.SameAs(definition));
            var enemy = WestGuardian();
            yield return WarpToCourtyard();
            var origin = player.transform.position;
            Assert.That(Vector3.Distance(origin, enemy.transform.position), Is.GreaterThan(combat.Vitals.Profile.Primary.Range));
            int health = enemy.Vitals.Health;
            yield return Click(enemy.transform.position + Vector3.up, MouseButton.Left);
            yield return Until(() => enemy.Vitals.Health < health);
            Assert.That(Vector3.Distance(origin, player.transform.position), Is.LessThan(.25f));
        }

        [UnityTest]
        public IEnumerator ClickingTheTombArchersBowSelectsTheSkeleton()
        {
            var world = Object.FindAnyObjectByType<WorldJourney>();
            var kael = world.MapSites.Single(site => site.Action == SiteAction.Talk);
            Assert.That(world.Travel(WorldArea.Camp), Is.True);
            var agent = player.GetComponent<NavMeshAgent>();
            Assert.That(agent.Warp(kael.transform.position + Vector3.back), Is.True);
            Assert.That(world.Interact(kael), Is.True);
            world.ConfirmDialogue();
            Assert.That(world.Travel(WorldArea.Cemetery), Is.True);
            var entrance = world.MapSites.Single(site => site.Area == WorldArea.Cemetery && site.Destination == WorldArea.Cellars);
            Assert.That(world.IsSiteVisible(entrance), Is.False);
            Assert.That(agent.Warp(entrance.transform.position + Vector3.back * 2f), Is.True);
            Assert.That(world.IsSiteVisible(entrance), Is.True);
            var archer = world.Expedition.Patrol.Single(enemy => enemy.name == "Tomb Archer");
            var bow = archer.GetComponentsInChildren<BoxCollider>().Single(box => box.name == "Tomb archer bow");
            var body = archer.GetComponent<CapsuleCollider>();
            Assert.That(agent.Warp(archer.transform.position + Vector3.back * 5), Is.True);
            yield return Until(() => Vector3.Distance(Camera.main.transform.position - new Vector3(-13f, 19.3f, -13f), player.transform.position) < 1f);
            var camera = Camera.main;
            var tip = new[] { -.57f, .57f, -.4f, .4f }.Select(height =>
                bow.transform.TransformPoint(new Vector3(0, height, .09f))).First(point =>
                !body.Raycast(camera.ScreenPointToRay(camera.WorldToScreenPoint(point)), out _, 100));
            Vector2 screen = camera.WorldToScreenPoint(tip);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
            var navigation = Object.FindAnyObjectByType<ClickNavigation>();
            yield return Until(() => navigation.HoveredEnemy == archer);
            yield return Click(tip, MouseButton.Left);
            Assert.That(combat.Target, Is.SameAs(archer));
            archer.ReceiveHit(archer.Vitals.Health);
            Assert.That(bow.enabled, Is.False);
            archer.ResetEnemy();
            Assert.That(bow.enabled, Is.True);
        }

        [UnityTest]
        public IEnumerator VisibleMeshOutsideTheBodyCapsuleAcceptsHoverAndAttack()
        {
            var enemy = WestGuardian();
            yield return WarpToCourtyard();
            var camera = Camera.main;
            var navigation = Object.FindAnyObjectByType<ClickNavigation>();
            var part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            part.GetComponent<Collider>().enabled = false;
            part.transform.SetParent(enemy.transform, false);
            part.transform.localScale = Vector3.one * .55f;
            var point = enemy.transform.position + Vector3.up * 1.4f + camera.transform.right * 1.65f;
            part.transform.position = point;
            Vector2 screen = camera.WorldToScreenPoint(point);
            var ray = camera.ScreenPointToRay(screen);
            Assert.That(enemy.GetComponent<Collider>().Raycast(ray, out _, 100f), Is.False);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
            yield return null;
            Assert.That(navigation.HoveredEnemy, Is.SameAs(enemy));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen }.WithButton(MouseButton.Left));
            yield return null;
            Assert.That(combat.Target, Is.SameAs(enemy));
            Object.Destroy(part);
        }

        [UnityTest]
        public IEnumerator TabSelectsNearestThenCyclesWithoutRepeating()
        {
            yield return WarpToCourtyard();
            var first = WestGuardian();
            var second = Object.FindAnyObjectByType<CombatEncounter>().Guardians.First(e => e != first);
            var agent = second.GetComponent<NavMeshAgent>();
            Assert.That(agent.Warp(player.transform.position + new Vector3(4f, 0, -2.5f)), Is.True);
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab));
            yield return null;
            Assert.That(combat.Target, Is.SameAs(first));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab));
            yield return null;
            Assert.That(combat.Target, Is.SameAs(second));
        }

        [UnityTest]
        public IEnumerator ShiftClickOnEmptyGroundKeepsAttackTarget()
        {
            yield return WarpToCourtyard();
            var enemy = WestGuardian();
            Assert.That(combat.SelectTarget(enemy), Is.True);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
            yield return null;
            yield return Click(player.transform.position + Vector3.back * 2f, MouseButton.Left);
            Assert.That(combat.Target, Is.SameAs(enemy));
        }

        [UnityTest]
        public IEnumerator LeftClickBesideAnEnemySelectsIt()
        {
            var enemy = WestGuardian();
            yield return WarpToCourtyard();
            Vector3 point = enemy.transform.position + Camera.main.transform.right * .95f;
            Vector3 screen = Camera.main.WorldToScreenPoint(point);
            Assert.That(enemy.GetComponent<Collider>().Raycast(Camera.main.ScreenPointToRay(screen), out _, 100f), Is.False);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
            var hud = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var status = hud.Q<Label>("target-state");
            yield return Until(() => status.text == "LMB  ATTACK");
            Assert.That(hud.Q<Label>("target-name").text, Is.EqualTo(enemy.name));
            Assert.That(hud.Q<Label>("target-health-value").text, Does.Contain(enemy.Vitals.Health.ToString()));
            yield return Until(() => enemy.GetComponentsInChildren<MeshRenderer>().Any(renderer => renderer.name == "Outline surface"));
            yield return Click(point, MouseButton.Left);
            Assert.That(combat.Target, Is.SameAs(enemy));
            yield return Until(() => status.text == "ATTACKING");
            var marker = GameObject.Find("Attack target marker").GetComponent<LineRenderer>();
            Assert.That(marker.enabled, Is.True);
            Assert.That(Vector3.Distance(marker.transform.position, enemy.transform.position), Is.LessThan(.15f));
        }

        [UnityTest]
        public IEnumerator WarriorBuildsAThreeHitComboAndShowsActualDamage()
        {
            var enemy = Object.FindObjectsByType<RavenwatchEnemy>().Single(foe => foe.name == "Fallen Watchman");
            var start = enemy.transform.position + Vector3.back * 1.35f;
            Assert.That(NavMesh.SamplePosition(start, out var surface, .5f, NavMesh.AllAreas), Is.True);
            Assert.That(player.GetComponent<NavMeshAgent>().Warp(surface.position), Is.True);
            Assert.That(combat.SelectTarget(enemy), Is.True);
            int health = enemy.Vitals.Health;
            int damage = player.GetComponent<HeroStats>().MeleeDamage;
            int heavy = Mathf.RoundToInt(damage * 1.5f);

            yield return Until(() => enemy.Vitals.Health < health);
            Assert.That(enemy.Vitals.Health, Is.EqualTo(health - damage));
            Assert.That(combat.ComboHits, Is.EqualTo(1));
            yield return Until(() => enemy.Vitals.Health < health - damage);
            Assert.That(enemy.Vitals.Health, Is.EqualTo(health - damage * 2));
            Assert.That(combat.ComboHits, Is.EqualTo(2));
            yield return Until(() => enemy.Vitals.Health < health - damage * 2);
            Assert.That(enemy.Vitals.Health, Is.EqualTo(health - damage * 2 - heavy));
            Assert.That(combat.ComboHits, Is.Zero);
            var hud = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Assert.That(hud.Q("damage-numbers").Children().OfType<Label>().Any(label => label.text == heavy.ToString()), Is.True);
        }

        [UnityTest]
        public IEnumerator SorcererEchoSplashesOnceAndKeepsComboThroughDodge()
        {
            var enemy = PrepareCasterCombo(HeroClass.Sorcerer);
            var neighbor = WestGuardian();
            var neighborAgent = neighbor.GetComponent<NavMeshAgent>();
            var nearby = enemy.transform.position + Vector3.left * 2.3f;
            Assert.That(NavMesh.SamplePosition(nearby, out var surface, .5f, NavMesh.AllAreas), Is.True);
            Assert.That(neighborAgent.Warp(surface.position), Is.True);
            neighborAgent.isStopped = true;
            int health = enemy.Vitals.Health;
            int neighborHealth = neighbor.Vitals.Health;
            int damage = player.GetComponent<HeroStats>().MeleeDamage;
            float mana = combat.Vitals.Mana;

            Assert.That(combat.SelectTarget(enemy), Is.True);
            yield return Until(() => combat.ComboHits == 1);
            Assert.That(combat.TryStep(player.transform.position + Vector3.back * 2f), Is.True);
            Assert.That(combat.Target, Is.SameAs(enemy));
            Assert.That(combat.ComboHits, Is.EqualTo(1));
            yield return Until(() => combat.ComboHits == 2);
            Assert.That(neighbor.Vitals.Health, Is.EqualTo(neighborHealth));
            yield return Until(() => neighbor.Vitals.Health < neighborHealth);
            Assert.That(neighbor.Vitals.Health, Is.EqualTo(neighborHealth - Mathf.RoundToInt(damage * .65f)));
            Assert.That(enemy.Vitals.Health, Is.EqualTo(health - damage * 3));
            Assert.That(combat.Vitals.Mana, Is.EqualTo(mana));
        }

        [UnityTest]
        public IEnumerator NecromancerSiphonHealsFromActualDamageOnThirdHit()
        {
            var enemy = PrepareCasterCombo(HeroClass.Necromancer);
            int damage = player.GetComponent<HeroStats>().MeleeDamage;
            enemy.ReceiveHit(enemy.Vitals.Health - (damage * 2 + 5));
            Assert.That(combat.Vitals.TakeDamage(35), Is.True);
            combat.Vitals.Protect(3f);
            int wounded = combat.Vitals.Health;

            Assert.That(combat.SelectTarget(enemy), Is.True);
            yield return Until(() => combat.ComboHits == 2);
            Assert.That(enemy.Vitals.Health, Is.EqualTo(5));
            Assert.That(combat.Vitals.Health, Is.EqualTo(wounded));
            yield return Until(() => !enemy.Vitals.IsAlive);
            Assert.That(combat.Vitals.Health, Is.EqualTo(wounded + 2));
            var hud = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Assert.That(hud.Q("damage-numbers").Children().OfType<Label>()
                .Any(label => label.text == "+2" && label.ClassListContains("healing-number")), Is.True);
        }

        private RavenwatchEnemy PrepareCasterCombo(HeroClass hero)
        {
            Assert.That(player.GetComponent<HeroProgression>().ChooseClass(hero), Is.True);
            combat.Vitals.Restore();
            var enemy = Object.FindObjectsByType<RavenwatchEnemy>().Single(foe => foe.name == "Fallen Watchman");
            var start = enemy.transform.position + Vector3.back * 1.35f;
            Assert.That(NavMesh.SamplePosition(start, out var surface, .5f, NavMesh.AllAreas), Is.True);
            Assert.That(player.GetComponent<NavMeshAgent>().Warp(surface.position), Is.True);
            return enemy;
        }

        [UnityTest]
        public IEnumerator PerfectStepRewardsOnlyTheFirstSuccessfulHit()
        {
            yield return WarpToCourtyard();
            var enemy = WestGuardian();
            var effects = combat.Feedback;
            yield return Until(() => effects.GetComponentsInChildren<LineRenderer>()
                .Any(line => line.enabled && line.positionCount == 19 && line.widthMultiplier > .14f));
            int health = combat.Vitals.Health;
            Assert.That(combat.TryStep(player.transform.position + Vector3.back * 3f), Is.True);
            yield return Until(() => combat.CounterRemaining > 0f);
            Assert.That(combat.Vitals.Health, Is.EqualTo(health));
            int before = enemy.Vitals.Health;
            int normal = player.GetComponent<HeroStats>().MeleeDamage;
            Assert.That(combat.SelectTarget(enemy), Is.True);
            yield return Until(() => enemy.Vitals.Health < before);
            int after = enemy.Vitals.Health;
            Assert.That(before - after, Is.EqualTo(Mathf.RoundToInt(normal * 1.35f)));
            Assert.That(combat.CounterRemaining, Is.Zero);
            yield return Until(() => enemy.Vitals.Health < after);
            Assert.That(after - enemy.Vitals.Health, Is.EqualTo(normal));
        }

        [UnityTest]
        public IEnumerator SteppingWithoutIncomingDamageGivesNoCounter()
        {
            Assert.That(combat.TryStep(player.transform.position + Vector3.forward * 2f), Is.True);
            yield return new WaitForSeconds(.3f);
            Assert.That(combat.CounterRemaining, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ShieldBashOpensExactlyOneCriticalPrimary()
        {
            yield return WarpToCourtyard();
            var enemy = WestGuardian();
            var encounter = Object.FindAnyObjectByType<CombatEncounter>();
            encounter.HitArea(enemy.transform.position, .25f, 1, 0, source: ActiveSkill.ShieldBash);
            Assert.That(enemy.Stunned && enemy.Exposed, Is.True);
            Assert.That(enemy.ReceivePrimary(0), Is.Zero);
            Assert.That(enemy.Exposed, Is.True);
            Assert.That(enemy.ReceivePrimary(4), Is.EqualTo(6));
            Assert.That(enemy.ReceivePrimary(4), Is.EqualTo(4));
            Assert.That(enemy.Exposed, Is.False);
            enemy.ResetEnemy();
            Assert.That(enemy.Stunned, Is.False);
        }

        [UnityTest]
        public IEnumerator FrostExpiresBeforeExposureAndPoisonRefreshesWithoutStacking()
        {
            yield return WarpToCourtyard();
            var enemy = WestGuardian();
            var encounter = Object.FindAnyObjectByType<CombatEncounter>();
            encounter.HitArea(enemy.transform.position, .25f, 1, 0, true, source: ActiveSkill.FrostRing);
            Assert.That(enemy.Frozen, Is.True);
            yield return new WaitForSeconds(.8f);
            Assert.That(enemy.Frozen, Is.False);
            Assert.That(enemy.Exposed, Is.True);
            for (int i = 0; i < 2; i++)
                encounter.HitArea(enemy.transform.position, .25f, 1, 0, source: ActiveSkill.GraveMist);
            int before = enemy.Vitals.Health;
            Assert.That(enemy.Poisoned, Is.True);
            yield return Until(() => enemy.Vitals.Health < before);
            Assert.That(before - enemy.Vitals.Health, Is.EqualTo(2));
            enemy.ResetEnemy();
            Assert.That(enemy.Poisoned || enemy.Exposed || enemy.Frozen, Is.False);
        }

        [UnityTest]
        public IEnumerator GuardCannotHitBehindItsTelegraph()
        {
            yield return WarpToCourtyard();
            var effects = combat.Feedback;
            LineRenderer warning = null;
            yield return Until(() => (warning = effects.GetComponentsInChildren<LineRenderer>()
                .FirstOrDefault(line => line.enabled && line.positionCount == 19)) != null);

            var origin = warning.GetPosition(0) - Vector3.up * .09f;
            var forward = (warning.GetPosition(9) - warning.GetPosition(0)).normalized;
            var behind = origin - forward * 1.05f;
            Assert.That(NavMesh.SamplePosition(behind, out var surface, .35f, NavMesh.AllAreas), Is.True);
            Assert.That(player.GetComponent<NavMeshAgent>().Warp(surface.position), Is.True);
            int health = combat.Vitals.Health;
            yield return Until(() => effects.GetComponentsInChildren<LineRenderer>()
                .Any(line => line.enabled && line.positionCount == 15));
            Assert.That(combat.Vitals.Health, Is.EqualTo(health));
        }

        [UnityTest]
        public IEnumerator RightClickSpendsManaAndDamagesOnlyTheTargetArea()
        {
            var enemy = WestGuardian();
            var distant = Object.FindObjectsByType<RavenwatchEnemy>().Single(foe => foe.name == "Fallen Watchman");
            float initialMana = combat.Vitals.Mana;
            var attack = combat.Vitals.Profile.Skill;
            Assert.That(combat.TryCast(enemy.transform.position), Is.False);
            Assert.That(combat.Vitals.Mana, Is.EqualTo(initialMana));

            yield return WarpToCourtyard();
            yield return Click(enemy.transform.position + Vector3.up, MouseButton.Right);
            Assert.That(combat.Vitals.Mana, Is.EqualTo(initialMana - attack.ManaCost));
            Assert.That(combat.TryCast(enemy.transform.position), Is.False);
            yield return Until(() => enemy.Vitals.Health < enemy.Vitals.Profile.Health);
            Assert.That(enemy.Vitals.Health, Is.EqualTo(enemy.Vitals.Profile.Health - attack.Damage));
            Assert.That(distant.Vitals.Health, Is.EqualTo(distant.Vitals.Profile.Health));
            Assert.That(combat.CooldownRemaining(ActiveSkill.VeilBurst), Is.GreaterThan(0f));
            yield return Until(() => combat.SkillReady);
            Assert.That(combat.Vitals.TrySpendMana(Mathf.FloorToInt(combat.Vitals.Mana)), Is.True);
            Assert.That(combat.TryCast(enemy.transform.position), Is.False);
        }

        [UnityTest]
        public IEnumerator BufferedDodgeFiresAfterTheQueuedCastLands()
        {
            yield return WarpToCourtyard();
            var enemy = WestGuardian();
            int health = enemy.Vitals.Health;
            float mana = combat.Vitals.Mana;
            var before = player.transform.position;

            Assert.That(combat.TryCast(enemy.transform.position), Is.True);
            Assert.That(combat.RequestSkill(ActiveSkill.VeilStep, before + Vector3.back * 2f), Is.True);
            Assert.That(combat.IsBuffered(ActiveSkill.VeilStep), Is.True);
            Assert.That(player.transform.position, Is.EqualTo(before));
            yield return Until(() => Vector3.Distance(before, player.transform.position) > 1f);
            Assert.That(enemy.Vitals.Health, Is.EqualTo(health - combat.Vitals.Profile.Skill.Damage));
            Assert.That(combat.Vitals.Mana, Is.EqualTo(mana - combat.Vitals.Profile.Skill.ManaCost));
            Assert.That(combat.CooldownRemaining(ActiveSkill.VeilStep), Is.GreaterThan(.5f));
            Assert.That(combat.IsBuffered(ActiveSkill.VeilStep), Is.False);
        }

        [UnityTest]
        public IEnumerator BufferedSkillLetsTheWeaponHitAndCutsItsRecovery()
        {
            var enemy = Object.FindObjectsByType<RavenwatchEnemy>().Single(foe => foe.name == "Fallen Watchman");
            var start = enemy.transform.position + Vector3.back * 1.35f;
            Assert.That(NavMesh.SamplePosition(start, out var surface, .5f, NavMesh.AllAreas), Is.True);
            Assert.That(player.GetComponent<NavMeshAgent>().Warp(surface.position), Is.True);
            int health = enemy.Vitals.Health;
            float mana = combat.Vitals.Mana;
            Assert.That(combat.SelectTarget(enemy), Is.True);
            yield return Until(() => combat.CooldownRemaining(ActiveSkill.VeilBurst) > 0f);
            Assert.That(enemy.Vitals.Health, Is.EqualTo(health));
            Assert.That(combat.RequestSkill(ActiveSkill.VeilBurst, enemy.transform.position), Is.True);
            Assert.That(combat.IsBuffered(ActiveSkill.VeilBurst), Is.True);
            Assert.That(combat.Vitals.Mana, Is.EqualTo(mana));
            yield return Until(() => combat.Vitals.Mana < mana);
            int strike = player.GetComponent<HeroStats>().MeleeDamage;
            Assert.That(enemy.Vitals.Health, Is.EqualTo(health - strike));
            yield return Until(() => enemy.Vitals.Health < health - strike);
            Assert.That(enemy.Vitals.Health, Is.EqualTo(health - strike - combat.Vitals.Profile.Skill.Damage));
            Assert.That(combat.IsBuffered(ActiveSkill.VeilBurst), Is.False);
        }

        [UnityTest]
        public IEnumerator ExpeditionCreaturesAndQueenHaveDistinctAnimatedModels()
        {
            var enemies = Object.FindObjectsByType<RavenwatchEnemy>(FindObjectsInactive.Include);
            var garments = new[]
            {
                "Penitent Monk", "Bellkeeper", "Blight Stalker", "Hollow Marauder", "Cinder Acolyte", "Ember Revenant"
            }.Select(name =>
            {
                var rig = Named(name).transform.Find("Enemy Pose");
                Assert.That(rig.Find("Sculpted enemy head/Sculpted face"), Is.Not.Null, name);
                return rig.Find("Layered enemy torso").GetComponent<MeshRenderer>().sharedMaterial;
            }).ToArray();
            Assert.That(garments.Distinct().Count(), Is.EqualTo(garments.Length));
            Assert.That(Named("Tomb Archer").GetComponentsInChildren<Transform>().Any(part => part.name == "Tomb archer bow"), Is.True);
            Assert.That(Named("Queen Elara").transform.Find("Elara Rig/Elara face and crown/Sculpted face"), Is.Not.Null);
            Assert.That(Named("Queen Elara").GetComponent<BossCombat>(), Is.Not.Null);

            var ash = Named("Ash Hound");
            var cinder = Named("Cinder Hound");
            foreach (var hound in new[] { ash, cinder })
            {
                var rig = hound.transform.Find("Enemy Pose");
                Assert.That(rig.Cast<Transform>().Count(part => part.name == "Front leg pivot"), Is.EqualTo(2));
                Assert.That(rig.Cast<Transform>().Count(part => part.name == "Hind leg pivot"), Is.EqualTo(2));
                Assert.That(rig.Find("Hound head pivot/Nose"), Is.Not.Null);
                Assert.That(rig.Find("Hound tail pivot/Tapered tail"), Is.Not.Null);
            }
            Assert.That(ash.transform.Find("Enemy Pose/Coal in the ridge"), Is.Null);
            Assert.That(cinder.transform.Find("Enemy Pose/Coal in the ridge"), Is.Not.Null);

            var head = ash.transform.Find("Enemy Pose/Hound head pivot");
            var frontLeg = ash.transform.Find("Enemy Pose/Front leg pivot");
            var rest = head.localRotation;
            float reach = ash.Vitals.Profile.Primary.Range;
            ash.GetComponent<LocomotionPose>().PlayAttack(.65f);
            yield return Until(() => Quaternion.Angle(rest, head.localRotation) > 3f &&
                Quaternion.Angle(Quaternion.identity, frontLeg.localRotation) > 2f);
            Assert.That(ash.Vitals.Profile.Primary.Range, Is.EqualTo(reach));

            RavenwatchEnemy Named(string name) => enemies.Single(enemy => enemy.name == name);
        }

        [UnityTest]
        public IEnumerator NearbyAttackersStaggerTheirImpacts()
        {
            yield return WarpToCourtyard();
            var guard = WestGuardian();
            var origin = player.transform.position;
            Assert.That(guard.GetComponent<NavMeshAgent>().Warp(origin + Vector3.forward * 1.2f), Is.True);
            var partner = Object.Instantiate(guard, origin + Vector3.back * 1.2f, Quaternion.identity);
            try
            {
                var hits = new System.Collections.Generic.List<float>();
                void Record(Vector3 position, int amount, CombatFeedback.NumberKind kind)
                {
                    if (kind == CombatFeedback.NumberKind.DamageToHero)
                        hits.Add(Time.time);
                }
                combat.Feedback.NumberShown += Record;
                try
                {
                    yield return Until(() => hits.Count >= 2);
                    Assert.That(hits[1] - hits[0], Is.GreaterThanOrEqualTo(.25f));
                }
                finally
                {
                    combat.Feedback.NumberShown -= Record;
                }
            }
            finally
            {
                Object.Destroy(partner.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator WardenSignalsSpecialAndResetsAfterInterruption()
        {
            var world = Object.FindAnyObjectByType<WorldJourney>();
            var kael = world.MapSites.Single(site => site.Action == SiteAction.Talk);
            Assert.That(world.Travel(WorldArea.Camp), Is.True);
            var agent = player.GetComponent<NavMeshAgent>();
            Assert.That(agent.Warp(kael.transform.position + Vector3.back), Is.True);
            Assert.That(world.Interact(kael), Is.True);
            world.ConfirmDialogue();
            Assert.That(world.Travel(WorldArea.Cemetery), Is.True);
            var warden = world.Expedition.Patrol.Single(enemy => enemy.name == "Grave Warden");
            Assert.That(warden.IsElite, Is.True);
            Assert.That(agent.Warp(warden.transform.position + Vector3.back * 1.2f), Is.True);
            combat.Vitals.Protect(15f);
            yield return Until(() => warden.Intent == "Grave shock");
            Object.FindAnyObjectByType<CombatEncounter>().HitArea(warden.transform.position, .25f,
                1, 0, source: ActiveSkill.ShieldBash);
            Assert.That(warden.Stunned, Is.True);
            Assert.That(warden.Intent, Is.Empty);
            warden.ResetEnemy();
            Assert.That(warden.Retreating || warden.Stunned, Is.False);
        }

        [UnityTest]
        public IEnumerator ForgeChargesOnceAndSocketsSurviveSave()
        {
            var inventory = player.GetComponent<HeroInventory>();
            var world = Object.FindAnyObjectByType<WorldJourney>();
            var merchant = world.MapSites.Single(site => site.Action == SiteAction.Trade);
            var table = Resources.FindObjectsOfTypeAll<LootTable>().Single(asset => asset.name == "Crypt Weapons");
            var random = new System.Random(5);
            var weapon = table.Generate(random);
            var original = weapon.Bonuses;
            Assert.That(inventory.Store(weapon) && inventory.Equip(weapon), Is.True);
            Assert.That(inventory.Socket(weapon, Inlay.Fang), Is.False);
            Assert.That(inventory.Forge(weapon, ItemRarity.Legendary), Is.False);
            Assert.That(world.Travel(WorldArea.Camp), Is.True);
            yield return null;
            yield return Click(merchant.transform.position + Vector3.up, MouseButton.Left);
            yield return Until(() => world.Merchant == merchant);
            for (int i = 0; i < 32 && inventory.Gold < 300; i++)
            {
                var stock = table.Generate(random);
                Assert.That(inventory.Store(stock) && world.SellToMerchant(stock), Is.True);
            }
            int before = inventory.Gold;
            Assert.That(inventory.Forge(weapon, ItemRarity.Set), Is.False);
            Assert.That(inventory.Socket(weapon, Inlay.Fang), Is.True);
            Assert.That(inventory.Socket(weapon, Inlay.Fang), Is.False);
            Assert.That(inventory.Socket(weapon, Inlay.Ruby), Is.True);
            Assert.That(inventory.Socket(weapon, Inlay.Sapphire), Is.True);
            Assert.That(inventory.Forge(weapon, ItemRarity.Legendary), Is.True);
            Assert.That(inventory.Forge(weapon, ItemRarity.Legendary), Is.False);
            Assert.That(inventory.Gold, Is.EqualTo(before - HeroInventory.LegendaryCost -
                HeroInventory.RuneCost - 2 * HeroInventory.GemCost));
            string json = JsonUtility.ToJson(new CampaignSave { items = inventory.Record() });
            inventory.Restore(JsonUtility.FromJson<CampaignSave>(json).items, table.Items);
            var restored = inventory.Equipped(EquipmentSlot.Weapon);
            Assert.That(restored.Rarity, Is.EqualTo(ItemRarity.Legendary));
            Assert.That(restored.Rune, Is.EqualTo(Inlay.Fang));
            Assert.That(restored.Gem, Is.EqualTo(Inlay.Sapphire));
            Assert.That(restored.Bonuses.Damage, Is.EqualTo(original.Damage + 11));
            Assert.That(restored.Bonuses.Health, Is.EqualTo(original.Health + 2));
        }

        [UnityTest]
        public IEnumerator BothSetsStackAndLoseOnlyBrokenThresholds()
        {
            var inventory = player.GetComponent<HeroInventory>();
            var catalog = Resources.FindObjectsOfTypeAll<ItemDefinition>()
                .Where(item => ItemRoll.Family(item.Slot) != RelicSet.None)
                .GroupBy(item => item.Slot).Select(group => group.First()).ToArray();
            Assert.That(catalog.Length, Is.EqualTo(6));
            var prototype = Resources.FindObjectsOfTypeAll<LootTable>().Single(asset => asset.name == "Crypt Armor")
                .Generate(new System.Random(5));
            inventory.Restore(catalog.Select(item => new SavedItem(prototype, default, true)
                { id = item.Id, equippedSlot = item.Slot, rarity = ItemRarity.Set, affix = default }).ToArray(), catalog);
            Assert.That(inventory.SetBonuses().Armor, Is.EqualTo(4));
            Assert.That(inventory.SetBonuses().LifeRegeneration, Is.EqualTo(1f));
            Assert.That(inventory.Unequip(EquipmentSlot.Shield), Is.True);
            Assert.That(inventory.SetBonuses().Armor, Is.Zero);
            Assert.That(inventory.SetBonuses().Health, Is.EqualTo(18));
            Assert.That(inventory.Unequip(EquipmentSlot.Helmet), Is.True);
            Assert.That(inventory.SetBonuses().Health, Is.Zero);
            Assert.That(inventory.SetBonuses().Damage, Is.EqualTo(5));
            Assert.That(inventory.Unequip(EquipmentSlot.Cloak), Is.True);
            Assert.That(inventory.SetBonuses().LifeRegeneration, Is.Zero);
            Assert.That(inventory.SetBonuses().Damage, Is.EqualTo(5));
            yield return null;
        }

        [UnityTest]
        public IEnumerator HeavyAttackWarningExpandsAndCancelsWithItsOwner()
        {
            var feedback = Object.FindFirstObjectByType<CombatFeedback>();
            var boss = Object.FindObjectsByType<BossCombat>(FindObjectsInactive.Include).First();
            feedback.Clear();
            var move = new BossMove("Test lane", BossShape.Lane, 5f, 1f, 2f, 1f, 25);
            feedback.BossMark(move, Vector3.zero, Vector3.forward, move.Windup, false, boss.transform);
            var lines = feedback.GetComponentsInChildren<LineRenderer>().Where(line => line.enabled)
                .OrderBy(line => line.GetPosition(1).z).ToArray();
            Assert.That(lines, Has.Length.EqualTo(2));
            Assert.That(lines[1].GetPosition(1).z, Is.EqualTo(move.Reach));
            float start = lines[0].GetPosition(1).z;
            yield return Until(() => lines[0].GetPosition(1).z > start + .15f);
            feedback.CancelWarning(boss.transform);
            Assert.That(lines.All(line => !line.enabled), Is.True);
        }

        [UnityTest]
        public IEnumerator GuardiansPursueAndAttackAndRestartRestoresTheEncounter()
        {
            var enemy = WestGuardian();
            var rig = enemy.transform.Find("Enemy Pose");
            Assert.That(rig.Find("Skeletal torso").GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.GreaterThan(900));
            Assert.That(rig.Find("Skeletal head/Cranium").GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.GreaterThan(300));
            Assert.That(rig.Find("Skeletal head/Individual teeth"), Is.Not.Null);
            var animatedLeg = rig.Find("Leg pivot");
            Assert.That(animatedLeg.Find("Femur, tibia, fibula and toes"), Is.Not.Null);
            var rest = animatedLeg.localRotation;
            var idlePosition = enemy.transform.position;
            var origin = player.transform.position;
            yield return WarpToCourtyard();
            yield return Until(() => Quaternion.Angle(rest, animatedLeg.localRotation) > 3f);
            yield return Until(() => combat.Vitals.Health < combat.Vitals.Profile.Health);
            Assert.That(Vector3.Distance(enemy.transform.position, idlePosition), Is.GreaterThan(.5f));
            enemy.ReceiveHit(enemy.Vitals.Health);
            combat.Vitals.TakeDamage(combat.Vitals.Health);
            yield return null;
            var hud = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Assert.That(hud.Q("defeated").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(combat.CanMove, Is.False);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
            yield return Until(() => combat.Vitals.IsAlive);
            Assert.That(combat.Vitals.Health, Is.EqualTo(combat.Vitals.Profile.Health));
            Assert.That(Vector3.Distance(player.transform.position, origin), Is.LessThan(.15f));
            Assert.That(Vector3.Distance(enemy.transform.position, idlePosition), Is.LessThan(.15f));
            Assert.That(Object.FindAnyObjectByType<CombatEncounter>().Remaining, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator HeroRegeneratesOnlyAfterLeavingCombat()
        {
            var world = Object.FindAnyObjectByType<WorldJourney>();
            var enemy = WestGuardian();
            var agent = enemy.GetComponent<NavMeshAgent>();
            var vitals = combat.Vitals;
            var rules = player.GetComponent<HeroProgression>().Rules;
            Assert.That(vitals.LifeRegeneration, Is.EqualTo(1f).Within(.001f));

            yield return WarpToCourtyard();
            agent.isStopped = true;
            Assert.That(vitals.TakeDamage(12), Is.True);
            int wounded = vitals.Health;
            vitals.Protect(rules.LifeRegenerationDelay + 3f);
            yield return new WaitForSeconds(rules.LifeRegenerationDelay + 1.1f);
            Assert.That(vitals.Health, Is.EqualTo(wounded), "A pursuing guard should prevent recovery.");

            Assert.That(world.Travel(WorldArea.Camp), Is.True);
            yield return new WaitForSeconds(rules.LifeRegenerationDelay - .2f);
            Assert.That(vitals.Health, Is.EqualTo(wounded));
            yield return Until(() => vitals.Health > wounded);
            Assert.That(vitals.Health, Is.EqualTo(wounded + 1));
        }

        [UnityTest]
        public IEnumerator RewardsGrantOneLevelAndCharacterSheetSpendsItsPoints()
        {
            var progression = player.GetComponent<HeroProgression>();
            var stats = player.GetComponent<HeroStats>();
            var skeletons = Object.FindObjectsByType<RavenwatchEnemy>().Where(foe => foe.name == "Restless Dead").ToArray();
            foreach (var skeleton in skeletons)
                skeleton.ReceiveHit(skeleton.Vitals.Health);
            skeletons[0].ReceiveHit(1000);
            Assert.That(progression.Level, Is.EqualTo(2));
            Assert.That(progression.Experience, Is.EqualTo(5));
            Assert.That(progression.AttributePoints, Is.EqualTo(5));
            Assert.That(progression.SkillPoints, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<GroundLoot>().Count(drop => drop.Item != null), Is.EqualTo(2));

            var (sheet, hud) = OpenCharacterSheet();
            yield return Until(() => sheet.IsOpen);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(hud.Q<Label>("character-heading").text, Does.Contain("Level 2"));
            int baseDamage = stats.MeleeDamage;
            int baseHealth = combat.Vitals.MaxHealth;
            float baseRecovery = combat.Vitals.LifeRegeneration;
            int baseSkill = stats.SkillDamage;
            Submit(hud.Q<Button>("spend-Strength"));
            Submit(hud.Q<Button>("spend-Vitality"));
            Submit(hud.Q<Button>("train-veil"));
            yield return null;
            Assert.That(progression.AttributePoints, Is.EqualTo(3));
            Assert.That(progression.SkillPoints, Is.Zero);
            Assert.That(progression.VeilBurstRank, Is.EqualTo(2));
            Assert.That(stats.MeleeDamage, Is.EqualTo(baseDamage + progression.Rules.DamagePerStrength));
            Assert.That(combat.Vitals.MaxHealth, Is.EqualTo(baseHealth + progression.Rules.HealthPerVitality));
            Assert.That(combat.Vitals.LifeRegeneration, Is.EqualTo(baseRecovery + .15f).Within(.001f));
            Assert.That(hud.Q<Label>("character-summary").text, Does.Contain("Life regen"));
            Assert.That(stats.SkillDamage, Is.EqualTo(baseSkill + progression.Rules.DamagePerSkillRank));

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return Until(() => !sheet.IsOpen);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
            yield return Until(() => skeletons.All(foe => foe.Vitals.IsAlive));
            Assert.That(progression.Level, Is.EqualTo(2));
            Assert.That(combat.Vitals.Health, Is.EqualTo(combat.Vitals.MaxHealth));
            Assert.That(Object.FindObjectsByType<GroundLoot>(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator ClickPicksUpLootAndEquipmentChangesDamageAndAppearance()
        {
            var inventory = player.GetComponent<HeroInventory>();
            var stats = player.GetComponent<HeroStats>();
            var enemy = WestGuardian();
            enemy.ReceiveHit(enemy.Vitals.Health);
            var drop = Object.FindObjectsByType<GroundLoot>().Single(candidate => candidate.Item != null);
            var item = drop.Item;
            var loot = Object.FindAnyObjectByType<LootRewards>();
            Assert.That(loot.TryPickup(drop, player.transform.position), Is.False);
            yield return WarpToCourtyard();
            yield return Click(drop.transform.position + Vector3.up * .39f, MouseButton.Left);
            yield return Until(() => inventory.Entries.Count == 1);
            Assert.That(inventory.Entries[0].Item, Is.SameAs(item));
            Assert.That(loot.TryPickup(drop, player.transform.position), Is.False);

            var (sheet, hud) = OpenCharacterSheet();
            yield return Until(() => sheet.IsOpen);
            var blade = player.GetComponentsInChildren<MeshRenderer>(true).Single(mesh => mesh.name == "Blade");
            Assert.That(blade.gameObject.activeInHierarchy, Is.False);
            var initialMaterial = blade.sharedMaterial;
            int initialDamage = stats.MeleeDamage;
            Assert.That(hud.Q<Button>("item-0-0").Q<Image>("item-portrait").sprite, Is.Not.Null);
            Assert.That(inventory.Grid, Is.EqualTo(new Vector2Int(16, 8)));
            Assert.That(hud.Q("inventory-board").Query<VisualElement>(className: "inventory-cell").ToList(), Has.Count.EqualTo(128));
            Assert.That(hud.Q<Label>("inventory-capacity").text, Does.EndWith("/ 128 cells"));
            var tile = hud.Q<Button>("item-0-0");
            yield return ClickButton(hud.Q<Button>("highlight-Socketed"));
            Assert.That(tile.ClassListContains("muted-item"), Is.True);
            yield return ClickButton(hud.Q<Button>("highlight-All"));
            Assert.That(tile.ClassListContains("muted-item"), Is.False);
            Assert.That(hud.Q<Button>("item-0-0"), Is.SameAs(tile));
            yield return ClickButton(hud.Q<Button>("item-0-0"));
            yield return ClickButton(hud.Q<Button>("open-forge"));
            Assert.That(hud.Q("forge-panel").style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(hud.Q("inventory-filters").style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(hud.Q("forge-panel").Query<Label>(className: "threshold").ToList(), Has.Count.EqualTo(4));
            Assert.That(hud.Q("inventory-board").style.display.value, Is.EqualTo(DisplayStyle.None));
            yield return ClickButton(hud.Q<Button>("open-forge"));
            Assert.That(hud.Q("inventory-board").style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(hud.Q<Label>("item-detail").text, Does.Contain(item.DisplayName));
            Assert.That(hud.Q<Image>("detail-portrait").sprite, Is.Not.Null);
            yield return ClickButton(hud.Q<Button>("weapon-slot"));
            Assert.That(inventory.Equipped(EquipmentSlot.Weapon), Is.SameAs(item));
            Assert.That(inventory.Entries, Is.Empty);
            Assert.That(blade.gameObject.activeInHierarchy, Is.False);
            var equipped = player.GetComponentInChildren<EquipmentModel>();
            Assert.That(equipped.name, Is.EqualTo(item.Definition.DisplayName));
            Assert.That(equipped.GetComponentInChildren<MeshRenderer>().sharedMaterial, Is.SameAs(item.Definition.Material));
            Assert.That(equipped.GetComponentInChildren<MeshFilter>().sharedMesh, Is.Not.SameAs(blade.GetComponent<MeshFilter>().sharedMesh));
            Assert.That(hud.Q<Image>("weapon-portrait").sprite, Is.SameAs(hud.Q<Image>("detail-portrait").sprite));
            Assert.That(stats.MeleeDamage, Is.EqualTo(initialDamage + item.Bonuses.Damage));

            yield return ClickButton(hud.Q<Button>("equip-item"));
            Assert.That(blade.sharedMaterial, Is.SameAs(initialMaterial));
            Assert.That(blade.gameObject.activeInHierarchy, Is.False);
            Assert.That(hud.Q<Image>("weapon-portrait").sprite, Is.Null);
            Assert.That(player.GetComponentInChildren<EquipmentModel>(), Is.Null);
            Assert.That(stats.MeleeDamage, Is.EqualTo(initialDamage));
            Assert.That(inventory.Entries[0].Item, Is.SameAs(item));
            yield return ClickButton(hud.Q<Button>("item-0-0"), MouseButton.Right);
            Assert.That(inventory.Equipped(EquipmentSlot.Weapon), Is.SameAs(item));
            yield return ClickButton(hud.Q<Button>("equip-item"));
            yield return ClickButton(hud.Q<Button>("drop-item"));
            Assert.That(inventory.Entries, Is.Empty);
            Assert.That(Object.FindObjectsByType<GroundLoot>().Single(candidate => candidate.Item != null).Item, Is.SameAs(item));
        }

        [UnityTest]
        public IEnumerator InventoryButtonAndNearbyLootWorkWithoutAimingAtTheDrop()
        {
            var sheet = Object.FindAnyObjectByType<CharacterSheet>();
            var hud = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var bag = player.GetComponent<HeroInventory>();
            var loot = Object.FindAnyObjectByType<LootRewards>();
            var enemy = WestGuardian();
            enemy.ReceiveHit(enemy.Vitals.Health);
            var drops = Object.FindObjectsByType<GroundLoot>();
            var drop = drops.Single(candidate => candidate.Item != null);
            var item = drop.Item;

            var inventoryButton = hud.Q<Button>("open-inventory");
            var pickupButton = hud.Q<Button>("pickup-nearby");
            yield return ClickButton(inventoryButton);
            Assert.That(sheet.IsOpen, Is.True);
            Assert.That(player.IsNavigating, Is.False);
            yield return ClickButton(hud.Q<Button>("close-sheet"));
            Assert.That(sheet.IsOpen, Is.False);

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            Assert.That(bag.Entries, Is.Empty);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;

            var agent = player.GetComponent<NavMeshAgent>();
            Assert.That(agent.Warp(drop.transform.position), Is.True);
            yield return Until(() => pickupButton.resolvedStyle.display == DisplayStyle.Flex);
            Assert.That(pickupButton.text, Does.Contain(item.DisplayName));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return Until(() => bag.Entries.Count == 1);
            Assert.That(bag.Entries[0].Item, Is.SameAs(item));

            Assert.That(loot.DropFromInventory(item, player.transform), Is.True);
            var returned = Object.FindObjectsByType<GroundLoot>().Single(candidate => candidate.Item == item);
            Assert.That(agent.Warp(returned.transform.position), Is.True);
            yield return Until(() => pickupButton.resolvedStyle.display == DisplayStyle.Flex);
            yield return ClickButton(pickupButton);
            Assert.That(bag.Entries.Count, Is.EqualTo(1));
            Assert.That(player.IsNavigating, Is.False);
        }

        [UnityTest]
        public IEnumerator EnemyPotionsCanBePickedUpUsedInCombatAndSaved()
        {
            var encounter = Object.FindAnyObjectByType<CombatEncounter>();
            var hud = Object.FindAnyObjectByType<ExplorationHud>().GetComponent<UIDocument>();
            var potionCooldown = hud.rootVisualElement.Q<Label>("potion-cooldown");
            var lifePotion = hud.rootVisualElement.Q<Button>("life-potions");
            var manaPotion = hud.rootVisualElement.Q<Button>("mana-potions");
            var bag = player.GetComponent<HeroInventory>();
            var agent = player.GetComponent<NavMeshAgent>();
            var vitals = combat.Vitals;
            encounter.Guardians[0].ReceiveHit(encounter.Guardians[0].Vitals.Health);
            encounter.Guardians[1].ReceiveHit(encounter.Guardians[1].Vitals.Health);
            var drops = Object.FindObjectsByType<GroundLoot>();
            var life = drops.Single(drop => drop.Potion == PotionKind.Life);
            var mana = drops.Single(drop => drop.Potion == PotionKind.Mana);
            Assert.That(agent.Warp(life.transform.position), Is.True);
            yield return Tap(Key.F);
            Assert.That(bag.PotionCount(PotionKind.Life), Is.EqualTo(1));
            Assert.That(agent.Warp(mana.transform.position), Is.True);
            yield return Tap(Key.F);
            Assert.That(bag.PotionCount(PotionKind.Mana), Is.EqualTo(1));
            Assert.That(bag.Entries, Is.Empty);

            yield return PointAt(manaPotion);
            var hover = hud.rootVisualElement.Q("potion-hover");
            Assert.That(hover.resolvedStyle.visibility, Is.EqualTo(Visibility.Visible));
            Assert.That(hover.Q<Label>("potion-hover-recovery").text,
                Is.EqualTo($"Restores up to {Mathf.CeilToInt(vitals.MaxMana * .4f)} Mana (40% of max)"));
            Assert.That(hover.Q<Label>("potion-hover-current").text, Is.EqualTo("Current recovery: +0 Mana"));
            yield return PointAt(lifePotion);
            yield return Tap(Key.Digit1);
            Assert.That(bag.PotionCount(PotionKind.Life), Is.EqualTo(1), "Full life must not consume a potion.");
            Assert.That(potionCooldown.text, Is.EqualTo("Life is full"));
            Assert.That(vitals.TakeDamage(70), Is.True);
            int wounded = vitals.Health;
            Assert.That(combat.TryCast(player.transform.position), Is.True);
            Assert.That(combat.CanMove, Is.False);
            yield return null;
            Assert.That(hover.Q<Label>("potion-hover-current").text,
                Is.EqualTo($"Current recovery: +{Mathf.CeilToInt(vitals.MaxHealth * .35f)} Life"));
            yield return ClickButton(lifePotion);
            Assert.That(vitals.Health, Is.EqualTo(wounded + Mathf.CeilToInt(vitals.MaxHealth * .35f)));
            Assert.That(bag.PotionCount(PotionKind.Life), Is.Zero);
            Assert.That(potionCooldown.text, Does.StartWith("Potions  ").And.EndWith("s"));
            yield return ClickButton(manaPotion);
            Assert.That(bag.PotionCount(PotionKind.Mana), Is.EqualTo(1), "Potions share a cooldown.");
            yield return Until(() => combat.PotionCooldown == 0f);
            yield return null;
            Assert.That(potionCooldown.text, Is.Empty);
            yield return ClickButton(lifePotion);
            Assert.That(potionCooldown.text, Is.EqualTo("No life potions"));
            yield return Tap(Key.Digit2);
            Assert.That(vitals.Mana, Is.EqualTo(vitals.MaxMana));
            Assert.That(bag.PotionCount(PotionKind.Mana), Is.Zero);

            Assert.That(bag.StorePotion(PotionKind.Mana), Is.True);
            var store = new CampaignSaveStore(saveFolder);
            yield return Until(() => store.Load()?.manaPotions == 1);
            yield return LoadCampaign();
            yield return null;
            var reloaded = Object.FindAnyObjectByType<HeroInventory>();
            Assert.That(reloaded.PotionCount(PotionKind.Mana), Is.EqualTo(1));
            Assert.That(reloaded.PotionCount(PotionKind.Life), Is.Zero);

            IEnumerator Tap(Key key)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator GamepadFocusShowsColoredEquipmentComparisonWithoutSelecting()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                var inventory = player.GetComponent<HeroInventory>();
                var armor = Resources.FindObjectsOfTypeAll<LootTable>().Single(table => table.name == "Crypt Armor");
                var coat = armor.Generate(new System.Random(12));
                inventory.Restore(new[]
                {
                    new SavedItem(coat, Vector2Int.zero, false) { affix = new ItemBonuses { Armor = 3 } },
                    new SavedItem(coat, new Vector2Int(2, 0), false) { affix = new ItemBonuses { Health = 6 } },
                    new SavedItem(coat, Vector2Int.zero, true) { affix = new ItemBonuses { Armor = 1 } }
                }, armor.Items);
                var equipped = inventory.Equipped(EquipmentSlot.Armor);
                var hud = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
                var popup = hud.Q("item-hover");
                var comparison = popup.Q<Label>("hover-comparison");

                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.Select));
                yield return Until(() => popup.resolvedStyle.visibility == Visibility.Visible &&
                    comparison.text.Contains("<color=#9de0a7>Armor +2</color>"), "Opening inventory previews the first focused item.");
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.DpadRight));
                yield return Until(() => comparison.text.Contains("<color=#9de0a7>Life +6</color>"),
                    "Moving focus to the next item updates its comparison.");
                Assert.That(comparison.text, Does.Contain("<color=#ff9b94>Armor -1</color>"));
                Assert.That(popup.Q<Label>("hover-stats").text, Does.Contain($"Life +{coat.Definition.BaseBonuses.Health + 6}"));
                Assert.That(hud.Q<Button>("equip-item").enabledSelf, Is.False);
                Assert.That(inventory.Equipped(EquipmentSlot.Armor), Is.SameAs(equipped));
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
            }
        }

        [UnityTest]
        public IEnumerator IdenticalArmorPortraitsShowTheirOwnRollsAndCompareAgainstEquippedArmor()
        {
            var inventory = player.GetComponent<HeroInventory>();
            var table = Resources.FindObjectsOfTypeAll<LootTable>().Single(asset => asset.name == "Crypt Armor");
            var coat = table.Generate(new System.Random(12));
            var records = new[]
            {
                new SavedItem(coat, Vector2Int.zero, false) { affix = new ItemBonuses { Armor = 3 } },
                new SavedItem(coat, new Vector2Int(2, 0), false) { affix = new ItemBonuses { Health = 6 } },
                new SavedItem(coat, Vector2Int.zero, true) { affix = new ItemBonuses { Armor = 1 } }
            };
            inventory.Restore(records, table.Items);

            var (sheet, hud) = OpenCharacterSheet();
            yield return Until(() => sheet.IsOpen);
            yield return null;
            var first = hud.Q<Button>("item-0-0");
            var second = hud.Q<Button>("item-2-0");
            var popup = hud.Q("item-hover");
            var stats = popup.Q<Label>("hover-stats");
            var hoverComparison = popup.Q<Label>("hover-comparison");
            var comparison = hud.Q<Label>("item-comparison");
            int baseArmor = coat.Definition.BaseBonuses.Armor;
            int baseLife = coat.Definition.BaseBonuses.Health;
            Assert.That(first.Q<Image>("item-portrait").sprite, Is.SameAs(second.Q<Image>("item-portrait").sprite));
            Assert.That(first.Q<Label>("item-compact-stats").text, Does.Contain($"ARM +{baseArmor + 3}"));
            Assert.That(second.Q<Label>("item-compact-stats").text, Does.Contain($"HP +{baseLife + 6}"));
            Assert.That(stats.resolvedStyle.unityFontDefinition.fontAsset?.name, Is.EqualTo("Inter UI"));

            var equip = hud.Q<Button>("equip-item");
            var drop = hud.Q<Button>("drop-item");
            var equippedBefore = inventory.Equipped(EquipmentSlot.Armor);
            yield return PointAt(first);
            Assert.That(popup.resolvedStyle.visibility, Is.EqualTo(Visibility.Visible));
            Assert.That(popup.worldBound.Contains(first.worldBound.center), Is.False);
            Assert.That(stats.text, Does.Contain($"Armor +{baseArmor + 3}").And.Contain($"Life +{baseLife}"));
            Assert.That(hoverComparison.text, Does.Contain("<color=#9de0a7>Armor +2</color>"));
            Assert.That(equip.enabledSelf || drop.enabledSelf, Is.False);
            yield return PointAt(second);
            Assert.That(stats.text, Does.Contain($"Armor +{baseArmor}").And.Contain($"Life +{baseLife + 6}"));
            Assert.That(hoverComparison.text, Does.Contain("<color=#9de0a7>Life +6</color>")
                .And.Contain("<color=#ff9b94>Armor -1</color>"));
            var overlay = hud.Q("character-sheet").worldBound;
            Assert.That(popup.worldBound.xMax, Is.LessThanOrEqualTo(overlay.xMax + 1f));
            Assert.That(popup.worldBound.yMax, Is.LessThanOrEqualTo(overlay.yMax + 1f));
            Assert.That(inventory.Equipped(EquipmentSlot.Armor), Is.SameAs(equippedBefore));
            yield return PointAt(hud.Q<Button>("armor-slot"));
            Assert.That(hoverComparison.text, Is.EqualTo("Equipped"));
            yield return PointAt(hud.Q<Button>("close-sheet"));
            Assert.That(popup.resolvedStyle.visibility, Is.EqualTo(Visibility.Hidden));
            Assert.That(hud.Q<Label>("item-detail").text, Does.StartWith("Hover over"));

            var secondRoll = inventory.Entries.Single(entry => entry.Position == new Vector2Int(2, 0)).Item;
            yield return ClickButton(second);
            yield return PointAt(first);
            Assert.That(hoverComparison.text, Does.Contain("Armor +2"));
            Assert.That(comparison.text, Does.Contain("Life +6"));
            yield return PointAt(equip);
            Assert.That(comparison.text, Does.Contain("Life +6"));
            yield return ClickButton(equip);
            Assert.That(inventory.Equipped(EquipmentSlot.Armor), Is.SameAs(secondRoll));
            Assert.That(comparison.text, Is.EqualTo("Equipped"));
            yield return ClickButton(hud.Q<Button>("item-2-0"));
            Assert.That(comparison.text, Does.Contain("Life -6"));
        }

        [UnityTest]
        public IEnumerator ReplacingArmorChangesItsMeshAndUnequippingRestoresTheStarterPlate()
        {
            var tables = Resources.FindObjectsOfTypeAll<LootTable>();
            var coat = tables.Single(table => table.name == "Crypt Armor").Generate(new System.Random(5));
            var elite = tables.Single(table => table.name == "Watchman Relics");
            var random = new System.Random(9);
            var plate = Enumerable.Range(0, 20).Select(_ => elite.Generate(random))
                .First(item => item.Definition.Id == "crypt_ward_plate");
            var inventory = player.GetComponent<HeroInventory>();
            var starter = player.GetComponentsInChildren<MeshRenderer>().Single(renderer => renderer.name == "Fitted indigo gambeson");

            Assert.That(inventory.Store(coat) && inventory.Store(plate), Is.True);
            float baseRecovery = combat.Vitals.LifeRegeneration;
            Assert.That(inventory.Equip(coat), Is.True);
            Assert.That(combat.Vitals.LifeRegeneration, Is.EqualTo(baseRecovery + .6f).Within(.001f));
            Assert.That(starter.gameObject.activeInHierarchy, Is.False);
            var coatModel = player.GetComponentInChildren<EquipmentModel>();
            var coatMesh = coatModel.GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.That(coatModel.name, Is.EqualTo("Scale Coat"));

            Assert.That(inventory.Equip(plate), Is.True);
            Assert.That(combat.Vitals.LifeRegeneration, Is.EqualTo(baseRecovery + .9f).Within(.001f));
            Assert.That(coatModel.gameObject.activeInHierarchy, Is.False);
            var plateModel = player.GetComponentInChildren<EquipmentModel>();
            Assert.That(plateModel.name, Is.EqualTo("Crypt Ward Plate"));
            Assert.That(plateModel.GetComponentInChildren<MeshFilter>().sharedMesh, Is.Not.SameAs(coatMesh));
            Assert.That(inventory.Unequip(EquipmentSlot.Armor), Is.True);
            Assert.That(combat.Vitals.LifeRegeneration, Is.EqualTo(baseRecovery).Within(.001f));
            Assert.That(starter.gameObject.activeInHierarchy, Is.True);
            Assert.That(player.GetComponentInChildren<EquipmentModel>(), Is.Null);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryItemDefinitionResolvesToAnInventoryPortrait()
        {
            var items = Resources.FindObjectsOfTypeAll<ItemDefinition>()
                .Where(item => !string.IsNullOrEmpty(item.Id))
                .GroupBy(item => item.Id).Select(group => group.First()).ToArray();
            Assert.That(items, Has.Length.EqualTo(113));
            var image = new Image();
            foreach (var item in items)
            {
                ItemPortraits.Show(image, item, item.Slot);
                if (!item.Portrait && (item.Slot == EquipmentSlot.Weapon || item.Slot == EquipmentSlot.Armor))
                    Assert.That(image.sprite, Is.Not.Null, item.Id);
                else
                {
                    Assert.That(item.Portrait, Is.Not.Null, item.Id);
                    Assert.That(image.image, Is.SameAs(item.Portrait), item.Id);
                }
                Assert.That(item.Model, Is.Not.Null, item.Id);
            }

            var variants = items.Where(item => item.Id.StartsWith("expedition_0_")).Select(item =>
            {
                ItemPortraits.Show(image, item, item.Slot);
                return image.tintColor;
            }).Distinct();
            Assert.That(variants.Count(), Is.EqualTo(5));
            yield return null;
        }

        [UnityTest]
        public IEnumerator BothRingSocketsKeepTheirItemsThroughDragAndReload()
        {
            var inventory = player.GetComponent<HeroInventory>();
            var rings = Resources.FindObjectsOfTypeAll<ItemDefinition>()
                .Where(item => item.Slot == EquipmentSlot.Ring).OrderBy(item => item.Id).ToArray();
            Assert.That(rings, Has.Length.EqualTo(2));
            var vault = Resources.FindObjectsOfTypeAll<LootTable>().Single(table => table.name == "Expedition Vault Loot");
            var random = new System.Random(445);
            var rolls = rings.Select(ring => Enumerable.Range(0, 512).Select(_ => vault.Generate(random))
                .First(item => item.Definition == ring)).ToArray();
            var baseBonuses = rolls[0].Bonuses + rolls[1].Bonuses;
            foreach (var roll in rolls)
                Assert.That(inventory.Store(roll), Is.True);

            var (sheet, hud) = OpenCharacterSheet();
            yield return Until(() => sheet.IsOpen);
            var first = hud.Q<Button>("ring-slot");
            var second = hud.Q<Button>("secondring-slot");
            var board = hud.Q("inventory-board");
            yield return Until(() => first.worldBound.width > 0 && second.worldBound.width > 0);
            yield return DragMouse(board.panel, hud.Q<Button>("item-0-0").worldBound.center, second.worldBound.center);
            yield return DragMouse(board.panel, hud.Q<Button>("item-1-0").worldBound.center, first.worldBound.center);
            Assert.That(inventory.Equipped(EquipmentSlot.Ring)?.Definition, Is.SameAs(rings[1]));
            Assert.That(inventory.Equipped(EquipmentSlot.SecondRing)?.Definition, Is.SameAs(rings[0]));
            Assert.That(inventory.Bonuses, Is.EqualTo(baseBonuses));
            yield return DragMouse(board.panel, second.worldBound.center, first.worldBound.center);
            Assert.That(inventory.Equipped(EquipmentSlot.Ring)?.Definition, Is.SameAs(rings[0]));
            Assert.That(inventory.Equipped(EquipmentSlot.SecondRing)?.Definition, Is.SameAs(rings[1]));
            Assert.That(inventory.Bonuses, Is.EqualTo(baseBonuses));
            sheet.Close();

            var save = new CampaignSaveStore(saveFolder);
            yield return Until(() => save.Load()?.items.Any(item => item.equippedSlot == EquipmentSlot.SecondRing &&
                item.id == rings[1].Id && item.equipped) == true);
            yield return LoadCampaign();
            yield return null;
            var restored = Object.FindAnyObjectByType<HeroInventory>();
            Assert.That(restored.Equipped(EquipmentSlot.Ring)?.Definition.Id, Is.EqualTo(rings[0].Id));
            Assert.That(restored.Equipped(EquipmentSlot.SecondRing)?.Definition.Id, Is.EqualTo(rings[1].Id));
        }

        [UnityTest]
        public IEnumerator HeroShowsBareHeadAndBackUntilEquippedAndUsesTheAxeModel()
        {
            var world = Object.FindAnyObjectByType<WorldJourney>();
            Assert.That(world.Travel(WorldArea.Camp), Is.True);
            var inventory = player.GetComponent<HeroInventory>();
            var progression = player.GetComponent<HeroProgression>();
            var pose = player.transform.Find("Pose");
            foreach (var hero in new[] { HeroClass.Warrior, HeroClass.Sorcerer, HeroClass.Necromancer })
            {
                if (progression.Class != hero)
                    Assert.That(progression.ChooseClass(hero), Is.True);
                Assert.That(pose.Find($"{hero} uncovered head").gameObject.activeSelf, Is.True);
                Assert.That(ActivePart("Sculpted face"), Is.True);
                Assert.That(ActivePart("Rounded shell"), Is.False);
                Assert.That(ActivePart("Green wool cloak"), Is.False);
                Assert.That(ActivePart("Blade") || ActivePart("Staff shaft") || ActivePart("Sickle edge"), Is.False);
                Assert.That(ActivePart("Forged shield body"), Is.False);
            }

            var tables = Resources.FindObjectsOfTypeAll<LootTable>();
            var road = tables.Single(table => table.name == "Expedition Road Loot");
            var vault = tables.Single(table => table.name == "Expedition Vault Loot");
            var random = new System.Random(148);
            var axe = Find(road, "ravenwatch_war_axe");
            var shield = Find(road, "ravenwatch_watch_shield");
            var cloak = Find(road, "ravenwatch_road_cloak");
            var helmet = Find(vault, "ravenwatch_guard_helmet");
            foreach (var item in new[] { axe, cloak, helmet, shield })
                Assert.That(inventory.Store(item) && inventory.Equip(item), Is.True);
            Assert.That(ActivePart("Bearded axe head"), Is.True);
            Assert.That(ActivePart("Sickle edge"), Is.False);
            Assert.That(ActivePart("Sculpted face"), Is.False);
            Assert.That(ActivePart("Rounded shell"), Is.True);
            Assert.That(ActivePart("Green wool cloak"), Is.True);
            Assert.That(ActivePart("Forged shield body"), Is.True);

            Assert.That(inventory.Unequip(EquipmentSlot.Helmet) && inventory.Unequip(EquipmentSlot.Cloak), Is.True);
            Assert.That(ActivePart("Sculpted face"), Is.True);
            Assert.That(ActivePart("Rounded shell"), Is.False);
            Assert.That(ActivePart("Green wool cloak"), Is.False);
            Assert.That(ActivePart("Bearded axe head"), Is.True);
            Assert.That(inventory.Unequip(EquipmentSlot.Shield), Is.True);
            Assert.That(ActivePart("Forged shield body"), Is.False);
            Assert.That(ActivePart("Bearded axe head"), Is.True);
            Assert.That(inventory.Unequip(EquipmentSlot.Weapon), Is.True);
            Assert.That(ActivePart("Bearded axe head") || ActivePart("Sickle edge"), Is.False);
            yield return null;

            bool ActivePart(string part) => pose.GetComponentsInChildren<MeshRenderer>().Any(renderer => renderer.name == part);
            ItemRoll Find(LootTable table, string id) => Enumerable.Range(0, 512).Select(_ => table.Generate(random))
                .First(item => item.Definition.Id == id);
        }

        [UnityTest]
        public IEnumerator WarriorArtAndThreeLoadoutsMatchTheInventoryPreview()
        {
            var inventory = player.GetComponent<HeroInventory>();
            var definitions = Resources.FindObjectsOfTypeAll<ItemDefinition>().ToDictionary(item => item.Id);
            var prototype = Resources.FindObjectsOfTypeAll<LootTable>().Single(table => table.name == "Crypt Weapons")
                .Generate(new System.Random(5));
            var loadouts = new[]
            {
                new[] { "ravenwatch_hunting_bow", "ravenwatch_trail_boots" },
                new[] { "ravenwatch_war_axe", "valenor_scale_coat", "ravenwatch_watch_shield" },
                new[] { "ravenwatch_arming_sword", "crypt_ward_plate", "ravenwatch_guard_helmet", "ravenwatch_iron_pauldrons", "ravenwatch_road_cloak" }
            };
            string captures = System.Environment.GetEnvironmentVariable("DARK_REALMS_WARRIOR_CAPTURES");
            for (int i = 0; i < loadouts.Length; i++)
            {
                var gear = loadouts[i].Select(id => definitions[id]).ToArray();
                inventory.Restore(gear.Select(item => new SavedItem(prototype, Vector2Int.zero, true)
                    { id = item.Id, equippedSlot = item.Slot, affix = default, prefix = null }).ToArray(), gear);
                yield return null;
                var worldMeshes = player.transform.Find("Pose").GetComponentsInChildren<MeshRenderer>()
                    .Where(mesh => mesh.enabled).Select(mesh => mesh.name).ToArray();
                var worldModels = player.GetComponentsInChildren<EquipmentModel>();
                foreach (var item in gear)
                    Assert.That(worldModels.Any(model => model.name == item.DisplayName), Is.True, item.Id);
                Assert.That(worldMeshes.Contains("Squared beard"), Is.EqualTo(i < 2));
                Assert.That(worldMeshes.Contains("Fitted indigo gambeson"), Is.EqualTo(i == 0));
                Assert.That(worldMeshes.Contains("Overlapping iron scale"), Is.EqualTo(i == 1));
                Assert.That(worldMeshes.Contains("Forged breastplate"), Is.EqualTo(i == 2));
                Assert.That(worldMeshes.Count(name => name == "Tapered riding trousers"), Is.EqualTo(2));
                Capture(Camera.main, i, "world");

                var sheet = Object.FindAnyObjectByType<CharacterSheet>();
                sheet.Toggle();
                Assert.That(sheet.IsOpen, Is.True);
                yield return null;
                var camera = Resources.FindObjectsOfTypeAll<Camera>().Single(entry =>
                    entry.name == "Character Preview Camera" && entry.gameObject.activeInHierarchy);
                var model = camera.transform.parent.Cast<Transform>().Single(node =>
                    node.name == "Character Preview Model" && node.gameObject.activeSelf);
                Assert.That(model.GetComponentsInChildren<MeshRenderer>().Select(mesh => mesh.name),
                    Is.EquivalentTo(worldMeshes));
                Capture(camera, i, "inventory");
                sheet.Close();
                yield return null;
            }

            void Capture(Camera camera, int index, string view)
            {
                if (string.IsNullOrEmpty(captures) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                    return;
                Directory.CreateDirectory(captures);
                CaptureCamera(camera, Path.Combine(captures, $"warrior-{index + 1}-{view}.bmp"), view == "world" ? 1280 : 640);
            }
        }

        [UnityTest]
        public IEnumerator ChapelForecourtIsReachableAndCanBeCaptured()
        {
            var world = Object.FindAnyObjectByType<WorldJourney>();
            var kael = world.MapSites.Single(site => site.Action == SiteAction.Talk);
            Assert.That(world.Travel(WorldArea.Camp), Is.True);
            var agent = player.GetComponent<NavMeshAgent>();
            Assert.That(agent.Warp(kael.transform.position + Vector3.back), Is.True);
            Assert.That(world.Interact(kael), Is.True);
            world.ConfirmDialogue();
            Assert.That(world.Travel(WorldArea.Cemetery), Is.True);
            var cemetery = GameObject.Find("/Forsaken Cemetery").transform;
            var forecourt = cemetery.TransformPoint(new Vector3(14, .02f, 35));
            var path = new NavMeshPath();
            Assert.That(agent.CalculatePath(forecourt, path) && path.status == NavMeshPathStatus.PathComplete, Is.True);
            Assert.That(agent.Warp(forecourt), Is.True);
            var camera = Camera.main;
            var expected = player.transform.position + new Vector3(-13f, 19.3f, -13f);
            yield return Until(() => Vector3.Distance(camera.transform.position, expected) < .1f);
            string capture = System.Environment.GetEnvironmentVariable("DARK_REALMS_CHAPEL_CAPTURE");
            if (!string.IsNullOrEmpty(capture) && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                CaptureCamera(camera, capture, 1280);
        }

        [UnityTest]
        public IEnumerator CemeteryMausoleumAndGraveLaneCanBeReachedAndCaptured()
        {
            var world = Object.FindAnyObjectByType<WorldJourney>();
            var kael = world.MapSites.Single(site => site.Action == SiteAction.Talk);
            Assert.That(world.Travel(WorldArea.Camp), Is.True);
            var agent = player.GetComponent<NavMeshAgent>();
            Assert.That(agent.Warp(kael.transform.position + Vector3.back), Is.True);
            Assert.That(world.Interact(kael), Is.True);
            world.ConfirmDialogue();
            Assert.That(world.Travel(WorldArea.Cemetery), Is.True);
            var cemetery = GameObject.Find("/Forsaken Cemetery").transform;
            string captures = System.Environment.GetEnvironmentVariable("DARK_REALMS_CEMETERY_CAPTURES");
            foreach (var (name, local) in new[]
            {
                ("mausoleum", new Vector3(0, .02f, 24.7f)),
                ("graves", new Vector3(-23f, .02f, -10f))
            })
            {
                var destination = cemetery.TransformPoint(local);
                var path = new NavMeshPath();
                Assert.That(agent.CalculatePath(destination, path) && path.status == NavMeshPathStatus.PathComplete, Is.True);
                Assert.That(agent.Warp(destination), Is.True);
                var camera = Camera.main;
                var expected = player.transform.position + new Vector3(-13f, 19.3f, -13f);
                yield return Until(() => Vector3.Distance(camera.transform.position, expected) < .1f);
                if (!string.IsNullOrEmpty(captures) && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                {
                    Directory.CreateDirectory(captures);
                    CaptureCamera(camera, Path.Combine(captures, name + ".bmp"), 1280);
                }
            }
        }

        private static void CaptureCamera(Camera camera, string destination, int width)
        {
                var previous = camera.targetTexture;
                var previousActive = RenderTexture.active;
                var frame = RenderTexture.GetTemporary(width, 720, 24);
                var pixels = new Texture2D(frame.width, frame.height, TextureFormat.RGB24, false);
                try
                {
                    camera.targetTexture = frame;
                    camera.Render();
                    RenderTexture.active = frame;
                    pixels.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0);
                    using var file = new BinaryWriter(File.Create(destination));
                    var colors = pixels.GetPixels32();
                    file.Write((ushort)0x4D42);
                    file.Write(54 + colors.Length * 3);
                    file.Write(0);
                    file.Write(54);
                    file.Write(40);
                    file.Write(frame.width);
                    file.Write(frame.height);
                    file.Write((ushort)1);
                    file.Write((ushort)24);
                    for (int field = 0; field < 6; field++)
                        file.Write(0);
                    foreach (var color in colors)
                    {
                        file.Write(color.b);
                        file.Write(color.g);
                        file.Write(color.r);
                    }
                }
                finally
                {
                    camera.targetTexture = previous;
                    RenderTexture.active = previousActive;
                    RenderTexture.ReleaseTemporary(frame);
                    Object.Destroy(pixels);
                }
        }

        [UnityTest]
        public IEnumerator CharacterPreviewRotatesZoomsAndTracksEquippedItems()
        {
            var table = Resources.FindObjectsOfTypeAll<LootTable>().Single(source => source.name == "Crypt Weapons");
            var sword = table.Generate(new System.Random(43));
            var inventory = player.GetComponent<HeroInventory>();
            Assert.That(inventory.Store(sword), Is.True);

            var (sheet, hud) = OpenCharacterSheet();
            yield return Until(() => sheet.IsOpen);
            yield return null;
            var viewport = hud.Q<Image>("character-preview-image");
            var camera = Resources.FindObjectsOfTypeAll<Camera>().Single(candidate =>
                candidate.name == "Character Preview Camera" && candidate.gameObject.activeInHierarchy);
            var studio = camera.transform.parent;
            var model = ActiveModel();
            var initialRotation = model.localRotation;
            float initialSize = camera.orthographicSize;
            Assert.That(viewport.image, Is.SameAs(camera.targetTexture));
            Assert.That(model.GetComponentsInChildren<MeshRenderer>().Any(mesh => mesh.name == "Sculpted face"), Is.True);
            Assert.That(model.GetComponentsInChildren<MeshRenderer>().Count(mesh => mesh.name == "Leather boot"), Is.EqualTo(2));

            var point = viewport.worldBound.center;
            yield return DragMouse(viewport.panel, point, point + new Vector2(84f, 20f));
            Assert.That(Quaternion.Angle(model.localRotation, initialRotation), Is.GreaterThan(20f));
            Assert.That(Time.timeScale, Is.Zero);
            yield return PointAt(viewport);
            InputSystem.QueueDeltaStateEvent(mouse.scroll, new Vector2(0f, 120f));
            yield return Until(() => Mathf.Abs(camera.orthographicSize - initialSize) > .05f);

            yield return ClickButton(hud.Q<Button>("item-0-0"));
            yield return ClickButton(hud.Q<Button>("weapon-slot"));
            yield return Until(() => ActiveModel().GetComponentsInChildren<MeshRenderer>().Any(mesh => mesh.name == "Forged blade"));
            Assert.That(inventory.Equipped(EquipmentSlot.Weapon), Is.SameAs(sword));
            Assert.That(Quaternion.Angle(ActiveModel().localRotation, initialRotation), Is.GreaterThan(20f));

            yield return ClickButton(hud.Q<Button>("character-preview-reset"));
            Assert.That(Quaternion.Angle(ActiveModel().localRotation, initialRotation), Is.LessThan(.1f));
            sheet.Close();
            Assert.That(viewport.image, Is.Null);
            Assert.That(studio.gameObject.activeSelf, Is.False);

            Transform ActiveModel() => studio.Cast<Transform>().Single(node =>
                node.name == "Character Preview Model" && node.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator MouseDragsItemsAcrossGridAndOntoMatchingEquipmentSlots()
        {
            var inventory = player.GetComponent<HeroInventory>();
            var tables = Resources.FindObjectsOfTypeAll<LootTable>();
            var swordTable = tables.Single(table => table.name == "Crypt Weapons");
            var armorTable = tables.Single(table => table.name == "Crypt Armor");
            var random = new System.Random(12);
            var sword = swordTable.Generate(random);
            var coat = armorTable.Generate(random);
            Assert.That(inventory.Store(sword) && inventory.Store(coat), Is.True);

            var (sheet, hud) = OpenCharacterSheet();
            yield return Until(() => sheet.IsOpen);
            yield return null;
            var board = hud.Q("inventory-board");
            var weaponSlot = hud.Q<Button>("weapon-slot");
            var armorSlot = hud.Q<Button>("armor-slot");
            var swordStart = Position(sword);
            var coatStart = Position(coat);
            float cellSize = board.worldBound.width / inventory.Grid.x;
            var gridDestination = inventory.Grid - sword.Definition.Size;
            var insideCell = new Vector2(18f, 19f);

            yield return DragMouse(board.panel, Grab(sword), At(coatStart) + insideCell);
            Assert.That(Position(sword), Is.EqualTo(swordStart));
            Assert.That(Position(coat), Is.EqualTo(coatStart));
            yield return DragMouse(board.panel, Grab(sword), armorSlot.worldBound.center);
            Assert.That(inventory.Equipped(EquipmentSlot.Armor), Is.Null);
            Assert.That(Position(sword), Is.EqualTo(swordStart));

            yield return DragMouse(board.panel, Grab(sword), At(gridDestination) + insideCell);
            Assert.That(Position(sword), Is.EqualTo(gridDestination));
            Assert.That(hud.Q("inventory-drag-ghost"), Is.Null);
            yield return DragMouse(board.panel, Grab(sword), weaponSlot.worldBound.center);
            Assert.That(inventory.Equipped(EquipmentSlot.Weapon), Is.SameAs(sword));

            var replacement = swordTable.Generate(random);
            Assert.That(inventory.Store(replacement), Is.True);
            yield return null;
            var replacementStart = Position(replacement);
            yield return DragMouse(board.panel, Grab(replacement), weaponSlot.worldBound.center);
            Assert.That(inventory.Equipped(EquipmentSlot.Weapon), Is.SameAs(replacement));
            Assert.That(Position(sword), Is.EqualTo(replacementStart));

            yield return DragMouse(board.panel, Grab(coat), armorSlot.worldBound.center);
            Assert.That(inventory.Equipped(EquipmentSlot.Armor), Is.SameAs(coat));
            var coatTarget = inventory.Grid - coat.Definition.Size;
            yield return DragMouse(board.panel, armorSlot.worldBound.center,
                At(coatTarget) + (Vector2)coat.Definition.Size * (cellSize * .5f));
            Assert.That(inventory.Equipped(EquipmentSlot.Armor), Is.Null);
            Assert.That(Position(coat), Is.EqualTo(coatTarget));
            Assert.That(inventory.Entries.Count, Is.EqualTo(2));
            var store = new CampaignSaveStore(saveFolder);
            yield return Until(() => store.Load()?.items.Any(entry => entry.id == coat.Definition.Id &&
                entry.position == coatTarget && !entry.equipped) == true);
            sheet.Close();
            yield return LoadCampaign();
            yield return null;
            Assert.That(Object.FindAnyObjectByType<HeroInventory>().Entries.Any(entry =>
                entry.Item.Definition.Id == coat.Definition.Id && entry.Position == coatTarget), Is.True);

            Vector2Int Position(ItemRoll item) => inventory.Entries.Single(entry => entry.Item == item).Position;
            Vector2 At(Vector2Int cell) => board.worldBound.position + (Vector2)cell * cellSize;
            Vector2 Grab(ItemRoll item) => At(Position(item)) + insideCell;
        }

        [UnityTest]
        public IEnumerator SortInventoryPacksItemsAndSavesTheirNewPositions()
        {
            var inventory = player.GetComponent<HeroInventory>();
            var tables = Resources.FindObjectsOfTypeAll<LootTable>();
            var weapons = tables.Single(table => table.name == "Crypt Weapons");
            var armor = tables.Single(table => table.name == "Crypt Armor");
            var random = new System.Random(12);
            var equipped = weapons.Generate(random);
            var sword = weapons.Generate(random);
            var coat = armor.Generate(random);
            Assert.That(inventory.Store(equipped) && inventory.Equip(equipped), Is.True);
            Assert.That(inventory.Store(sword) && inventory.Store(coat), Is.True);
            Assert.That(inventory.Place(sword, inventory.Grid - sword.Definition.Size), Is.True);
            Assert.That(inventory.Place(coat, new Vector2Int(9, 2)), Is.True);
            Assert.That(inventory.StorePotion(PotionKind.Life), Is.True);

            var (sheet, hud) = OpenCharacterSheet();
            yield return Until(() => sheet.IsOpen);
            var sort = hud.Q<Button>("sort-inventory");
            yield return ClickButton(sort);
            Assert.That(inventory.Entries.Single(entry => entry.Item == coat).Position, Is.EqualTo(Vector2Int.zero));
            Assert.That(inventory.Entries.Single(entry => entry.Item == sword).Position,
                Is.EqualTo(new Vector2Int(coat.Definition.Size.x, 0)));
            Assert.That(inventory.Equipped(EquipmentSlot.Weapon), Is.SameAs(equipped));
            Assert.That(inventory.PotionCount(PotionKind.Life), Is.EqualTo(1));
            Assert.That(hud.Q<Label>("item-detail").text, Is.EqualTo("Inventory sorted."));

            yield return ClickButton(sort);
            Assert.That(hud.Q<Label>("item-detail").text, Is.EqualTo("No items moved."));
            var store = new CampaignSaveStore(saveFolder);
            yield return Until(() => store.Load()?.items.Any(entry => entry.id == coat.Definition.Id &&
                entry.position == Vector2Int.zero && !entry.equipped) == true);
        }

        [UnityTest]
        public IEnumerator CampMerchantBuysOnlyBackpackItemsAndSavesGold()
        {
            var world = Object.FindAnyObjectByType<WorldJourney>();
            var merchant = world.MapSites.Single(site => site.Action == SiteAction.Trade);
            var inventory = player.GetComponent<HeroInventory>();
            var weapons = Resources.FindObjectsOfTypeAll<LootTable>().Single(table => table.name == "Crypt Weapons");
            var random = new System.Random(42);
            var equipped = weapons.Generate(random);
            var forSale = weapons.Generate(random);
            Assert.That(inventory.Store(equipped) && inventory.Equip(equipped), Is.True);
            Assert.That(inventory.Store(forSale), Is.True);
            Assert.That(world.SellToMerchant(forSale), Is.False);
            Assert.That(world.Travel(WorldArea.Camp), Is.True);
            Assert.That(inventory.Gold, Is.Zero);
            yield return null;

            yield return Click(merchant.transform.position + Vector3.up, MouseButton.Left);
            yield return Until(() => world.Merchant == merchant);
            var hud = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var offers = hud.Q<ScrollView>("merchant-items");
            yield return Until(() => offers.Query<Button>(className: "merchant-sell").ToList().Count == 1);
            var sell = offers.Q<Button>(className: "merchant-sell");
            Assert.That(sell.userData, Is.SameAs(forSale));
            Assert.That(sell.text, Does.Contain($"{forSale.SalePrice} gold"));
            Assert.That(world.SellToMerchant(equipped), Is.False);
            yield return ClickButton(sell);
            Assert.That(inventory.Gold, Is.EqualTo(forSale.SalePrice));
            Assert.That(inventory.Entries, Is.Empty);
            Assert.That(inventory.Equipped(EquipmentSlot.Weapon), Is.SameAs(equipped));
            Assert.That(offers.Q<Button>(className: "merchant-sell"), Is.Null);
            Assert.That(hud.Q<Label>("merchant-gold").text, Is.EqualTo($"{forSale.SalePrice} gold"));
            Assert.That(world.SellToMerchant(forSale), Is.False);
            Assert.That(world.Stage, Is.EqualTo(QuestStage.MeetKael));

            yield return ClickButton(hud.Q<Button>("merchant-close"));
            Assert.That(world.Talking, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            var store = new CampaignSaveStore(saveFolder);
            yield return Until(() => store.Load()?.gold == forSale.SalePrice);
            yield return LoadCampaign();
            yield return null;
            var restored = Object.FindAnyObjectByType<HeroInventory>();
            Assert.That(restored.Gold, Is.EqualTo(forSale.SalePrice));
            Assert.That(restored.Entries, Is.Empty);
            Assert.That(restored.Equipped(EquipmentSlot.Weapon)?.DisplayName, Is.EqualTo(equipped.DisplayName));
        }

        [UnityTest]
        public IEnumerator MerchantPurchasesAndAccessorySlotsSurviveReloading()
        {
            var world = Object.FindAnyObjectByType<WorldJourney>();
            var inventory = player.GetComponent<HeroInventory>();
            var merchant = world.MapSites.Single(site => site.Action == SiteAction.Trade);
            Assert.That(world.Travel(WorldArea.Camp), Is.True);
            yield return null;
            Assert.That(player.GetComponent<NavMeshAgent>().Warp(merchant.transform.position), Is.True);
            Assert.That(world.Interact(merchant), Is.True);
            var hud = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            yield return ClickButton(hud.Q<Button>("merchant-buy-tab"));
            var life = hud.Q<Button>("buy-potion-Life");
            yield return ClickButton(life);
            Assert.That(hud.Q<Label>("merchant-status").text, Is.EqualTo("You do not have enough gold."));
            Assert.That(inventory.PotionCount(PotionKind.Life), Is.Zero);

            var armorTable = Resources.FindObjectsOfTypeAll<LootTable>().Single(table => table.name == "Crypt Armor");
            var random = new System.Random(745);
            for (int i = 0; i < 16; i++)
            {
                var stock = armorTable.Generate(random);
                Assert.That(inventory.Store(stock) && world.SellToMerchant(stock), Is.True);
            }
            int startingGold = inventory.Gold;
            inventory.RestorePotions(20, 0);
            yield return ClickButton(life);
            Assert.That(hud.Q<Label>("merchant-status").text, Is.EqualTo("Your potion belt is full."));
            Assert.That(inventory.Gold, Is.EqualTo(startingGold));
            inventory.RestorePotions(0, 0);
            yield return ClickButton(life);
            yield return ClickButton(hud.Q<Button>("buy-potion-Mana"));
            Assert.That(inventory.PotionCount(PotionKind.Life), Is.EqualTo(1));
            Assert.That(inventory.PotionCount(PotionKind.Mana), Is.EqualTo(1));
            var offers = hud.Q<ScrollView>("merchant-items");
            foreach (string id in new[]
            {
                "ravenwatch_arming_sword", "valenor_scale_coat", "ravenwatch_trail_boots",
                "ravenwatch_iron_pauldrons", "ravenwatch_road_cloak", "ravenwatch_guard_helmet", "ravenwatch_watch_shield"
            })
            {
                var offer = offers.Q<Button>($"buy-{id}");
                Assert.That(offer, Is.Not.Null);
                offers.ScrollTo(offer);
                yield return ClickButton(offer);
                Assert.That(inventory.Entries.Any(entry => entry.Item.Definition.Id == id), Is.True, id);
            }
            Assert.That(inventory.Gold, Is.EqualTo(startingGold - 13 -
                inventory.Entries.Sum(entry => entry.Item.PurchasePrice)));

            yield return ClickButton(hud.Q<Button>("merchant-close"));
            var (sheet, _) = OpenCharacterSheet();
            yield return Until(() => sheet.IsOpen);
            yield return null;
            var helmet = inventory.Entries.Single(entry => entry.Item.Definition.Slot == EquipmentSlot.Helmet);
            var helmetItem = hud.Q<Button>($"item-{helmet.Position.x}-{helmet.Position.y}");
            var helmetSlot = hud.Q<Button>("helmet-slot");
            Assert.That(helmetItem.Q<Image>("item-portrait").image, Is.SameAs(helmet.Item.Definition.Portrait));
            yield return DragMouse(helmetItem.panel, helmetItem.worldBound.center, helmetSlot.worldBound.center);
            Assert.That(inventory.Equipped(EquipmentSlot.Helmet), Is.SameAs(helmet.Item));
            foreach (var slot in new[] { EquipmentSlot.Boots, EquipmentSlot.Shoulders, EquipmentSlot.Cloak, EquipmentSlot.Shield })
            {
                var entry = inventory.Entries.Single(candidate => candidate.Item.Definition.Slot == slot);
                yield return ClickButton(hud.Q<Button>($"item-{entry.Position.x}-{entry.Position.y}"));
                yield return ClickButton(hud.Q<Button>($"{slot.ToString().ToLowerInvariant()}-slot"));
                Assert.That(inventory.Equipped(slot), Is.SameAs(entry.Item));
            }
            Assert.That(inventory.Bonuses.Armor, Is.EqualTo(10));
            Assert.That(player.GetComponentsInChildren<EquipmentModel>(), Has.Length.EqualTo(7));
            Assert.That(hud.Q<Image>("shield-portrait").image, Is.Not.Null);
            var studio = Resources.FindObjectsOfTypeAll<Camera>().Single(c => c.name == "Character Preview Camera" &&
                c.gameObject.activeInHierarchy).transform.parent;
            yield return Until(() => studio.GetComponentsInChildren<MeshRenderer>().Any(mesh => mesh.name == "Forged shield body"));
            sheet.Close();

            int savedGold = inventory.Gold;
            var store = new CampaignSaveStore(saveFolder);
            yield return Until(() => store.Load()?.items.Count(item => item.equipped) == 5);
            yield return LoadCampaign();
            yield return null;
            var restored = Object.FindAnyObjectByType<HeroInventory>();
            Assert.That(restored.Gold, Is.EqualTo(savedGold));
            Assert.That(restored.PotionCount(PotionKind.Mana), Is.EqualTo(1));
            foreach (var slot in new[] { EquipmentSlot.Helmet, EquipmentSlot.Boots, EquipmentSlot.Shoulders, EquipmentSlot.Cloak, EquipmentSlot.Shield })
                Assert.That(restored.Equipped(slot)?.Definition.Slot, Is.EqualTo(slot));
        }

        [UnityTest]
        public IEnumerator MouseAssignsSkillsAndKeysUseTheSavedLoadout()
        {
            var progression = player.GetComponent<HeroProgression>();
            Assert.That(progression.SkillAt(SkillSlot.RightMouse), Is.EqualTo(ActiveSkill.VeilBurst));
            var (sheet, hud) = OpenCharacterSheet();
            yield return Until(() => sheet.IsOpen);
            yield return ClickButton(hud.Q<Button>("choose-VeilBurst"));
            yield return ClickButton(hud.Q<Button>("bind-Q"));
            Assert.That(progression.SkillAt(SkillSlot.RightMouse), Is.EqualTo(ActiveSkill.Empty));
            yield return ClickButton(hud.Q<Button>("choose-VeilStep"));
            yield return ClickButton(hud.Q<Button>("bind-RightMouse"));
            yield return ClickButton(hud.Q<Button>("close-sheet"));
            Assert.That(sheet.IsOpen, Is.False);
            Assert.That(hud.Q<Label>("active-Q").text, Does.Contain("Veil Burst"));
            Assert.That(hud.Q<Label>("active-RightMouse").text, Does.Contain("Veil Step"));

            var startingPoint = player.transform.position;
            yield return Click(startingPoint + Vector3.forward * 3.5f, MouseButton.Right);
            yield return Until(() => Vector3.Distance(startingPoint, player.transform.position) > 2.7f);
            Assert.That(combat.Vitals.Mana, Is.EqualTo(combat.Vitals.MaxMana));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
            yield return Until(() => combat.Vitals.Mana == combat.Vitals.MaxMana - combat.Vitals.Profile.Skill.ManaCost);

            var store = new CampaignSaveStore(saveFolder);
            yield return Until(() => store.Load()?.skillSlots is { Length: 4 } slots && slots[1] == ActiveSkill.VeilBurst);
            yield return LoadCampaign();
            yield return null;
            var restored = Object.FindAnyObjectByType<HeroProgression>();
            Assert.That(restored.SkillAt(SkillSlot.Q), Is.EqualTo(ActiveSkill.VeilBurst));
            Assert.That(restored.SkillAt(SkillSlot.RightMouse), Is.EqualTo(ActiveSkill.VeilStep));
        }

        [UnityTest]
        public IEnumerator GeneratedArmorRollsVaryAndAFullBagKeepsEquippedArmor()
        {
            var table = Resources.FindObjectsOfTypeAll<LootTable>().Single(source => source.name == "Crypt Armor");
            var random = new System.Random(2419);
            var rolls = Enumerable.Range(0, 40).Select(_ => table.Generate(random)).ToArray();
            Assert.That(rolls.Select(item => item.Rarity).Distinct().Count(), Is.GreaterThan(1));
            Assert.That(rolls.Select(item => (item.Bonuses.Health, item.Bonuses.Armor)).Distinct().Count(), Is.GreaterThan(1));

            var inventory = player.GetComponent<HeroInventory>();
            var armor = rolls[0];
            Assert.That(inventory.Store(armor) && inventory.Equip(armor), Is.True);
            var size = armor.Definition.Size;
            int capacity = (inventory.Grid.x / size.x) * (inventory.Grid.y / size.y);
            for (int i = 1; i <= capacity; i++)
                Assert.That(inventory.Store(rolls[i]), Is.True);
            Assert.That(inventory.Store(rolls[capacity + 1]), Is.False);
            Assert.That(inventory.Unequip(EquipmentSlot.Armor), Is.False);
            Assert.That(inventory.Equipped(EquipmentSlot.Armor), Is.SameAs(armor));
            int health = combat.Vitals.Health;
            combat.Vitals.TakeDamage(20);
            Assert.That(combat.Vitals.Health, Is.EqualTo(health - 20 + Mathf.Min(10, armor.Bonuses.Armor)));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ActOneRunsFromKaelThroughBothBossesToSavedFinale()
        {
            var world = Object.FindAnyObjectByType<WorldJourney>();
            var agent = player.GetComponent<NavMeshAgent>();
            var kael = world.MapSites.Single(site => site.Action == SiteAction.Talk);
            Assert.That(world.Travel(WorldArea.Crypt), Is.False);
            Assert.That(world.Travel(WorldArea.Camp), Is.True);
            var hud = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var waypoint = hud.Q<Label>("mission-waypoint");
            yield return Until(() => waypoint.text == kael.Label);
            Assert.That(hud.Q("mission-guide").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            yield return Click(kael.transform.position + Vector3.up, MouseButton.Left);
            yield return Until(() => world.Talking);
            Assert.That(Time.timeScale, Is.Zero);
            Submit(hud.Q<Button>("dialogue-confirm"));
            Assert.That(world.Stage, Is.EqualTo(QuestStage.ClearWatchstone));
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            var road = world.MapSites.Single(site => site.Area == WorldArea.Camp && site.Destination == WorldArea.Outskirts);
            yield return Until(() => waypoint.text == road.Label);
            Assert.That(agent.Warp(road.transform.position + Vector3.back), Is.True);
            Assert.That(world.Interact(road), Is.True);
            var encounter = Object.FindAnyObjectByType<CombatEncounter>();
            foreach (var guard in encounter.Guardians)
                guard.ReceiveHit(guard.Vitals.Health);
            Assert.That(agent.Warp(new Vector3(0, .05f, 11.6f)), Is.True);
            yield return Until(() => world.Stage == QuestStage.ExploreCrypt);

            var portal = world.MapSites.Single(site => site.Destination == WorldArea.Crypt && site.Action == SiteAction.Travel);
            yield return Until(() => waypoint.text == portal.Label);
            Assert.That(agent.Warp(portal.transform.position + Vector3.back), Is.True);
            Assert.That(world.Interact(portal), Is.True);
            yield return null;
            var crypt = world.Crypt;
            var path = new NavMeshPath();
            Vector3 vault = crypt.At(crypt.Layout.Vault);
            Assert.That(agent.CalculatePath(vault, path) && path.status == NavMeshPathStatus.PathComplete, Is.True);
            Assert.That(path.corners.Length, Is.GreaterThan(2));
            Assert.That(crypt.Layout.Rooms, Is.EqualTo(DungeonLayout.Generate(world.Seed).Rooms));
            Assert.That(crypt.Layout.Rooms, Has.Count.GreaterThanOrEqualTo(6));
            Assert.That(agent.Warp(vault), Is.True);
            var seal = world.MapSites.Single(site => site.Action == SiteAction.ClaimSeal);
            Assert.That(world.Interact(seal), Is.False);
            var castellan = world.ActiveBoss;
            Assert.That(castellan.Title, Is.EqualTo("The Crypt Castellan"));
            yield return Until(() => waypoint.text == castellan.Title);
            var sentry = Object.FindObjectsByType<RavenwatchEnemy>().Single(enemy => enemy.name == "Crypt Sentry");
            sentry.ReceiveHit(sentry.Vitals.Health);
            var progression = player.GetComponent<HeroProgression>();
            while (progression.AttributePoints > 0)
                progression.SpendAttribute(HeroAttribute.Strength);
            var swordTable = Resources.FindObjectsOfTypeAll<LootTable>().Single(source => source.name == "Crypt Weapons");
            var sword = swordTable.Generate(new System.Random(5));
            var bag = player.GetComponent<HeroInventory>();
            Assert.That(bag.Store(sword) && bag.Equip(sword), Is.True);
            yield return FightBoss(castellan, world, false);
            Assert.That(agent.Warp(vault), Is.True);
            Assert.That(world.Interact(seal), Is.True);
            Assert.That(world.Stage, Is.EqualTo(QuestStage.ReturnSeal));

            var exit = world.MapSites.Single(site => site.Area == WorldArea.Crypt && site.Action == SiteAction.Travel);
            Assert.That(agent.Warp(exit.transform.position + Vector3.forward), Is.True);
            Assert.That(world.Interact(exit), Is.True);
            Assert.That(world.Travel(WorldArea.Camp), Is.True);
            Assert.That(agent.Warp(kael.transform.position + Vector3.back), Is.True);
            Assert.That(world.Interact(kael), Is.True);
            Submit(hud.Q<Button>("dialogue-confirm"));
            Assert.That(world.Stage, Is.EqualTo(QuestStage.ConfrontQueen));

            var royalGate = world.MapSites.Single(site => site.Destination == WorldArea.Throne && site.Action == SiteAction.Travel);
            Assert.That(agent.Warp(royalGate.transform.position + Vector3.back), Is.True);
            Assert.That(world.Interact(royalGate), Is.True);
            var queen = world.ActiveBoss;
            Assert.That(queen.Title, Does.Contain("Queen Elara"));
            yield return Until(() => queen.Engaged && queen.TelegraphName == "Soulbrand");
            var firstStrike = queen.TelegraphMove;
            Assert.That(queen.TelegraphRemaining, Is.InRange(0f, firstStrike.Windup));
            yield return Until(() => hud.Q("boss-cast").style.display.value == DisplayStyle.Flex);
            Assert.That(hud.Q<Label>("boss-cast-name").text, Does.Contain("Soulbrand"));
            Assert.That(hud.Q<Label>("boss-percent").text, Does.EndWith("%"));
            var marked = queen.TelegraphOrigin;
            var direction = queen.TelegraphDirection;
            var start = player.transform.position;
            int life = combat.Vitals.Health;
            Assert.That(firstStrike.Contains(marked, direction, start), Is.True);
            var screen = (Vector2)Camera.main.WorldToScreenPoint(start + Vector3.right * 5f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            yield return Until(() => Vector3.Distance(start, player.transform.position) > 2.5f);
            Assert.That(firstStrike.Contains(marked, direction, player.transform.position), Is.False);
            yield return Until(() => queen.TelegraphName == null);
            Assert.That(queen.TelegraphRemaining, Is.Zero);
            Assert.That(combat.Vitals.Health, Is.EqualTo(life));

            // A second telegraph must actually damage a hero who remains in the marked space.
            yield return Until(() => queen.TelegraphName != null);
            yield return Until(() => combat.Vitals.Health < life);
            Assert.That(agent.Warp(queen.transform.position + Vector3.back * 4f), Is.True);
            int queenLife = queen.Vitals.Health;
            Assert.That(combat.TryCast(queen.transform.position), Is.True);
            yield return Until(() => queen.Vitals.Health < queenLife);
            yield return FightBoss(queen, world, true);
            Assert.That(world.Stage, Is.EqualTo(QuestStage.ReadTestimony));
            var record = world.MapSites.Single(site => site.Action == SiteAction.Testimony);
            Assert.That(record.gameObject.activeSelf, Is.True);
            Assert.That(agent.CalculatePath(record.transform.position, path) && path.status == NavMeshPathStatus.PathComplete, Is.True);
            Assert.That(agent.Warp(record.transform.position), Is.True);
            Assert.That(world.Interact(record), Is.True);
            yield return null;
            Assert.That(hud.Q<Label>("dialogue-message").text, Does.Contain("The Order broke"));
            Submit(hud.Q<Button>("dialogue-preserve"));
            Assert.That(world.Stage, Is.EqualTo(QuestStage.Finale));
            Assert.That(world.Decision, Is.EqualTo(SoulDecision.Preserve));
            world.CloseDialogue();
            world.RestartArea();
            Assert.That(queen.Vitals.IsAlive, Is.False);
            var store = new CampaignSaveStore(saveFolder);
            yield return Until(() => store.Load()?.decision == SoulDecision.Preserve);

            yield return LoadCampaign();
            yield return null;
            var restored = Object.FindAnyObjectByType<WorldJourney>();
            Assert.That(restored.Area, Is.EqualTo(WorldArea.Throne));
            Assert.That(restored.Stage, Is.EqualTo(QuestStage.Finale));
            Assert.That(restored.Decision, Is.EqualTo(SoulDecision.Preserve));
            Assert.That(restored.ActiveBoss.gameObject.activeSelf, Is.False);
            var chest = restored.MapSites.Single(site => site.Action == SiteAction.ClaimRegalia);
            Assert.That(chest.gameObject.activeSelf, Is.True);
            var restoredPlayer = Object.FindAnyObjectByType<PlayerMotor>();
            Assert.That(restoredPlayer.GetComponent<NavMeshAgent>().Warp(chest.transform.position), Is.True);
            Assert.That(restored.Interact(chest), Is.True);
            Assert.That(restored.Interact(chest), Is.False);
            Assert.That(restoredPlayer.GetComponent<HeroInventory>().Entries.Any(entry =>
                entry.Item.Definition.Id == "elara_elegy"), Is.True);
            yield return Until(() => store.Load()?.royalRewardClaimed == true);
        }

        private IEnumerator FightBoss(BossCombat boss, WorldJourney world, bool hasWards)
        {
            var enemy = boss.GetComponent<RavenwatchEnemy>();
            var wardSites = world.MapSites.Where(site => site.Action == SiteAction.BreakWard).ToArray();
            bool sawWards = false;
            bool verifiedShield = false;
            bool sawSecondPhase = false;
            float nextCommand = 0f;
            float deadline = Time.time + 36f;
            while (boss.Vitals.IsAlive && combat.Vitals.IsAlive && Time.time < deadline)
            {
                sawSecondPhase |= boss.Phase == 2;
                sawWards |= boss.WardsRemaining > 0;
                if (Time.time >= nextCommand && combat.CanMove)
                {
                    nextCommand = Time.time + .12f;
                    if (TryAvoidTelegraph(boss))
                    {
                        yield return null;
                        continue;
                    }
                    if (boss.WardsRemaining > 0)
                    {
                        if (!verifiedShield)
                        {
                            int previous = boss.Vitals.Health;
                            if (combat.TryCast(boss.transform.position))
                            {
                                yield return new WaitForSeconds(.3f);
                                Assert.That(boss.Vitals.Health, Is.EqualTo(previous));
                                verifiedShield = true;
                            }
                        }
                        var ward = wardSites.Where(site => site.gameObject.activeSelf)
                            .OrderBy(site => (site.transform.position - player.transform.position).sqrMagnitude).First();
                        combat.CancelAttack();
                        if (world.InReach(ward))
                            Assert.That(world.Interact(ward), Is.True);
                        else
                            player.TryMove(ward.transform.position, out _);
                    }
                    else
                    {
                        // Keep mana available to verify that the wards absorb a full cast.
                        bool fired = (!hasWards || sawWards) && combat.TryCast(boss.transform.position);
                        if (!fired && !combat.Target)
                            combat.SelectTarget(enemy);
                    }
                }
                yield return null;
            }
            Assert.That(combat.Vitals.IsAlive, Is.True, $"The hero fell to {boss.Title}.");
            Assert.That(boss.Vitals.IsAlive, Is.False, $"The hero did not defeat {boss.Title}.");
            Assert.That(sawSecondPhase, Is.True);
            Assert.That(sawWards, Is.EqualTo(hasWards));
            if (hasWards)
                Assert.That(verifiedShield, Is.True);
        }

        private bool TryAvoidTelegraph(BossCombat boss)
        {
            if (boss.TelegraphName == null)
                return false;
            Vector3 from = player.transform.position;
            if (Safe(from))
                return false;

            for (int i = 0; i < 12; i++)
            {
                Vector3 end = from + Quaternion.Euler(0, i * 30f, 0) * Vector3.forward * 3.24f;
                if (!Safe(end) || NavMesh.Raycast(from, end, out _, NavMesh.AllAreas))
                    continue;
                if (!combat.TryStep(end))
                {
                    combat.CancelAttack();
                    player.TryMove(end, out _);
                }
                return true;
            }
            return false;

            bool Safe(Vector3 point) =>
                !boss.TelegraphMove.Contains(boss.TelegraphOrigin, boss.TelegraphDirection, point);
        }

        [UnityTest]
        public IEnumerator CheckpointRestoresQuestEquipmentAndRolledStatsAcrossSceneReload()
        {
            var world = Object.FindAnyObjectByType<WorldJourney>();
            var kael = world.MapSites.Single(site => site.Action == SiteAction.Talk);
            Assert.That(world.Travel(WorldArea.Camp), Is.True);
            Assert.That(player.GetComponent<NavMeshAgent>().Warp(kael.transform.position + Vector3.back), Is.True);
            Assert.That(world.Interact(kael), Is.True);
            world.ConfirmDialogue();
            var progression = player.GetComponent<HeroProgression>();
            progression.GrantExperience(70);
            progression.SpendAttribute(HeroAttribute.Strength);
            var table = Resources.FindObjectsOfTypeAll<LootTable>().Single(source => source.name == "Crypt Weapons");
            var item = table.Generate(new System.Random(5));
            var inventory = player.GetComponent<HeroInventory>();
            Assert.That(inventory.Store(item) && inventory.Equip(item), Is.True);
            Assert.That(world.Travel(WorldArea.Outskirts), Is.True);
            int damage = player.GetComponent<HeroStats>().MeleeDamage;
            int seed = world.Seed;
            var store = new CampaignSaveStore(saveFolder);
            yield return Until(() => store.Load()?.level == 2);

            yield return LoadCampaign();
            yield return null;
            var restored = Object.FindAnyObjectByType<WorldJourney>();
            var actor = Object.FindAnyObjectByType<PlayerMotor>();
            Assert.That(restored.Area, Is.EqualTo(WorldArea.Outskirts));
            Assert.That(restored.Stage, Is.EqualTo(QuestStage.ClearWatchstone));
            Assert.That(restored.Seed, Is.EqualTo(seed));
            Assert.That(actor.GetComponent<HeroProgression>().Attribute(HeroAttribute.Strength), Is.EqualTo(1));
            Assert.That(actor.GetComponent<HeroStats>().MeleeDamage, Is.EqualTo(damage));
            Assert.That(actor.GetComponent<HeroInventory>().Equipped(EquipmentSlot.Weapon).DisplayName, Is.EqualTo(item.DisplayName));

            var earlier = store.Load();
            store.Write(earlier);
            File.WriteAllText(Path.Combine(saveFolder, "ravenwatch.json"), "{truncated");
            Assert.That(store.Load()?.level, Is.EqualTo(2));
        }

        private (CharacterSheet sheet, VisualElement hud) OpenCharacterSheet()
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.I));
            return (Object.FindAnyObjectByType<CharacterSheet>(), Object.FindAnyObjectByType<UIDocument>().rootVisualElement);
        }

        private static void Submit(Button button)
        {
            Assert.That(button, Is.Not.Null);
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        private static RavenwatchEnemy WestGuardian() =>
            Object.FindAnyObjectByType<CombatEncounter>().Guardians.Single(foe => foe.transform.position.x < 0f);

        [UnityTest]
        public IEnumerator CampClassSelectionChangesSkillsAndSurvivesReload()
        {
            var world = Object.FindAnyObjectByType<WorldJourney>();
            Assert.That(world.Travel(WorldArea.Camp), Is.True);
            var progression = player.GetComponent<HeroProgression>();
            var stats = player.GetComponent<HeroStats>();
            Assert.That(progression.Rules.LevelCap, Is.EqualTo(20));
            Assert.That(progression.Class, Is.EqualTo(HeroClass.Warrior));
            Assert.That(stats.PrimaryRange, Is.LessThan(3));
            var (sheet, hud) = OpenCharacterSheet();
            yield return Until(() => sheet.IsOpen);
            yield return ClickButton(hud.Q<Button>("class-Sorcerer"));
            Assert.That(progression.Class, Is.EqualTo(HeroClass.Sorcerer));
            Assert.That(player.GetComponentsInChildren<MeshRenderer>().Any(renderer => renderer.name == "Staff shaft"), Is.False);
            Assert.That(player.GetComponentsInChildren<MeshRenderer>().Any(renderer => renderer.name == "Blade"), Is.False);
            Assert.That(progression.SkillAt(SkillSlot.RightMouse), Is.EqualTo(ActiveSkill.Ember));
            Assert.That(stats.PrimaryRange, Is.GreaterThan(8));
            Assert.That(hud.Q<Button>("choose-Meteor").enabledSelf, Is.False);
            yield return ClickButton(hud.Q<Button>("class-Necromancer"));
            Assert.That(progression.SkillAt(SkillSlot.Q), Is.EqualTo(ActiveSkill.Siphon));
            Assert.That(hud.Q<Button>("choose-Ember"), Is.Null);
            yield return ClickButton(hud.Q<Button>("close-sheet"));
            float mana = combat.Vitals.Mana;
            Vector3 position = player.transform.position + Vector3.forward * 3f;
            yield return Click(position, MouseButton.Right);
            yield return Until(() => combat.Vitals.Mana < mana);
            Assert.That(combat.Vitals.Mana, Is.EqualTo(mana - ClassSkills.Get(ActiveSkill.GraveBolt).Mana));
            var store = new CampaignSaveStore(saveFolder);
            yield return Until(() => store.Load()?.heroClass == HeroClass.Necromancer);
            yield return LoadCampaign();
            yield return null;
            var restored = Object.FindAnyObjectByType<HeroProgression>();
            Assert.That(restored.Class, Is.EqualTo(HeroClass.Necromancer));
            Assert.That(restored.SkillAt(SkillSlot.RightMouse), Is.EqualTo(ActiveSkill.GraveBolt));
            Assert.That(restored.GetComponentsInChildren<MeshRenderer>().Any(renderer => renderer.name == "Sickle edge"), Is.False);
        }

        [UnityTest]
        public IEnumerator BothExpeditionsOpenAfterPatrolsAndSaveTheirRelics()
        {
            var world = Object.FindAnyObjectByType<WorldJourney>();
            var kael = world.MapSites.Single(site => site.Action == SiteAction.Talk);
            Assert.That(world.Travel(WorldArea.Camp), Is.True);
            var agent = player.GetComponent<NavMeshAgent>();
            Assert.That(agent.Warp(kael.transform.position + Vector3.back), Is.True);
            Assert.That(world.Interact(kael), Is.True);
            world.ConfirmDialogue();
            foreach (var map in new[] { (WorldArea.Cemetery, WorldArea.Cellars), (WorldArea.Hollowbrook, WorldArea.Ossuary) })
            {
                Assert.That(world.Travel(map.Item1), Is.True);
                var route = world.Expedition;
                Assert.That(world.Travel(map.Item2), Is.False);
                foreach (var patrol in route.Patrol)
                    patrol.ReceiveHit(patrol.Vitals.Health);
                yield return Until(() => world.MissionDone(map.Item1 == WorldArea.Cemetery ? 1 : 5));
                Assert.That(world.Travel(map.Item2), Is.True);
                yield return null;
                var path = new NavMeshPath();
                Assert.That(agent.CalculatePath(route.Relic.transform.position, path), Is.True);
                Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete));
                Assert.That(agent.Warp(route.Relic.transform.position), Is.True);
                Assert.That(world.Interact(route.Relic), Is.False);
                var boss = world.ActiveBoss;
                yield return Until(() => boss.Engaged && boss.TelegraphName != null);
                foreach (var guard in route.Guards)
                    guard.ReceiveHit(guard.Vitals.Health);
                Assert.That(world.Interact(route.Relic), Is.True);
            }
            Assert.That(world.Travel(WorldArea.Camp), Is.True);
            Assert.That(agent.Warp(kael.transform.position + Vector3.back), Is.True);
            Assert.That(world.Interact(kael), Is.True);
            world.CloseDialogue();
            Assert.That(world.MissionFlags, Is.EqualTo(511));
            int armory = Resources.FindObjectsOfTypeAll<ItemDefinition>().Select(item => item.Id)
                .Where(id => id.StartsWith("expedition_")).Distinct().Count();
            Assert.That(armory, Is.EqualTo(95));
            var store = new CampaignSaveStore(saveFolder);
            yield return Until(() => store.Load()?.expeditionMissions == 511);
        }

        private IEnumerator WarpToCourtyard()
        {
            var agent = player.GetComponent<NavMeshAgent>();
            Assert.That(agent.Warp(new Vector3(-4.4f, .04f, 4.8f)), Is.True);
            yield return Until(() =>
                Vector3.Distance(Camera.main.transform.position - new Vector3(-13f, 19.3f, -13f), player.transform.position) < 1f);
        }

        private IEnumerator Click(Vector3 target, MouseButton button)
        {
            Vector2 position = Camera.main.WorldToScreenPoint(target);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position }.WithButton(button));
            yield return null;
        }

        private IEnumerator ClickButton(Button button, MouseButton key = MouseButton.Left)
        {
            Assert.That(button, Is.Not.Null);
            yield return null;
            yield return null;
            var position = PanelToScreen(button.panel, button.worldBound.center);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position }.WithButton(key));
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            yield return null;
            yield return null;
        }

        private IEnumerator PointAt(VisualElement element)
        {
            var position = PanelToScreen(element.panel, element.worldBound.center);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            yield return null;
            yield return null;
        }

        private IEnumerator DragMouse(IPanel panel, Vector2 start, Vector2 end)
        {
            var press = PanelToScreen(panel, start);
            var release = PanelToScreen(panel, end);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = press });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = press }.WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(mouse,
                new MouseState { position = Vector2.Lerp(press, release, .55f) }.WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = release }.WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = release });
            yield return null;
            yield return null;
        }

        private static Vector2 PanelToScreen(IPanel panel, Vector2 point)
        {
            Vector2 bottomRight = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(Screen.width, Screen.height));
            return new Vector2(point.x * Screen.width / bottomRight.x,
                Screen.height - point.y * Screen.height / bottomRight.y);
        }

        private static IEnumerator Until(System.Func<bool> condition, string message = "Timed out waiting for the prototype state.")
        {
            float deadline = Time.realtimeSinceStartup + 15f;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(condition(), Is.True, message);
        }
    }
}
