using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkRealms
{
    public sealed class ClickNavigation : MonoBehaviour
    {
        [SerializeField] private PlayerMotor player;
        [SerializeField] private Camera view;
        [SerializeField] private CinemachineCamera followCamera;
        [SerializeField] private GameObject marker;
        [SerializeField] private LayerMask walkableSurfaces;
        private InputAction move, zoom, reset, exit;
        private int moveFrame = -1;
        private float zoomTarget;

        public void Configure(PlayerMotor motor, Camera output, CinemachineCamera source,
            GameObject destinationMarker, LayerMask ground)
        {
            player = motor;
            view = output;
            followCamera = source;
            marker = destinationMarker;
            walkableSurfaces = ground;
        }

        private void Awake()
        {
            move = new InputAction(binding: "<Mouse>/leftButton", type: InputActionType.Button);
            zoom = new InputAction(binding: "<Mouse>/scroll/y", type: InputActionType.PassThrough);
            reset = new InputAction(binding: "<Keyboard>/r", type: InputActionType.Button);
            exit = new InputAction(binding: "<Keyboard>/escape", type: InputActionType.Button);
            zoomTarget = followCamera.Lens.OrthographicSize;
            move.performed += OnClick;
            zoom.performed += OnScroll;
        }

        private void OnEnable()
        {
            move.Enable();
            zoom.Enable();
            reset.Enable();
            exit.Enable();
        }

        private void OnDisable()
        {
            move.Disable();
            zoom.Disable();
            reset.Disable();
            exit.Disable();
        }

        private void OnDestroy()
        {
            move.Dispose();
            zoom.Dispose();
            reset.Dispose();
            exit.Dispose();
        }

        private void Update()
        {
            if (reset.WasPressedThisFrame())
            {
                player.ResetToSpawn();
                moveFrame = -1;
                marker.SetActive(false);
            }

            if (exit.WasPressedThisFrame())
                Application.Quit();

            if (moveFrame >= 0 && Time.frameCount > moveFrame && !player.IsNavigating)
            {
                marker.SetActive(false);
                moveFrame = -1;
            }

            var lens = followCamera.Lens;
            lens.OrthographicSize = Mathf.Lerp(lens.OrthographicSize, zoomTarget, 1f - Mathf.Exp(-10f * Time.deltaTime));
            followCamera.Lens = lens;
        }

        private void OnClick(InputAction.CallbackContext context)
        {
            if (context.control.device is Mouse mouse)
                TryMoveAtScreenPoint(mouse.position.ReadValue());
        }

        private void OnScroll(InputAction.CallbackContext context) =>
            zoomTarget = Mathf.Clamp(zoomTarget - context.ReadValue<float>() * .8f, 6.5f, 15f);

        public bool TryMoveAtScreenPoint(Vector2 screenPoint)
        {
            Ray ray = view.ScreenPointToRay(screenPoint);
            if (!Physics.Raycast(ray, out var hit, view.farClipPlane, walkableSurfaces)
                || !player.TryMove(hit.point, out var destination))
                return false;

            marker.transform.position = destination + Vector3.up * .05f;
            marker.SetActive(true);
            moveFrame = Time.frameCount;
            return true;
        }
    }
}
