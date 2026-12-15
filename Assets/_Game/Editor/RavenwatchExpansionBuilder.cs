using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        public static void ExpandActOneMaps()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            ExpandActOneTerrain();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.InvalidOperationException("The expanded Act I terrain could not be saved.");
        }

        private static void ExpandActOneTerrain()
        {
            Expand(WorldArea.Outskirts, "Ravenwatch | Outskirts", "Terrain/Walkable glade", "Ravenwatch Navigation",
                "Paving Mortar");
            Expand(WorldArea.Camp, "Ravenwatch Camp", "Camp clearing", "Camp Navigation",
                "Camp Stone");
            Expand(WorldArea.Cemetery, "Forsaken Cemetery", "Territory floor", "Forsaken Cemetery Navigation",
                "Forsaken Cemetery Paving");
            ExpandCemeteryDistricts();
            Expand(WorldArea.Hollowbrook, "Hollowbrook Village", "Territory floor", "Hollowbrook Village Navigation",
                "Hollowbrook Village Paving");
            Expand(WorldArea.Throne, "Royal Catacombs", "Hall foundation", "Royal Catacombs Navigation",
                "Royal Ashlar");
        }

        private static void Expand(WorldArea area, string rootName, string groundName, string navigation,
            string pavingName)
        {
            var root = GameObject.Find("/" + rootName).transform;
            if (root.Find("Outer routes"))
                return;
            var surface = root.Find(groundName);
            Vector2 size = WorldAreaSize.Ground(area);
            surface.localScale = new Vector3(size.x, surface.localScale.y, size.y);
            surface.localPosition += Vector3.forward * WorldAreaSize.GroundOffsetZ(area);

            var routes = Group("Outer routes", root, Vector3.zero);
            var paving = AssetDatabase.LoadAssetAtPath<Material>(Materials + "/" + pavingName + ".mat");
            float pathHeight = surface.localPosition.y + surface.localScale.y * .5f + .012f;
            var (sidePath, northPath, southPath) = area == WorldArea.Cemetery
                ? (17f, 21f, 14.5f) : WorldAreaSize.OuterPaths(area);
            const float width = WorldAreaSize.OuterPathWidth;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = sidePath * side;
                Path("Outer trail", x, (northPath - southPath) * .5f, width, northPath + southPath + width);
                for (int step = 0; step < 3; step++)
                {
                    float z = Mathf.Lerp(-southPath, northPath, (step + .5f) / 3f);
                    Path("Wayside clearing", x, z, width + 2f, 4f);
                }
            }
            Path("North crossing", 0f, northPath, sidePath * 2f + width, width);
            Path("South crossing", 0f, -southPath, sidePath * 2f + width, width);
            BakeSurface(root.gameObject, navigation);

            void Path(string label, float x, float z, float w, float depth) =>
                Part(label, routes, new Vector3(x, pathHeight, z), new Vector3(w, .024f, depth), paving);
        }
    }
}
