using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkRealms
{
    public sealed class ClickNavigation : MonoBehaviour
    {
        [SerializeField] private PlayerMotor player;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private CharacterSheet sheet;
        [SerializeField] private LootRewards loot;
        [SerializeField] private WorldJourney world;
        [SerializeField] private Camera view;
        [SerializeField] private CinemachineCamera followCamera;
        [SerializeField] private GameObject marker;
        [SerializeField] private LayerMask walkableSurfaces;
        [SerializeField] private LayerMask targetSurfaces;
        [SerializeField] private LayerMask lootSurfaces;
        [SerializeField] private LayerMask siteSurfaces;
        private InputAction move, skill, zoom, reset, exit, inventory, step;
        private GroundLoot pickup;
        private WorldSite visit;
        public GroundLoot HoveredLoot { get; private set; }
        public WorldSite HoveredSite { get; private set; }
        private int moveFrame = -1;
        private float zoomTarget;

        public void Configure(PlayerMotor motor, Camera output, CinemachineCamera source,
            GameObject destinationMarker, LayerMask ground, LayerMask targets,
            CharacterSheet characterSheet, LootRewards rewards, LayerMask itemLayer, WorldJourney journey, LayerMask siteLayer)
        {
            player = motor;
            combat = motor.GetComponent<PlayerCombat>();
            sheet = characterSheet;
            loot = rewards;
            view = output;
            followCamera = source;
            marker = destinationMarker;
            walkableSurfaces = ground;
            targetSurfaces = targets;
            lootSurfaces = itemLayer;
            world = journey;
            siteSurfaces = siteLayer;
        }

        private void Awake()
        {
            move = new InputAction(binding: "<Mouse>/leftButton", type: InputActionType.Button);
            skill = new InputAction(binding: "<Mouse>/rightButton", type: InputActionType.Button);
            zoom = new InputAction(binding: "<Mouse>/scroll/y", type: InputActionType.PassThrough);
            reset = new InputAction(binding: "<Keyboard>/r", type: InputActionType.Button);
            exit = new InputAction(binding: "<Keyboard>/escape", type: InputActionType.Button);
            inventory = new InputAction(binding: "<Keyboard>/i", type: InputActionType.Button);
            step = new InputAction(binding: "<Keyboard>/space", type: InputActionType.Button);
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
            step.Enable();
        }

        private void OnDisable()
        {
            move.Disable();
            skill.Disable();
            zoom.Disable();
            reset.Disable();
            exit.Disable();
            inventory.Disable();
            step.Disable();
        }

        private void OnDestroy()
        {
            move.Dispose();
            skill.Dispose();
            zoom.Dispose();
            reset.Dispose();
            exit.Dispose();
            inventory.Dispose();
            step.Dispose();
        }

        private void Update()
        {
            if (inventory.WasPressedThisFrame() && !world.Talking)
                sheet.Toggle();
            if (exit.WasPressedThisFrame())
            {
                if (world.Talking)
                    world.CloseDialogue();
                else if (sheet.IsOpen)
                    sheet.Close();
                else
                    Application.Quit();
            }
            if (sheet.IsOpen || world.Talking)
            {
                HoveredLoot = null;
                HoveredSite = null;
                return;
            }

            if (reset.WasPressedThisFrame())
            {
                world.RestartArea();
                CancelPickup();
            }
            if (step.WasPressedThisFrame() && Mouse.current != null &&
                Physics.Raycast(view.ScreenPointToRay(Mouse.current.position.ReadValue()), out var point, view.farClipPlane, walkableSurfaces) &&
                combat.TryStep(point.point))
                CancelPickup();

            HoveredLoot = Mouse.current != null ? GroundLootAt(Mouse.current.position.ReadValue()) : null;
            HoveredSite = Mouse.current != null ? SiteAt(Mouse.current.position.ReadValue()) : null;
            if (visit && combat.CanMove && world.InReach(visit))
            {
                player.Stop();
                var destination = visit;
                visit = null;
                world.Interact(destination);
                HideMarker();
            }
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
            if (sheet.IsOpen || world.Talking || context.control.device is not Mouse mouse)
                return;
            Vector2 point = mouse.position.ReadValue();
            var site = SiteAt(point);
            if (site)
            {
                if (combat.CanMove && (world.InReach(site) || player.TryMove(site.transform.position, out _)))
                {
                    combat.CancelAttack();
                    pickup = null;
                    visit = site;
                    HideMarker();
                }
                return;
            }
            var item = GroundLootAt(point);
            if (item)
            {
                if (combat.CanMove && (loot.CanReach(item, player.transform.position)
                    || player.TryMove(item.transform.position, out _)))
                {
                    combat.CancelAttack();
                    pickup = item;
                    visit = null;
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
                    visit = null;
                    HideMarker();
                }
            }
            else
                TryMoveAtScreenPoint(point);
        }

        private void OnSkill(InputAction.CallbackContext context)
        {
            if (sheet.IsOpen || world.Talking || context.control.device is not Mouse mouse)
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

        private WorldSite SiteAt(Vector2 point)
        {
            var ray = view.ScreenPointToRay(point);
            if (Physics.Raycast(ray, out var hit, view.farClipPlane, targetSurfaces.value | siteSurfaces.value,
                    QueryTriggerInteraction.Ignore))
            {
                var site = hit.collider.GetComponentInParent<WorldSite>();
                return site && site.Area == world.Area ? site : null;
            }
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
            visit = null;
            HideMarker();
        }

        private void OnScroll(InputAction.CallbackContext context)
        {
            if (!sheet.IsOpen && !world.Talking)
                zoomTarget = Mathf.Clamp(zoomTarget - context.ReadValue<float>() * .8f, 6.5f, 15f);
        }

        public bool TryMoveAtScreenPoint(Vector2 screenPoint)
        {
            Ray ray = view.ScreenPointToRay(screenPoint);
            if (sheet.IsOpen || world.Talking || !combat.CanMove || !Physics.Raycast(ray, out var hit, view.farClipPlane, walkableSurfaces)
                || !player.TryMove(hit.point, out var destination))
                return false;

            combat.CancelAttack();
            pickup = null;
            visit = null;
            marker.transform.position = destination + Vector3.up * .05f;
            marker.SetActive(true);
            moveFrame = Time.frameCount;
            return true;
        }
    }
}
