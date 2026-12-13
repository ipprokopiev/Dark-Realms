using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace DarkRealms
{
    internal sealed class CharacterPreview : IDisposable
    {
        private const float DefaultYaw = -26f;
        private const float DefaultPitch = 9f;
        private static readonly Vector3 StudioPosition = new(0f, -4000f, 0f);
        private readonly Image viewport;
        private readonly Button reset;
        private readonly LocomotionPose pose;
        private readonly HeroInventory inventory;
        private readonly HeroProgression progression;
        private readonly ItemDefinition[] shownItems = new ItemDefinition[Enum.GetValues(typeof(EquipmentSlot)).Length];
        private GameObject studio, model;
        private Camera camera;
        private RenderTexture texture;
        private Material plinthMaterial;
        private int layer, pointer = -1;
        private HeroClass shownClass;
        private float yaw, pitch, zoom, center, fittedSize;
        private Vector2 lastPointerPosition;

        public CharacterPreview(Image viewport, Button reset, LocomotionPose pose, HeroInventory inventory,
            HeroProgression progression)
        {
            this.viewport = viewport;
            this.reset = reset;
            this.pose = pose;
            this.inventory = inventory;
            this.progression = progression;
            viewport.RegisterCallback<PointerDownEvent>(BeginRotation);
            viewport.RegisterCallback<PointerMoveEvent>(Rotate);
            viewport.RegisterCallback<PointerUpEvent>(EndRotation);
            viewport.RegisterCallback<PointerCancelEvent>(CancelRotation);
            viewport.RegisterCallback<PointerCaptureOutEvent>(LoseCapture);
            viewport.RegisterCallback<WheelEvent>(Zoom);
            reset.clicked += ResetView;
        }

        public void Open()
        {
            layer = LayerMask.NameToLayer("Character Preview");
            if (layer < 0)
                return;
            studio = new GameObject("Character Preview Studio") { hideFlags = HideFlags.HideAndDontSave };
            studio.transform.position = StudioPosition;

            var cameraObject = new GameObject("Character Preview Camera");
            cameraObject.transform.SetParent(studio.transform, false);
            camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.cullingMask = 1 << layer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.065f, .088f, .105f);
            camera.orthographic = true;
            camera.useOcclusionCulling = false;
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 12f;
            camera.allowHDR = false;

            texture = new RenderTexture(640, 768, 24) { name = "Character Preview Texture", antiAliasing = 2 };
            camera.targetTexture = texture;
            viewport.image = texture;

            AddLight("Key light", new Vector3(-2f, 3f, 3f), new Color(1f, .83f, .66f), 13f);
            AddLight("Fill light", new Vector3(2f, 1.65f, 2f), new Color(.64f, .78f, 1f), 6f);
            AddLight("Rim light", new Vector3(.9f, 2.5f, -2f), new Color(.69f, .83f, 1f), 12f);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader)
            {
                plinthMaterial = new Material(shader) { color = new Color(.16f, .21f, .24f) };
                var plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                plinth.name = "Preview plinth";
                plinth.layer = layer;
                plinth.transform.SetParent(studio.transform, false);
                plinth.transform.localPosition = new Vector3(0f, -.072f, 0f);
                plinth.transform.localScale = new Vector3(1.33f, .073f, 1.33f);
                plinth.GetComponent<MeshRenderer>().sharedMaterial = plinthMaterial;
                Object.Destroy(plinth.GetComponent<Collider>());
            }

            ResetView();
            Refresh();
            camera.enabled = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
        }

        public void Refresh()
        {
            if (!studio)
                return;

            bool appearanceChanged = !model || shownClass != progression.Class;
            shownClass = progression.Class;
            for (int i = 0; i < shownItems.Length; i++)
            {
                var current = inventory.Equipped((EquipmentSlot)i)?.Definition;
                appearanceChanged |= shownItems[i] != current;
                shownItems[i] = current;
            }
            if (!appearanceChanged)
                return;

            if (model)
            {
                model.SetActive(false);
                Object.Destroy(model);
            }
            model = new GameObject("Character Preview Model");
            model.transform.SetParent(studio.transform, false);
            CopyMeshes(pose.VisualRig, model.transform);

            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0)
                return;
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            center = bounds.center.y - StudioPosition.y;
            float width = Mathf.Max(Mathf.Abs(bounds.min.x - StudioPosition.x), Mathf.Abs(bounds.max.x - StudioPosition.x));
            float depth = Mathf.Max(Mathf.Abs(bounds.min.z - StudioPosition.z), Mathf.Abs(bounds.max.z - StudioPosition.z));
            float radius = new Vector2(width, depth).magnitude;
            fittedSize = Mathf.Max(bounds.extents.y * 1.30f, radius / camera.aspect * 1.12f);
            ApplyView();
        }

        private void CopyMeshes(Transform source, Transform destination)
        {
            var mesh = source.GetComponent<MeshFilter>();
            var renderer = source.GetComponent<MeshRenderer>();
            if (mesh && renderer && renderer.enabled)
            {
                destination.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                var copy = destination.gameObject.AddComponent<MeshRenderer>();
                copy.sharedMaterials = renderer.sharedMaterials;
                destination.gameObject.layer = layer;
            }

            foreach (Transform child in source)
            {
                if (!child.gameObject.activeSelf)
                    continue;
                var node = new GameObject(child.name).transform;
                node.SetParent(destination, false);
                node.SetLocalPositionAndRotation(child.localPosition,
                    pose.IsLimbPivot(child) ? Quaternion.identity : child.localRotation);
                node.localScale = child.localScale;
                CopyMeshes(child, node);
            }
        }

        private void AddLight(string name, Vector3 position, Color color, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(studio.transform, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.cullingMask = 1 << layer;
            light.color = color;
            light.intensity = intensity;
            light.range = 7f;
        }

        private void ResetView()
        {
            yaw = DefaultYaw;
            pitch = DefaultPitch;
            zoom = 1f;
            ApplyView();
        }

        private void ApplyView()
        {
            if (!model || !camera)
                return;
            model.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var target = StudioPosition + Vector3.up * center;
            var offset = Quaternion.Euler(-pitch, 0f, 0f) * (Vector3.forward * 4f);
            camera.transform.position = target + offset;
            camera.transform.LookAt(target);
            camera.orthographicSize = fittedSize * zoom;
        }

        internal void AdjustWithGamepad(Vector2 stick, float zoomInput)
        {
            if (!studio || (stick.sqrMagnitude < .025f && Mathf.Abs(zoomInput) < .1f))
                return;
            float time = Time.unscaledDeltaTime;
            yaw = Mathf.Repeat(yaw - stick.x * 105f * time, 360f);
            pitch = Mathf.Clamp(pitch + stick.y * 45f * time, -12f, 36f);
            zoom = Mathf.Clamp(zoom * Mathf.Exp(-zoomInput * time), .45f, 1.55f);
            ApplyView();
        }

        private void BeginRotation(PointerDownEvent evt)
        {
            if (!studio || evt.button != 0 || pointer >= 0)
                return;
            pointer = evt.pointerId;
            lastPointerPosition = evt.position;
            viewport.CapturePointer(pointer);
            evt.StopPropagation();
        }

        private void Rotate(PointerMoveEvent evt)
        {
            if (evt.pointerId != pointer)
                return;
            RotateTo(evt.position);
            evt.StopPropagation();
        }

        private void EndRotation(PointerUpEvent evt)
        {
            if (evt.pointerId != pointer || evt.button != 0)
                return;
            RotateTo(evt.position);
            ReleaseRotation();
            evt.StopPropagation();
        }

        private void RotateTo(Vector2 position)
        {
            var delta = position - lastPointerPosition;
            lastPointerPosition = position;
            if (delta == Vector2.zero)
                return;
            yaw = Mathf.Repeat(yaw - delta.x * .6f, 360f);
            pitch = Mathf.Clamp(pitch + delta.y * .26f, -12f, 36f);
            ApplyView();
        }

        private void CancelRotation(PointerCancelEvent evt)
        {
            if (evt.pointerId == pointer)
                ReleaseRotation();
        }

        private void LoseCapture(PointerCaptureOutEvent evt)
        {
            if (evt.pointerId == pointer)
                pointer = -1;
        }

        private void ReleaseRotation()
        {
            int captured = pointer;
            pointer = -1;
            if (captured >= 0 && viewport.HasPointerCapture(captured))
                viewport.ReleasePointer(captured);
        }

        private void Zoom(WheelEvent evt)
        {
            if (!studio)
                return;
            zoom = Mathf.Clamp(zoom * Mathf.Exp(evt.delta.y * .06f), .45f, 1.55f);
            ApplyView();
            evt.StopPropagation();
        }

        public void Close()
        {
            ReleaseRotation();
            viewport.image = null;
            if (studio)
            {
                studio.SetActive(false);
                camera.targetTexture = null;
                Object.Destroy(studio);
                Object.Destroy(texture);
                if (plinthMaterial)
                    Object.Destroy(plinthMaterial);
            }
            studio = null;
            model = null;
            camera = null;
            texture = null;
            plinthMaterial = null;
        }

        public void Dispose()
        {
            Close();
            viewport.UnregisterCallback<PointerDownEvent>(BeginRotation);
            viewport.UnregisterCallback<PointerMoveEvent>(Rotate);
            viewport.UnregisterCallback<PointerUpEvent>(EndRotation);
            viewport.UnregisterCallback<PointerCancelEvent>(CancelRotation);
            viewport.UnregisterCallback<PointerCaptureOutEvent>(LoseCapture);
            viewport.UnregisterCallback<WheelEvent>(Zoom);
            reset.clicked -= ResetView;
        }
    }
}
