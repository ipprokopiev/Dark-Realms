using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using System.Collections.Generic;

namespace DarkRealms
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class CharacterSheet : MonoBehaviour
    {
        private const int Cell = 34;
        private const float HoverGap = 14f;
        [SerializeField] private HeroProgression progression;
        [SerializeField] private HeroInventory inventory;
        [SerializeField] private HeroStats stats;
        [SerializeField] private CombatVitals vitals;
        [SerializeField] private LootRewards loot;
        [SerializeField] private WorldJourney world;
        private VisualElement sheet, board, itemHover;
        private Label heading, summary, attributePoints, skillPoints, detail, itemStats, itemComparison, capacity, gold;
        private Label hoverName, hoverStats, hoverComparison;
        private Image detailPortrait;
        private Button train, equipButton, dropButton, sortButton, close;
        private Button resetActs, confirmResetActs, cancelResetActs;
        private VisualElement actResetConfirmation;
        private Label actResetMessage;
        private readonly Button[] gearButtons = new Button[System.Enum.GetValues(typeof(EquipmentSlot)).Length];
        private readonly System.Action[] gearClicks = new System.Action[System.Enum.GetValues(typeof(EquipmentSlot)).Length];
        private readonly Button[] attributeButtons = new Button[4];
        private readonly Button[] slotButtons = new Button[ActiveSkills.SlotCount];
        private readonly Dictionary<ActiveSkill, Button> skillChoices = new();
        private readonly Button[] classButtons = new Button[3];
        private VisualElement skillChoiceRow;
        private ActiveSkill selectedSkill = ActiveSkill.VeilBurst;
        private ItemRoll selected, hovered;
        private InventoryDrag inventoryDrag;
        private CharacterPreview preview;
        private string actionNote;
        private float timeScaleBeforeOpen;
        private bool gamepadMode, forgeOpen;
        private Button forgeButton;
        private VisualElement forgePanel;
        private Label previewHint;
        public bool IsOpen { get; private set; }

        public void Configure(GameObject hero, LootRewards rewards, WorldJourney journey)
        {
            progression = hero.GetComponent<HeroProgression>();
            inventory = hero.GetComponent<HeroInventory>();
            stats = hero.GetComponent<HeroStats>();
            vitals = hero.GetComponent<CombatVitals>();
            loot = rewards;
            world = journey;
        }

        public bool MenuOpen { get; private set; }
        private int menuClosedAt = -1;
        internal bool MenuJustClosed => menuClosedAt == Time.frameCount;
        internal bool BlocksGameplay => MenuOpen || IsOpen || MenuJustClosed;
        private VisualElement menu, menuCard, columns, tree, movingPanel;
        private Button treeTab;
        private float transitionStart, menuTimeScale;
        private bool firstJourney, paused, choosing, treeVisible;
        private HeroClass candidate;
        private int node;

        private static Button ActionButton(VisualElement parent, string id, string caption, System.Action action)
        {
            var button = new Button(action) { name = id, text = caption };
            button.AddToClassList("sheet-button");
            parent.Add(button);
            return button;
        }

        private static Label Caption(VisualElement parent, string text, string style)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            parent.Add(label);
            return label;
        }

        private void Reveal(VisualElement panel)
        {
            if (movingPanel != null)
            {
                movingPanel.style.opacity = 1f;
                movingPanel.style.translate = new Translate(0, 0, 0);
            }
            movingPanel = panel;
            transitionStart = Time.unscaledTime;
            AnimatePanel();
        }

        private void AnimatePanel()
        {
            if (movingPanel == null)
                return;
            float t = Mathf.Clamp01((Time.unscaledTime - transitionStart) / .23f);
            float offset = (1 - t) * (1 - t) * (1 - t);
            movingPanel.style.opacity = 1f - .85f * offset;
            movingPanel.style.translate = new Translate(0, 14f * offset, 0);
            if (t >= 1)
                movingPanel = null;
        }

        private void PaintHorizon(MeshGenerationContext context)
        {
            var pen = context.painter2D;
            float w = menu.contentRect.width, h = menu.contentRect.height;
            if (!(w > 0 && h > 0))
                return;
            var random = new System.Random(147);
            for (int i = 0; i < 95; i++)
            {
                float x = w * (float)random.NextDouble();
                float y = h * .65f * (float)random.NextDouble();
                float r = .5f + (float)random.NextDouble();
                pen.fillColor = new Color(.93f, .83f, .62f, r * .43f);
                pen.BeginPath();
                pen.MoveTo(new Vector2(x, y - 1.5f * r));
                pen.LineTo(new Vector2(x + r, y));
                pen.LineTo(new Vector2(x, y + 1.5f * r));
                pen.LineTo(new Vector2(x - r, y));
                pen.ClosePath();
                pen.Fill();
            }
            for (int layer = 0; layer < 3; layer++)
            {
                pen.fillColor = Color.Lerp(new Color(.1f,.18f,.23f), new Color(.025f,.045f,.075f), layer * .5f);
                pen.BeginPath();
                pen.MoveTo(new Vector2(0, h));
                for (int i = 0; i <= 88; i++)
                {
                    float x = i / 88f;
                    float y = .37f + layer * .17f + .21f * Mathf.Sin(Mathf.PI * x) +
                        .05f * Mathf.Sin(x * 33 + layer) + (float)random.NextDouble() * .095f;
                    pen.LineTo(new Vector2(x * w, y * h));
                }
                pen.LineTo(new Vector2(w, h));
                pen.ClosePath();
                pen.Fill();
            }
        }

        private void SetupPanels(VisualElement root)
        {
            menu = root.Q("campaign-menu");
            menu.generateVisualContent += PaintHorizon;
            menuCard = root.Q("campaign-card");
            menu.RegisterCallback<GeometryChangedEvent>(FitMenu);
            menuCard.RegisterCallback<GeometryChangedEvent>(FitMenu);
            columns = card.Q(className: "sheet-columns");
            tree = card.Q("mastery-tree");
            treeTab = card.Q<Button>("tree-tab");
            treeTab.clicked += ToggleTree;
            world.CampaignReady += Launch;
        }

        private void DisposePanels()
        {
            world.CampaignReady -= Launch;
            menu.generateVisualContent -= PaintHorizon;
            treeTab.clicked -= ToggleTree;
            menu.UnregisterCallback<GeometryChangedEvent>(FitMenu);
            menuCard.UnregisterCallback<GeometryChangedEvent>(FitMenu);
            menuCard.Clear();
            tree.Clear();
            movingPanel = null;
        }

        private void FitMenu(GeometryChangedEvent evt)
        {
            var size = menuCard.layout.size;
            var space = menu.contentRect.size;
            if (!(size.x > 0 && size.y > 0 && space.x > 32 && space.y > 32))
                return;
            float zoom = Mathf.Min(1f, Mathf.Min((space.x - 32) / size.x, (space.y - 32) / size.y));
            menuCard.style.scale = new Scale(new Vector3(zoom, zoom, 1));
        }

        private readonly WindowsUpdate updates = new();

        private void Launch(bool hasSave)
        {
            ShowMenu(!hasSave, false);
            if (updates.Enabled)
                StartCoroutine(updates.Check());
        }
        internal void OpenPauseMenu() => ShowMenu(false, true);

        private void ShowMenu(bool fresh, bool pause)
        {
            if (MenuOpen || IsOpen || world.Talking)
                return;
            firstJourney = fresh;
            paused = pause;
            candidate = progression.Class;
            menuTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            MenuOpen = true;
            menu.style.display = DisplayStyle.Flex;
            Home();
        }

        private void MenuHeading(string context)
        {
            menuCard.Clear();
            Caption(menuCard, "T H E   S H A T T E R E D   C O V E N A N T", "campaign-kicker");
            Caption(menuCard, "DARK REALMS", "campaign-logo");
            Caption(menuCard, context, "campaign-context");
            Reveal(menuCard);
        }

        private void Home()
        {
            choosing = false;
            MenuHeading(firstJourney ? "A new journey begins in Ravenwatch" :
                $"{ClassSkills.Name(progression.Class)}    ·    Level {progression.Level}    ·    {world.Area}");
            var primary = ActionButton(menuCard, "campaign-start", firstJourney ? "Choose your hero" :
                paused ? "Resume" : "Continue", () =>
                {
                    if (firstJourney) HeroRoster();
                    else DismissMenu();
                });
            primary.AddToClassList("primary-action");
            if (!firstJourney && vitals.IsAlive)
            {
                var change = ActionButton(menuCard, "campaign-class", "Change hero class", HeroRoster);
                change.SetEnabled(world.Area == WorldArea.Camp);
                if (world.Area != WorldArea.Camp)
                    change.text = "Change class at Ravenwatch Camp";
                ActionButton(menuCard, "campaign-skills", "Skill tree   [K]", () =>
                {
                    DismissMenu();
                    ToggleTree();
                });
            }
            ActionButton(menuCard, "campaign-quit", "Exit game", () => Application.Quit());
            if (updates.Enabled)
            {
                var status = Caption(menuCard, "", "campaign-help");
                var install = ActionButton(menuCard, "campaign-update", "", () =>
                    StartCoroutine(updates.Install(menuCard, world)));
                install.AddToClassList("primary-action");
                updates.Bind(status, install);
            }
            Caption(menuCard, "I   Armory       K   Skill tree       M   Map       J   Journal       Esc   Menu", "campaign-help");
            primary.Focus();
        }

        private void HeroRoster()
        {
            choosing = true;
            MenuHeading("Choose your hero");
            var roster = new VisualElement { name = "hero-roster" };
            menuCard.Add(roster);
            var choices = new Button[3];
            var descriptions = new[] { "Close combat and defense", "Elemental attacks and control", "Life drain and bone magic" };
            for (int i = 0; i < choices.Length; i++)
            {
                var hero = (HeroClass)i;
                var button = ActionButton(roster, $"hero-{hero}", "", () =>
                {
                    candidate = hero;
                    MarkChoice();
                });
                choices[i] = button;
                button.AddToClassList("hero-card");
                button.AddToClassList(hero.ToString());
                var sign = new ExplorationHud.SkillMark();
                sign.SetSkill(ClassSkills.At(hero, hero == HeroClass.Warrior ? 1 : hero == HeroClass.Sorcerer ? 0 : 1));
                button.Add(sign);
                Caption(button, ClassSkills.Name(hero), "hero-name");
                Caption(button, descriptions[i], "hero-role");
                Caption(button, $"{ClassSkills.Get(ClassSkills.At(hero, 0)).Name}   ·   {ClassSkills.Get(ClassSkills.At(hero, 1)).Name}", "hero-pair");
            }
            Caption(menuCard, firstJourney ? "Your class can be changed later at camp." :
                "Changing class refunds mastery points and resets active slots. Gear and level stay with you.", "campaign-help");
            ActionButton(menuCard, "hero-confirm", firstJourney ? "Enter Ravenwatch" : "Confirm and resume", () =>
            {
                if (world.Area != WorldArea.Camp)
                    return;
                ChooseClass(candidate);
                if (firstJourney && candidate == HeroClass.Warrior)
                {
                    progression.AssignSkill(SkillSlot.RightMouse, ActiveSkill.Cleave);
                    progression.AssignSkill(SkillSlot.Q, ActiveSkill.IronGuard);
                    progression.AssignSkill(SkillSlot.W, ActiveSkill.VeilStep);
                }
                DismissMenu();
            }).AddToClassList("primary-action");
            ActionButton(menuCard, "hero-back", "Back", Home);
            MarkChoice();
            choices[(int)candidate].Focus();

            void MarkChoice()
            {
                for (int i = 0; i < choices.Length; i++)
                    choices[i].EnableInClassList("chosen", i == (int)candidate);
            }
        }

        internal void BackFromMenu()
        {
            if (updates.Busy) return;
            if (choosing) Home();
            else if (paused) DismissMenu();
        }

        private void DismissMenu()
        {
            if (!MenuOpen)
                return;
            menu.style.display = DisplayStyle.None;
            MenuOpen = false;
            menuClosedAt = Time.frameCount;
            Time.timeScale = menuTimeScale;
        }

        internal void ToggleTree()
        {
            if (MenuOpen || world.Talking || !vitals.IsAlive)
                return;
            if (!IsOpen)
                Toggle();
            SetTree(!treeVisible);
        }

        private void SetTree(bool visible)
        {
            treeVisible = visible;
            treeTab.text = visible ? "Armory   [K]" : "Skill tree   [K]";
            tree.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            columns.style.display = skillChoiceRow.style.display = visible ? DisplayStyle.None : DisplayStyle.Flex;
            if (visible)
            {
                inventoryDrag.Cancel();
                ShowHover(null);
                node = 0;
                BuildTree();
                Reveal(tree);
            }
            else
            {
                tree.Clear();
                if (!ClassSkills.Available(selectedSkill, progression.Class, progression.Level))
                    selectedSkill = ActiveSkill.VeilBurst;
                Reveal(columns);
            }
            RefreshSkillSlots();
        }

        private void BuildTree()
        {
            tree.Clear();
            var hero = progression.Class;
            string[] paths = hero switch
            {
                HeroClass.Warrior => new[] { "VANGUARD", "IRON WILL" },
                HeroClass.Sorcerer => new[] { "STARFIRE", "TEMPEST" },
                _ => new[] { "BONE", "SPIRIT" }
            };
            Caption(tree, $"MASTERY     /     {progression.SkillPoints} points available", "tree-heading");
            Caption(tree, "Base skills unlock by level. Follow a branch from left to right to reduce cooldowns. Changing class refunds mastery points.", "tree-help");
            var buttons = new Button[ClassSkills.PerClass];
            var detailRow = new VisualElement { name = "mastery-detail" };
            var description = Caption(detailRow, "", "mastery-description");
            var learn = ActionButton(detailRow, "master-skill", "", () => progression.Master(node));
            learn.AddToClassList("primary-action");
            for (int branch = 0; branch < 2; branch++)
            {
                var row = new VisualElement();
                row.AddToClassList("mastery-row");
                tree.Add(row);
                Caption(row, paths[branch], "branch-title");
                for (int i = branch; i < buttons.Length; i += 2)
                {
                    int index = i;
                    ActiveSkill skill = ClassSkills.At(hero, index);
                    var info = ClassSkills.Get(skill);
                    bool learned = progression.Mastered(index);
                    bool available = progression.Level >= info.Level;
                    var link = new VisualElement { pickingMode = PickingMode.Ignore };
                    link.AddToClassList("branch-link");
                    link.EnableInClassList("lit", index < 2 || progression.Mastered(index - 2));
                    row.Add(link);
                    var button = ActionButton(row, $"node-{skill}", "", () =>
                    {
                        node = index;
                        Inspect();
                    });
                    buttons[i] = button;
                    button.AddToClassList("mastery-node");
                    button.EnableInClassList("mastered", learned);
                    button.EnableInClassList("locked", !available);
                    var mark = new ExplorationHud.SkillMark();
                    mark.SetSkill(skill);
                    button.Add(mark);
                    Caption(button, info.Name, "node-name");
                    Caption(button, learned ? "✓  Mastered" : available ? "Available" : $"Level {info.Level}", "node-state");
                }
            }

            tree.Add(detailRow);
            Inspect();

            void Inspect()
            {
                var skill = ClassSkills.At(hero, node);
                var info = ClassSkills.Get(skill);
                bool unlocked = progression.Level >= info.Level;
                bool mastered = progression.Mastered(node);
                for (int i = 0; i < buttons.Length; i++)
                    buttons[i].EnableInClassList("chosen", i == node);
                string requirement = !unlocked ? $"Unlocks at level {info.Level}" :
                    mastered ? "Mastered  ·  15% shorter cooldown" :
                    node >= 2 && !progression.Mastered(node - 2) ?
                        $"Master {ClassSkills.Get(ClassSkills.At(hero, node - 2)).Name} first" :
                    $"Mastery reduces cooldown to {info.Cooldown * .85f:0.##}s";
                description.text = $"{info.Name}    /    {info.Effect}    ·    {info.Mana} mana    ·    {progression.ClassCooldown(skill):0.##}s cooldown\n{requirement}";
                learn.text = mastered ? "Mastered" : "Master   ·   1 point";
                learn.SetEnabled(progression.CanMaster(node));
                selectedSkill = skill;
                RefreshSkillSlots();
            }
        }

        private void FitCard(GeometryChangedEvent evt)
        {
            var size = card.layout.size;
            var bounds = sheet.contentRect.size;
            if (!(size.x > 0 && size.y > 0 && bounds.x > 24 && bounds.y > 24))
                return;
            float zoom = Mathf.Min(1f, Mathf.Min((bounds.x - 24) / size.x, (bounds.y - 24) / size.y));
            card.style.scale = new Scale(new Vector3(zoom, zoom, 1));
        }

        private enum Highlight { All, Rare, Legendary, Set, Socketed }
        private Highlight highlight;
        private VisualElement card, filters;
        private readonly List<Button> tabs = new();

        private void BuildFilters()
        {
            filters = new VisualElement { name = "inventory-filters" };
            board.parent.Insert(board.parent.IndexOf(board), filters);
            foreach (Highlight mode in System.Enum.GetValues(typeof(Highlight)))
            {
                var tab = new Button(() =>
                {
                    highlight = mode;
                    RefreshHighlights();
                }) { name = $"highlight-{mode}", text = mode.ToString() };
                tab.AddToClassList("sheet-button");
                tabs.Add(tab);
                filters.Add(tab);
            }
        }

        private void RefreshHighlights()
        {
            foreach (var tile in board.Children())
            {
                if (tile.userData is not ItemRoll item)
                    continue;
                bool match = highlight switch
                {
                    Highlight.Rare => item.Rarity == ItemRarity.Rare,
                    Highlight.Legendary => item.Rarity == ItemRarity.Legendary,
                    Highlight.Set => item.Rarity == ItemRarity.Set,
                    Highlight.Socketed => item.Rune != Inlay.Empty || item.Gem != Inlay.Empty,
                    _ => true
                };
                tile.EnableInClassList("muted-item", !match && item != selected);
            }
            for (int i = 0; i < tabs.Count; i++)
                tabs[i].EnableInClassList("chosen", i == (int)highlight);
        }

        private static void DrawSockets(Button tile, ItemRoll item)
        {
            tile.Q("inlays")?.RemoveFromHierarchy();
            if (item == null || (item.Rune == Inlay.Empty && item.Gem == Inlay.Empty))
                return;
            var sockets = new VisualElement { name = "inlays", pickingMode = PickingMode.Ignore };
            tile.Add(sockets);
            Add(item.Rune);
            Add(item.Gem);
            void Add(Inlay stone)
            {
                if (stone == Inlay.Empty)
                    return;
                var mark = new VisualElement { pickingMode = PickingMode.Ignore };
                mark.AddToClassList("inlay");
                mark.AddToClassList(stone.ToString());
                sockets.Add(mark);
            }
        }

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            sheet = root.Q("character-sheet");
            resetActs = root.Q<Button>("reset-acts");
            confirmResetActs = root.Q<Button>("confirm-reset-acts");
            cancelResetActs = root.Q<Button>("cancel-reset-acts");
            actResetConfirmation = root.Q("act-reset-confirmation");
            actResetMessage = root.Q<Label>("act-reset-message");
            resetActs.clicked += OpenActReset;
            confirmResetActs.clicked += ConfirmActReset;
            cancelResetActs.clicked += CancelActReset;
            board = root.Q("inventory-board");
            card = sheet.Q(className: "character-card");
            SetupPanels(root);
            card.RegisterCallback<GeometryChangedEvent>(FitCard);
            sheet.RegisterCallback<GeometryChangedEvent>(FitCard);
            BuildFilters();
            previewHint = root.Q<Label>("preview-controls");
            heading = root.Q<Label>("character-heading");
            summary = root.Q<Label>("character-summary");
            attributePoints = root.Q<Label>("attribute-points");
            skillPoints = root.Q<Label>("skill-points");
            detail = root.Q<Label>("item-detail");
            itemStats = root.Q<Label>("item-stats");
            itemComparison = root.Q<Label>("item-comparison");
            itemHover = root.Q("item-hover");
            hoverName = itemHover.Q<Label>("hover-name");
            hoverStats = itemHover.Q<Label>("hover-stats");
            hoverComparison = itemHover.Q<Label>("hover-comparison");
            capacity = root.Q<Label>("inventory-capacity");
            gold = root.Q<Label>("inventory-gold");
            detailPortrait = root.Q<Image>("detail-portrait");
            for (int i = 0; i < gearButtons.Length; i++)
            {
                var slot = (EquipmentSlot)i;
                var button = root.Q<Button>($"{slot.ToString().ToLowerInvariant()}-slot");
                gearButtons[i] = button;
                gearClicks[i] = () => SelectGear(slot);
                button.clicked += gearClicks[i];
            }
            train = root.Q<Button>("train-veil");
            equipButton = root.Q<Button>("equip-item");
            dropButton = root.Q<Button>("drop-item");
            sortButton = root.Q<Button>("sort-inventory");
            forgeButton = new Button(ToggleForge) { name = "open-forge", text = "Forge" };
            forgeButton.AddToClassList("sheet-button");
            sortButton.parent.Add(forgeButton);
            forgePanel = new VisualElement { name = "forge-panel" };
            forgePanel.AddToClassList("forge-panel");
            forgePanel.style.display = DisplayStyle.None;
            board.parent.Insert(board.parent.IndexOf(board) + 1, forgePanel);
            close = root.Q<Button>("close-sheet");
            train.clicked += Train;
            equipButton.clicked += EquipSelected;
            dropButton.clicked += DropSelected;
            sortButton.clicked += SortInventory;
            close.clicked += Close;
            inventoryDrag = new InventoryDrag(inventory, sheet, board, gearButtons, Cell,
                Select, SelectGear, ShowInventoryNote);
            preview = new CharacterPreview(root.Q<Image>("character-preview-image"),
                root.Q<Button>("character-preview-reset"), inventory.GetComponent<LocomotionPose>(), inventory, progression);

            skillChoiceRow = root.Q("skill-choices");
            for (int i = 0; i < classButtons.Length; i++)
            {
                var hero = (HeroClass)i;
                var option = new Button(() => ChooseClass(hero))
                {
                    name = $"class-{hero}",
                    text = ClassSkills.Name(hero)
                };
                option.AddToClassList("sheet-button");
                root.Q("class-choices").Add(option);
                classButtons[i] = option;
            }
            for (int i = 0; i < slotButtons.Length; i++)
            {
                var slot = (SkillSlot)i;
                var button = new Button(() => progression.AssignSkill(slot, selectedSkill)) { name = $"bind-{slot}" };
                button.AddToClassList("sheet-button");
                root.Q("sheet-skill-slots").Add(button);
                slotButtons[i] = button;
            }

            for (int i = 0; i < attributeButtons.Length; i++)
            {
                var attribute = (HeroAttribute)i;
                var button = new Button(() => progression.SpendAttribute(attribute)) { name = $"spend-{attribute}" };
                button.AddToClassList("sheet-button");
                root.Q("attributes").Add(button);
                attributeButtons[i] = button;
            }
            progression.Changed += RefreshIfOpen;
            inventory.Changed += RefreshIfOpen;
        }

        private void OnDisable()
        {
            Close();
            DisposePanels();
            card.UnregisterCallback<GeometryChangedEvent>(FitCard);
            sheet.UnregisterCallback<GeometryChangedEvent>(FitCard);
            tabs.Clear();
            filters.RemoveFromHierarchy();
            forgeButton.RemoveFromHierarchy();
            forgePanel.RemoveFromHierarchy();
            inventoryDrag.Dispose();
            preview.Dispose();
            progression.Changed -= RefreshIfOpen;
            inventory.Changed -= RefreshIfOpen;
            for (int i = 0; i < gearButtons.Length; i++)
                gearButtons[i].clicked -= gearClicks[i];
            train.clicked -= Train;
            equipButton.clicked -= EquipSelected;
            dropButton.clicked -= DropSelected;
            sortButton.clicked -= SortInventory;
            close.clicked -= Close;
            resetActs.clicked -= OpenActReset;
            confirmResetActs.clicked -= ConfirmActReset;
            cancelResetActs.clicked -= CancelActReset;
            foreach (var button in attributeButtons)
                button.RemoveFromHierarchy();
            foreach (var button in slotButtons)
                button.RemoveFromHierarchy();
            foreach (var button in classButtons)
                button.RemoveFromHierarchy();
            skillChoiceRow.Clear();
            skillChoices.Clear();
        }

        public void Toggle()
        {
            if (MenuOpen)
                return;
            if (IsOpen)
                Close();
            else if (vitals.IsAlive)
            {
                timeScaleBeforeOpen = Time.timeScale;
                Time.timeScale = 0f;
                IsOpen = true;
                sheet.style.display = DisplayStyle.Flex;
                resetActs.style.display = world.CanResetActProgress ? DisplayStyle.Flex : DisplayStyle.None;
                CancelActReset();
                preview.Open();
                Refresh();
                Reveal(card);
            }
        }

        public void Close()
        {
            DismissMenu();
            if (!IsOpen)
                return;
            inventoryDrag.Cancel();
            if (treeVisible)
                SetTree(false);
            forgeOpen = false;
            highlight = Highlight.All;
            preview.Close();
            ShowHover(null);
            IsOpen = false;
            Time.timeScale = timeScaleBeforeOpen;
            sheet.style.display = DisplayStyle.None;
        }

        private void OpenActReset()
        {
            if (!world.CanResetActProgress)
                return;
            actResetMessage.text = "Return to the start of Act I? Story, quests and dungeon discoveries will reset. Your character keeps their level and items.";
            actResetConfirmation.style.display = DisplayStyle.Flex;
            cancelResetActs.Focus();
        }

        private void CancelActReset() => actResetConfirmation.style.display = DisplayStyle.None;

        private void ConfirmActReset()
        {
            if (world.ResetActProgress())
                Close();
            else
                actResetMessage.text = "The act progress could not be reset. Your current progress is still active.";
        }

        internal void SetGamepadMode(bool enabled)
        {
            if (gamepadMode != enabled)
            {
                gamepadMode = enabled;
                previewHint.text = enabled ? "RS  Rotate  ·  LT / RT  Zoom" : "Drag to rotate  ·  Scroll to zoom";
                close.text = enabled ? "Close [B]" : "Close  [I]";
                RefreshSkillSlots();
                RefreshSelection();
            }
            if (!enabled || treeVisible)
                return;
            var focused = sheet.focusController?.focusedElement as VisualElement;
            if (focused == null || !sheet.Contains(focused))
                (board.Q<Button>() ?? close).Focus();
        }

        internal void EquipWithGamepad()
        {
            if (treeVisible) return;
            if (sheet.focusController?.focusedElement is Button button)
            {
                if (button.userData is ItemRoll item)
                    Select(item);
                else
                    for (int i = 0; i < gearButtons.Length; i++)
                        if (button == gearButtons[i])
                            Select(inventory.Equipped((EquipmentSlot)i));
            }
            EquipSelected();
        }

        internal void SortWithGamepad() { if (!treeVisible) SortInventory(); }
        internal void AdjustPreview(Vector2 stick, float zoom) => preview.AdjustWithGamepad(stick, zoom);

        private void RefreshIfOpen()
        {
            if (IsOpen)
                Refresh();
        }

        private void LateUpdate()
        {
            AnimatePanel();
            if (!IsOpen || treeVisible)
                return;

            preview.Refresh();
            var panel = sheet.panel;
            if (inventoryDrag.IsDragging || panel == null)
            {
                ShowHover(null);
                return;
            }

            if (gamepadMode)
            {
                var focused = sheet.focusController?.focusedElement as VisualElement;
                bool inSheet = focused != null && sheet.Contains(focused);
                ShowHover(inSheet ? focused.userData as ItemRoll : null);
                if (hovered != null)
                    PositionHover(sheet.WorldToLocal(focused.worldBound.min), sheet.WorldToLocal(focused.worldBound.max));
                return;
            }

            var mouse = Mouse.current;
            if (mouse == null)
            {
                ShowHover(null);
                return;
            }
            var screen = mouse.position.ReadValue();
            var point = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
            ShowHover(panel.Pick(point)?.userData as ItemRoll);
            if (hovered != null)
            {
                var cursor = sheet.WorldToLocal(point);
                PositionHover(cursor, cursor);
            }
        }

        private void PositionHover(Vector2 start, Vector2 end)
        {
            var size = itemHover.layout.size;
            var bounds = sheet.contentRect;
            itemHover.style.left = HoverPosition(start.x, end.x, size.x, bounds.width);
            itemHover.style.top = HoverPosition(start.y, start.y, size.y, bounds.height);
        }

        private static float HoverPosition(float near, float far, float size, float available)
        {
            float position = far + HoverGap;
            if (position + size > available)
                position = near - size - HoverGap;
            return Mathf.Clamp(position, 0f, Mathf.Max(0f, available - size));
        }

        private void ShowHover(ItemRoll item)
        {
            if (item == hovered)
                return;
            hovered = item;
            itemHover.style.visibility = item == null ? Visibility.Hidden : Visibility.Visible;
            if (item == null)
                return;
            hoverName.text = ItemTitle(item);
            hoverName.style.color = RarityColor(item.Rarity);
            hoverStats.text = DescribeBonuses(item.Definition.Slot, item.Bonuses);
            if (item.Rune != Inlay.Empty || item.Gem != Inlay.Empty)
                hoverStats.text += $"\nRune: {item.Rune}   ·   Gem: {item.Gem}";
            hoverComparison.text = ComparisonFor(item);
        }

        private void Refresh()
        {
            heading.text = $"{ClassSkills.Name(progression.Class)}  /  Level {progression.Level}";
            summary.text = $"Life {vitals.MaxHealth}  ·  Mana {vitals.MaxMana}  ·  Armor {stats.Armor}\n" +
                $"Attack {stats.MeleeDamage} damage  ·  Veil Burst {stats.SkillDamage} damage\n" +
                $"Life regen {vitals.LifeRegeneration:0.##}/s outside combat";
            attributePoints.text = $"Attributes  ·  {progression.AttributePoints} points";
            skillPoints.text = $"Skill  ·  {progression.SkillPoints} points";

            for (int i = 0; i < attributeButtons.Length; i++)
            {
                var attribute = (HeroAttribute)i;
                var button = attributeButtons[i];
                button.text = $"{attribute}   {progression.Attribute(attribute)}   +";
                button.SetEnabled(progression.AttributePoints > 0);
            }

            train.text = $"Veil Burst   Rank {progression.VeilBurstRank}   +";
            train.SetEnabled(progression.SkillPoints > 0 && progression.VeilBurstRank < progression.Rules.MaxVeilBurstRank);
            for (int i = 0; i < gearButtons.Length; i++)
                ShowGear(gearButtons[i], (EquipmentSlot)i);
            ShowHover(null);
            RefreshBoard();
            RefreshSelection();
            for (int i = 0; i < classButtons.Length; i++)
            {
                classButtons[i].SetEnabled(world.Area == WorldArea.Camp);
                classButtons[i].EnableInClassList("selected", i == (int)progression.Class);
            }
            RefreshSkillChoices();
            if (treeVisible)
                BuildTree();
            RefreshSkillSlots();
        }

        private void RefreshBoard()
        {
            inventoryDrag.Cancel();
            board.Clear();
            Vector2Int size = inventory.Grid;
            int used = 0;
            board.style.width = size.x * Cell;
            board.style.height = size.y * Cell;
            for (int y = 0; y < size.y; y++)
            for (int x = 0; x < size.x; x++)
            {
                var cell = new VisualElement { pickingMode = PickingMode.Ignore };
                cell.AddToClassList("inventory-cell");
                Position(cell, new Vector2Int(x, y), Vector2Int.one, 1f);
                board.Add(cell);
            }
            foreach (var entry in inventory.Entries)
            {
                var item = entry.Item;
                used += item.Definition.Size.x * item.Definition.Size.y;
                var button = new Button(() => Select(item))
                {
                    tooltip = item.DisplayName, userData = item
                };
                var icon = new Image { name = "item-portrait", scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                icon.AddToClassList("inventory-portrait");
                ItemPortraits.Show(icon, item.Definition, item.Definition.Slot);
                button.Add(icon);
                var stat = new Label(CompactStats(item)) { name = "item-compact-stats", pickingMode = PickingMode.Ignore };
                stat.AddToClassList("inventory-item-stat");
                button.Add(stat);
                button.RegisterCallback<PointerUpEvent>(evt =>
                {
                    if (evt.button != 1)
                        return;
                    Select(item);
                    EquipSelected();
                    evt.StopPropagation();
                });
                button.name = $"item-{entry.Position.x}-{entry.Position.y}";
                button.AddToClassList("inventory-item");
                button.EnableInClassList("shallow-item", item.Definition.Size.y == 1);
                button.EnableInClassList("selected", item == selected);
                ApplyRarity(button, item.Rarity);
                DrawSockets(button, item);
                Position(button, entry.Position, item.Definition.Size, 2f);
                board.Add(button);
            }
            int total = size.x * size.y;
            int free = total - used;
            capacity.text = free == 0 ? $"FULL  ·  {used} / {total}" : $"{free} free  ·  {used} / {total} cells";
            capacity.EnableInClassList("nearly-full", free > 0 && free <= total * .2f);
            capacity.EnableInClassList("full", free == 0);
            gold.text = $"{inventory.Gold} gold";
            sortButton.SetEnabled(inventory.Entries.Count > 0);
        }

        private void SortInventory() =>
            ShowInventoryNote(inventory.Sort() ? "Inventory sorted." : "No items moved.");

        private void ShowInventoryNote(string message)
        {
            actionNote = message;
            RefreshSelection();
        }

        private static void Position(VisualElement element, Vector2Int origin, Vector2Int size, float inset)
        {
            element.style.left = origin.x * Cell + inset;
            element.style.top = origin.y * Cell + inset;
            element.style.width = size.x * Cell - inset * 2;
            element.style.height = size.y * Cell - inset * 2;
        }

        private void ShowGear(Button button, EquipmentSlot slot)
        {
            var item = inventory.Equipped(slot);
            string fallback = slot switch
            {
                EquipmentSlot.Armor => "Traveler's clothes",
                _ => "Empty"
            };
            button.userData = item;
            var label = button.Q<Label>("gear-name");
            label.text = item?.DisplayName ?? fallback;
            label.style.color = RarityColor(item?.Rarity ?? ItemRarity.Common);
            button.Q<Label>("gear-stat").text = item == null
                ? (slot == EquipmentSlot.Armor ? "Starter gear" : "") : CompactStats(item, onGear: true);
            button.tooltip = item?.DisplayName ?? slot.ToString();
            ItemPortraits.Show(button.Q<Image>(className: "gear-portrait"), item?.Definition, slot);
            ApplyRarity(button, item?.Rarity ?? ItemRarity.Common);
            DrawSockets(button, item);
        }

        private void RefreshSelection()
        {
            if (selected != null && !inventory.Owns(selected))
                selected = null;
            bool wearing = selected != null && inventory.Equipped(inventory.PreferredSlot(selected)) == selected;
            equipButton.text = wearing ? "Unequip" : "Equip";
            equipButton.SetEnabled(selected != null);
            dropButton.SetEnabled(selected != null && !wearing);
            RefreshHighlights();
            foreach (var gear in gearButtons)
                gear.EnableInClassList("selected", selected != null && gear.userData == selected);
            RefreshInspection();
            RefreshForge();
        }

        private void ToggleForge()
        {
            forgeOpen = !forgeOpen;
            Reveal(forgeOpen ? forgePanel : board);
            ShowHover(null);
            actionNote = null;
            RefreshSelection();
        }

        private void RefreshForge()
        {
            var item = selected;
            bool available = inventory.Owns(item);
            forgeOpen &= available;
            filters.style.display = forgeOpen ? DisplayStyle.None : DisplayStyle.Flex;
            sortButton.style.display = forgeOpen ? DisplayStyle.None : DisplayStyle.Flex;
            dropButton.style.display = forgeOpen ? DisplayStyle.None : DisplayStyle.Flex;
            forgeButton.SetEnabled(available);
            forgeButton.text = forgeOpen ? "Back to bag" : "Forge";
            board.style.display = forgeOpen ? DisplayStyle.None : DisplayStyle.Flex;
            forgePanel.style.display = forgeOpen ? DisplayStyle.Flex : DisplayStyle.None;
            forgePanel.Clear();
            if (!forgeOpen)
                return;

            forgePanel.style.height = inventory.Grid.y * Cell + 32;
            int goldNow = inventory.Gold;
            var family = ItemRoll.Family(item.Definition.Slot);
            bool locked = item.Rarity is ItemRarity.Legendary or ItemRarity.Set;
            var power = item.Definition.Slot switch
            {
                EquipmentSlot.Weapon => "+8 damage",
                EquipmentSlot.Amulet or EquipmentSlot.Ring or EquipmentSlot.SecondRing => "+8 life, +0.6/s",
                _ => "+3 armor, +9 life"
            };
            Line(locked ? $"FORGED   /   {item.Rarity}   ·   Permanent" : "ASCENSION   /   Choose once per item");
            if (!locked)
            {
                var upgrades = Row();
                Choice(upgrades, $"Legendary  {power}   ·   {HeroInventory.LegendaryCost}g",
                    goldNow >= HeroInventory.LegendaryCost, () => inventory.Forge(item, ItemRarity.Legendary));
                if (family != RelicSet.None)
                    Choice(upgrades, $"{family}  +4 life   ·   {HeroInventory.SetCost}g",
                        goldNow >= HeroInventory.SetCost, () => inventory.Forge(item, ItemRarity.Set));
            }
            else
                Line(item.Rarity == ItemRarity.Legendary ? $"Legendary   ·   {power}" : $"{family}   ·   +4 life");
            SetRow(RelicSet.Ravenwatch, "Helm, armor, shield", "+18 life", "+4 armor");
            SetRow(RelicSet.Sareth, "Boots, shoulders, cloak", "+5 damage", "+1 life/s");
            Line($"RUNE   /   {item.Rune}     ·     {HeroInventory.RuneCost}g each");
            var runes = Row();
            Stone(runes, Inlay.Fang, "+2 damage", HeroInventory.RuneCost);
            Stone(runes, Inlay.Aegis, "+1 armor", HeroInventory.RuneCost);
            Line($"GEM   /   {item.Gem}     ·     {HeroInventory.GemCost}g each");
            var gems = Row();
            Stone(gems, Inlay.Ruby, "+6 life", HeroInventory.GemCost);
            Stone(gems, Inlay.Emerald, "+0.25 life/s", HeroInventory.GemCost);
            Stone(gems, Inlay.Sapphire, "+1 dmg, +2 life", HeroInventory.GemCost);
            Line("Replacing a rune or gem destroys the previous one.");

            void SetRow(RelicSet set, string parts, string two, string three)
            {
                int count = inventory.Pieces(set);
                var row = Row();
                row.AddToClassList("set-line");
                var title = new Label($"{set}   {count}/3    ·    {parts}");
                title.style.flexGrow = 1;
                row.Add(title);
                Threshold(2, two);
                Threshold(3, three);
                void Threshold(int pieces, string bonus)
                {
                    var tag = new Label($"{pieces}   {bonus}");
                    tag.AddToClassList("threshold");
                    tag.EnableInClassList("earned", count >= pieces);
                    row.Add(tag);
                }
            }
            void Line(string message) => forgePanel.Add(new Label(message));
            VisualElement Row()
            {
                var row = new VisualElement();
                row.AddToClassList("forge-row");
                forgePanel.Add(row);
                return row;
            }
            void Stone(VisualElement row, Inlay stone, string statsText, int cost) =>
                Choice(row, $"{stone}  {statsText}", goldNow >= cost && item.Rune != stone && item.Gem != stone,
                    () => inventory.Socket(item, stone), stone);
            void Choice(VisualElement row, string caption, bool enabled, System.Action action, Inlay stone = Inlay.Empty)
            {
                bool current = stone != Inlay.Empty && (item.Rune == stone || item.Gem == stone);
                var button = new Button(action) { text = current ? "✓  " + caption : caption };
                button.AddToClassList(stone == Inlay.Empty ? (row.childCount == 0 ? "ascend" : "set-upgrade") : stone.ToString());
                button.EnableInClassList("installed", current);
                button.AddToClassList("sheet-button");
                button.SetEnabled(enabled);
                row.Add(button);
            }
        }

        private void RefreshInspection()
        {
            var item = selected;
            detail.parent.parent.style.borderLeftColor = RarityColor(item?.Rarity ?? ItemRarity.Common);
            if (item == null)
            {
                detail.text = actionNote ?? (gamepadMode ? "D-pad  Compare  ·  X  Equip  ·  Y  Sort" : "Hover over an item to see its stats.");
                detail.style.color = RarityColor(ItemRarity.Common);
                itemStats.style.display = itemComparison.style.display = DisplayStyle.None;
                detailPortrait.sprite = null;
                detailPortrait.style.display = DisplayStyle.None;
                return;
            }

            ItemPortraits.Show(detailPortrait, item.Definition, item.Definition.Slot);
            detailPortrait.style.display = DisplayStyle.Flex;
            detail.text = ItemTitle(item);
            detail.style.color = RarityColor(item.Rarity);
            itemStats.text = DescribeBonuses(item.Definition.Slot, item.Bonuses);
            itemStats.style.display = DisplayStyle.Flex;
            itemComparison.text = actionNote ?? ComparisonFor(item);
            itemComparison.style.display = DisplayStyle.Flex;
        }

        private static string ItemTitle(ItemRoll item) => $"{item.DisplayName}  ·  {item.Rarity}";

        private void Select(ItemRoll item)
        {
            selected = item;
            actionNote = null;
            foreach (var slot in board.Children())
                if (slot.userData is ItemRoll roll)
                    slot.EnableInClassList("selected", roll == item);
            RefreshSelection();
        }

        private void SelectGear(EquipmentSlot slot)
        {
            var equipped = inventory.Equipped(slot);
            if (selected != null && selected != equipped && HeroInventory.FitsSlot(selected, slot))
                EquipSelected(slot);
            else
                Select(equipped);
        }

        private void SelectSkill(ActiveSkill skill)
        {
            selectedSkill = skill;
            RefreshSkillSlots();
        }

        private void ChooseClass(HeroClass hero)
        {
            if (world.Area == WorldArea.Camp && progression.ChooseClass(hero))
                vitals.Restore();
        }

        private void RefreshSkillChoices()
        {
            skillChoiceRow.Clear();
            skillChoices.Clear();
            if (!ClassSkills.Available(selectedSkill, progression.Class, progression.Level))
                selectedSkill = ActiveSkill.VeilBurst;
            Add(ActiveSkill.Empty);
            Add(ActiveSkill.VeilBurst);
            Add(ActiveSkill.VeilStep);
            for (int i = 0; i < ClassSkills.PerClass; i++)
                Add(ClassSkills.At(progression.Class, i));

            void Add(ActiveSkill skill)
            {
                bool enabled = ClassSkills.Available(skill, progression.Class, progression.Level);
                string label = skill == ActiveSkill.Empty ? "Clear slot" : ActiveSkills.Name(skill);
                var button = new Button(() => SelectSkill(skill))
                {
                    name = $"choose-{skill}",
                    text = enabled ? label : $"{label} · Lv {ClassSkills.Get(skill).Level}",
                    tooltip = ClassSkills.IsClassSkill(skill) ? $"{ClassSkills.Get(skill).Effect} · {ClassSkills.Get(skill).Mana} mana" : ""
                };
                button.SetEnabled(enabled);
                button.AddToClassList("sheet-button");
                skillChoiceRow.Add(button);
                skillChoices.Add(skill, button);
            }
        }

        private void RefreshSkillSlots()
        {
            foreach (var choice in skillChoices)
                choice.Value.EnableInClassList("selected", choice.Key == selectedSkill);
            for (int i = 0; i < slotButtons.Length; i++)
            {
                var slot = (SkillSlot)i;
                string key = gamepadMode ? ClickNavigation.GamepadSkillKey(slot) : ActiveSkills.Key(slot);
                slotButtons[i].SetEnabled(ClassSkills.Available(selectedSkill, progression.Class, progression.Level));
                slotButtons[i].text = $"{key}  ·  {ActiveSkills.Name(progression.SkillAt(slot))}";
            }
        }
        private void Train() => progression.TrainVeilBurst();

        private void DropSelected()
        {
            if (selected == null)
                return;
            if (loot.DropFromInventory(selected, vitals.transform))
                Select(null);
            else
            {
                actionNote = "No space to drop this item here.";
                RefreshSelection();
            }
        }

        private void EquipSelected() => EquipSelected(null);

        private void EquipSelected(EquipmentSlot? destination)
        {
            if (selected == null)
                return;
            var slot = destination ?? inventory.PreferredSlot(selected);
            actionNote = null;
            bool changed = inventory.Equipped(slot) == selected ? inventory.Unequip(slot) : inventory.Equip(selected, slot);
            if (!changed)
            {
                actionNote = "Make room in your inventory first.";
                RefreshSelection();
            }
        }

        private static string CompactStats(ItemRoll item, bool onGear = false)
        {
            var bonus = item.Bonuses;
            bool narrow = !onGear && item.Definition.Size.x == 1;
            string gap = narrow ? "" : " ";
            string primary = item.Definition.Slot == EquipmentSlot.Weapon || bonus.Damage != 0
                ? $"DMG{gap}{Delta(bonus.Damage)}"
                : $"ARM{gap}{Delta(bonus.Armor)}";
            if (bonus.Health == 0)
                return primary;
            string separator = narrow ? "\n" : "  ·  ";
            return $"{primary}{separator}HP{gap}{Delta(bonus.Health)}";
        }

        internal static string DescribeBonuses(EquipmentSlot slot, ItemBonuses bonus)
        {
            var values = new List<string>(4);
            if (slot == EquipmentSlot.Weapon || bonus.Damage != 0)
                values.Add($"Damage {Delta(bonus.Damage)}");
            if (slot != EquipmentSlot.Weapon || bonus.Armor != 0)
                values.Add($"Armor {Delta(bonus.Armor)}");
            if (bonus.Health != 0)
                values.Add($"Life {Delta(bonus.Health)}");
            if (Mathf.Abs(bonus.LifeRegeneration) >= .005f)
                values.Add($"Regen {bonus.LifeRegeneration:+0.##;-0.##}/s");
            return string.Join("  ·  ", values);
        }

        private string ComparisonFor(ItemRoll item)
        {
            var equipped = inventory.Equipped(inventory.PreferredSlot(item));
            if (equipped == item)
                return "Equipped";

            var candidate = item.Bonuses + inventory.SetBonuses(item);
            var baseline = (equipped?.Bonuses ?? default(ItemBonuses)) + inventory.SetBonuses();
            string reference = equipped != null ? "equipped" : item.Definition.Slot == EquipmentSlot.Armor ? "starter gear" : "empty slot";
            var changes = new List<string>(4);
            if (candidate.Damage != baseline.Damage)
                changes.Add(ColoredChange("Damage", candidate.Damage - baseline.Damage));
            if (candidate.Armor != baseline.Armor)
                changes.Add(ColoredChange("Armor", candidate.Armor - baseline.Armor));
            if (candidate.Health != baseline.Health)
                changes.Add(ColoredChange("Life", candidate.Health - baseline.Health));
            float recoveryChange = candidate.LifeRegeneration - baseline.LifeRegeneration;
            if (Mathf.Abs(recoveryChange) >= .005f)
                changes.Add(ColoredChange($"Regen {recoveryChange:+0.##;-0.##}/s", recoveryChange > 0f));
            return changes.Count == 0 ? $"Same stats as {reference}" : $"vs. {reference}  ·  {string.Join("  /  ", changes)}";
        }

        private static string ColoredChange(string stat, int change) =>
            ColoredChange($"{stat} {Delta(change)}", change > 0);

        private static string ColoredChange(string text, bool gain) =>
            $"<color={(gain ? "#9de0a7" : "#ff9b94")}>{text}</color>";

        private static string Delta(int number) => number > 0 ? $"+{number}" : number.ToString();

        private static void ApplyRarity(VisualElement tile, ItemRarity rarity)
        {
            tile.EnableInClassList("rarity-magic", rarity == ItemRarity.Magic);
            tile.EnableInClassList("rarity-rare", rarity == ItemRarity.Rare);
            tile.EnableInClassList("rarity-set", rarity == ItemRarity.Set);
            tile.EnableInClassList("rarity-legendary", rarity == ItemRarity.Legendary);
        }

        public static Color RarityColor(ItemRarity rarity) => rarity switch
        {
            ItemRarity.Set => new Color(.33f, .91f, .62f),
            ItemRarity.Legendary => new Color(1f, .52f, .22f),
            ItemRarity.Magic => new Color(.49f, .73f, 1f),
            ItemRarity.Rare => new Color(.98f, .8f, .4f),
            _ => new Color(.92f, .88f, .79f)
        };
    }
}
