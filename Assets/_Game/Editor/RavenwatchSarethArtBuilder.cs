using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private const string SarethDressName = "Sareth stonework and lighting";

        public static void PolishSarethArt()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            DressSarethFinale(GameObject.Find("/" + LabyrinthName).transform, GameObject.Find("/" + EmpireName).transform);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The Sareth art pass could not be saved.");
        }

        private static void DressSarethFinale(Transform labyrinth, Transform arena)
        {
            if (labyrinth.Find(SarethDressName))
                return;
            var jade = MaterialAt("Sareth Veined Jade", "#36545a");
            var black = MaterialAt("Sareth Polished Basalt", "#30303d");
            var silver = MaterialAt("Sareth Pale Limestone", "#797686");
            var bronze = MaterialAt("Sareth Aged Bronze", "#997043");
            var teal = MaterialAt("Sareth Cyan Crystal Facet", "#5fbebd", "#55b8c2");
            var violet = MaterialAt("Sareth Violet Crystal Facet", "#845ab4", "#865bc1");
            var pale = MaterialAt("Sareth Luminous Crystal Facet", "#bba5db", "#c5b8f5");
            var mazeArt = Group(SarethDressName, labyrinth, Vector3.zero);
            var arenaArt = Group(SarethDressName, arena, Vector3.zero);
            Pave(mazeArt, WorldArea.CrystalLabyrinth, new[] { black, jade, silver });
            Pave(arenaArt, WorldArea.BuriedEmpire, new[] { black, silver, bronze });

            var shardMesh = GetSarethShard();
            foreach (Transform area in new[] { labyrinth, arena })
            {
                bool imperial = area == arena;
                var art = imperial ? arenaArt : mazeArt;
                foreach (var renderer in area.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (renderer.name != "Faceted soul crystal")
                        continue;
                    renderer.GetComponent<MeshFilter>().sharedMesh = shardMesh;
                    renderer.sharedMaterials = new[] { imperial ? violet : teal, pale };
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int bay = 0; bay < 5; bay++)
                    {
                        float z = -15f + bay * 7.5f;
                        var pier = Group("Recessed wall pier", art, new Vector3(side * 15.75f, 0, z));
                        Part("Stepped plinth", pier, Vector3.up * .19f, new Vector3(1.05f, .34f, 1.4f), black);
                        Part("Fluted pier", pier, Vector3.up * 1.22f, new Vector3(.69f, 1.9f, .92f), imperial ? silver : jade);
                        Part("Pier capital", pier, Vector3.up * 2.25f, new Vector3(.91f, .22f, 1.2f), bronze);
                        Part("Gilded wall panel", pier, new Vector3(-side * .34f, 1.5f, 0), new Vector3(.045f, .77f, .32f), bronze);
                    }
                    for (int bay = 0; bay < 2; bay++)
                    {
                        float z = -10 + 20 * bay;
                        float x = side * (imperial ? 9f : 11f);
                        var cluster = Group("Crystalline outcrop", art, new Vector3(x, .07f, z));
                        for (int piece = 0; piece < 3; piece++)
                        {
                            var blade = Group("Crystal blade", cluster, new Vector3((piece - 1) * .32f, .55f + .2f * (piece % 2), 0));
                            blade.localRotation = Quaternion.Euler(piece * 9, piece * 38, (piece - 1) * 23);
                            blade.localScale = new Vector3(.53f, 1.35f + .5f * (piece % 2), .52f);
                            blade.gameObject.AddComponent<MeshFilter>().sharedMesh = shardMesh;
                            blade.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { imperial ? violet : teal, pale };
                        }
                        AddDecorativePointLight(cluster, new Vector3(0, 1.55f, 0), imperial ? "#aa83fa" : "#6ce9e7");
                    }
                }
            }

            var dais = Group("Imperial mosaic", arenaArt, new Vector3(0, .058f, 1.5f));
            Ring("Outer bronze rim", dais, Vector3.zero, 8.95f, .21f, bronze, 48);
            Ring("Inner silver rim", dais, Vector3.zero, 6.7f, .077f, silver, 48);
            for (int ray = 0; ray < 12; ray++)
            {
                float angle = ray * 30f;
                var spoke = Group("Sunburst panel", dais, Quaternion.Euler(0, angle, 0) * Vector3.forward * 7.8f);
                spoke.localRotation = Quaternion.Euler(0, angle, 0);
                Part("Imperial sunray", spoke, Vector3.zero, new Vector3(.14f, .016f, 1.42f), bronze);
                Part("Sunray diamond", spoke, new Vector3(0, 0, -.62f), new Vector3(.27f, .021f, .27f), silver)
                    .transform.localRotation = Quaternion.Euler(0, 45, 0);
            }

            var rig = arena.Find("The Devourer of Souls/Enemy Pose");
            var silhouette = Group("Devourer crown and carapace", rig, Vector3.zero);
            Part("Obsidian death mask", silhouette, new Vector3(0, 1.61f, .153f), new Vector3(.32f, .32f, .1f), black, PrimitiveType.Sphere);
            Part("Soul core", silhouette, new Vector3(0, 1.2f, .27f), new Vector3(.16f, .31f, .12f), pale, PrimitiveType.Sphere);
            for (int side = -1; side <= 1; side += 2)
            {
                Part("Violet gaze", silhouette, new Vector3(side * .075f, 1.64f, .205f), new Vector3(.069f, .035f, .031f), pale, PrimitiveType.Sphere);
                Part("Crown blade", silhouette, new Vector3(side * .145f, 1.88f, .025f), new Vector3(.09f, .38f, .11f), bronze)
                    .transform.localRotation = Quaternion.Euler(-18, 0, -side * 23);
                for (int plate = 0; plate < 3; plate++)
                {
                    var shell = Part("Layered obsidian carapace", silhouette,
                        new Vector3(side * (.31f + plate * .074f), 1.38f - plate * .065f, .015f),
                        new Vector3(.24f, .115f, .43f), plate == 0 ? bronze : black);
                    shell.transform.localRotation = Quaternion.Euler(12, 0, -side * 24);
                }
            }
        }

        private static void Pave(Transform root, WorldArea area, Material[] surfaces)
        {
            Vector2 size = WorldAreaSize.Ground(area);
            int columns = Mathf.CeilToInt(size.x / 2f);
            int rows = Mathf.CeilToInt(size.y / 2f);
            var vertices = new List<Vector3>(columns * rows * 4);
            var triangles = new[] { new List<int>(), new List<int>(), new List<int>() };
            const float edge = .025f;
            for (int z = 0; z < rows; z++)
            {
                for (int x = 0; x < columns; x++)
                {
                    float left = -size.x / 2 + x * 2;
                    float near = -size.y / 2 + z * 2;
                    float y = .019f + .001f * ((x + z) % 3);
                    int start = vertices.Count;
                    vertices.Add(new Vector3(left + edge, y, near + edge));
                    vertices.Add(new Vector3(left + edge, y, near + 2 - edge));
                    vertices.Add(new Vector3(left + 2 - edge, y, near + 2 - edge));
                    vertices.Add(new Vector3(left + 2 - edge, y, near + edge));
                    int accent = (x * 19 + z * 13 + x * z * 7) % 17;
                    int material = accent == 0 ? 2 : accent < 6 || x == 0 || x == columns - 1 ? 1 : 0;
                    triangles[material].AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                }
            }
            string path = SceneFolder + "/" + area + " Flagstones.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                mesh = new Mesh { name = area + " Flagstones", subMeshCount = surfaces.Length };
                mesh.SetVertices(vertices);
                for (int surface = 0; surface < triangles.Length; surface++)
                    mesh.SetTriangles(triangles[surface], surface);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, path);
            }
            var paving = Group("Flagstone mosaic", root, Vector3.zero);
            paving.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            paving.gameObject.AddComponent<MeshRenderer>().sharedMaterials = surfaces;
        }

        private static Mesh GetSarethShard()
        {
            string path = SceneFolder + "/Sareth Crystal Facets.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh)
                return mesh;
            var vertices = new List<Vector3>();
            var baseFaces = new List<int>();
            var glints = new List<int>();
            for (int side = 0; side < 6; side++)
            {
                Vector3 first = Rim(side);
                Vector3 second = Rim(side + 1);
                int start = vertices.Count;
                vertices.AddRange(new[] { Vector3.up * .69f, second, first, Vector3.down * .48f, first, second });
                (side % 3 == 1 ? glints : baseFaces).AddRange(new[] { start, start + 1, start + 2 });
                baseFaces.AddRange(new[] { start + 3, start + 4, start + 5 });
            }
            mesh = new Mesh { name = "Sareth Crystal Facets", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(baseFaces, 0);
            mesh.SetTriangles(glints, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;

            static Vector3 Rim(int side)
            {
                float angle = side * Mathf.PI / 3;
                return new Vector3(.52f * Mathf.Cos(angle), -.14f, .52f * Mathf.Sin(angle));
            }
        }

        private static void AddDecorativePointLight(Transform parent, Vector3 position, string color)
        {
            var light = Group("Local light spill", parent, position).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Html(color);
            light.range = 6.5f;
            light.intensity = 1.25f;
        }
    }
}
