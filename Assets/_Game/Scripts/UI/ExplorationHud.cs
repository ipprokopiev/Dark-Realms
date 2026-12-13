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
        private Label objective, distance, foeName, skillText;
        private Label level, lootText;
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
            skillText = root.Q<Label>("skill");
            lootText = root.Q<Label>("loot-notice");
            level = root.Q<Label>("level");
            foePanel = root.Q("target");
            foeName = root.Q<Label>("target-name");
            defeated = root.Q("defeated");
            health = new Meter(root, "health");
            mana = new Meter(root, "mana");
            foeHealth = new Meter(root, "target-health");
            experience = new Meter(root, "xp");
            progression = combat.GetComponent<HeroProgression>();
            lastDistance = lastRemaining = -1;
            reached = false;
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
            if (hovered)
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

            var skill = vitals.Profile.Skill;
            if (string.IsNullOrEmpty(skillText.text))
                skillText.text = $"RMB  {skill.DisplayName}  ·  {skill.ManaCost} mana";
            skillText.EnableInClassList("unavailable", !combat.SkillReady);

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
            private int previous = -1, previousMax = -1;

            public Meter(VisualElement root, string name)
            {
                fill = root.Q(name + "-fill");
                value = root.Q<Label>(name + "-value");
            }

            public void Refresh(int amount, int max)
            {
                if (previous == amount && previousMax == max)
                    return;
                fill.style.width = Length.Percent(max > 0 ? 100f * amount / max : 0f);
                value.text = $"{amount} / {max}";
                previous = amount;
                previousMax = max;
            }
        }
    }
}
