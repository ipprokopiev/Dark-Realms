using UnityEngine;
using UnityEngine.Rendering;

namespace DarkRealms
{
    internal static class ActOneAtmosphere
    {
        private static Material material;

        internal static void AddOutdoors()
        {
            var outskirts = GameObject.Find("/Ravenwatch | Outskirts");
            if (outskirts)
            {
                OutdoorDetails.DressForest(outskirts.transform);
                AddForestAir(outskirts.transform);
            }

            var cemetery = GameObject.Find("/Forsaken Cemetery");
            if (cemetery)
            {
                OutdoorDetails.Dress(cemetery.transform, false);
                Add("Drifting grave lights", cemetery.transform, new Vector3(0, .66f, 1),
                    new Vector3(58, .72f, 64), new Vector3(.10f, .055f, -.06f),
                    new Color(.49f, .92f, .83f, .74f), new ParticleSystem.MinMaxCurve(.055f, .12f),
                    5f, 6f, 32, 1f);
                Add("Low cemetery mist", cemetery.transform, new Vector3(0, .48f, 1),
                    new Vector3(62, .35f, 72), new Vector3(.26f, 0, .10f), new Color(.58f, .72f, .78f, .18f),
                    new ParticleSystem.MinMaxCurve(4.2f, 7.4f), 12f, 9f, 120, .24f);
                Add("High cemetery wisps", cemetery.transform, new Vector3(0, 1.4f, 1),
                    new Vector3(54, 1.2f, 64), new Vector3(.18f, .025f, .08f), new Color(.48f, .62f, .73f, .13f),
                    new ParticleSystem.MinMaxCurve(2.2f, 4.1f), 10f, 3f, 36, .35f);
                foreach (var brazier in cemetery.GetComponentsInChildren<Transform>())
                {
                    if (brazier.name is not ("Chapel vigil brazier" or "Mausoleum vigil brazier"))
                        continue;
                    Add("Vigil flame", brazier, Vector3.up * 1.14f, new Vector3(.28f, .15f, .28f),
                        new Vector3(.08f, .83f, .04f), new Color(1f, .48f, .13f, .95f),
                        new ParticleSystem.MinMaxCurve(.25f, .44f), .8f, 19f, 24, 1.8f);
                    Add("Vigil smoke", brazier, Vector3.up * 1.45f, new Vector3(.18f, .17f, .18f),
                        new Vector3(.26f, .51f, .12f), new Color(.43f, .40f, .37f, .35f),
                        new ParticleSystem.MinMaxCurve(.39f, .68f), 3.4f, 6f, 24, 1.7f);
                }
            }

            var camp = GameObject.Find("/Ravenwatch Camp");
            if (!camp)
                return;
            OutdoorDetails.Dress(camp.transform, true);
            foreach (var fixture in camp.GetComponentsInChildren<Transform>())
            {
                if (fixture.name is not ("Council hearth" or "Cast iron brazier"))
                    continue;
                bool hearth = fixture.name == "Council hearth";
                if (hearth)
                    Add("Council fire core", fixture, Vector3.up * .32f,
                        new Vector3(.62f, .09f, .52f), new Vector3(.08f, .94f, .04f),
                        new Color(1f, .48f, .12f, .88f), new ParticleSystem.MinMaxCurve(.16f, .33f),
                        .65f, 27f, 20, 1.75f);
                Add("Floating embers", fixture, Vector3.up * (hearth ? .45f : 1.02f),
                    new Vector3(.28f, .12f, .28f), new Vector3(.12f, .78f, .06f),
                    new Color(1f, .55f, .16f, .85f), new ParticleSystem.MinMaxCurve(.025f, .065f),
                    1.8f, hearth ? 7f : 4f, 16, 1.3f);
                Add("Rising smoke", fixture, Vector3.up * (hearth ? .32f : .91f), new Vector3(.44f, .16f, .44f),
                    new Vector3(.16f, .67f, .07f), new Color(.45f, .43f, .41f, .34f),
                    new ParticleSystem.MinMaxCurve(.44f, .84f), 4.2f, hearth ? 8f : 5f, 40, 1.8f);
            }
        }

        private static void AddForestAir(Transform root)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var fringe = new Vector3(side * 13f, .34f, 0);
                Add("Blackwood bank mist", root, fringe, new Vector3(8, .38f, 39),
                    new Vector3(.10f, .012f, .31f), new Color(.52f, .70f, .76f, .16f),
                    new ParticleSystem.MinMaxCurve(2.6f, 5f), 9f, 3f, 30, .22f);
                Add("Windborne pollen", root, fringe + Vector3.up * 1.5f, new Vector3(10, 2, 39),
                    new Vector3(.18f, -.07f, .36f), new Color(.98f, .80f, .43f, .74f),
                    new ParticleSystem.MinMaxCurve(.044f, .095f), 7f, 5f, 36, 1f);
            }

            var ruins = root.Find("Ruined masonry");
            if (!ruins)
                return;
            foreach (Transform fixture in ruins)
            {
                if (fixture.name == "The Watchstone")
                    Add("Veil spiral", fixture, Vector3.up * .45f, new Vector3(2f, .18f, 2f),
                        new Vector3(0, .68f, 0), new Color(.34f, 1f, .82f, .93f),
                        new ParticleSystem.MinMaxCurve(.055f, .125f), 3.4f, 12f, 44, 1.7f, 1.35f);
                else if (fixture.name == "Ravenwatch brazier")
                    Add("Roadside sparks", fixture, Vector3.up * 1.35f, new Vector3(.25f, .12f, .25f),
                        new Vector3(.15f, .81f, .08f), new Color(1f, .49f, .14f, .93f),
                        new ParticleSystem.MinMaxCurve(.028f, .075f), 1.55f, 7f, 12, 1.6f);
            }
        }

        internal static void AddDust(Transform room, Vector3 center, Vector2 size)
        {
            Add("Drifting dungeon dust", room, center + Vector3.up * 1.16f,
                new Vector3(size.x * .64f, 1.68f, size.y * .64f), new Vector3(.12f, .042f, -.06f),
                new Color(.80f, .70f, .56f, .65f), new ParticleSystem.MinMaxCurve(.045f, .125f), 5f, 3f, 20, .92f);
        }

        private static void Add(string label, Transform parent, Vector3 origin, Vector3 volume, Vector3 drift, Color tint,
            ParticleSystem.MinMaxCurve size, float lifetime, float rate, int limit, float stretch, float orbit = 0f)
        {
            if (!material)
            {
                var shader = Resources.Load<Shader>("Ambient Motes");
                if (!shader)
                    return;
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }

            var emitter = new GameObject(label);
            emitter.transform.SetParent(parent, false);
            emitter.transform.localPosition = origin;
            var particles = emitter.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.startSpeed = 0;
            main.startLifetime = lifetime;
            main.startSize3D = true;
            main.startSizeX = size;
            main.startSizeY = new ParticleSystem.MinMaxCurve(size.constantMin * stretch, size.constantMax * stretch);
            main.startSizeZ = size;
            main.startColor = tint;
            main.maxParticles = limit;
            main.cullingMode = ParticleSystemCullingMode.Pause;
            var emission = particles.emission;
            emission.rateOverTime = rate;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = volume;
            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = drift.x;
            velocity.y = drift.y;
            velocity.z = drift.z;
            if (orbit != 0f)
                velocity.orbitalY = orbit;

            var colors = particles.colorOverLifetime;
            colors.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .24f), new GradientAlphaKey(.73f, .66f), new GradientAlphaKey(0, 1) });
            colors.color = fade;
            var growth = particles.sizeOverLifetime;
            growth.enabled = true;
            growth.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, .55f, 1, 1.4f));
            var renderer = emitter.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            particles.Play();
        }
    }
}
