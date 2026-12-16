using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DarkRealms
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class ExplorationHud : MonoBehaviour
    {
        [SerializeField] private WatchstoneRoute route;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private CombatEncounter encounter;
        [SerializeField] private LootRewards loot;
        [SerializeField] private ClickNavigation navigation;
        private HeroProgression progression;
        private Label objective, distance, foeName, foeState;
        private readonly Label[] skillLabels = new Label[ActiveSkills.SlotCount];
        private readonly VisualElement[] recoveryBars = new VisualElement[ActiveSkills.SlotCount];
        private readonly float[] recoveryPeaks = new float[ActiveSkills.SlotCount];
        private readonly ActiveSkill[] tracked = new ActiveSkill[ActiveSkills.SlotCount];
        private readonly Label[] skillTimers = new Label[ActiveSkills.SlotCount];
        private readonly List<DamageNumber> damageNumbers = new();
        private Label level, lootText, dodge, combo, potionCooldown;
        private Label controls, defeatedHelp;
        private Label potionHoverName, potionHoverRecovery, potionHoverCurrent;
        private Button inventoryButton, nearbyButton, lifePotions, manaPotions;
        private Meter health, mana, foeHealth;
        private Meter experience;
        private VisualElement foePanel, defeated, damageLayer, potionHover;
        private int lastDistance, lastRemaining;
        private bool reached;
        private string potionNotice;
        private float potionNoticeUntil;

        public void Configure(WatchstoneRoute watchstoneRoute, PlayerCombat player, CombatEncounter battle,
            LootRewards rewards, ClickNavigation input)
        {
            route = watchstoneRoute;
            combat = player;
            encounter = battle;
            loot = rewards;
            navigation = input;
        }

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            objective = root.Q<Label>("objective");
            distance = root.Q<Label>("distance");
            var bar = root.Q("active-bar");
            bar.Clear();
            for (int i = 0; i < skillLabels.Length; i++)
            {
                var label = new Label { name = $"active-{(SkillSlot)i}", pickingMode = PickingMode.Ignore };
                var timer = new Label { pickingMode = PickingMode.Ignore };
                timer.AddToClassList("skill-cooldown");
                var slot = new VisualElement { pickingMode = PickingMode.Ignore };
                slot.AddToClassList("active-slot");
                var strip = new VisualElement { pickingMode = PickingMode.Ignore };
                strip.AddToClassList("recovery-strip");
                recoveryBars[i] = strip;
                recoveryPeaks[i] = 0f;
                slot.Add(strip);
                slot.Add(label);
                slot.Add(timer);
                bar.Add(slot);
                skillLabels[i] = label;
                skillTimers[i] = timer;
            }
            lootText = root.Q<Label>("loot-notice");
            dodge = root.Q<Label>("dodge-status");
            combo = root.Q<Label>("combo-status");
            lifePotions = root.Q<Button>("life-potions");
            manaPotions = root.Q<Button>("mana-potions");
            lifePotions.clicked += DrinkLifePotion;
            manaPotions.clicked += DrinkManaPotion;
            potionCooldown = root.Q<Label>("potion-cooldown");
            potionHover = root.Q("potion-hover");
            potionHoverName = potionHover.Q<Label>("potion-hover-name");
            potionHoverRecovery = potionHover.Q<Label>("potion-hover-recovery");
            potionHoverCurrent = potionHover.Q<Label>("potion-hover-current");
            potionNoticeUntil = 0f;
            navigation.PotionRejected += ShowPotionNotice;
            damageLayer = root.Q("damage-numbers");
            combat.Feedback.NumberShown += ShowNumber;
            combat.Feedback.Cleared += ClearDamage;
            inventoryButton = root.Q<Button>("open-inventory");
            nearbyButton = root.Q<Button>("pickup-nearby");
            controls = root.Q<Label>("input-controls");
            defeatedHelp = root.Q<Label>(className: "defeated-help");
            inventoryButton.focusable = nearbyButton.focusable = lifePotions.focusable = manaPotions.focusable = false;
            inventoryButton.clicked += navigation.ToggleInventory;
            nearbyButton.clicked += navigation.PickUpNearby;
            navigation.SetHudHitTest(IsHudButton);
            level = root.Q<Label>("level");
            foePanel = root.Q("target");
            foeName = root.Q<Label>("target-name");
            foeState = root.Q<Label>("target-state");
            defeated = root.Q("defeated");
            health = new Meter(root, "health", vertical: true);
            mana = new Meter(root, "mana", vertical: true);
            foeHealth = new Meter(root, "target-health");
            experience = new Meter(root, "xp");
            progression = combat.GetComponent<HeroProgression>();
            lastDistance = lastRemaining = -1;
            reached = false;
        }

        private void OnDisable()
        {
            inventoryButton.clicked -= navigation.ToggleInventory;
            nearbyButton.clicked -= navigation.PickUpNearby;
            lifePotions.clicked -= DrinkLifePotion;
            manaPotions.clicked -= DrinkManaPotion;
            navigation.PotionRejected -= ShowPotionNotice;
            navigation.SetHudHitTest(null);
            combat.Feedback.NumberShown -= ShowNumber;
            combat.Feedback.Cleared -= ClearDamage;
            damageLayer.Clear();
            damageNumbers.Clear();
        }

        private bool IsHudButton(Vector2 screenPosition)
        {
            var panel = inventoryButton.panel;
            if (panel == null)
                return false;
            var point = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
            return inventoryButton.worldBound.Contains(point) ||
                lifePotions.worldBound.Contains(point) || manaPotions.worldBound.Contains(point) ||
                (nearbyButton.resolvedStyle.display != DisplayStyle.None && nearbyButton.worldBound.Contains(point));
        }

        private void DrinkLifePotion() => navigation.DrinkPotion(PotionKind.Life);
        private void DrinkManaPotion() => navigation.DrinkPotion(PotionKind.Mana);

        private void RefreshPotionHover()
        {
            var panel = potionHover.panel;
            var mouse = Mouse.current;
            if (panel == null || mouse == null || navigation.UsingGamepad ||
                !navigation.CanUsePotionControls || !combat.Vitals.IsAlive)
            {
                potionHover.style.visibility = Visibility.Hidden;
                return;
            }

            var screen = mouse.position.ReadValue();
            var point = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
            PotionKind? kind = lifePotions.worldBound.Contains(point) ? PotionKind.Life :
                manaPotions.worldBound.Contains(point) ? PotionKind.Mana : null;
            var drop = navigation.HoveredLoot;
            if (kind == null && drop && drop.gameObject.activeSelf && !IsHudButton(screen))
                kind = drop.Potion;
            potionHover.style.visibility = kind.HasValue ? Visibility.Visible : Visibility.Hidden;
            if (kind is not { } potion)
                return;

            var vitals = combat.Vitals;
            bool life = potion == PotionKind.Life;
            string resource = life ? "Life" : "Mana";
            int amount = Potions.RecoveryAmount(potion, vitals);
            float missing = life ? vitals.MaxHealth - vitals.Health : vitals.MaxMana - vitals.Mana;
            potionHoverName.text = Potions.Name(potion);
            potionHoverName.style.color = Potions.LabelColor(potion);
            potionHoverRecovery.text = $"Restores up to {amount} {resource} ({Potions.RecoveryPercent(potion)}% of max)";
            potionHoverCurrent.text = $"Current recovery: +{Mathf.Min(amount, missing):0.#} {resource}";

            const float gap = 12f;
            var container = potionHover.parent;
            var cursor = container.WorldToLocal(point);
            var size = potionHover.layout.size;
            var bounds = container.contentRect;
            float left = cursor.x + gap + size.x <= bounds.width ? cursor.x + gap : cursor.x - size.x - gap;
            float top = cursor.y >= size.y + gap ? cursor.y - size.y - gap : cursor.y + gap;
            potionHover.style.left = Mathf.Clamp(left, 0f, Mathf.Max(0f, bounds.width - size.x));
            potionHover.style.top = Mathf.Clamp(top, 0f, Mathf.Max(0f, bounds.height - size.y));
        }

        private void Update()
        {
            bool pad = navigation.UsingGamepad;
            controls.text = pad ? "LS  Move  ·  RS  Aim  ·  X  Attack  ·  A  Interact" : Keyboard.current?.shiftKey.isPressed == true
                ? "Shift + LMB  Attack only  ·  Tab  Next target"
                : "LMB  Move / Attack  ·  Tab  Target  ·  F  Loot";
            inventoryButton.text = pad ? "Inventory [View]" : "Inventory [I]";
            defeatedHelp.text = pad ? "Press A to return to Ravenwatch" : "Press R to return to Ravenwatch";
            var vitals = combat.Vitals;
            health.Refresh(vitals.Health, vitals.MaxHealth);
            mana.Refresh(Mathf.FloorToInt(vitals.Mana), vitals.MaxMana);
            experience.Refresh(progression.Experience, progression.ExperienceToLevel);
            string levelText = $"LEVEL {progression.Level}  ·  XP";
            if (level.text != levelText)
                level.text = levelText;
            var hovered = navigation.HoveredLoot;
            var nearby = navigation.NearbyLoot;
            nearbyButton.style.display = nearby && nearby.gameObject.activeSelf ? DisplayStyle.Flex : DisplayStyle.None;
            if (nearby && nearby.gameObject.activeSelf)
            {
                nearbyButton.text = $"[{(pad ? "A" : "F")}]  Pick up {nearby.DisplayName}";
                if (pad && navigation.NearbySite)
                    nearbyButton.style.display = DisplayStyle.None;
                nearbyButton.style.color = LootColor(nearby);
            }
            if (loot.Notice == "Inventory full")
            {
                lootText.text = pad ? "Inventory full · [View] Make room" : "Inventory full · [I] Make room";
                lootText.style.color = CharacterSheet.RarityColor(ItemRarity.Common);
            }
            else if (hovered && hovered.gameObject.activeSelf && hovered != nearby)
            {
                lootText.text = $"LMB  Pick up {hovered.DisplayName}";
                lootText.style.color = LootColor(hovered);
            }
            else
            {
                lootText.text = loot.Notice;
                lootText.style.color = CharacterSheet.RarityColor(ItemRarity.Common);
            }
            lootText.style.display = string.IsNullOrEmpty(lootText.text) ? DisplayStyle.None : DisplayStyle.Flex;
            defeated.style.display = vitals.IsAlive ? DisplayStyle.None : DisplayStyle.Flex;
            var hoveredEnemy = navigation.HoveredEnemy;
            var enemy = hoveredEnemy ? hoveredEnemy : combat.Target;
            var boss = navigation.Journey.ActiveBoss;
            bool showTarget = vitals.IsAlive && enemy && enemy.Vitals.IsAlive && !enemy.HiddenByFog &&
                navigation.Journey.InSight(enemy.transform.position) &&
                !(boss && boss.Engaged && boss.Vitals.IsAlive);
            foePanel.style.display = showTarget ? DisplayStyle.Flex : DisplayStyle.None;
            if (showTarget)
            {
                bool selected = enemy == combat.Target;
                string condition = enemy.Condition;
                string intent = enemy.Intent;
                foeState.text = intent.Length > 0 ? intent : condition.Length > 0 ? condition :
                    selected ? "ATTACKING" : "LMB  ATTACK";
                string title = enemy.IsElite ? $"Elite {enemy.name}" : enemy.name;
                foeName.text = enemy.Exposed ? $"{title}  ·  CRIT" : title;
                foePanel.EnableInClassList("target-selected", selected);
                foeHealth.Refresh(enemy.Vitals.Health, enemy.Vitals.MaxHealth);
            }

            for (int i = 0; i < skillLabels.Length; i++)
            {
                var slot = (SkillSlot)i;
                ActiveSkill skill = progression.SkillAt(slot);
                var label = skillLabels[i];
                float cooldown = combat.CooldownRemaining(skill);
                string text = $"{(pad ? ClickNavigation.GamepadSkillKey(slot) : ActiveSkills.Key(slot))}  {ActiveSkills.Name(skill)}";
                if (label.text != text)
                    label.text = text;
                var timer = skillTimers[i];
                string countdown = combat.IsBuffered(skill) ? "Next" :
                    cooldown > 0f ? $"{Mathf.Ceil(cooldown * 10f) * .1f:0.0}s" : "";
                if (timer.text != countdown)
                    timer.text = countdown;
                bool ready = combat.IsReady(skill);
                label.parent.EnableInClassList("unavailable", !ready);
                label.parent.EnableInClassList("queued", combat.IsBuffered(skill));
                if (tracked[i] != skill || cooldown <= 0f)
                    recoveryPeaks[i] = 0f;
                tracked[i] = skill;
                recoveryPeaks[i] = Mathf.Max(recoveryPeaks[i], cooldown);
                float progress = cooldown > 0f ? 1f - cooldown / recoveryPeaks[i] : (ready ? 1f : 0f);
                recoveryBars[i].style.width = Length.Percent(Mathf.Round(progress * 100f));
            }
            float dodgeCooldown = combat.CooldownRemaining(ActiveSkill.VeilStep);
            string dodgeKey = pad ? "B" : "SPACE";
            dodge.text = combat.IsBuffered(ActiveSkill.VeilStep) ? $"{dodgeKey}  Dodge  ·  Next" :
                dodgeCooldown > 0f ? $"{dodgeKey}  Dodge  {Mathf.Ceil(dodgeCooldown * 10f) * .1f:0.0}s" : $"{dodgeKey}  Dodge";
            dodge.EnableInClassList("unavailable", !combat.StepReady);
            RefreshPotionSlot(lifePotions, PotionKind.Life, pad ? "D-pad Up  Life" : "1  Life");
            RefreshPotionSlot(manaPotions, PotionKind.Mana, pad ? "D-pad Down  Mana" : "2  Mana");
            RefreshPotionStatus();
            int comboHits = combat.ComboHits;
            float counter = combat.CounterRemaining;
            combo.text = counter > 0f ? $"Counter +35%  {Mathf.Ceil(counter * 10f) * .1f:0.0}s" : comboHits switch
            {
                2 => progression.Class switch
                {
                    HeroClass.Sorcerer => "Arcane Echo next",
                    HeroClass.Necromancer => "Soul Siphon next",
                    _ => "Heavy Strike next"
                },
                1 => "Combo  1/3",
                _ => ""
            };
            combo.EnableInClassList("arcane-combo", progression.Class == HeroClass.Sorcerer);
            combo.EnableInClassList("siphon-combo", progression.Class == HeroClass.Necromancer);

            if (navigation.Journey.InSareth)
            {
                string text = navigation.Journey.SarethObjective;
                if (objective.text != text)
                    objective.text = text;
                distance.text = navigation.Journey.SarethStage == 9 ? "ACT II COMPLETE" : "SARETH";
                lastDistance = -1;
                return;
            }
            int count = encounter.Remaining;
            int meters = route.Reached ? 0 : Mathf.CeilToInt(route.Distance);
            if (lastDistance == meters && lastRemaining == count && reached == route.Reached)
                return;

            reached = route.Reached;
            lastDistance = meters;
            lastRemaining = count;
            if (reached)
            {
                objective.text = count == 0 ? "Watchstone secured" : "Watchstone discovered";
                distance.text = count == 0 ? "THE VEIL FALLS SILENT" :
                    $"Guardians defeated  {encounter.Total - count} / {encounter.Total}";
            }
            else
            {
                objective.text = "Find the Watchstone";
                distance.text = $"{meters} m";
            }
        }

        private static Color LootColor(GroundLoot drop) => drop.Potion is { } kind
            ? Potions.LabelColor(kind) : CharacterSheet.RarityColor(drop.Item.Rarity);

        private void ShowPotionNotice(PotionKind kind, PotionUseBlock reason)
        {
            string message = reason switch
            {
                PotionUseBlock.Empty => kind == PotionKind.Life ? "No life potions" : "No mana potions",
                PotionUseBlock.Full => kind == PotionKind.Life ? "Life is full" : "Mana is full",
                _ => null
            };
            if (message == null)
                return;
            potionNotice = message;
            potionNoticeUntil = Time.unscaledTime + 1.6f;
        }

        private void RefreshPotionStatus()
        {
            float wait = combat.PotionCooldown;
            if (wait > 0f)
                potionNoticeUntil = 0f;
            bool showNotice = Time.unscaledTime < potionNoticeUntil;
            string text = showNotice ? potionNotice :
                wait > 0f ? $"Potions  {Mathf.Ceil(wait * 10f) * .1f:0.0}s" : "";
            if (potionCooldown.text != text)
                potionCooldown.text = text;
            potionCooldown.EnableInClassList("potion-notice", showNotice);
        }

        private void RefreshPotionSlot(Button button, PotionKind kind, string key)
        {
            int count = combat.PotionCount(kind);
            string text = $"{key} ×{count}";
            if (button.text != text)
                button.text = text;
            button.EnableInClassList("empty", count == 0);
            button.EnableInClassList("unavailable", !combat.CanDrinkPotion(kind));
        }

        private void ShowNumber(Vector3 position, int amount, CombatFeedback.NumberKind kind)
        {
            var number = damageNumbers.Find(entry => Time.time >= entry.Expires);
            if (number == null)
            {
                if (damageNumbers.Count >= 24)
                    return;
                var label = new Label { pickingMode = PickingMode.Ignore };
                label.AddToClassList("damage-number");
                damageLayer.Add(label);
                number = new DamageNumber { Label = label };
                damageNumbers.Add(number);
            }
            number.Position = position + Vector3.up * 1.65f;
            number.Expires = Time.time + DamageNumber.Duration;
            number.Label.text = kind switch
            {
                CombatFeedback.NumberKind.DamageToHero => $"-{amount}",
                CombatFeedback.NumberKind.Healing => $"+{amount}",
                CombatFeedback.NumberKind.Critical => $"{amount}!",
                _ => amount.ToString()
            };
            number.Label.style.color = kind == CombatFeedback.NumberKind.Critical
                ? new StyleColor(new Color(1f, .79f, .26f)) : new StyleColor(StyleKeyword.Null);
            number.Label.EnableInClassList("hero-damage", kind == CombatFeedback.NumberKind.DamageToHero);
            number.Label.EnableInClassList("healing-number", kind == CombatFeedback.NumberKind.Healing);
        }

        private void ClearDamage()
        {
            foreach (var number in damageNumbers)
            {
                number.Expires = 0f;
                number.Label.style.display = DisplayStyle.None;
            }
        }

        private void LateUpdate()
        {
            RefreshPotionHover();
            if (damageNumbers.Count == 0 || damageLayer.panel == null)
                return;
            var camera = Camera.main;
            if (!camera)
                return;
            foreach (var number in damageNumbers)
            {
                float remaining = number.Expires - Time.time;
                if (remaining <= 0f)
                {
                    number.Label.style.display = DisplayStyle.None;
                    continue;
                }
                var screen = camera.WorldToScreenPoint(number.Position);
                bool visible = screen.z > 0f &&
                    screen.x >= 0f && screen.x <= Screen.width && screen.y >= 0f && screen.y <= Screen.height;
                number.Label.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                if (!visible)
                    continue;
                var point = RuntimePanelUtils.ScreenToPanel(damageLayer.panel, new Vector2(screen.x, Screen.height - screen.y));
                number.Label.style.left = point.x - 25f;
                number.Label.style.top = point.y - Mathf.Lerp(35f, 4f, remaining / DamageNumber.Duration);
                number.Label.style.opacity = Mathf.Clamp01(remaining / .24f);
            }
        }

        private sealed class DamageNumber
        {
            public const float Duration = .8f;
            public Label Label;
            public Vector3 Position;
            public float Expires;
        }

        private sealed class Meter
        {
            private readonly VisualElement fill;
            private readonly Label value;
            private readonly Label lifeTitle;
            private readonly bool vertical;
            private int previous = -1, previousMax = -1;

            public Meter(VisualElement root, string name, bool vertical = false)
            {
                fill = root.Q(name + "-fill");
                value = root.Q<Label>(name + "-value");
                this.vertical = vertical;
                if (name == "health")
                    lifeTitle = fill.parent.Q<Label>(className: "vital-label");
            }

            public void Refresh(int amount, int max)
            {
                if (previous == amount && previousMax == max)
                    return;
                var fraction = Length.Percent(max > 0 ? 100f * amount / max : 0f);
                if (vertical)
                    fill.style.height = fraction;
                else
                    fill.style.width = fraction;
                if (lifeTitle != null)
                {
                    bool critical = amount > 0 && amount <= max * .3f;
                    lifeTitle.text = critical ? "LOW LIFE" : "LIFE";
                    fill.parent.parent.EnableInClassList("critical", critical);
                }
                value.text = $"{amount} / {max}";
                previous = amount;
                previousMax = max;
            }
        }
    }
}
