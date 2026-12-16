using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DarkRealms
{
    // One static grass mesh per zone. The original ground and navigation stay in place.
    public sealed class OutdoorDetails : MonoBehaviour
    {
        private Mesh grass;
        private readonly List<Mesh> forestMeshes = new();
        private Material blades, earth;
        private Texture2D soil;

        internal static void Dress(Transform root, bool camp)
        {
            if (root.GetComponent<OutdoorDetails>())
                return;
            var floor = root.Find(camp ? "Camp clearing" : "Territory floor");
            if (!floor || !floor.TryGetComponent<MeshRenderer>(out var surface) || !surface.sharedMaterial)
                return;
            var details = root.gameObject.AddComponent<OutdoorDetails>();
            details.Plant(surface.sharedMaterial, camp);
            if (camp)
                details.DressCamp(surface);
        }

        private void DressCamp(MeshRenderer surface)
        {
            var fire = transform.Find("Campfire");
            if (fire && fire.TryGetComponent<Light>(out var glow) && !Application.isMobilePlatform &&
                SystemInfo.supportsShadows && QualitySettings.shadows != ShadowQuality.Disable)
            {
                glow.shadows = LightShadows.Soft;
                glow.shadowStrength = .56f;
                glow.shadowNearPlane = .15f;
            }

            TextureGround(surface, false);
        }

        internal static void DressForest(Transform root)
        {
            if (root.GetComponent<OutdoorDetails>())
                return;
            var forest = root.Find("Forest and shale");
            if (!forest)
                return;
            var details = root.gameObject.AddComponent<OutdoorDetails>();
            var ground = root.Find("Terrain/Walkable glade");
            if (ground && ground.TryGetComponent<MeshRenderer>(out var surface) && surface.sharedMaterial)
                details.TextureGround(surface, true);

            for (int i = 0; i < 4; i++)
                details.forestMeshes.Add(BuildCrown(137 + i));
            details.forestMeshes.Add(BuildShale());
            int tier = 0;
            foreach (var filter in forest.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.name == "Needles" && filter.transform.parent.name == "Blackwood pine")
                    filter.sharedMesh = details.forestMeshes[tier++ % 4];
                else if (filter.name == "Ground cover")
                    filter.sharedMesh = details.forestMeshes[4];
            }
        }

        // Every face gets its own normal to match the angular masonry and terrain.
        private static Mesh Facets(string label, List<Vector3> points)
        {
            var indices = new int[points.Count];
            for (int i = 0; i < indices.Length; i++)
                indices[i] = i;
            var mesh = new Mesh { name = label };
            mesh.SetVertices(points);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static Mesh BuildCrown(int seed)
        {
            var random = new System.Random(seed);
            float Roll() => (float)random.NextDouble();
            var points = new List<Vector3>();
            // Two overlapping skirts per original tier, with drooping branch tips.
            for (int layer = 0; layer < 2; layer++)
            {
                int count = layer == 0 ? 20 : 14;
                float phase = Roll() * Mathf.PI;
                float baseY = layer * .32f;
                var top = new Vector3(.045f * (Roll() - .5f), layer == 0 ? .75f : 1f, 0);
                var hub = Vector3.up * (baseY + .08f);
                var rim = new Vector3[count];
                for (int i = 0; i < count; i++)
                {
                    bool tip = i % 2 == 0;
                    float a = phase + 2f * Mathf.PI * (i + .23f * Roll()) / count;
                    float radius = (tip ? .44f : .28f) * (1f - .29f * layer) * (.93f + .27f * Roll());
                    rim[i] = new Vector3(radius * Mathf.Cos(a), baseY + (tip ? -.07f : .04f) +
                        Roll() * .075f, radius * Mathf.Sin(a));
                }
                for (int i = 0; i < count; i++)
                {
                    var a = rim[i];
                    var b = rim[(i + 1) % count];
                    points.Add(a); points.Add(top); points.Add(b);
                    points.Add(a); points.Add(b); points.Add(hub);
                }
            }
            return Facets("Blackwood boughs " + seed, points);
        }

        private static Mesh BuildShale()
        {
            var points = new List<Vector3>();
            var peak = new Vector3(.12f, .52f, -.07f);
            var bottom = Vector3.down * .47f;
            Vector3 Edge(int i)
            {
                float a = i * Mathf.PI * .25f;
                float radius = i % 2 == 0 ? .55f : .46f;
                return new Vector3(radius * Mathf.Cos(a), .08f * (i % 3), radius * Mathf.Sin(a));
            }
            for (int i = 0; i < 8; i++)
            {
                var a = Edge(i);
                var b = Edge((i + 1) % 8);
                points.Add(a); points.Add(peak); points.Add(b);
                points.Add(a); points.Add(b); points.Add(bottom);
            }
            return Facets("Fractured shale", points);
        }

        private void TextureGround(MeshRenderer surface, bool forest)
        {
            var source = surface.sharedMaterial;
            if (!source.HasProperty("_BaseMap") || source.GetTexture("_BaseMap"))
                return;
            const int size = 128;
            soil = new Texture2D(size, size, TextureFormat.RGB24, true)
            {
                name = forest ? "Blackwood moss" : "Ravenwatch loam",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            var pixels = new Color32[size * size];
            var random = new System.Random(5381);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float patch = Noise(u, v, 4) * .68f + Noise(u, v, 17) * .32f;
                var color = Color.Lerp(new Color(.83f, .67f, .55f), new Color(.62f, .88f, .63f),
                    Mathf.SmoothStep(0f, 1f, (patch - .31f) / .38f));
                if (forest)
                    color = Color.Lerp(new Color(.65f, .61f, .53f), new Color(.78f, .96f, .63f),
                        Mathf.SmoothStep(0f, 1f, (patch - .34f) / .32f));
                pixels[y * size + x] = color * (.86f + .27f * (float)random.NextDouble());
            }
            soil.SetPixels32(pixels);
            soil.Apply(true, true);
            earth = new Material(source);
            earth.SetTexture("_BaseMap", soil);
            var span = surface.transform.lossyScale;
            earth.SetTextureScale("_BaseMap", new Vector2(Mathf.Abs(span.x), Mathf.Abs(span.z)) / 5f);
            if (earth.HasProperty("_BaseColor"))
            {
                var tint = earth.GetColor("_BaseColor");
                earth.SetColor("_BaseColor", tint * new Color(1.38f, 1.28f, 1.52f, 1f));
            }
            surface.sharedMaterial = earth;
        }

        // Crossfade translated samples so both edges of the soil tile meet.
        private static float Noise(float u, float v, float scale)
        {
            float x = 31f + u * scale, y = 43f + v * scale;
            float a = Mathf.SmoothStep(0, 1, u), b = Mathf.SmoothStep(0, 1, v);
            return Mathf.Lerp(
                Mathf.Lerp(Mathf.PerlinNoise(x, y), Mathf.PerlinNoise(x - scale, y), a),
                Mathf.Lerp(Mathf.PerlinNoise(x, y - scale), Mathf.PerlinNoise(x - scale, y - scale), a), b);
        }

        private void Plant(Material source, bool camp)
        {
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            var random = new System.Random(camp ? 631 : 907);
            float Roll() => (float)random.NextDouble();
            foreach (var anchor in GetComponentsInChildren<Transform>(true))
            {
                if (camp ? anchor.name != "Palisade" :
                    anchor.name != "Grave base" && anchor.name != "Bare cemetery yew")
                    continue;
                var center = transform.InverseTransformPoint(anchor.position);
                center.y = -.015f;
                for (int clump = 0; clump < 5; clump++)
                {
                    float angle = Roll() * Mathf.PI * 2f;
                    var offset = camp
                        ? new Vector3(-Mathf.Sign(center.x) * (.27f + Roll() * .32f), 0, Roll() * .76f - .38f)
                        : new Vector3(.74f * Mathf.Cos(angle), 0, 1.06f * Mathf.Sin(angle));
                    for (int i = 0; i < 9; i++)
                    {
                        float turn = Roll() * Mathf.PI * 2f;
                        var lean = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                        var width = Vector3.Cross(Vector3.up, lean) * (.017f + .017f * Roll());
                        var foot = center + offset + lean * (.12f * Roll());
                        var tip = foot + Vector3.up * (.15f + Roll() * .26f) + lean * (.06f + Roll() * .15f);
                        int k = vertices.Count;
                        vertices.Add(foot - width);
                        vertices.Add(foot + width);
                        vertices.Add(tip);
                        // Separate back faces keep the lighting normals independent.
                        vertices.Add(tip);
                        vertices.Add(foot + width);
                        vertices.Add(foot - width);
                        for (int j = 0; j < 6; j++)
                            indices.Add(k + j);
                    }
                }
            }
            if (vertices.Count == 0)
                return;
            grass = new Mesh { name = "Windblown sedge" };
            if (vertices.Count > 65535)
                grass.indexFormat = IndexFormat.UInt32;
            grass.SetVertices(vertices);
            grass.SetTriangles(indices, 0);
            grass.RecalculateNormals();
            blades = new Material(source);
            if (blades.HasProperty("_BaseMap"))
                blades.SetTexture("_BaseMap", null);
            if (blades.HasProperty("_BaseColor"))
                blades.SetColor("_BaseColor", camp ? new Color(.35f, .42f, .23f) : new Color(.47f, .44f, .26f));
            var patch = new GameObject("Sedge beds");
            patch.transform.SetParent(transform, false);
            patch.AddComponent<MeshFilter>().sharedMesh = grass;
            var renderer = patch.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = blades;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void OnDestroy()
        {
            foreach (var mesh in forestMeshes)
                if (mesh) Destroy(mesh);
            if (grass) Destroy(grass);
            if (blades) Destroy(blades);
            if (earth) Destroy(earth);
            if (soil) Destroy(soil);
        }
    }
}
