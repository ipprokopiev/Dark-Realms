using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkRealms
{
    public sealed class ClickNavigation : MonoBehaviour
    {
        [SerializeField] private PlayerMotor player;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private WatchstoneRoute route;
        [SerializeField] private CharacterSheet sheet;
        [SerializeField] private LootRewards loot;
        [SerializeField] private Camera view;
        [SerializeField] private CinemachineCamera followCamera;
        [SerializeField] private GameObject marker;
        [SerializeField] private LayerMask walkableSurfaces;
        [SerializeField] private LayerMask targetSurfaces;
        [SerializeField] private LayerMask lootSurfaces;
        private InputAction move, skill, zoom, reset, exit, inventory;
        private GroundLoot pickup;
        public GroundLoot HoveredLoot { get; private set; }
        private int moveFrame = -1;
        private float zoomTarget;

        public void Configure(PlayerMotor motor, Camera output, CinemachineCamera source,
            GameObject destinationMarker, WatchstoneRoute objective, LayerMask ground, LayerMask targets,
            CharacterSheet characterSheet, LootRewards rewards, LayerMask itemLayer)
        {
            player = motor;
            combat = motor.GetComponent<PlayerCombat>();
            route = objective;
            sheet = characterSheet;
            loot = rewards;
            view = output;
            followCamera = source;
            marker = destinationMarker;
            walkableSurfaces = ground;
            targetSurfaces = targets;
            lootSurfaces = itemLayer;
        }

        private void Awake()
        {
            move = new InputAction(binding: "<Mouse>/leftButton", type: InputActionType.Button);
            skill = new InputAction(binding: "<Mouse>/rightButton", type: InputActionType.Button);
            zoom = new InputAction(binding: "<Mouse>/scroll/y", type: InputActionType.PassThrough);
            reset = new InputAction(binding: "<Keyboard>/r", type: InputActionType.Button);
            exit = new InputAction(binding: "<Keyboard>/escape", type: InputActionType.Button);
            inventory = new InputAction(binding: "<Keyboard>/i", type: InputActionType.Button);
            zoomTarget = followCamera.Lens.OrthographicSize;
            move.performed += OnClick;
            skill.performed += OnSkill;
            zoom.performed += OnScroll;
        }

        private void OnEnable()
        {
            move.Enable();
            skill.Enable();
            zoom.Enable();
            reset.Enable();
            exit.Enable();
            inventory.Enable();
        }

        private void OnDisable()
        {
            move.Disable();
            skill.Disable();
            zoom.Disable();
            reset.Disable();
            exit.Disable();
            inventory.Disable();
        }

        private void OnDestroy()
        {
            move.Dispose();
            skill.Dispose();
            zoom.Dispose();
            reset.Dispose();
            exit.Dispose();
            inventory.Dispose();
        }

        private void Update()
        {
            if (inventory.WasPressedThisFrame())
                sheet.Toggle();
            if (exit.WasPressedThisFrame())
            {
                if (sheet.IsOpen)
                    sheet.Close();
                else
                    Application.Quit();
            }
            if (sheet.IsOpen)
            {
                HoveredLoot = null;
                return;
            }

            if (reset.WasPressedThisFrame())
            {
                combat.Restart();
                route.ResetDiscovery();
                loot.Clear();
                pickup = null;
                HideMarker();
            }

            HoveredLoot = Mouse.current != null ? GroundLootAt(Mouse.current.position.ReadValue()) : null;
            if (pickup && combat.CanMove && loot.CanReach(pickup, player.transform.position))
            {
                player.Stop();
                loot.TryPickup(pickup, player.transform.position);
                pickup = null;
                HideMarker();
            }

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
            if (sheet.IsOpen || context.control.device is not Mouse mouse)
                return;
            Vector2 point = mouse.position.ReadValue();
            var item = GroundLootAt(point);
            if (item)
            {
                if (combat.CanMove && (loot.CanReach(item, player.transform.position)
                    || player.TryMove(item.transform.position, out _)))
                {
                    combat.CancelAttack();
                    pickup = item;
                    HideMarker();
                }
                return;
            }
            var target = EnemyAt(point);
            if (target)
            {
                if (combat.SelectTarget(target))
                {
                    pickup = null;
                    HideMarker();
                }
            }
            else
                TryMoveAtScreenPoint(point);
        }

        private void OnSkill(InputAction.CallbackContext context)
        {
            if (sheet.IsOpen || context.control.device is not Mouse mouse)
                return;
            Vector2 point = mouse.position.ReadValue();
            var target = EnemyAt(point);
            if (target)
            {
                if (combat.TryCast(target.transform.position))
                    CancelPickup();
            }
            else if (Physics.Raycast(view.ScreenPointToRay(point), out var hit, view.farClipPlane, walkableSurfaces)
                     && combat.TryCast(hit.point))
                CancelPickup();
        }

        private GroundLoot GroundLootAt(Vector2 point)
        {
            var ray = view.ScreenPointToRay(point);
            if (Physics.Raycast(ray, out var hit, view.farClipPlane, targetSurfaces.value | lootSurfaces.value,
                    QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<GroundLoot>();
            return null;
        }

        private RavenwatchEnemy EnemyAt(Vector2 point)
        {
            var ray = view.ScreenPointToRay(point);
            if (Physics.Raycast(ray, out var hit, view.farClipPlane, targetSurfaces, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<RavenwatchEnemy>();
            return null;
        }

        private void HideMarker()
        {
            moveFrame = -1;
            marker.SetActive(false);
        }

        private void CancelPickup()
        {
            pickup = null;
            HideMarker();
        }

        private void OnScroll(InputAction.CallbackContext context)
        {
            if (!sheet.IsOpen)
                zoomTarget = Mathf.Clamp(zoomTarget - context.ReadValue<float>() * .8f, 6.5f, 15f);
        }

        public bool TryMoveAtScreenPoint(Vector2 screenPoint)
        {
            Ray ray = view.ScreenPointToRay(screenPoint);
            if (sheet.IsOpen || !combat.CanMove || !Physics.Raycast(ray, out var hit, view.farClipPlane, walkableSurfaces)
                || !player.TryMove(hit.point, out var destination))
                return false;

            combat.CancelAttack();
            pickup = null;
            marker.transform.position = destination + Vector3.up * .05f;
            marker.SetActive(true);
            moveFrame = Time.frameCount;
            return true;
        }
    }
}
