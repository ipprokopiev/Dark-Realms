using UnityEngine;

namespace DarkRealms
{
    [RequireComponent(typeof(Light))]
    public sealed class LanternFlicker : MonoBehaviour
    {
        private Light lantern;
        private float intensity;
        private float phase;

        private void Awake()
        {
            lantern = GetComponent<Light>();
            intensity = lantern.intensity;
            var position = transform.position;
            phase = position.x * .37f + position.z * .61f;
        }

        private void Update()
        {
            float time = Time.time;
            lantern.intensity = intensity * (.94f + .12f * Mathf.PerlinNoise(phase, time * 3f) +
                .045f * Mathf.Sin(time * 10f + phase));
        }
    }
}
