using UnityEngine;
using UnityEngine.UIElements;

namespace DarkRealms
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class ExplorationHud : MonoBehaviour
    {
        [SerializeField] private WatchstoneRoute route;
        private Label objective, distance;
        private int lastDistance = -1;
        private bool reached;

        public void Configure(WatchstoneRoute watchstoneRoute) => route = watchstoneRoute;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            objective = root.Q<Label>("objective");
            distance = root.Q<Label>("distance");
            reached = false;
            lastDistance = -1;
        }

        private void Update()
        {
            if (route.Reached)
            {
                if (!reached)
                {
                    objective.text = "Watchstone discovered";
                    distance.text = "THE VEIL STIRS";
                    reached = true;
                }
                return;
            }

            int meters = Mathf.CeilToInt(route.Distance);
            if (meters == lastDistance)
                return;

            distance.text = $"{meters} m";
            lastDistance = meters;
        }
    }
}
