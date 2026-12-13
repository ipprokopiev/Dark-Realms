using System;
using UnityEngine;

namespace DarkRealms
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class ActScore : MonoBehaviour
    {
        [SerializeField] private WorldJourney world;
        private AudioSource speaker;
        private AudioClip road, court;
        private float volume;

        public void Configure(WorldJourney journey) => world = journey;

        private void Awake()
        {
            speaker = GetComponent<AudioSource>();
            speaker.playOnAwake = false;
            speaker.loop = true;
            road = Compose("Watchfires", new[] { 45, 48, 41, 43 }, 1.8);
            court = Compose("The Fallen Queen", new[] { 38, 46, 41, 39 }, 1.55);
            speaker.clip = road;
            speaker.volume = 0f;
            speaker.Play();
        }

        private void Update()
        {
            var boss = world.ActiveBoss;
            bool engaged = boss && boss.Engaged && boss.Vitals.IsAlive;
            var target = engaged || world.Area == WorldArea.Throne && world.Stage < QuestStage.Finale ? court : road;
            volume = Mathf.MoveTowards(volume, speaker.clip == target ? (engaged ? .42f : .26f) : 0f,
                Time.unscaledDeltaTime * .4f);
            if (speaker.clip != target && volume <= 0f)
            {
                speaker.clip = target;
                speaker.Play();
            }
            speaker.volume = volume;
        }

        private void OnDestroy()
        {
            Destroy(road);
            Destroy(court);
        }

        private static AudioClip Compose(string name, int[] roots, double secondsPerBar)
        {
            const int rate = 22050;
            int barSamples = (int)(rate * secondsPerBar);
            var samples = new float[barSamples * roots.Length * 2];
            for (int i = 0; i < samples.Length; i++)
            {
                double time = i / (double)rate;
                int bar = i / barSamples;
                int root = roots[bar % roots.Length];
                double within = (i % barSamples) / (double)barSamples;
                double sustain = Math.Sin(Math.PI * within);
                double bed = Voice(root - 12) * .22 + Voice(root) * .11 + Voice(root + 7) * .065;
                double pulse = within * 4d % 1d;
                int pitch = root + (int)(within * 4d) % 2 * 7 + 12;
                double bell = (Voice(pitch) + .25 * Voice(pitch + 12)) * Math.Sin(Math.PI * pulse) *
                    Math.Exp(-pulse * 3d) * .092;
                samples[i] = (float)(bed * sustain + bell);

                double Voice(int note) => Math.Sin(Math.PI * 2d * time * 440d * Math.Pow(2d, (note - 69) / 12d));
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
