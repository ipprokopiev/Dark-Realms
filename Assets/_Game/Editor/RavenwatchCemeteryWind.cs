using UnityEditor;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private static void WindCemeteryLanes()
        {
            var cemetery = GameObject.Find("/Forsaken Cemetery").transform;
            cemetery.position = new Vector3(-165f, 0, 0);
            if (cemetery.Find("Expanded winding avenues"))
                return;
            var oldLanes = cemetery.Find("Winding avenues");
            if (oldLanes)
                UnityEngine.Object.DestroyImmediate(oldLanes.gameObject);
            foreach (Transform child in cemetery)
                if (child.name == "Road flagstones")
                    child.gameObject.SetActive(false);
            var ground = cemetery.Find("Territory floor");
            var area = WorldAreaSize.Ground(WorldArea.Cemetery);
            ground.localScale = new Vector3(area.x, ground.localScale.y, area.y);
            var grounds = cemetery.Find("Cemetery districts");
            // Replace the straight outer loop and central extensions, keeping the links between burial plots.
            foreach (Transform child in grounds)
                if (child.name == "Cemetery lane" &&
                    (child.localScale.z > 13f || child.localScale.x > 50f || Mathf.Abs(child.localPosition.x) < .1f))
                    child.gameObject.SetActive(false);
            cemetery.Find("Outer routes").gameObject.SetActive(false);

            var lanes = Group("Expanded winding avenues", cemetery, Vector3.zero);
            var paving = AssetDatabase.LoadAssetAtPath<Material>(Materials + "/Forsaken Cemetery Paving.mat");
            var stones = MaterialAt("Valenor Weathered Stone", "#474e53");
            var wood = MaterialAt("Camp Wood", "#574135");
            for (int lane = 0; lane < CemeteryLanes.Count; lane++)
            {
                int segments = CemeteryLanes.Segments;
                var vertices = new Vector3[(segments + 1) * 2];
                var triangles = new int[segments * 6];
                for (int step = 0; step <= segments; step++)
                {
                    float t = (float)step / segments;
                    var point = CemeteryLanes.Point(lane, t);
                    var heading = CemeteryLanes.Point(lane, Mathf.Min(1, t + .01f)) -
                        CemeteryLanes.Point(lane, Mathf.Max(0, t - .01f));
                    var normal = new Vector2(-heading.y, heading.x).normalized;
                    var left = point + normal * CemeteryLanes.Width(lane, t) * .5f;
                    var right = point - normal * CemeteryLanes.Width(lane, t) * .5f;
                    int index = step * 2;
                    vertices[index] = new Vector3(left.x, .052f, left.y);
                    vertices[index + 1] = new Vector3(right.x, .052f, right.y);
                    if (step == segments)
                        continue;
                    int triangle = step * 6;
                    triangles[triangle] = index;
                    triangles[triangle + 1] = index + 2;
                    triangles[triangle + 2] = index + 1;
                    triangles[triangle + 3] = index + 1;
                    triangles[triangle + 4] = index + 2;
                    triangles[triangle + 5] = index + 3;
                    if (step % 3 == 1)
                        Part("Sunken edging stone", lanes, new Vector3(left.x, .10f, left.y),
                            new Vector3(.35f, .18f, .54f), stones).transform.localRotation =
                            Quaternion.Euler(0, Mathf.Atan2(heading.x, heading.y) * Mathf.Rad2Deg, 0);
                }
                var mesh = SaveCemeteryMesh("Cemetery winding lane " + lane, vertices, triangles);
                MeshPart("Curved cemetery paving", lanes, Vector3.zero, Vector3.one, mesh, paving);
            }

            var bannerMesh = BuildCemeteryBanner();
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Art/Cemetery Banner.shader");
            foreach (var (position, angle, color) in new[]
            {
                (new Vector3(-3.3f, 0, -22), 14f, "#805243"),
                (new Vector3(-25f, 0, -5), 28f, "#507074"),
                (new Vector3(27f, 0, 9), -31f, "#72534e"),
                (new Vector3(3.2f, 0, 24), 8f, "#805243"),
                (new Vector3(-24f, 0, 32), 47f, "#507074")
            })
            {
                var post = Group("Old cemetery standard", lanes, position);
                post.localRotation = Quaternion.Euler(0, angle, -3f);
                Part("Stone pole socket", post, Vector3.up * .15f, new Vector3(.58f, .29f, .58f), stones);
                Part("Weathered pole", post, Vector3.up * 1.65f, new Vector3(.115f, 1.65f, .115f), wood, PrimitiveType.Cylinder);
                Part("Banner crosspiece", post, new Vector3(.53f, 3.12f, 0), new Vector3(1.13f, .075f, .093f), wood);
                Part("Pole finial", post, Vector3.up * 3.31f, Vector3.one * .19f, stones, PrimitiveType.Sphere);
                string path = Materials + "/Cemetery cloth " + color.Substring(1) + ".mat";
                var cloth = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!cloth)
                {
                    cloth = new Material(shader);
                    cloth.SetColor("_ClothColor", Html(color));
                    AssetDatabase.CreateAsset(cloth, path);
                }
                MeshPart("Windblown torn cloth", post, new Vector3(.07f, 3.08f, 0), Vector3.one, bannerMesh, cloth);
            }
        }

        private static Mesh BuildCemeteryBanner()
        {
            const int columns = 10, rows = 14;
            var vertices = new Vector3[(columns + 1) * (rows + 1)];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[columns * rows * 6];
            int triangle = 0;
            for (int y = 0; y <= rows; y++)
            for (int x = 0; x <= columns; x++)
            {
                float u = (float)x / columns, v = (float)y / rows;
                int index = y * (columns + 1) + x;
                float torn = .22f * Mathf.Abs(Mathf.Sin(x * 1.78f)) + (x == 7 ? .3f : 0f);
                vertices[index] = new Vector3(u * .94f, -v * (1.59f - torn), 0);
                uv[index] = new Vector2(u, v);
                if (x == columns || y == rows)
                    continue;
                triangles[triangle++] = index;
                triangles[triangle++] = index + 1;
                triangles[triangle++] = index + columns + 1;
                triangles[triangle++] = index + 1;
                triangles[triangle++] = index + columns + 2;
                triangles[triangle++] = index + columns + 1;
            }
            return SaveCemeteryMesh("Torn cemetery banner", vertices, triangles, uv);
        }

        private static Mesh SaveCemeteryMesh(string name, Vector3[] vertices, int[] triangles, Vector2[] uv = null)
        {
            string path = SceneFolder + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                mesh = new Mesh { name = name };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            if (uv != null)
                mesh.uv = uv;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (uv != null)
            {
                var bounds = mesh.bounds;
                bounds.Expand(.8f);
                mesh.bounds = bounds;
            }
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
