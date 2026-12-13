using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DarkRealms
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class CombatFeedback : MonoBehaviour
    {
        private sealed class Trace
        {
            public LineRenderer Line;
            public float Ends, Duration, Width;
        }

        [SerializeField] private Material steel, danger, veil, impact;
        private readonly List<Trace> traces = new();
        private AudioSource speaker;
        private AudioClip blade, arcane, blow, collapse;

        public void Configure(Material warm, Material warning, Material magic, Material strike)
        {
            steel = warm;
            danger = warning;
            veil = magic;
            impact = strike;
        }

        private void Awake()
        {
            speaker = GetComponent<AudioSource>();
            blade = Tone("Steel sweep", .19f, 230f, 80f, .72f);
            arcane = Tone("Veil burst", .38f, 540f, 205f, .15f);
            blow = Tone("Armor impact", .17f, 110f, 42f, .65f);
            collapse = Tone("Fall", .29f, 72f, 36f, .43f);
        }

        private void OnDestroy()
        {
            Destroy(blade);
            Destroy(arcane);
            Destroy(blow);
            Destroy(collapse);
        }

        private void Update()
        {
            foreach (var trace in traces)
            {
                if (!trace.Line.enabled)
                    continue;

                float fraction = (trace.Ends - Time.time) / trace.Duration;
                if (fraction <= 0f)
                    trace.Line.enabled = false;
                else
                    trace.Line.widthMultiplier = Mathf.Lerp(.012f, trace.Width, fraction);
            }
        }

        public void Telegraph(Vector3 center, float radius, float duration) =>
            Draw(center + Vector3.up * .09f, radius, Vector3.forward, 360f, danger, duration, .068f);

        public void Channel(Vector3 center, float radius, float duration) =>
            Draw(center + Vector3.up * .11f, radius, Vector3.forward, 360f, veil, duration, .065f);

        public void BossMark(BossMove move, Vector3 origin, Vector3 forward, float duration, bool struck)
        {
            origin += Vector3.up * .16f;
            var material = struck ? impact : danger;
            float width = struck ? .22f : .11f;
            if (move.Shape == BossShape.Lane)
            {
                var line = BeginTrace(material, duration, width, 5);
                var side = Vector3.Cross(Vector3.up, forward) * move.Size;
                var end = origin + forward * move.Reach;
                line.SetPosition(0, origin - side);
                line.SetPosition(1, end - side);
                line.SetPosition(2, end + side);
                line.SetPosition(3, origin + side);
                line.SetPosition(4, origin - side);
            }
            else
            {
                Draw(origin, move.Size, Vector3.forward, 360f, material, duration, width);
                Draw(origin, move.Size * .84f, Vector3.forward, 360f, material, duration, width * .62f);
            }
            if (struck)
                speaker.PlayOneShot(arcane, .58f);
        }

        public void Swing(Vector3 position, Vector3 facing, float radius, bool hero)
        {
            Draw(position + Vector3.up * .76f, radius * .75f, facing, 116f, hero ? steel : danger, .19f, .15f);
            speaker.PlayOneShot(blade, hero ? .35f : .19f);
        }

        public void Burst(Vector3 position, float radius)
        {
            Draw(position + Vector3.up * .14f, radius, Vector3.forward, 360f, veil, .6f, .14f);
            Draw(position + Vector3.up * .63f, radius * .72f, Vector3.forward, 360f, veil, .4f, .1f);
            Draw(position + Vector3.up * 1.1f, radius * .32f, Vector3.forward, 360f, veil, .32f, .17f);
            speaker.PlayOneShot(arcane, .48f);
        }

        public void Hit(Vector3 position)
        {
            Draw(position + Vector3.up * .91f, .48f, Vector3.forward, 360f, impact, .17f, .10f);
            speaker.PlayOneShot(blow, .27f);
        }

        public void Fall(Vector3 position)
        {
            Draw(position + Vector3.up * .12f, .72f, Vector3.forward, 360f, impact, .26f, .08f);
            speaker.PlayOneShot(collapse, .33f);
        }

        public void Clear()
        {
            foreach (var trace in traces)
                trace.Line.enabled = false;
            speaker.Stop();
        }

        private void Draw(Vector3 center, float radius, Vector3 direction, float arc, Material material,
            float duration, float width)
        {
            if (duration <= 0f)
                return;
            var path = BeginTrace(material, duration, width, arc >= 360f ? 37 : 15);
            for (int i = 0; i < path.positionCount; i++)
            {
                float angle = arc * (i / (path.positionCount - 1f) - .5f);
                path.SetPosition(i, center + Quaternion.AngleAxis(angle, Vector3.up) * direction * radius);
            }
        }

        private LineRenderer BeginTrace(Material material, float duration, float width, int positions)
        {
            var trace = traces.Find(entry => !entry.Line.enabled);
            if (trace == null)
            {
                var line = new GameObject("Combat trace").AddComponent<LineRenderer>();
                line.transform.SetParent(transform, false);
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                trace = new Trace { Line = line };
                traces.Add(trace);
            }

            var path = trace.Line;
            path.enabled = true;
            path.sharedMaterial = material;
            path.positionCount = positions;
            path.widthMultiplier = width;
            trace.Duration = duration;
            trace.Ends = Time.time + duration;
            trace.Width = width;
            return path;
        }

        private static AudioClip Tone(string label, float seconds, float startHz, float endHz, float grit)
        {
            const int sampleRate = 24000;
            var samples = new float[Mathf.RoundToInt(seconds * sampleRate)];
            var noise = new System.Random(2419);
            float phase = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)samples.Length;
                phase += Mathf.Lerp(startHz, endHz, t) * 2f * Mathf.PI / sampleRate;
                float envelope = Mathf.Min(t * 45f, 1f) * Mathf.Pow(1f - t, 2.8f);
                float texture = (float)(noise.NextDouble() * 2d - 1d);
                samples[i] = envelope * (Mathf.Sin(phase) * (1f - grit) + texture * grit) * .75f;
            }
            var clip = AudioClip.Create(label, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
