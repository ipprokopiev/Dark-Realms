using System;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private const string Root = "Assets/_Game";
        private const string Materials = Root + "/Art/Materials";
        private const string Settings = Root + "/ScriptableObjects";
        private const string SceneFolder = Root + "/Scenes/Act01";
        public const string ScenePath = SceneFolder + "/RavenwatchOutskirts.unity";
        private const int GroundLayer = 8;
        private const int EnemyLayer = 9;
        private const int LootLayer = 10;
        private const int SiteLayer = 11;
        private const int CombatObstacles = (1 << GroundLayer) | 1;

        [MenuItem("Dark Realms/Create Ravenwatch Prototype")]
        private static void RebuildFromMenu()
        {
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Rebuild Ravenwatch?",
                    "This regenerates the prototype scene and replaces scene edits.", "Rebuild", "Cancel"))
                return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Generate();
        }

        public static void Generate()
        {
            Directory.CreateDirectory(Materials);
            Directory.CreateDirectory(Settings);
            Directory.CreateDirectory(SceneFolder);
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            var layers = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            layers.FindProperty("layers").GetArrayElementAtIndex(GroundLayer).stringValue = "Walkable Ground";
            layers.FindProperty("layers").GetArrayElementAtIndex(EnemyLayer).stringValue = "Combat Target";
            layers.FindProperty("layers").GetArrayElementAtIndex(LootLayer).stringValue = "Ground Loot";
            layers.FindProperty("layers").GetArrayElementAtIndex(SiteLayer).stringValue = "World Interaction";
            layers.ApplyModifiedPropertiesWithoutUndo();
            ConfigureEnvironment();

            var builder = new RavenwatchEnvironment(MaterialAt, Primitive);
            var environment = new GameObject("Ravenwatch | Outskirts");
            var target = builder.Build(environment.transform, GroundLayer);

            var player = CreatePlayer();
            CreateGameplay(player, target);
            ExpandActOneTerrain();
            DressCamp(GameObject.Find("/Ravenwatch Camp").transform);
            DressActOneRegions();
            DetailActOneLandmarks();
            DetailActOneEntrances();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        internal static void BakeSurface(GameObject root, string name)
        {
            var nav = root.GetComponent<NavMeshSurface>();
            if (!nav)
                nav = root.AddComponent<NavMeshSurface>();
            nav.collectObjects = CollectObjects.Children;
            nav.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            nav.layerMask = CombatObstacles;
            nav.BuildNavMesh();
            string meshPath = SceneFolder + "/" + name + ".asset";
            var previousMesh = AssetDatabase.LoadAssetAtPath<NavMeshData>(meshPath);
            if (previousMesh)
            {
                EditorUtility.CopySerialized(nav.navMeshData, previousMesh);
                nav.RemoveData();
                UnityEngine.Object.DestroyImmediate(nav.navMeshData);
                nav.navMeshData = previousMesh;
                nav.AddData();
            }
            else
                AssetDatabase.CreateAsset(nav.navMeshData, meshPath);
        }

        public static void BuildWindows()
        {
            string releaseDirectory = Environment.GetEnvironmentVariable("DARK_REALMS_WINDOWS_OUTPUT");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = string.IsNullOrEmpty(releaseDirectory) ? "Builds/Windows/Dark Realms.exe" :
                    Path.Combine(releaseDirectory, "Dark Realms.exe"),
                target = BuildTarget.StandaloneWindows64
            };
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            var summary = BuildPipeline.BuildPlayer(options).summary;
            if (summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Windows build failed: {summary.result}");
            const string fontLicense = "Inter-LICENSE.txt";
            File.Copy(Root + "/UI/Fonts/" + fontLicense,
                Path.Combine(Path.GetDirectoryName(summary.outputPath), fontLicense), true);
            ExportBalanceDefaults(Path.GetDirectoryName(summary.outputPath));
            Debug.Log($"Windows build ready: {summary.outputPath}");
        }

        private static void ConfigureEnvironment()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Html("#889ba8");
            RenderSettings.ambientEquatorColor = Html("#454c59");
            RenderSettings.ambientGroundColor = Html("#292c2c");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Html("#34414c");
            RenderSettings.fogStartDistance = 21f;
            RenderSettings.fogEndDistance = 53f;

            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = Html("#b5c8f3");
            moon.intensity = 1.65f;
            moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(43f, -33f, 0f);
        }

        private static PlayerMotor CreatePlayer()
        {
            var actor = new GameObject("Veilmarked | Ironborn");
            actor.transform.SetPositionAndRotation(new Vector3(0f, .05f, -11.9f), Quaternion.Euler(0, -27, 0));
            var agent = actor.AddComponent<NavMeshAgent>();
            agent.enabled = false;
            agent.radius = .48f;
            agent.height = 1.9f;
            var motor = actor.AddComponent<PlayerMotor>();
            motor.Configure(LoadOrCreate<MovementSettings>(Settings + "/Ironborn Movement.asset"));

            actor.AddComponent<LocomotionPose>();
            actor.AddComponent<HeroProgression>().Configure(LoadOrCreate<ProgressionRules>(Settings + "/Ironborn Progression.asset"));
            actor.AddComponent<HeroInventory>();
            actor.AddComponent<GearAppearance>();
            BuildHeroVisual(actor, agent);
            return motor;
        }

        private static void CreateGameplay(PlayerMotor player, Transform target)
        {
            Vector3 offset = new(-13f, 19.3f, -13f);
            Quaternion tilt = Quaternion.LookRotation(-offset);
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.SetPositionAndRotation(player.transform.position + offset, tilt);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 10f;
            camera.backgroundColor = Html("#25313b");
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.farClipPlane = 110f;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<CinemachineBrain>();

            var rig = new GameObject("Isometric Camera");
            rig.transform.SetPositionAndRotation(cameraObject.transform.position, tilt);
            var virtualCamera = rig.AddComponent<CinemachineCamera>();
            virtualCamera.Follow = player.transform;
            var lens = virtualCamera.Lens;
            lens.OrthographicSize = camera.orthographicSize;
            lens.FarClipPlane = camera.farClipPlane;
            virtualCamera.Lens = lens;
            var follow = rig.AddComponent<CinemachineFollow>();
            follow.FollowOffset = offset;
            follow.TrackerSettings.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
            follow.TrackerSettings.PositionDamping = new Vector3(.35f, .35f, .35f);

            var marker = new GameObject("Click Destination");
            Ring("Destination Ring", marker.transform, Vector3.zero, .45f, .037f,
                MaterialAt("Destination Gold", "#d9b477", "#d9b477"), 30);
            marker.SetActive(false);
            var gameplay = new GameObject("Exploration");
            var encounter = CreateCombat(player, gameplay.transform);
            var zones = CreateZones(player, encounter);
            var expedition = CreateExpeditions(player, encounter, zones.Camp.parent);
            encounter.SetAdditional(zones.Guards.Append(zones.Queen)
                .Concat(expedition.Routes.SelectMany(branch => branch.Patrol.Concat(branch.Guards))).ToArray());
            var loot = CreateLoot(player, encounter, zones.Guards, zones.Queen, expedition.Routes, gameplay.transform, out var catalog,
                out var royalReward);
            var route = gameplay.AddComponent<WatchstoneRoute>();
            route.Configure(player, target);
            var world = gameplay.AddComponent<WorldJourney>();
            world.Configure(player, virtualCamera, zones.Camp, zones.Road, zones.Crypt, zones.Return,
                route, encounter, loot, zones.Dungeon, LoadOrCreate<RavenwatchQuest>(Settings + "/Ravenwatch Quest.asset"),
                catalog, zones.Sites.Concat(expedition.Sites).ToArray(), zones.Throne, zones.Queen, zones.Testimony, zones.Chest, royalReward);
            world.ConfigureExpeditions(expedition.Routes);
            RegisterHuntingBow(world);
            BuildSareth(world, encounter, loot, player);
            BuildKingsTomb(world, encounter, loot, player);
            BuildSarethFinale(world, encounter, loot, player);

            var hud = new GameObject("Exploration HUD");
            var uiInput = new GameObject("Interface Input");
            uiInput.AddComponent<EventSystem>();
            uiInput.AddComponent<InputSystemUIInputModule>();
            var panel = LoadOrCreate<PanelSettings>(Settings + "/Exploration Panel.asset");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1440, 900);
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Root + "/UI/Exploration.tss");
            EditorUtility.SetDirty(panel);
            var document = hud.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Root + "/UI/Exploration.uxml");
            var sheet = hud.AddComponent<CharacterSheet>();
            sheet.Configure(player.gameObject, loot, world);
            var navigation = gameplay.AddComponent<ClickNavigation>();
            navigation.Configure(player, camera, virtualCamera, marker, 1 << GroundLayer,
                CombatObstacles | (1 << EnemyLayer), sheet, loot, 1 << LootLayer, world, 1 << SiteLayer);
            hud.AddComponent<ExplorationHud>().Configure(route, player.GetComponent<PlayerCombat>(), encounter, loot, navigation);
            hud.AddComponent<WorldHud>().Configure(world, player, navigation);
            var score = new GameObject("Forgotten Lands Score").AddComponent<ActScore>();
            score.Configure(world);
        }

        internal static void Ring(string name, Transform parent, Vector3 position, float radius, float width,
            Material material, int count)
        {
            Transform group = Group(name, parent, position);
            var line = group.gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.alignment = LineAlignment.TransformZ;
            group.localRotation = Quaternion.Euler(90f, 0f, 0f);
            line.loop = true;
            line.widthMultiplier = width;
            line.sharedMaterial = material;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.positionCount = count;
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2f * Mathf.PI / count;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * radius);
            }
        }

        internal static Transform Group(string name, Transform parent, Vector3 position)
        {
            var item = new GameObject(name).transform;
            item.SetParent(parent, false);
            item.localPosition = position;
            return item;
        }

        private static GameObject Part(string name, Transform parent, Vector3 position, Vector3 size,
            Material material, PrimitiveType shape = PrimitiveType.Cube) =>
            Primitive(name, parent, position, size, material, shape, false);

        private static GameObject Primitive(string name, Transform parent, Vector3 position, Vector3 size,
            Material material, PrimitiveType shape, bool solid)
        {
            var item = GameObject.CreatePrimitive(shape);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = size;
            item.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!solid)
                UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());
            return item;
        }

        private static Material MaterialAt(string name, string color, string emission)
        {
            string path = Materials + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
                return material;
            var shader = Shader.Find(emission == null ? "Universal Render Pipeline/Lit" : "Universal Render Pipeline/Unlit");
            material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", Html(emission ?? color));
            if (emission == null)
                material.SetFloat("_Smoothness", .14f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Material MaterialAt(string name, string color) => MaterialAt(name, color, null);

        internal static Color Html(string value)
        {
            ColorUtility.TryParseHtmlString(value, out var color);
            return color;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset)
                return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
