using UnityEngine;

namespace DarkRealms
{
    public sealed class WatchstoneRoute : MonoBehaviour
    {
        [SerializeField] private PlayerMotor player;
        [SerializeField] private Transform watchstone;
        [SerializeField, Min(.1f)] private float discoveryRadius = 2.8f;
        public bool Reached { get; private set; }
        internal Transform Landmark => watchstone;
        public float Distance => Vector3.Distance(player.transform.position, watchstone.position);

        public void Configure(PlayerMotor motor, Transform target)
        {
            player = motor;
            watchstone = target;
        }

        public void ResetDiscovery() => Reached = false;

        private void Update()
        {
            if (!Reached && Distance <= discoveryRadius)
                Reached = true;
        }
    }
}
