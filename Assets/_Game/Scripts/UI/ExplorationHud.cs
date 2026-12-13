using UnityEngine;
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
        private Label objective, distance, foeName;
        private readonly Label[] skillLabels = new Label[ActiveSkills.SlotCount];
        private Label level, lootText;
        private Button inventoryButton, nearbyButton;
        private Meter health, mana, foeHealth;
        private Meter experience;
        private VisualElement foePanel, defeated;
        private int lastDistance, lastRemaining;
        private bool reached;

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
                label.AddToClassList("active-slot");
                bar.Add(label);
                skillLabels[i] = label;
            }
            lootText = root.Q<Label>("loot-notice");
            inventoryButton = root.Q<Button>("open-inventory");
            nearbyButton = root.Q<Button>("pickup-nearby");
            inventoryButton.clicked += navigation.ToggleInventory;
            nearbyButton.clicked += navigation.PickUpNearby;
            navigation.SetHudHitTest(IsHudButton);
            level = root.Q<Label>("level");
            foePanel = root.Q("target");
            foeName = root.Q<Label>("target-name");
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
            navigation.SetHudHitTest(null);
        }

        private bool IsHudButton(Vector2 screenPosition)
        {
            var panel = inventoryButton.panel;
            if (panel == null)
                return false;
            var point = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
            return inventoryButton.worldBound.Contains(point) ||
                (nearbyButton.resolvedStyle.display != DisplayStyle.None && nearbyButton.worldBound.Contains(point));
        }

        private void Update()
        {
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
                nearbyButton.text = $"[F]  Pick up {nearby.Item.DisplayName}";
                nearbyButton.style.color = CharacterSheet.RarityColor(nearby.Item.Rarity);
            }
            if (loot.Notice == "Inventory full")
            {
                lootText.text = "Inventory full · [I] Make room";
                lootText.style.color = CharacterSheet.RarityColor(ItemRarity.Common);
            }
            else if (hovered && hovered.gameObject.activeSelf && hovered != nearby)
            {
                lootText.text = $"LMB  Pick up {hovered.Item.DisplayName}";
                lootText.style.color = CharacterSheet.RarityColor(hovered.Item.Rarity);
            }
            else
            {
                lootText.text = loot.Notice;
                lootText.style.color = CharacterSheet.RarityColor(ItemRarity.Common);
            }
            lootText.style.display = string.IsNullOrEmpty(lootText.text) ? DisplayStyle.None : DisplayStyle.Flex;
            defeated.style.display = vitals.IsAlive ? DisplayStyle.None : DisplayStyle.Flex;
            var enemy = combat.Target;
            foePanel.style.display = enemy ? DisplayStyle.Flex : DisplayStyle.None;
            if (enemy)
            {
                foeName.text = enemy.name;
                foeHealth.Refresh(enemy.Vitals.Health, enemy.Vitals.Profile.Health);
            }

            for (int i = 0; i < skillLabels.Length; i++)
            {
                var slot = (SkillSlot)i;
                ActiveSkill skill = progression.SkillAt(slot);
                var label = skillLabels[i];
                string text = $"{ActiveSkills.Key(slot)}  {ActiveSkills.Name(skill)}";
                if (label.text != text)
                    label.text = text;
                bool ready = combat.IsReady(skill);
                label.EnableInClassList("unavailable", !ready);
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

        private sealed class Meter
        {
            private readonly VisualElement fill;
            private readonly Label value;
            private readonly bool vertical;
            private int previous = -1, previousMax = -1;

            public Meter(VisualElement root, string name, bool vertical = false)
            {
                fill = root.Q(name + "-fill");
                value = root.Q<Label>(name + "-value");
                this.vertical = vertical;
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
                value.text = $"{amount} / {max}";
                previous = amount;
                previousMax = max;
            }
        }
    }
}
