using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.InputSystem;
using UnityEngine.AI;
using System.Text;

namespace DarkRealms
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class WorldHud : MonoBehaviour
    {
        private const float MapWidth = 176f;
        private const float MapHeight = 150f;
        [SerializeField] private WorldJourney world;
        [SerializeField] private PlayerMotor player;
        [SerializeField] private ClickNavigation navigation;
        private VisualElement map, heroDot, dialogue, journal, bossPanel, bossFill;
        private Label place, title, objective, speaker, message, hint, bossName, bossPhase;
        private Label discovery, threats;
        private Label journalAct, journalLocation;
        private Button confirm, preserve, close;
        private VisualElement merchantPanel;
        private ScrollView merchantItems;
        private Label merchantName, merchantGold, merchantStatus;
        private Button merchantClose, merchantBuy, merchantSell;
        private HeroInventory inventory;
        private WorldSite shownMerchant;
        private WorldArea lastArea = (WorldArea)(-1);
        private QuestStage lastStage = (QuestStage)(-1);
        private bool lastReading;
        private int lastWards;
        private int lastMissions = -1;
        private Label missions;
        private InputAction journalToggle;
        private bool lastReward;
        private Rect bounds;
        private VisualElement cemeteryMapFog;
        private Vector2 cemeteryFogCenter;
        private VisualElement missionGuide, missionArrow;
        private Label missionWaypoint;
        private NavMeshAgent missionAgent;
        private NavMeshPath missionPath;
        private float refreshMissionAt;

        public void Configure(WorldJourney journey, PlayerMotor actor, ClickNavigation input)
        {
            world = journey;
            player = actor;
            navigation = input;
        }

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            map = root.Q("world-map");
            mapFrame = root.Q("map-frame");
            mapKey = root.Q<Label>("map-key");
            mapDistance = root.Q<Label>("map-distance");
            combat = player.GetComponent<PlayerCombat>();
            expanded = false;
            trackedBoss = null;
            bossStage = root.Q<Label>("boss-stage");
            bossPercent = root.Q<Label>("boss-percent");
            bossTrail = root.Q("boss-trail");
            threshold = root.Q("boss-threshold");
            cast = root.Q("boss-cast");
            castFill = root.Q("boss-cast-fill");
            castName = root.Q<Label>("boss-cast-name");
            place = root.Q<Label>("world-place");
            journalAct = root.Q<Label>("journal-act");
            journalLocation = root.Q<Label>("journal-location");
            discovery = root.Q<Label>("dungeon-discovery");
            threats = root.Q<Label>("dungeon-threats");
            title = root.Q<Label>("world-quest");
            objective = root.Q<Label>("world-objective");
            missionGuide = root.Q("mission-guide");
            missionArrow = root.Q("mission-arrow");
            missionWaypoint = root.Q<Label>("mission-waypoint");
            missionAgent = player.GetComponent<NavMeshAgent>();
            missionPath = new NavMeshPath();
            refreshMissionAt = 0;
            missionArrow.generateVisualContent += DrawMissionArrow;
            dialogue = root.Q("dialogue");
            journal = root.Q(className: "journal");
            speaker = root.Q<Label>("dialogue-speaker");
            message = root.Q<Label>("dialogue-message");
            hint = root.Q<Label>("world-hint");
            bossPanel = root.Q("boss-panel");
            bossFill = root.Q("boss-fill");
            bossName = root.Q<Label>("boss-name");
            bossPhase = root.Q<Label>("boss-phase");
            confirm = root.Q<Button>("dialogue-confirm");
            preserve = root.Q<Button>("dialogue-preserve");
            close = root.Q<Button>("dialogue-close");
            confirm.clicked += world.ConfirmDialogue;
            preserve.clicked += world.PreserveSouls;
            close.clicked += world.CloseDialogue;
            inventory = player.GetComponent<HeroInventory>();
            merchantPanel = root.Q("merchant");
            merchantName = root.Q<Label>("merchant-name");
            merchantGold = root.Q<Label>("merchant-gold");
            merchantStatus = root.Q<Label>("merchant-status");
            merchantItems = root.Q<ScrollView>("merchant-items");
            merchantClose = root.Q<Button>("merchant-close");
            merchantBuy = root.Q<Button>("merchant-buy-tab");
            merchantSell = root.Q<Button>("merchant-sell-tab");
            merchantClose.clicked += world.CloseDialogue;
            merchantBuy.clicked += ShowMerchantStock;
            merchantSell.clicked += ShowMerchantBackpack;
            shownMerchant = null;
            lastArea = (WorldArea)(-1);
            lastStage = (QuestStage)(-1);
            lastReading = false;
            lastWards = 0;
            missions = root.Q<Label>("mission-journal");
            journalToggle = new InputAction(binding: "<Keyboard>/j", type: InputActionType.Button);
            journalToggle.AddBinding("<Gamepad>/start");
            journalToggle.Enable();
            missions.style.display = DisplayStyle.None;
            lastMissions = -1;
            lastReward = false;
        }

        private void OnDisable()
        {
            missionArrow.generateVisualContent -= DrawMissionArrow;
            confirm.clicked -= world.ConfirmDialogue;
            preserve.clicked -= world.PreserveSouls;
            close.clicked -= world.CloseDialogue;
            merchantClose.clicked -= world.CloseDialogue;
            merchantBuy.clicked -= ShowMerchantStock;
            merchantSell.clicked -= ShowMerchantBackpack;
            journalToggle.Dispose();
        }

        private int dungeonMapRevision = -1;

        private VisualElement mapFrame, routeLayer, targetPin, lootPin;
        private Label mapKey, mapDistance;
        private PlayerCombat combat;
        private bool expanded;
        private readonly System.Collections.Generic.List<Vector2> routePoints = new();
        private VisualElement bossTrail, threshold, cast, castFill;
        private Label bossPercent, bossStage, castName;
        private BossCombat trackedBoss;
        private float trailPercent;

        private void UpdateMapSize()
        {
            if (map.panel == null)
                return;
            if (Keyboard.current?.mKey.wasPressedThisFrame == true && !world.Talking && Time.timeScale > 0f)
                expanded = !expanded;
            var size = map.panel.visualTree.contentRect.size;
            float zoom = expanded ? Mathf.Clamp(Mathf.Min((size.x - 540f) / 356f, (size.y - 430f) / 152f), 1f, 2f) : 1f;
            if (!Mathf.Approximately(mapFrame.style.width.value.value, 178f * zoom))
            {
                mapFrame.style.width = 178f * zoom;
                mapFrame.style.height = 152f * zoom;
                mapFrame.parent.style.width = 178f * zoom + 28f;
                map.style.scale = new Scale(new Vector3(zoom, zoom, 1));
            }
            mapFrame.parent.EnableInClassList("map-expanded", expanded && zoom > 1.35f);
            mapKey.text = expanded ? "M   Shrink" : "M   Enlarge";
        }

        private void UpdatePins()
        {
            var enemy = navigation.HoveredEnemy ? navigation.HoveredEnemy : combat.Target;
            var drop = navigation.HoveredLoot ? navigation.HoveredLoot : navigation.NearbyLoot;
            Show(targetPin, enemy && enemy.gameObject.activeInHierarchy && enemy.Vitals.IsAlive &&
                !enemy.HiddenByFog ? enemy.transform : null, 5f);
            Show(lootPin, drop && drop.gameObject.activeInHierarchy ? drop.transform : null, 3.5f);

            void Show(VisualElement pin, Transform subject, float half)
            {
                if (!subject || !world.InSight(subject.position) ||
                    !bounds.Contains(new Vector2(subject.position.x, subject.position.z)))
                {
                    pin.style.display = DisplayStyle.None;
                    return;
                }
                var pos = Project(subject.position.x, subject.position.z);
                pin.style.left = pos.x - half;
                pin.style.top = pos.y - half;
                pin.style.display = DisplayStyle.Flex;
            }
        }

        private void DrawRoute(MeshGenerationContext context)
        {
            if (routePoints.Count < 2)
                return;
            var pen = context.painter2D;
            pen.strokeColor = new Color(1f, .8f, .38f, .92f);
            pen.lineWidth = 1.4f;
            pen.BeginPath();
            pen.MoveTo(routePoints[0]);
            for (int i = 1; i < routePoints.Count; i++)
                pen.LineTo(routePoints[i]);
            pen.Stroke();
            var end = routePoints[routePoints.Count - 1];
            pen.BeginPath();
            pen.MoveTo(end + Vector2.up * 5);
            pen.LineTo(end + Vector2.right * 5);
            pen.LineTo(end + Vector2.down * 5);
            pen.LineTo(end + Vector2.left * 5);
            pen.ClosePath();
            pen.Stroke();
        }

        private void RefreshBoss(BossCombat boss, int wards)
        {
            float percent = Mathf.Clamp(100f * boss.Vitals.Health / Mathf.Max(1, boss.Vitals.MaxHealth), 0f, 100f);
            if (trackedBoss != boss || trailPercent < percent)
                trailPercent = percent;
            trackedBoss = boss;
            trailPercent = Mathf.MoveTowards(trailPercent, percent, Time.deltaTime * 22f);
            bossTrail.style.width = Length.Percent(trailPercent);
            bossFill.style.width = Length.Percent(percent);
            bossPercent.text = $"{Mathf.CeilToInt(percent)}%";
            bossStage.text = $"PHASE {boss.Phase}";
            bossPanel.EnableInClassList("warded", wards > 0);
            threshold.style.display = boss.Phase == 1 ? DisplayStyle.Flex : DisplayStyle.None;
            threshold.style.left = Length.Percent(100f * Mathf.Clamp01(boss.Definition.Threshold));
            bossPhase.text = wards > 0 ? $"Release the Soul Wards  ·  {wards} left" : boss.PhaseName;
            bool warning = boss.TelegraphName != null;
            cast.style.display = warning ? DisplayStyle.Flex : DisplayStyle.None;
            if (!warning)
                return;
            float remaining = boss.TelegraphRemaining;
            float duration = Mathf.Max(.001f, boss.TelegraphMove.Windup);
            castFill.style.width = Length.Percent(100f * Mathf.Clamp01(1f - remaining / duration));
            castName.text = $"{boss.TelegraphName}   ·   {Mathf.Ceil(remaining * 10f) * .1f:0.0}s";
        }

        private void UpdateMissionGuide()
        {
            if (Time.unscaledTime < refreshMissionAt)
                return;
            refreshMissionAt = Time.unscaledTime + .2f;
            routePoints.Clear();
            routeLayer.MarkDirtyRepaint();
            mapDistance.text = "";
            var (target, label) = world.MissionWaypoint();
            var camera = Camera.main;
            if (!target || !camera || world.Talking || !missionAgent.isOnNavMesh)
            {
                missionGuide.style.display = DisplayStyle.None;
                return;
            }

            var origin = player.transform.position;
            var destination = target.position;
            bool near = CombatTargeting.InRange(origin, destination, 1.65f);
            missionGuide.style.display = DisplayStyle.Flex;
            missionWaypoint.text = label;
            missionArrow.style.visibility = near ? Visibility.Hidden : Visibility.Visible;
            if (near)
            {
                mapDistance.text = "Arrived";
                return;
            }
            var turn = destination;
            var filter = new NavMeshQueryFilter { agentTypeID = missionAgent.agentTypeID, areaMask = missionAgent.areaMask };
            if (NavMesh.SamplePosition(destination, out var end, 2f, filter) &&
                missionAgent.CalculatePath(end.position, missionPath))
            {
                var corners = missionPath.corners;
                if (missionPath.status == NavMeshPathStatus.PathComplete && corners.Length > 0 &&
                    !world.VisibleDungeon && lastArea != WorldArea.Cemetery)
                {
                    float distance = 0f;
                    Vector3 prior = origin;
                    routePoints.Add(Project(origin.x, origin.z));
                    foreach (var point in corners)
                    {
                        if (!bounds.Contains(new Vector2(point.x, point.z)))
                        {
                            routePoints.Clear();
                            break;
                        }
                        float step = Vector3.Distance(prior, point);
                        if (step > .01f)
                            routePoints.Add(Project(point.x, point.z));
                        distance += step;
                        prior = point;
                    }
                    if (routePoints.Count > 1)
                        mapDistance.text = $"{Mathf.CeilToInt(distance)} m";
                }
                foreach (var corner in corners)
                {
                    if (CombatTargeting.InRange(origin, corner, .6f))
                        continue;
                    turn = corner;
                    break;
                }
            }
            var direction = camera.WorldToScreenPoint(turn) - camera.WorldToScreenPoint(origin);
            missionArrow.style.rotate = new Rotate(new Angle(Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg));
        }

        private static void DrawMissionArrow(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            painter.fillColor = new Color(.94f, .78f, .49f);
            painter.BeginPath();
            painter.MoveTo(new Vector2(10.5f, 2));
            painter.LineTo(new Vector2(18, 18));
            painter.LineTo(new Vector2(10.5f, 14));
            painter.LineTo(new Vector2(3, 18));
            painter.ClosePath();
            painter.Fill();
        }

        private void Update()
        {
            UpdateMapSize();
            if (Time.timeScale > 0f && journalToggle.WasPressedThisFrame())
                missions.style.display = missions.style.display.value == DisplayStyle.None ? DisplayStyle.Flex : DisplayStyle.None;
            if (world.Area != lastArea)
            {
                lastArea = world.Area;
                lastStage = (QuestStage)(-1);
                BuildMap();
                place.text = lastArea switch
                {
                    WorldArea.Camp => "RAVENWATCH CAMP",
                    WorldArea.Crypt => "WATCHSTONE CRYPT",
                    WorldArea.Throne => "ROYAL CATACOMBS",
                    WorldArea.Outskirts => "VALENOR ROAD",
                    WorldArea.GoldenDust => "CITY OF GOLDEN DUST",
                    WorldArea.EndlessDesert => "THE ENDLESS DESERT",
                    WorldArea.EternalKings => "TOMBS OF THE ETERNAL KINGS",
                    WorldArea.CrystalLabyrinth => "THE CRYSTAL LABYRINTH",
                    WorldArea.BuriedEmpire => "THE BURIED EMPIRE",
                    _ => (world.Area == world.Expedition.Exterior ? world.Expedition.ExteriorName :
                        world.Expedition.InteriorName).ToUpperInvariant()
                };
                journal.style.display = lastArea == WorldArea.Outskirts || world.InSareth ? DisplayStyle.Flex : DisplayStyle.None;
                journalAct.text = world.InSareth ? "ACT II  /  SARETH" : "ACT I  /  VALENOR";
                journalLocation.text = world.InSareth ? place.text : "Ravenwatch Outskirts";
            }
            if (lastStage != world.Stage || lastReading != world.ReadingTestimony || lastMissions != world.MissionFlags)
            {
                if (lastStage != world.Stage && (lastArea == WorldArea.Crypt || lastArea == WorldArea.Throne))
                    BuildMap();
                lastStage = world.Stage;
                lastReading = world.ReadingTestimony;
                lastMissions = world.MissionFlags;
                var journalText = new StringBuilder("ACT I  /  MISSIONS\n\n");
                journalText.Append(world.Stage == QuestStage.Finale ? "✓  " : "○  ").AppendLine(world.Quest.Title);
                for (int i = 0; i < ExpeditionMissions.Titles.Length; i++)
                {
                    bool done = world.MissionDone(i);
                    journalText.Append(done ? "✓  " : "○  ").Append(ExpeditionMissions.Titles[i]);
                    if (!done)
                        journalText.Append("  ·  ").Append(ExpeditionMissions.Objectives[i]);
                    journalText.AppendLine();
                }
                journalText.Append("\nJ / Menu  Close journal");
                missions.text = journalText.ToString();
                title.text = world.Quest.Title;
                objective.text = world.Quest.Objective(lastStage);
                RenderDialogue();
            }
            if (lastReward != world.RoyalRewardClaimed)
            {
                lastReward = world.RoyalRewardClaimed;
                if (lastArea == WorldArea.Throne)
                    BuildMap();
            }
            if (world.InSareth)
            {
                string sareth = $"ACT II  /  THE EMPIRE BENEATH THE SANDS\n\n{world.SarethObjective}";
                if (missions.text != sareth)
                    missions.text = sareth;
            }

            var dungeon = world.VisibleDungeon;
            if (dungeon && dungeon.MapRevision != dungeonMapRevision)
                BuildMap();
            if (dungeon)
            {
                string explored = $"Explored chambers  {dungeon.ExploredRooms} / {dungeon.KnownRoomCount}";
                if (discovery.text != explored)
                    discovery.text = explored;
            }
            int alive = dungeon ? dungeon.LivingEnemiesInHall(player.transform.position) : -1;
            discovery.style.display = dungeon ? DisplayStyle.Flex : DisplayStyle.None;
            threats.style.display = alive >= 0 ? DisplayStyle.Flex : DisplayStyle.None;
            threats.EnableInClassList("cleared", alive == 0);
            string hall = alive > 0 ? $"Battle hall  ·  {alive} enemies" : "Battle hall  ·  Clear";
            if (threats.text != hall)
                threats.text = hall;
            var marker = Project(player.transform.position.x, player.transform.position.z);
            heroDot.style.left = marker.x - 3.5f;
            heroDot.style.top = marker.y - 3.5f;
            if (cemeteryMapFog != null && (marker - cemeteryFogCenter).sqrMagnitude > .16f)
            {
                cemeteryFogCenter = marker;
                cemeteryMapFog.MarkDirtyRepaint();
            }
            dialogue.style.display = world.Talking && !world.Merchant ? DisplayStyle.Flex : DisplayStyle.None;
            if (shownMerchant != world.Merchant)
                RenderMerchant();
            if (world.Talking && navigation.UsingGamepad)
            {
                var active = world.Merchant ? merchantPanel : dialogue;
                var focused = active.focusController?.focusedElement as VisualElement;
                if (focused == null || !active.Contains(focused))
                {
                    var first = world.Merchant ? merchantBuy : confirm;
                    first.schedule.Execute(() => { if (world.Talking) first.Focus(); });
                }
            }
            string interactHint = navigation.UsingGamepad
                ? (navigation.NearbySite ? $"A  {navigation.NearbySite.Label}" : null)
                : navigation.HoveredSite ? $"LMB  {navigation.HoveredSite.Label}" : null;
            string text = world.Notice ?? interactHint;
            if (hint.text != text)
                hint.text = text;
            hint.style.display = string.IsNullOrEmpty(text) || world.Talking ? DisplayStyle.None : DisplayStyle.Flex;
            var boss = world.ActiveBoss;
            int wardCount = boss ? boss.WardsRemaining : 0;
            if (lastWards != wardCount)
            {
                lastWards = wardCount;
                BuildMap();
                heroDot.style.left = marker.x - 3.5f;
                heroDot.style.top = marker.y - 3.5f;
            }
            UpdateMissionGuide();
            UpdatePins();
            bool showBoss = boss && boss.Engaged && boss.Vitals.IsAlive;
            if (!showBoss)
                trackedBoss = null;
            bossPanel.style.display = showBoss ? DisplayStyle.Flex : DisplayStyle.None;
            if (showBoss)
            {
                var opponent = boss.GetComponent<RavenwatchEnemy>();
                bossName.text = opponent.Exposed ? $"{boss.Title}  ·  CRIT" :
                    opponent.Poisoned ? $"{boss.Title}  ·  POISON" : boss.Title;
                RefreshBoss(boss, wardCount);
            }
        }

        private void RenderDialogue()
        {
            bool choice = lastReading && lastStage == QuestStage.ReadTestimony;
            preserve.style.display = choice ? DisplayStyle.Flex : DisplayStyle.None;
            speaker.text = lastStage == QuestStage.Finale ? "Act I  /  The Forgotten Lands" :
                lastReading ? "Elara's Testimony" : "Kael Draven";
            message.text = lastStage switch
            {
                QuestStage.MeetKael => world.Quest.Opening,
                QuestStage.ReturnSeal => world.Quest.Report,
                QuestStage.ConfrontQueen => world.Quest.Report,
                QuestStage.ReadTestimony when lastReading => world.Quest.Testimony,
                QuestStage.Finale => world.Quest.Epilogue(world.Decision),
                _ => world.Quest.Objective(lastStage)
            };
            confirm.text = lastStage switch
            {
                QuestStage.MeetKael => "Accept quest",
                QuestStage.ReturnSeal => "Hand over the seal",
                QuestStage.ReadTestimony when choice => "Release the souls",
                _ => "Continue"
            };
        }

        private void RenderMerchant()
        {
            shownMerchant = world.Merchant;
            merchantPanel.style.display = shownMerchant ? DisplayStyle.Flex : DisplayStyle.None;
            merchantItems.Clear();
            if (!shownMerchant)
                return;

            merchantName.text = shownMerchant.Label;
            merchantGold.text = $"{inventory.Gold} gold";
            ShowMerchantBackpack();
        }

        private void ShowMerchantBackpack()
        {
            PrepareMerchantTab(buying: false);
            merchantStatus.text = inventory.Entries.Count == 0 ? "Your inventory has no items to sell." : "";
            foreach (var entry in inventory.Entries)
            {
                var item = entry.Item;
                var button = new Button { text = $"Sell for {item.SalePrice} gold", userData = item };
                button.AddToClassList("merchant-sale");
                var row = AddMerchantItem(item, button);
                button.clicked += () => SellItem(item, row);
            }
        }

        private void ShowMerchantStock()
        {
            PrepareMerchantTab(buying: true);
            foreach (var kind in new[] { PotionKind.Life, PotionKind.Mana })
            {
                var color = Potions.LabelColor(kind);
                var icon = new Label(kind == PotionKind.Life ? "HP" : "MP");
                icon.AddToClassList("merchant-potion-icon");
                icon.style.color = color;
                string resource = kind == PotionKind.Life ? "Life" : "Mana";
                AddMerchantRow(icon, $"{Potions.Name(kind)}\nRestores {Potions.RecoveryPercent(kind)}% of max {resource}",
                    color, new Button(() => ShowPurchase(world.BuyFromMerchant(kind), Potions.Name(kind), Potions.PurchasePrice(kind),
                        "Your potion belt is full."))
                    { name = $"buy-potion-{kind}", text = $"Buy for {Potions.PurchasePrice(kind)} gold" });
            }

            foreach (var item in world.MerchantEquipment)
            {
                var offer = item;
                AddMerchantItem(offer, new Button(() => ShowPurchase(world.BuyFromMerchant(offer), offer.DisplayName,
                    offer.PurchasePrice, "Make room in your inventory first."))
                    { name = $"buy-{offer.Definition.Id}", text = $"Buy for {offer.PurchasePrice} gold" });
            }
        }

        private void PrepareMerchantTab(bool buying)
        {
            merchantItems.Clear();
            merchantItems.scrollOffset = Vector2.zero;
            merchantStatus.text = "";
            merchantBuy.EnableInClassList("selected", buying);
            merchantSell.EnableInClassList("selected", !buying);
        }

        private VisualElement AddMerchantItem(ItemRoll item, Button button)
        {
            var portrait = new Image { scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            ItemPortraits.Show(portrait, item.Definition, item.Definition.Slot);
            return AddMerchantRow(portrait, $"{item.DisplayName}  ·  {item.Rarity}\n" +
                CharacterSheet.DescribeBonuses(item.Definition.Slot, item.Bonuses), CharacterSheet.RarityColor(item.Rarity), button);
        }

        private VisualElement AddMerchantRow(VisualElement portrait, string title, Color color, Button button)
        {
            var row = new VisualElement();
            row.AddToClassList("merchant-row");
            portrait.AddToClassList("merchant-portrait");
            var name = new Label(title);
            name.AddToClassList("merchant-item-name");
            name.style.color = color;
            button.AddToClassList("sheet-button");
            button.AddToClassList("merchant-sell");
            button.RegisterCallback<FocusInEvent>(_ => merchantItems.ScrollTo(button));
            row.Add(portrait);
            row.Add(name);
            row.Add(button);
            merchantItems.Add(row);
            return row;
        }

        private void ShowPurchase(PurchaseResult result, string title, int price, string noSpace)
        {
            merchantGold.text = $"{inventory.Gold} gold";
            merchantStatus.text = result switch
            {
                PurchaseResult.Bought => $"Bought {title} for {price} gold.",
                PurchaseResult.NoGold => "You do not have enough gold.",
                PurchaseResult.NoSpace => noSpace,
                _ => "This item is unavailable."
            };
        }

        private void SellItem(ItemRoll item, VisualElement row)
        {
            if (!world.SellToMerchant(item))
            {
                merchantStatus.text = "This item could not be sold.";
                return;
            }
            row.RemoveFromHierarchy();
            merchantGold.text = $"{inventory.Gold} gold";
            merchantStatus.text = $"Sold {item.DisplayName} for {item.SalePrice} gold.";
        }

        private void BuildMap()
        {
            map.Clear();
            var stone = new Color(.27f, .34f, .35f);
            var dungeon = world.VisibleDungeon;
            if (dungeon && dungeon.Layout != null)
            {
                dungeonMapRevision = dungeon.MapRevision;
                bounds = DungeonBounds(dungeon);
                foreach (var room in dungeon.Layout.Rooms)
                {
                    var center = dungeon.At(room);
                    Vector2 size = dungeon.Layout.SizeOf(room);
                    if (dungeon.Visited(room))
                    {
                        var chamber = dungeon.Layout.IsBattleHall(room) ? new Color(.54f, .34f, .27f) : stone;
                        float cut = dungeon.Layout.CornerCut(room);
                        Rectangle(center.x, center.z, size.x, size.y - cut, chamber);
                        if (cut > 0)
                            Rectangle(center.x, center.z, size.x - cut, size.y, chamber);
                    }
                    if (dungeon.Layout.Contains(room + Vector2Int.right))
                        DrawPassage(room, Vector2Int.right, center);
                    if (dungeon.Layout.Contains(room + Vector2Int.up))
                        DrawPassage(room, Vector2Int.up, center);
                }

                void DrawPassage(Vector2Int room, Vector2Int direction, Vector3 center)
                {
                    if (!dungeon.PassageVisible(room, room + direction))
                        return;
                    float side = dungeon.Layout.Depth(room, direction);
                    float adjacent = dungeon.Layout.Depth(room + direction, direction);
                    float offset = DungeonLayout.Spacing * .5f + (side - adjacent) * .25f;
                    float length = DungeonLayout.Spacing - (side + adjacent) * .5f + .28f;
                    float width = DungeonLayout.CorridorWidth;
                    Rectangle(center.x + offset * direction.x, center.z + offset * direction.y,
                        direction.x != 0 ? length : width, direction.y != 0 ? length : width, stone);
                }
            }
            else
            {
                float x = world.InSareth ? WorldAreaSize.SarethCenterX(lastArea) :
                    world.Expedition is { } route ? route.ExteriorArrival.parent.position.x :
                    lastArea == WorldArea.Camp ? -82f : lastArea == WorldArea.Throne ? 171f : 0f;
                float z = WorldAreaSize.GroundOffsetZ(lastArea);
                Vector2 size = WorldAreaSize.Ground(lastArea);
                bounds = new Rect(x - size.x * .5f - 2f, z - size.y * .5f - 2f, size.x + 4f, size.y + 4f);
                Rectangle(x, z, size.x, size.y, world.InSareth ? new Color(.40f, .31f, .23f) : new Color(.18f, .25f, .23f));
                if (!world.InSareth && lastArea != WorldArea.Cemetery)
                {
                    var (side, north, south) = WorldAreaSize.OuterPaths(lastArea);
                    const float width = WorldAreaSize.OuterPathWidth;
                    Rectangle(x - side, (north - south) * .5f, width, north + south + width, stone);
                    Rectangle(x + side, (north - south) * .5f, width, north + south + width, stone);
                    Rectangle(x, north, side * 2f + width, width, stone);
                    Rectangle(x, -south, side * 2f + width, width, stone);
                }
                if (lastArea == WorldArea.Cemetery)
                {
                    for (int lane = 0; lane < CemeteryLanes.Count; lane++)
                    for (int step = 0; step < CemeteryLanes.Segments; step++)
                    {
                        var start = CemeteryLanes.Point(lane, (float)step / CemeteryLanes.Segments);
                        var end = CemeteryLanes.Point(lane, (float)(step + 1) / CemeteryLanes.Segments);
                        var center = (start + end) * .5f;
                        var delta = Project(x + end.x, end.y) - Project(x + start.x, start.y);
                        var segment = Rectangle(x + center.x, center.y, Vector2.Distance(start, end) + .4f,
                            CemeteryLanes.Width(lane, (step + .5f) / CemeteryLanes.Segments), stone);
                        segment.style.rotate = new Rotate(new Angle(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg));
                    }
                    Rectangle(x, 29, 8.5f, 6, new Color(.37f, .41f, .43f));
                    Rectangle(x + 15, 40, 8.5f, 7, new Color(.37f, .41f, .43f));
                    foreach (float hand in new[] { -1f, 1f })
                    {
                        Rectangle(x + hand * 23, -10, 12, 2.8f, stone);
                        Rectangle(x + hand * 23, 16, 12, 2.8f, stone);
                    }
                }
                else if (lastArea == WorldArea.Throne)
                {
                    Rectangle(x, 0f, 23f, 27f, stone);
                    Rectangle(x, 3f, 11f, 11f, new Color(.39f, .34f, .45f));
                    Rectangle(x, 9.4f, 5.5f, 3.2f, new Color(.53f, .43f, .35f));
                }
                else if (lastArea == WorldArea.Outskirts)
                {
                    Rectangle(x, 0, 7.8f, 36f, stone);
                    Rectangle(x, 13f, 16f, 10f, stone);
                }
                else if (lastArea == WorldArea.CrystalLabyrinth)
                {
                    var wall = new Color(.22f, .22f, .31f);
                    Rectangle(x - 16.4f, 0, 1, 45, wall);
                    Rectangle(x + 16.4f, 0, 1, 45, wall);
                    Rectangle(x - 4.4f, -9, 23.8f, 1, wall);
                    Rectangle(x + 4.4f, 7, 23.8f, 1, wall);
                }
                else if (lastArea == WorldArea.BuriedEmpire)
                    Rectangle(x, 1.5f, 17.2f, 17.2f, new Color(.37f, .29f, .46f));
                else if (lastArea != WorldArea.EndlessDesert)
                {
                    Rectangle(x, 0, 5f, lastArea == WorldArea.Camp ? 20f : 31f, stone);
                }
            }
            foreach (var site in world.InteractableSites)
                if (site.Action != SiteAction.SecretDoor && site.gameObject.activeSelf &&
                    (lastArea == WorldArea.Cemetery ? site.Area == lastArea : world.IsSiteVisible(site)))
                    Rectangle(site.transform.position.x, site.transform.position.z, 1.4f, 1.4f, site.Action switch
                    {
                        SiteAction.Travel => new Color(.37f, .83f, .75f),
                        SiteAction.Trade => new Color(.7f, .9f, .45f),
                        _ => new Color(.91f, .71f, .37f)
                    });
            cemeteryMapFog = null;
            if (lastArea == WorldArea.Cemetery)
            {
                cemeteryFogCenter = Project(player.transform.position.x, player.transform.position.z);
                cemeteryMapFog = new VisualElement { pickingMode = PickingMode.Ignore };
                cemeteryMapFog.style.position = Position.Absolute;
                cemeteryMapFog.style.width = MapWidth;
                cemeteryMapFog.style.height = MapHeight;
                cemeteryMapFog.generateVisualContent += DrawCemeteryMapFog;
                map.Add(cemeteryMapFog);
            }
            refreshMissionAt = 0;
            routeLayer = new VisualElement { name = "map-route", pickingMode = PickingMode.Ignore };
            routeLayer.style.position = Position.Absolute;
            routeLayer.style.width = MapWidth;
            routeLayer.style.height = MapHeight;
            routeLayer.generateVisualContent += DrawRoute;
            map.Add(routeLayer);
            targetPin = new VisualElement { name = "map-target", pickingMode = PickingMode.Ignore };
            lootPin = new VisualElement { name = "map-loot", pickingMode = PickingMode.Ignore };
            map.Add(targetPin);
            map.Add(lootPin);
            heroDot = Rectangle(0, 0, 1f, 1f, new Color(.98f, .94f, .84f));
            heroDot.name = "map-hero";
            heroDot.style.width = 7f;
            heroDot.style.height = 7f;
        }

        private static Rect DungeonBounds(CryptDungeon dungeon)
        {
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (var room in dungeon.Layout.Rooms)
            {
                var location = dungeon.At(room);
                var center = new Vector2(location.x, location.z);
                Vector2 padding = dungeon.Layout.SizeOf(room) * .5f + Vector2.one * 2f;
                min = Vector2.Min(min, center - padding);
                max = Vector2.Max(max, center + padding);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void DrawCemeteryMapFog(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            painter.fillColor = new Color(.035f, .055f, .068f);
            painter.BeginPath();
            painter.MoveTo(Vector2.zero);
            painter.LineTo(new Vector2(MapWidth, 0));
            painter.LineTo(new Vector2(MapWidth, MapHeight));
            painter.LineTo(new Vector2(0, MapHeight));
            painter.ClosePath();
            for (int i = 0; i < 40; i++)
            {
                float angle = i * Mathf.PI * 2f / 40;
                var vertex = cemeteryFogCenter + WorldJourney.CemeterySight * new Vector2(
                    Mathf.Cos(angle) * MapWidth / bounds.width, Mathf.Sin(angle) * MapHeight / bounds.height);
                if (i == 0)
                    painter.MoveTo(vertex);
                else
                    painter.LineTo(vertex);
            }
            painter.ClosePath();
            painter.Fill(FillRule.OddEven);
        }

        private VisualElement Rectangle(float x, float z, float w, float h, Color color)
        {
            var topLeft = Project(x - w * .5f, z + h * .5f);
            var part = new VisualElement { pickingMode = PickingMode.Ignore };
            part.style.position = Position.Absolute;
            part.style.left = topLeft.x;
            part.style.top = topLeft.y;
            part.style.width = MapWidth * w / bounds.width;
            part.style.height = MapHeight * h / bounds.height;
            part.style.backgroundColor = color;
            map.Add(part);
            return part;
        }

        private Vector2 Project(float x, float z) => new(
            Mathf.InverseLerp(bounds.xMin, bounds.xMax, x) * MapWidth,
            (1f - Mathf.InverseLerp(bounds.yMin, bounds.yMax, z)) * MapHeight);
    }
}
