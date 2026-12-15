using UnityEditor;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private static void DressChapelForecourt()
        {
            var chapel = GameObject.Find("/Forsaken Cemetery/Weathered cemetery grounds/Ruined chapel of the Lantern Keepers").transform;
            if (chapel.Find("Chapel forecourt"))
                return;
            var yard = Group("Chapel forecourt", chapel, Vector3.zero);
            var rock = MaterialAt("Cemetery Weathered Ashlar", "#68675a");
            var moss = MaterialAt("Cemetery Moss on Masonry", "#495139");
            var wet = HeroMetal("Chapel Wet Peat", "#4b4034", .34f);
            var mud = MaterialAt("Chapel Mud and Grit", "#6a5942");
            var charcoal = MaterialAt("Cemetery Blackened Timber", "#3b3329");
            var green = MaterialAt("Chapel Green Sedge", "#485331");
            var straw = MaterialAt("Chapel Dry Grass", "#7c7751");
            var iron = HeroMetal("Chapel Brazier Iron", "#463e31", .38f);
            var ember = MaterialAt("Chapel Live Embers", "#f98b37", "#f98b37");
            var rng = new System.Random(21409);
            Surface(mud, "Chapel muddy grit", false, 1);
            mud.SetColor("_BaseColor", Html("#806e57"));
            EditorUtility.SetDirty(mud);

            var strip = Group("Broken chapel approach", yard, Vector3.zero);
            for (int step = 0; step < 15; step++)
            {
                float t = step / 14f;
                var middle = new Vector3(Mathf.Lerp(-8.1f, 0, t * t), .039f, Mathf.Lerp(-9.0f, -2.55f, t));
                var bog = Part("Muddy verge", strip, middle + Vector3.down * .015f,
                    new Vector3(3.0f + (float)rng.NextDouble() * .8f, .039f, 1.16f), step % 4 == 2 ? wet : mud, PrimitiveType.Sphere);
                bog.transform.localRotation = Quaternion.Euler(0, 18 - 36 * t, 0);
                for (int lane = -2; lane <= 2; lane++)
                {
                    if (rng.NextDouble() < .18)
                        continue;
                    var center = middle + new Vector3(lane * .48f + Jitter(.08f), Jitter(.012f), Jitter(.09f));
                    var cobble = Part("Sunken irregular cobble", strip, center,
                        new Vector3(.43f + Jitter(.086f), .047f + Jitter(.015f), .42f + Jitter(.1f)),
                        (step + lane) % 5 == 0 ? moss : rock);
                    cobble.transform.localRotation = Quaternion.Euler(Jitter(5), Jitter(19), Jitter(5));
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 16; i++)
                {
                    float x = side * (3.4f + (float)rng.NextDouble() * 1.85f);
                    float z = -3f + Jitter(3.6f);
                    var scatter = Group("Masonry collapse", yard, new Vector3(x, 0, z));
                    var fragment = Part("Chipped masonry fragment", scatter, Vector3.up * .10f,
                        new Vector3(.4f + Jitter(.14f), .19f + Jitter(.075f), .35f + Jitter(.14f)), i % 4 == 0 ? moss : rock);
                    fragment.transform.localRotation = Quaternion.Euler(Jitter(18), rng.Next(360), Jitter(23));
                    for (int blade = 0; blade < 5; blade++)
                    {
                        float offset = (blade - 2) * .075f;
                        var start = new Vector3(offset, .01f, .24f + Jitter(.11f));
                        CreatureRod("Overgrown chapel verge", scatter, start,
                            start + new Vector3(offset * .82f, .22f + (float)rng.NextDouble() * .37f, Jitter(.14f)),
                            .018f, blade % 3 == 0 ? straw : green);
                    }
                }
                for (int timber = 0; timber < 3; timber++)
                {
                    var start = new Vector3(side * (4.4f + Jitter(.48f)), .084f, -2.4f + timber * .7f);
                    CreatureRod("Splintered roof beam", yard, start,
                        start + new Vector3(side * (1f + Jitter(.32f)), .09f, 1.3f + Jitter(.35f)), .16f, charcoal);
                }
            }

            var brazier = Group("Chapel vigil brazier", yard, new Vector3(2.85f, 0, -4.65f));
            Part("Vigil pedestal footing", brazier, new Vector3(0, .13f, 0), new Vector3(.74f, .24f, .75f), moss);
            Part("Iron brazier stem", brazier, new Vector3(0, .51f, 0), new Vector3(.21f, .39f, .21f), iron, PrimitiveType.Cylinder);
            Part("Forged bowl", brazier, new Vector3(0, .93f, 0), new Vector3(.62f, .12f, .62f), iron, PrimitiveType.Cylinder);
            Part("Live coal bed", brazier, new Vector3(0, 1.04f, 0), new Vector3(.46f, .087f, .46f), ember, PrimitiveType.Sphere);
            AddDecorativePointLight(brazier, new Vector3(0, 1.29f, -.16f), "#ff9960");
            var lamp = brazier.GetComponentInChildren<Light>();
            lamp.intensity = 5.2f;
            lamp.range = 8.5f;
            lamp.gameObject.AddComponent<LanternFlicker>();

            float Jitter(float span) => ((float)rng.NextDouble() * 2f - 1f) * span;
        }
    }
}
