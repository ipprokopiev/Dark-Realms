using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkRealms.Editor
{
    public sealed class CemeteryMapEditor : EditorWindow
    {
        private enum Mode { Move, Road, Wall, Tree, Grave }
        private const string CemeteryName = "Forsaken Cemetery";
        private const string EditLayerName = "Hand-placed cemetery details";
        private Mode mode;
        private Transform cemetery;
        private Transform moving;
        private Vector3 start, originalPosition;
        private readonly List<Vector3> roadStroke = new();
        private bool dragging;
        private int control;
        private double bakeAt;
        private bool bakeQueued;
        private string bakeStatus = "Navigation ready";

        [MenuItem("Dark Realms/Cemetery Map Editor")]
        private static void Open() => GetWindow<CemeteryMapEditor>("Cemetery Map");

        [InitializeOnLoadMethod]
        private static void OpenRequestedEditor()
        {
            const string request = "DarkRealms.Editor.CemeteryMapEditor.OpenCemeteryForEditing";
            if (!Application.isBatchMode && Environment.GetCommandLineArgs().Contains(request) &&
                !SessionState.GetBool(request, false))
                EditorApplication.delayCall += OpenCemeteryForEditing;
        }

        public static void OpenCemeteryForEditing()
        {
            SessionState.SetBool("DarkRealms.Editor.CemeteryMapEditor.OpenCemeteryForEditing", true);
            if (SceneManager.GetActiveScene().path != RavenwatchSceneBuilder.ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                EditorSceneManager.OpenScene(RavenwatchSceneBuilder.ScenePath);
            }
            var window = GetWindow<CemeteryMapEditor>("Cemetery Map");
            window.cemetery = FindCemetery();
            EditorApplication.delayCall += () =>
            {
                if (!window || !window.cemetery)
                    return;
                var ground = window.cemetery.Find("Territory floor").GetComponent<Renderer>();
                SceneView.lastActiveSceneView?.Frame(ground.bounds, false);
                window.Focus();
                Debug.Log("Cemetery Map Editor is open.");
            };
        }

        private void OnEnable()
        {
            SceneView.duringSceneGui += DrawScene;
            EditorApplication.update += UpdateBake;
            EditorApplication.playModeStateChanged += BeforePlay;
            Undo.postprocessModifications += OnModified;
            Undo.undoRedoPerformed += QueueBake;
        }

        private void OnDisable()
        {
            CancelDrag();
            if (bakeQueued && !EditorApplication.isPlayingOrWillChangePlaymode)
                Bake();
            SceneView.duringSceneGui -= DrawScene;
            EditorApplication.update -= UpdateBake;
            EditorApplication.playModeStateChanged -= BeforePlay;
            Undo.postprocessModifications -= OnModified;
            Undo.undoRedoPerformed -= QueueBake;
        }

        private void OnGUI()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox("Stop Play Mode to edit the cemetery.", MessageType.Info);
                return;
            }
            cemetery = FindCemetery();
            if (!cemetery)
            {
                if (GUILayout.Button("Open cemetery scene"))
                {
                    if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                        EditorSceneManager.OpenScene(RavenwatchSceneBuilder.ScenePath);
                }
                return;
            }

            if (GUILayout.Button("Frame Forsaken Cemetery"))
            {
                var ground = cemetery.Find("Territory floor").GetComponent<Renderer>();
                SceneView.lastActiveSceneView?.Frame(ground.bounds, false);
            }
            var nextMode = (Mode)GUILayout.Toolbar((int)mode, new[] { "Move", "Road", "Wall", "Tree", "Grave" });
            if (nextMode != mode)
            {
                CancelDrag();
                mode = nextMode;
                SceneView.RepaintAll();
            }
            EditorGUILayout.HelpBox(mode switch
            {
                Mode.Move => "Click a cemetery prop to select it. Drag it across the ground to move it.",
                Mode.Road => "Hold the left mouse button and draw the road. Release to place it.",
                Mode.Wall => "Drag from the start to the end of the wall.",
                _ => "Click on the ground to place the object."
            }, MessageType.Info);
            EditorGUILayout.LabelField(bakeStatus);
            if (GUILayout.Button("Rebuild navigation now"))
                Bake();
            if (GUILayout.Button("Save scene"))
            {
                if (!bakeQueued || Bake())
                    EditorSceneManager.SaveScene(cemetery.gameObject.scene);
            }
        }

        private static Transform FindCemetery()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != RavenwatchSceneBuilder.ScenePath)
                return null;
            return scene.GetRootGameObjects().FirstOrDefault(candidate => candidate.name == CemeteryName)?.transform;
        }

        private void DrawScene(SceneView view)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !cemetery)
                return;
            var input = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            var ground = cemetery.Find("Territory floor").GetComponent<Renderer>().bounds;
            var ray = HandleUtility.GUIPointToWorldRay(input.mousePosition);
            var plane = new Plane(Vector3.up, Vector3.up * ground.max.y);
            if (!plane.Raycast(ray, out float distance))
                return;
            var point = ray.GetPoint(distance);
            bool inside = point.x >= ground.min.x && point.x <= ground.max.x && point.z >= ground.min.z && point.z <= ground.max.z;
            if (input.type == EventType.Layout && inside && !input.alt)
                HandleUtility.AddDefaultControl(id);
            if (input.type == EventType.KeyDown && input.keyCode == KeyCode.Escape && dragging)
            {
                CancelDrag();
                input.Use();
                return;
            }
            if (input.type == EventType.Repaint && inside)
            {
                Handles.color = new Color(.96f, .76f, .37f);
                Handles.DrawWireDisc(point + Vector3.up * .03f, Vector3.up, .38f);
                if (dragging && mode == Mode.Road && roadStroke.Count > 1)
                    Handles.DrawAAPolyLine(4, HandDrawnRoad.Smooth(roadStroke));
                else if (dragging && mode == Mode.Wall)
                    Handles.DrawAAPolyLine(4, start + Vector3.up * .04f, point + Vector3.up * .04f);
            }
            if (input.type == EventType.MouseMove)
                view.Repaint();
            if (input.alt || input.button != 0)
                return;

            if (input.type == EventType.MouseDown && inside && HandleUtility.nearestControl == id)
            {
                if (mode == Mode.Move)
                {
                    moving = PickProp(input.mousePosition);
                    if (!moving)
                        return;
                    Selection.activeTransform = moving;
                    originalPosition = moving.position;
                }
                start = point;
                if (mode == Mode.Road)
                {
                    roadStroke.Clear();
                    AddRoadSample(point, true);
                }
                control = id;
                GUIUtility.hotControl = id;
                dragging = true;
                input.Use();
            }
            else if (dragging && GUIUtility.hotControl == control && input.type == EventType.MouseDrag)
            {
                if (moving && inside)
                    moving.position = originalPosition + point - start;
                else if (mode == Mode.Road && inside)
                    AddRoadSample(point, false);
                view.Repaint();
                input.Use();
            }
            else if (dragging && GUIUtility.hotControl == control && input.type == EventType.MouseUp)
            {
                if (moving)
                {
                    var end = moving.position;
                    moving.position = originalPosition;
                    if (end != originalPosition)
                    {
                        Undo.RecordObject(moving, "Move cemetery prop");
                        moving.position = end;
                        Changed();
                    }
                }
                else if (mode == Mode.Road)
                {
                    if (inside)
                        AddRoadSample(point, true);
                    if (roadStroke.Count > 1)
                        Place(mode, roadStroke[0], roadStroke[^1]);
                }
                else if (inside)
                {
                    Place(mode, start, point);
                }
                ReleaseDrag();
                input.Use();
            }
        }

        private void AddRoadSample(Vector3 point, bool endPoint)
        {
            point.y += .065f;
            float minimum = endPoint ? .09f : .32f;
            if (roadStroke.Count == 0 || (point - roadStroke[^1]).sqrMagnitude >= minimum * minimum)
                roadStroke.Add(point);
        }

        private Transform PickProp(Vector2 mouse)
        {
            var picked = HandleUtility.PickGameObject(mouse, false);
            for (var node = picked ? picked.transform : null; node && node != cemetery; node = node.parent)
            {
                if (!node.IsChildOf(cemetery))
                    return null;
                if (node.parent.name == EditLayerName || node.name is "Curved cemetery paving" or "Cemetery lane" or
                    "Weathered burial plot" or "Family tomb" or "Moorland thorn" or "Bare cemetery yew" or
                    "Broken cemetery boundary" or "Mausoleum side wall" or "Chapel ruined nave wall" or "Broken chapel paving" or
                    "Uneven moss-worn paver" or "Sunken irregular cobble")
                    return node;
            }
            return null;
        }

        private void Place(Mode type, Vector3 from, Vector3 to)
        {
            if (type == Mode.Wall && (to - from).sqrMagnitude < .25f)
                return;
            var layer = cemetery.Find(EditLayerName);
            if (!layer)
            {
                layer = new GameObject(EditLayerName).transform;
                layer.SetParent(cemetery, false);
                Undo.RegisterCreatedObjectUndo(layer.gameObject, "Create cemetery editing layer");
            }
            var prop = new GameObject(type.ToString());
            prop.transform.SetParent(layer, false);
            prop.transform.position = type == Mode.Wall ? (from + to) * .5f : type == Mode.Road ? from : to;
            if (type == Mode.Road)
            {
                var road = prop.AddComponent<HandDrawnRoad>();
                road.SetPath(roadStroke.Select(point => prop.transform.InverseTransformPoint(point)).ToArray());
                prop.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/_Game/Art/Materials/Cemetery Worn Dirt Road.mat");
            }
            else if (type == Mode.Wall)
            {
                var direction = to - from;
                prop.transform.rotation = Quaternion.LookRotation(direction);
                float length = direction.magnitude;
                int count = Mathf.CeilToInt(length / .78f);
                float spacing = length / count;
                Block(prop.transform, "Wall obstruction", Vector3.up * .54f, new Vector3(.56f, 1.08f, length),
                    "Cemetery Weathered Ashlar", true);
                for (int i = 0; i < count; i++)
                    Block(prop.transform, "Masonry coping", new Vector3(0, 1.10f, (i + .5f) * spacing - length * .5f),
                        new Vector3(.68f, .16f + .08f * (i % 3), spacing - .03f), "Cemetery Moss on Masonry", false);
            }
            else
            {
                string templateName = type == Mode.Tree ? "Moorland thorn" : "Weathered burial plot";
                var template = cemetery.GetComponentsInChildren<Transform>().FirstOrDefault(node => node.name == templateName);
                if (template)
                {
                    var copy = Instantiate(template.gameObject, prop.transform, false);
                    copy.name = templateName;
                    copy.transform.localPosition = Vector3.zero;
                }
                else if (type == Mode.Tree)
                    Block(prop.transform, "Dead tree trunk", Vector3.up * 1.21f, new Vector3(.35f, 2.42f, .34f),
                        "Cemetery Blackened Timber", false);
                else
                    Block(prop.transform, "Gravestone", new Vector3(0, .51f, .49f), new Vector3(.67f, 1.02f, .23f),
                        "Cemetery Weathered Ashlar", false);
                var blocker = prop.AddComponent<BoxCollider>();
                blocker.center = Vector3.up * (type == Mode.Tree ? .53f : .32f);
                blocker.size = type == Mode.Tree ? new Vector3(.43f, 1.06f, .44f) : new Vector3(1.05f, .64f, 1.54f);
            }
            Undo.RegisterCreatedObjectUndo(prop, "Place cemetery " + type.ToString().ToLowerInvariant());
            Selection.activeGameObject = prop;
            Changed();
        }

        private static void Block(Transform parent, string label, Vector3 position, Vector3 size, string materialName, bool solid)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = label;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = size;
            block.GetComponent<MeshRenderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Game/Art/Materials/{materialName}.mat");
            if (!solid)
                DestroyImmediate(block.GetComponent<Collider>());
        }

        private void CancelDrag()
        {
            if (moving)
                moving.position = originalPosition;
            ReleaseDrag();
        }

        private void ReleaseDrag()
        {
            dragging = false;
            roadStroke.Clear();
            moving = null;
            if (GUIUtility.hotControl == control)
                GUIUtility.hotControl = 0;
            control = 0;
        }

        private void Changed()
        {
            EditorSceneManager.MarkSceneDirty(cemetery.gameObject.scene);
            QueueBake();
        }

        private UndoPropertyModification[] OnModified(UndoPropertyModification[] changes)
        {
            if (cemetery && changes.Any(change => change.currentValue.target is Component component &&
                    component && component.transform.IsChildOf(cemetery)))
                QueueBake();
            return changes;
        }

        private void QueueBake()
        {
            if (!cemetery || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            bakeQueued = true;
            bakeAt = EditorApplication.timeSinceStartup + .45;
            bakeStatus = "Navigation rebuild queued";
            Repaint();
        }

        private void UpdateBake()
        {
            if (bakeQueued && !dragging && !EditorApplication.isPlayingOrWillChangePlaymode &&
                EditorApplication.timeSinceStartup >= bakeAt)
                Bake();
        }

        private void BeforePlay(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode && bakeQueued)
                Bake();
        }

        private bool Bake()
        {
            bakeQueued = false;
            if (!cemetery)
                return false;
            try
            {
                RavenwatchSceneBuilder.BakeSurface(cemetery.gameObject, "Forsaken Cemetery Navigation");
                AssetDatabase.SaveAssetIfDirty(cemetery.GetComponent<Unity.AI.Navigation.NavMeshSurface>().navMeshData);
                bakeStatus = "Navigation updated";
                return true;
            }
            catch (Exception error)
            {
                bakeStatus = "Navigation rebuild failed. See the Console.";
                Debug.LogException(error);
                return false;
            }
            finally { Repaint(); }
        }
    }
}
