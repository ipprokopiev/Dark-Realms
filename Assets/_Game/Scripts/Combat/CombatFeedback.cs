using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DarkRealms
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class CombatFeedback : MonoBehaviour
    {
        public enum NumberKind { DamageToEnemy, DamageToHero, Healing, Critical }

        private sealed class Trace
        {
            public LineRenderer Line;
            public float Ends, Duration, Width;
            public Transform Owner;
            public bool Charging, Steady;
            public Vector3 ChargeOrigin;
            public Vector3[] ChargeOutline;
        }

        [SerializeField] private Material steel, danger, veil, impact;
        private readonly List<Trace> traces = new();
        private AudioSource speaker;
        private AudioClip blade, arcane, blow, collapse;
        public event Action<Vector3, int, NumberKind> NumberShown;
        public event Action Cleared;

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
                else if (trace.Charging)
                {
                    float progress = Mathf.Clamp01(1f - fraction);
                    trace.Line.widthMultiplier = Mathf.Lerp(trace.Width * .45f, trace.Width, progress);
                    for (int i = 0; i < trace.ChargeOutline.Length; i++)
                        trace.Line.SetPosition(i, Vector3.Lerp(trace.ChargeOrigin, trace.ChargeOutline[i], .15f + .85f * progress));
                }
                else if (trace.Owner && trace.Line.sharedMaterial == danger)
                {
                    float remaining = trace.Ends - Time.time;
                    trace.Line.widthMultiplier = trace.Width *
                        (remaining <= PlayerCombat.PerfectWindow ? 1.65f : 1f);
                }
                else if (!trace.Steady)
                    trace.Line.widthMultiplier = Mathf.Lerp(.012f, trace.Width, fraction);
            }
        }

        public void CancelWarning(Transform owner)
        {
            foreach (var trace in traces)
                if (trace.Owner == owner)
                    trace.Line.enabled = false;
        }

        public void MeleeWarning(Vector3 origin, Vector3 forward, float range, float duration, Transform owner)
        {
            var center = origin + Vector3.up * .09f;
            var line = BeginTrace(danger, duration, .10f, 19, owner);
            line.SetPosition(0, center);
            for (int i = 0; i <= 16; i++)
            {
                float angle = CombatTargeting.MeleeArc * (i / 16f - .5f);
                line.SetPosition(i + 1, center + Quaternion.AngleAxis(angle, Vector3.up) * forward * range);
            }
            line.SetPosition(18, center);
        }

        public void Channel(Vector3 center, float radius, float duration) =>
            Draw(center + Vector3.up * .11f, radius, Vector3.forward, 360f, veil, duration, .065f);

        public void ArrowWarning(Transform owner, Vector3 origin, Vector3 forward, float range, float width, float duration) =>
            Lane(origin + Vector3.up * .11f, forward, range, width, danger, duration, .085f, owner);

        public void Arrow(Vector3 origin, Vector3 forward, float range, LayerMask obstacles)
        {
            var start = origin + Vector3.up * .95f;
            float length = Physics.Raycast(start, forward, out var hit, range, obstacles, QueryTriggerInteraction.Ignore)
                ? hit.distance : range;
            var line = BeginTrace(steel, .17f, .09f, 2);
            line.SetPosition(0, start);
            line.SetPosition(1, start + forward * length);
            speaker.PlayOneShot(blade, .24f);
        }

        public void BossMark(BossMove move, Vector3 origin, Vector3 forward, float duration, bool struck, Transform owner = null)
        {
            origin += Vector3.up * .16f;
            var material = struck ? impact : danger;
            float width = struck ? .24f : .17f;
            LineRenderer outline;
            if (move.Shape == BossShape.Lane)
            {
                outline = Lane(origin, forward, move.Reach, move.Size, material, duration, width, owner);
            }
            else
            {
                outline = Draw(origin, move.Size, Vector3.forward, 360f, material, duration, width, owner);
            }
            if (struck)
                speaker.PlayOneShot(arcane, .58f);
            else if (outline)
            {
                traces.Find(entry => entry.Line == outline).Steady = true;
                var line = BeginTrace(steel, duration, width * .72f, outline.positionCount, owner);
                var trace = traces.Find(entry => entry.Line == line);
                trace.Charging = true;
                trace.ChargeOrigin = origin;
                trace.ChargeOutline = new Vector3[outline.positionCount];
                outline.GetPositions(trace.ChargeOutline);
                for (int i = 0; i < trace.ChargeOutline.Length; i++)
                    line.SetPosition(i, Vector3.Lerp(origin, trace.ChargeOutline[i], .15f));
                speaker.PlayOneShot(blow, .32f);
            }
        }

        private LineRenderer Lane(Vector3 origin, Vector3 forward, float length, float halfWidth,
            Material material, float duration, float width, Transform owner)
        {
            var line = BeginTrace(material, duration, width, 5, owner);
            var side = Vector3.Cross(Vector3.up, forward) * halfWidth;
            var end = origin + forward * length;
            line.SetPosition(0, origin - side);
            line.SetPosition(1, end - side);
            line.SetPosition(2, end + side);
            line.SetPosition(3, origin + side);
            line.SetPosition(4, origin - side);
            return line;
        }

        public void Swing(Vector3 position, Vector3 facing, float radius, bool hero, bool finisher = false)
        {
            Draw(position + Vector3.up * .76f, radius, facing, CombatTargeting.MeleeArc,
                hero ? steel : danger, finisher ? .29f : .19f, finisher ? .26f : .15f);
            if (finisher)
            {
                var impactPoint = position + facing * radius * .78f;
                Draw(position + Vector3.up * 1.12f, radius * .83f, facing, 94f, steel, .25f, .15f);
                Draw(impactPoint + Vector3.up * .15f, radius * .38f, facing, 360f, impact, .36f, .16f);
                for (int i = -2; i <= 2; i++)
                {
                    var ray = Quaternion.Euler(0f, i * 22f, 0f) * facing;
                    var spark = BeginTrace(steel, .26f, .1f, 2);
                    spark.SetPosition(0, impactPoint + Vector3.up * .15f);
                    spark.SetPosition(1, impactPoint + ray * (.7f + .12f * Mathf.Abs(i)) + Vector3.up * .86f);
                }
                speaker.PlayOneShot(blow, .44f);
            }
            speaker.PlayOneShot(blade, hero ? .35f : .19f);
        }

        public void StepTrail(Vector3 from, Vector3 to, float radius)
        {
            var side = Vector3.Cross(Vector3.up, (to - from).normalized) * .28f;
            for (int i = -1; i <= 1; i++)
            {
                var trail = BeginTrace(veil, .22f, i == 0 ? .12f : .065f, 3);
                var offset = side * i;
                trail.SetPosition(0, from + offset + Vector3.up * .45f);
                trail.SetPosition(1, Vector3.Lerp(from, to, .6f) + offset + Vector3.up * .28f);
                trail.SetPosition(2, to + offset + Vector3.up * .38f);
            }
            Channel(to, radius, .19f);
        }

        public void Burst(Vector3 position, float radius)
        {
            Draw(position + Vector3.up * .14f, radius, Vector3.forward, 360f, veil, .6f, .14f);
            Draw(position + Vector3.up * .63f, radius * .72f, Vector3.forward, 360f, veil, .4f, .1f);
            Draw(position + Vector3.up * 1.1f, radius * .32f, Vector3.forward, 360f, veil, .32f, .17f);
            speaker.PlayOneShot(arcane, .48f);
        }

        public void ArcaneEcho(Vector3 position, float radius)
        {
            Burst(position, radius);
            Draw(position + Vector3.up * .21f, radius * .96f, Vector3.forward, 360f, steel, .32f, .18f);
            var center = position + Vector3.up * .32f;
            for (int i = 0; i < 6; i++)
            {
                var direction = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward;
                var spark = BeginTrace(i % 2 == 0 ? steel : veil, .35f, .13f, 4);
                var side = Vector3.Cross(Vector3.up, direction);
                spark.SetPosition(0, center + direction * radius * .15f);
                spark.SetPosition(1, center + direction * radius * .47f + side * .25f + Vector3.up * .22f);
                spark.SetPosition(2, center + direction * radius * .66f - side * .18f);
                spark.SetPosition(3, center + direction * radius);
            }
        }

        public void SoulSiphon(Vector3 source, Vector3 hero, int healing)
        {
            var from = source + Vector3.up * 1.08f;
            var to = hero + Vector3.up * 1.08f;
            var side = Vector3.Cross(Vector3.up, (to - from).normalized);
            for (int ribbon = -1; ribbon <= 1; ribbon++)
            {
                var trail = BeginTrace(ribbon == 0 ? impact : veil, .48f, ribbon == 0 ? .19f : .09f, 13);
                for (int i = 0; i < trail.positionCount; i++)
                {
                    float t = i / (trail.positionCount - 1f);
                    float arc = Mathf.Sin(t * Mathf.PI);
                    var curl = side * (ribbon * arc * .62f);
                    trail.SetPosition(i, Vector3.Lerp(from, to, t) + curl + Vector3.up * (arc * .85f));
                }
            }
            Draw(source + Vector3.up * .15f, .72f, Vector3.forward, 360f, impact, .35f, .14f);
            Draw(hero + Vector3.up * .13f, .85f, Vector3.forward, 360f, impact, .5f, .10f);
            speaker.PlayOneShot(arcane, .28f);
            if (healing > 0)
                NumberShown?.Invoke(hero, healing, NumberKind.Healing);
        }

        public void Hit(Vector3 position, int damage, bool hero = false, bool critical = false)
        {
            Draw(position + Vector3.up * .91f, .48f, Vector3.forward, 360f, impact, .17f, .10f);
            if (damage > 0)
                ImpactSparks(position + Vector3.up * .9f, hero);
            speaker.PlayOneShot(blow, .27f);
            NumberShown?.Invoke(position, damage, hero ? NumberKind.DamageToHero :
                critical ? NumberKind.Critical : NumberKind.DamageToEnemy);
        }

        private void ImpactSparks(Vector3 center, bool hero)
        {
            // Short, pooled streaks; no changes to damage or attack timing.
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 137.5f;
                var direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                var line = BeginTrace(hero ? danger : steel, .16f + .025f * (i % 3), .055f, 3);
                line.SetPosition(0, center + direction * .08f);
                line.SetPosition(1, center + direction * .34f + Vector3.up * .18f);
                line.SetPosition(2, center + direction * (.55f + .1f * (i % 3)) + Vector3.up * .08f);
            }
        }

        public void PotionSwell(Vector3 position, PotionKind kind, int healed)
        {
            var material = kind == PotionKind.Life ? impact : veil;
            Draw(position + Vector3.up * .16f, .69f, Vector3.forward, 360f, material, .45f, .12f);
            Draw(position + Vector3.up * .67f, .42f, Vector3.forward, 360f, material, .31f, .085f);
            if (healed > 0)
                NumberShown?.Invoke(position, healed, NumberKind.Healing);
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
            Cleared?.Invoke();
        }

        private LineRenderer Draw(Vector3 center, float radius, Vector3 direction, float arc, Material material,
            float duration, float width, Transform owner = null)
        {
            if (duration <= 0f)
                return null;
            var path = BeginTrace(material, duration, width, arc >= 360f ? 37 : 15, owner);
            for (int i = 0; i < path.positionCount; i++)
            {
                float angle = arc * (i / (path.positionCount - 1f) - .5f);
                path.SetPosition(i, center + Quaternion.AngleAxis(angle, Vector3.up) * direction * radius);
            }
            return path;
        }

        private LineRenderer BeginTrace(Material material, float duration, float width, int positions, Transform owner = null)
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
            trace.Owner = owner;
            trace.Charging = false;
            trace.Steady = false;
            trace.ChargeOutline = null;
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
