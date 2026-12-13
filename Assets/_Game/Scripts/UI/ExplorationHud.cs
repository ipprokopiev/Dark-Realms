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
        private Label objective, distance, foeName, skillText;
        private Meter health, mana, foeHealth;
        private VisualElement foePanel, defeated;
        private int lastDistance, lastRemaining;
        private bool reached;

        public void Configure(WatchstoneRoute watchstoneRoute, PlayerCombat player, CombatEncounter battle)
        {
            route = watchstoneRoute;
            combat = player;
            encounter = battle;
        }

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            objective = root.Q<Label>("objective");
            distance = root.Q<Label>("distance");
            skillText = root.Q<Label>("skill");
            foePanel = root.Q("target");
            foeName = root.Q<Label>("target-name");
            defeated = root.Q("defeated");
            health = new Meter(root, "health");
            mana = new Meter(root, "mana");
            foeHealth = new Meter(root, "target-health");
            lastDistance = lastRemaining = -1;
            reached = false;
        }

        private void Update()
        {
            var vitals = combat.Vitals;
            health.Refresh(vitals.Health, vitals.Profile.Health);
            mana.Refresh(Mathf.FloorToInt(vitals.Mana), vitals.Profile.Mana);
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
