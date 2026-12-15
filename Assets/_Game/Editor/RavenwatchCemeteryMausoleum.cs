using UnityEditor;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private static void WeatherMausoleumAndLanes()
        {
            var cemetery = GameObject.Find("/Forsaken Cemetery").transform;
            var stone = MaterialAt("Cemetery Weathered Ashlar", "#68675a");
            var moss = MaterialAt("Cemetery Moss on Masonry", "#495139");
            var districts = cemetery.Find("Cemetery districts");
            foreach (Transform child in districts)
                if (child.name == "Cemetery lane")
                    child.gameObject.SetActive(false);
            foreach (var renderer in districts.GetComponentsInChildren<MeshRenderer>())
            {
                if (renderer.name is "Carved gravestone" or "Broken carved lid")
                    renderer.sharedMaterial = stone;
                else if (renderer.name == "Grave base")
                    renderer.sharedMaterial = moss;
            }
            if (cemetery.Find("Weathered lanes and mausoleum"))
                return;
            var art = Group("Weathered lanes and mausoleum", cemetery, Vector3.zero);
            var timber = MaterialAt("Cemetery Blackened Timber", "#3b3329");
            var grass = MaterialAt("Chapel Green Sedge", "#485331");
            var dry = MaterialAt("Chapel Dry Grass", "#7c7751");
            var wet = MaterialAt("Cemetery Worn Dirt Road", "#6a5942");
            var mud = MaterialAt("Chapel Mud and Grit", "#6a5942");
            var light = MaterialAt("Chapel Live Embers", "#f98b37", "#f98b37");
            var iron = HeroMetal("Chapel Brazier Iron", "#463e31", .38f);
            Surface(wet, "Cemetery lane grit", false, 1);
            wet.SetColor("_BaseColor", Html("#777366"));
            EditorUtility.SetDirty(wet);
            var random = new System.Random(4427);
            var winding = cemetery.Find("Expanded winding avenues");
            foreach (Transform road in winding)
            {
                if (road.name != "Curved cemetery paving")
                    continue;
                var mesh = road.GetComponent<MeshFilter>().sharedMesh;
                var vertices = mesh.vertices;
                var uv = new Vector2[vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                    uv[i] = new Vector2(vertices[i].x, vertices[i].z) * .28f;
                mesh.uv = uv;
                EditorUtility.SetDirty(mesh);
                road.GetComponent<MeshRenderer>().sharedMaterial = wet;
            }

            var hall = cemetery.Find("Cemetery districts/North mausoleum");
            foreach (Transform piece in hall)
            {
                if (piece.name is "Mausoleum side wall" or "Entry pier" or "Mausoleum architrave" or "Memorial sarcophagus")
                    piece.GetComponent<MeshRenderer>().sharedMaterial = stone;
                if (piece.name == "Masonry cap")
                    piece.GetComponent<MeshRenderer>().sharedMaterial = moss;
            }
            var approach = Group("Mausoleum broken forecourt", art, new Vector3(0, 0, 29));
            for (int row = 0; row < 17; row++)
            {
                float z = -7.3f + row * .49f;
                float offset = .58f * Mathf.Sin(row * .25f);
                Part("Muddy mausoleum tread", approach, new Vector3(offset, .068f, z),
                    new Vector3(3.75f + Jitter(.45f), .04f, .83f), mud, PrimitiveType.Sphere);
                for (int column = -3; column <= 3; column++)
                    if (random.NextDouble() > .19)
                        Cobble(approach, new Vector3(offset + column * .5f, .113f, z), row * 7 + column);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int course = 0; course < 3; course++)
                for (int block = 0; block < 7; block++)
                {
                    if ((block + course * 3) % 8 == 0)
                        continue;
                    Part("Exposed mausoleum ashlar", approach, new Vector3(side * 3.64f, .28f + course * .49f, -2.6f + block * .76f),
                        new Vector3(.43f, .36f + Jitter(.05f), .73f + Jitter(.1f)), (block + course) % 4 == 0 ? moss : stone)
                        .transform.localRotation = Quaternion.Euler(0, Jitter(4), Jitter(5));
                }
                for (int i = 0; i < 13; i++)
                    Debris(approach, new Vector3(side * (2.65f + (float)random.NextDouble() * 2.9f), 0,
                        -7.2f + (float)random.NextDouble() * 8.5f));
                var start = new Vector3(side * 4.65f, .12f, -3.2f);
                CreatureRod("Fallen mausoleum brace", approach, start, start + new Vector3(side * 1.15f, -.04f, 1.4f),
                    .15f, timber);
            }
            var brazier = Group("Mausoleum vigil brazier", approach, new Vector3(2.56f, 0, -4.25f));
            Part("Mossy lantern plinth", brazier, new Vector3(0, .14f, 0), new Vector3(.66f, .28f, .66f), moss);
            Part("Brazier stem", brazier, new Vector3(0, .54f, 0), new Vector3(.19f, .40f, .19f), iron, PrimitiveType.Cylinder);
            Part("Brazier bowl", brazier, new Vector3(0, .96f, 0), new Vector3(.58f, .11f, .58f), iron, PrimitiveType.Cylinder);
            Part("Vigil coal bed", brazier, new Vector3(0, 1.05f, 0), new Vector3(.42f, .09f, .42f), light, PrimitiveType.Sphere);
            AddDecorativePointLight(brazier, new Vector3(0, 1.27f, -.12f), "#ff9960");
            var lamp = brazier.GetComponentInChildren<Light>();
            lamp.intensity = 4.7f;
            lamp.range = 8.5f;
            lamp.gameObject.AddComponent<LanternFlicker>();

            var lanes = Group("Weathered grave alleys", art, Vector3.zero);
            for (int lane = 0; lane < CemeteryLanes.Count; lane++)
            for (int step = 2; step < 32; step += 2)
            {
                float t = step / 32f;
                var point = CemeteryLanes.Point(lane, t);
                var heading = (CemeteryLanes.Point(lane, t + .012f) - point).normalized;
                var normal = new Vector2(-heading.y, heading.x);
                for (int column = -1; column <= 1; column++)
                {
                    var center = point + normal * (column * .53f + Jitter(.21f)) + heading * Jitter(.63f);
                    Cobble(lanes, new Vector3(center.x, .078f, center.y), lane + step + column);
                }
                var shoulder = point + normal * (2.2f * (step % 4 == 0 ? 1f : -1f));
                Debris(lanes, new Vector3(shoulder.x, 0, shoulder.y));
            }

            foreach (float side in new[] { -1f, 1f })
            foreach (float z in new[] { -10f, 16f })
            {
                for (int step = 0; step < 25; step++)
                {
                    float x = side * (17.1f + step * .50f);
                    float bend = .46f * Mathf.Sin(step * .25f + z);
                    Part("Muddy grave alley", lanes, new Vector3(x, .07f, z + bend),
                        new Vector3(.82f, .045f, 2.17f), mud, PrimitiveType.Sphere);
                    for (int row = -2; row <= 2; row++)
                        if (random.NextDouble() > .24)
                            Cobble(lanes, new Vector3(x, .105f, z + bend + row * .44f), step + row);
                    if (step % 2 == 0)
                        Debris(lanes, new Vector3(x + Jitter(.31f), 0, z + bend + (step % 4 == 0 ? 1.46f : -1.51f)));
                }
            }

            void Cobble(Transform root, Vector3 point, int serial)
            {
                var paver = Part("Uneven moss-worn paver", root, point + new Vector3(Jitter(.09f), Jitter(.009f), Jitter(.09f)),
                    new Vector3(.42f + Jitter(.09f), .051f + Jitter(.014f), .42f + Jitter(.09f)), serial % 5 == 0 ? moss : stone);
                paver.transform.localRotation = Quaternion.Euler(Jitter(8), Jitter(22), Jitter(7));
            }

            void Debris(Transform root, Vector3 point)
            {
                var chip = Part("Mossy rubble", root, point + Vector3.up * .092f,
                    new Vector3(.37f + Jitter(.11f), .18f + Jitter(.04f), .28f + Jitter(.08f)), moss);
                chip.transform.localRotation = Quaternion.Euler(Jitter(20), random.Next(360), Jitter(21));
                for (int blade = 0; blade < 5; blade++)
                {
                    var start = point + new Vector3((blade - 2) * .08f, .012f, Jitter(.13f));
                    CreatureRod("Grass in stonework", root, start,
                        start + new Vector3((blade - 2) * .081f, .27f + Jitter(.17f), Jitter(.21f)),
                        .019f, blade % 3 == 0 ? dry : grass);
                }
            }

            float Jitter(float span) => ((float)random.NextDouble() * 2f - 1f) * span;
        }
    }
}
