using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkRealms
{
    public sealed class ClickNavigation : MonoBehaviour
    {
        internal WorldJourney Journey => world;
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
        private InputAction move, zoom, reset, exit, inventory, step, grab, lifePotion, manaPotion;
        private System.Func<Vector2, bool> isHudButton;
        private readonly InputAction[] activeSlots = new InputAction[ActiveSkills.SlotCount];
        private HeroProgression progression;
        private GroundLoot pickup;
        private WorldSite visit;
        public GroundLoot HoveredLoot { get; private set; }
        public GroundLoot NearbyLoot { get; private set; }
        public WorldSite HoveredSite { get; private set; }
        public RavenwatchEnemy HoveredEnemy { get; private set; }
        private EnemyFocus enemyFocus;
        private readonly System.Collections.Generic.List<RavenwatchEnemy> cycleTargets = new(12);
        private readonly System.Collections.Generic.HashSet<RavenwatchEnemy> visibleTargets = new();
        private bool keyboardTarget;
        private Vector2 keyboardCursor;
        private static bool AttackOnly => Keyboard.current?.shiftKey.isPressed == true;
        private RaycastHit[] modelHits = new RaycastHit[16];
        private readonly System.Collections.Generic.List<MeshRenderer> parts = new(64);
        private Collider[] aimHits = new Collider[16];
        public WorldSite NearbySite { get; private set; }
        public bool UsingGamepad { get; private set; }
        internal static string GamepadSkillKey(SkillSlot slot) => slot switch
        {
            SkillSlot.RightMouse => "RT",
            SkillSlot.Q => "LB",
            SkillSlot.W => "RB",
            _ => "Y"
        };
        internal bool CanUsePotionControls => !sheet.BlocksGameplay && !world.Talking;
        internal event System.Action<PotionKind, PotionUseBlock> PotionRejected;
        private int moveFrame = -1;
        private float zoomTarget;
        private float attackSteeringUntil;
        private bool modalWasOpen;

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
            progression = player.GetComponent<HeroProgression>();
            BindSlot(SkillSlot.RightMouse, "<Mouse>/rightButton");
            BindSlot(SkillSlot.Q, "<Keyboard>/q");
            BindSlot(SkillSlot.W, "<Keyboard>/w");
            BindSlot(SkillSlot.E, "<Keyboard>/e");
            zoom = new InputAction(binding: "<Mouse>/scroll/y", type: InputActionType.PassThrough);
            reset = new InputAction(binding: "<Keyboard>/r", type: InputActionType.Button);
            exit = new InputAction(binding: "<Keyboard>/escape", type: InputActionType.Button);
            inventory = new InputAction(binding: "<Keyboard>/i", type: InputActionType.Button);
            step = new InputAction(binding: "<Keyboard>/space", type: InputActionType.Button);
            grab = new InputAction(binding: "<Keyboard>/f", type: InputActionType.Button);
            lifePotion = new InputAction(binding: "<Keyboard>/1", type: InputActionType.Button);
            lifePotion.AddBinding("<Keyboard>/numpad1");
            lifePotion.performed += _ => DrinkPotion(PotionKind.Life);
            manaPotion = new InputAction(binding: "<Keyboard>/2", type: InputActionType.Button);
            manaPotion.AddBinding("<Keyboard>/numpad2");
            manaPotion.performed += _ => DrinkPotion(PotionKind.Mana);
            zoomTarget = followCamera.Lens.OrthographicSize;
            move.performed += OnClick;
            zoom.performed += OnScroll;
        }

        private void OnEnable()
        {
            move.Enable();
            foreach (var slot in activeSlots)
                slot.Enable();
            zoom.Enable();
            reset.Enable();
            exit.Enable();
            inventory.Enable();
            step.Enable();
            grab.Enable();
            lifePotion.Enable();
            manaPotion.Enable();
        }

        private void OnDisable()
        {
            enemyFocus?.Dispose();
            enemyFocus = null;
            move.Disable();
            foreach (var slot in activeSlots)
                slot.Disable();
            zoom.Disable();
            reset.Disable();
            exit.Disable();
            inventory.Disable();
            step.Disable();
            grab.Disable();
            lifePotion.Disable();
            manaPotion.Disable();
        }

        private void OnDestroy()
        {
            move.Dispose();
            foreach (var slot in activeSlots)
                slot.Dispose();
            zoom.Dispose();
            reset.Dispose();
            exit.Dispose();
            inventory.Dispose();
            step.Dispose();
            grab.Dispose();
            lifePotion.Dispose();
            manaPotion.Dispose();
        }

        public void DrinkPotion(PotionKind kind)
        {
            if (CanUsePotionControls && !combat.TryDrinkPotion(kind))
                PotionRejected?.Invoke(kind, combat.PotionBlock(kind));
        }

        public void SetHudHitTest(System.Func<Vector2, bool> hitTest) => isHudButton = hitTest;

        public void ToggleInventory()
        {
            if (!world.Talking)
            {
                combat.ClearBufferedSkill();
                sheet.Toggle();
            }
        }

        public void PickUpNearby()
        {
            if (sheet.BlocksGameplay || world.Talking || !combat.CanMove)
                return;
            var nearest = loot.NearestReachable(player.transform.position);
            if (!nearest)
                return;
            combat.CancelAttack();
            player.Stop();
            CancelPickup();
            loot.TryPickup(nearest, player.transform.position);
        }

        private void LateUpdate()
        {
            if (enemyFocus == null)
            {
                var shader = Resources.Load<Shader>("Enemy Focus");
                if (!shader)
                    return;
                enemyFocus = new EnemyFocus(transform, shader);
            }
            bool show = combat.Vitals.IsAlive && !sheet.BlocksGameplay && !world.Talking;
            enemyFocus.Refresh(show && !UsingGamepad && CanTarget(HoveredEnemy) ? HoveredEnemy : null,
                show && CanTarget(combat.Target) ? combat.Target : null);
        }

        private void Update()
        {
            player.MoveWithStick(Vector3.zero);
            var pad = Gamepad.current;
            if (sheet.MenuOpen)
            {
                modalWasOpen = true;
                HoveredEnemy = null;
                HoveredLoot = NearbyLoot = null;
                HoveredSite = NearbySite = null;
                if (exit.WasPressedThisFrame() || pad?.buttonEast.wasPressedThisFrame == true)
                    sheet.BackFromMenu();
                return;
            }
            if (sheet.MenuJustClosed)
                return;
            if (pad == null || Mouse.current?.delta.ReadValue().sqrMagnitude > 1f ||
                Mouse.current?.leftButton.wasPressedThisFrame == true || Keyboard.current?.anyKey.wasPressedThisFrame == true)
                UsingGamepad = false;
            if (pad != null)
                UpdateGamepad(pad);
            if (!UsingGamepad)
                NearbySite = null;

            if (Keyboard.current?.kKey.wasPressedThisFrame == true && !world.Talking && combat.Vitals.IsAlive)
            {
                combat.ClearBufferedSkill();
                sheet.ToggleTree();
                return;
            }
            if (inventory.WasPressedThisFrame())
                ToggleInventory();
            if (exit.WasPressedThisFrame())
            {
                if (world.Talking)
                    world.CloseDialogue();
                else if (sheet.IsOpen)
                    sheet.Close();
                else
                {
                    combat.ClearBufferedSkill();
                    sheet.OpenPauseMenu();
                    return;
                }
            }
            modalWasOpen = sheet.IsOpen || world.Talking;
            if (sheet.IsOpen)
                sheet.SetGamepadMode(UsingGamepad);
            if (modalWasOpen)
            {
                HoveredLoot = null;
                NearbyLoot = null;
                HoveredSite = null;
                HoveredEnemy = null;
                NearbySite = null;
                return;
            }

            if (reset.WasPressedThisFrame())
            {
                world.RestartArea();
                CancelPickup();
            }
            if (step.WasPressedThisFrame() && Mouse.current != null)
                UseAimedSkill(ActiveSkill.VeilStep, Mouse.current.position.ReadValue());
            if (grab.WasPressedThisFrame())
                PickUpNearby();

            if (Keyboard.current?.tabKey.wasPressedThisFrame == true && !Keyboard.current.altKey.isPressed &&
                !UsingGamepad && Time.timeScale > 0f && combat.Vitals.IsAlive)
                CycleTarget();

            if (keyboardTarget && (UsingGamepad || !combat.Target ||
                (Mouse.current != null && (Mouse.current.position.ReadValue() - keyboardCursor).sqrMagnitude > 9f)))
                keyboardTarget = false;
            HoveredLoot = !AttackOnly && !UsingGamepad && Mouse.current != null ? GroundLootAt(Mouse.current.position.ReadValue()) : null;
            HoveredSite = !AttackOnly && !UsingGamepad && Mouse.current != null ? SiteAt(Mouse.current.position.ReadValue()) : null;
            HoveredEnemy = !keyboardTarget && !UsingGamepad && Mouse.current != null && !HoveredSite && !HoveredLoot
                ? PrimaryTargetAt(Mouse.current.position.ReadValue()) : null;
            NearbyLoot = combat.CanMove ? loot.NearestReachable(player.transform.position) : null;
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

        private void UpdateGamepad(Gamepad pad)
        {
            Vector2 stick = pad.leftStick.ReadValue();
            Vector2 aim = pad.rightStick.ReadValue();
            if (stick.sqrMagnitude > .025f || aim.sqrMagnitude > .025f || pad.dpad.IsActuated() ||
                pad.buttonSouth.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame ||
                pad.buttonWest.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame ||
                pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame ||
                pad.rightTrigger.wasPressedThisFrame || pad.leftTrigger.wasPressedThisFrame ||
                pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame)
                UsingGamepad = true;

            if (pad.selectButton.wasPressedThisFrame)
            {
                ToggleInventory();
                return;
            }
            if (world.Talking || sheet.IsOpen)
            {
                if (pad.buttonEast.wasPressedThisFrame)
                {
                    if (world.Talking)
                        world.CloseDialogue();
                    else
                        sheet.Close();
                }
                if (sheet.IsOpen && UsingGamepad)
                {
                    sheet.SetGamepadMode(UsingGamepad);
                    if (pad.buttonWest.wasPressedThisFrame)
                        sheet.EquipWithGamepad();
                    if (pad.buttonNorth.wasPressedThisFrame)
                        sheet.SortWithGamepad();
                    sheet.AdjustPreview(aim, pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue());
                }
                return;
            }
            if (!UsingGamepad)
                return;
            if (!combat.Vitals.IsAlive)
            {
                if (pad.buttonSouth.wasPressedThisFrame)
                {
                    world.RestartArea();
                    CancelPickup();
                }
                return;
            }

            Vector3 position = player.transform.position;
            Vector3 movement = CameraDirection(stick);
            Vector3 facing = aim.sqrMagnitude > .025f ? CameraDirection(aim).normalized :
                movement.sqrMagnitude > .025f ? movement.normalized : player.transform.forward;
            bool directionalAim = aim.sqrMagnitude > .025f;
            NearbySite = NearestSite(position);
            if (pad.buttonSouth.wasPressedThisFrame && combat.CanMove && !modalWasOpen)
            {
                if (NearbySite)
                {
                    combat.CancelAttack();
                    player.Stop();
                    CancelPickup();
                    world.Interact(NearbySite);
                    return;
                }
                PickUpNearby();
            }
            if (pad.dpad.up.wasPressedThisFrame)
                DrinkPotion(PotionKind.Life);
            if (pad.dpad.down.wasPressedThisFrame)
                DrinkPotion(PotionKind.Mana);
            if (pad.dpad.left.wasPressedThisFrame)
                zoomTarget = Mathf.Min(15f, zoomTarget + .8f);
            if (pad.dpad.right.wasPressedThisFrame)
                zoomTarget = Mathf.Max(4f, zoomTarget - .8f);
            if (pad.buttonEast.wasPressedThisFrame)
            {
                if (combat.RequestSkill(ActiveSkill.VeilStep, position + facing * 8f))
                    CancelPickup();
                return;
            }
            if (pad.buttonWest.wasPressedThisFrame)
            {
                var target = PadTarget(position, facing, 8f, directionalAim);
                if (target && combat.SelectTarget(target))
                {
                    attackSteeringUntil = Time.time + .32f;
                    CancelPickup();
                }
            }
            if (pad.rightTrigger.wasPressedThisFrame)
                UsePadSkill(SkillSlot.RightMouse, position, facing, directionalAim);
            if (pad.leftShoulder.wasPressedThisFrame)
                UsePadSkill(SkillSlot.Q, position, facing, directionalAim);
            if (pad.rightShoulder.wasPressedThisFrame)
                UsePadSkill(SkillSlot.W, position, facing, directionalAim);
            if (pad.buttonNorth.wasPressedThisFrame)
                UsePadSkill(SkillSlot.E, position, facing, directionalAim);

            if (!combat.CanMove || (combat.Target && (pad.buttonWest.isPressed || Time.time < attackSteeringUntil)) ||
                movement.sqrMagnitude <= .025f)
                return;
            combat.CancelAttack();
            CancelPickup();
            player.MoveWithStick(movement);
        }

        private Vector3 CameraDirection(Vector2 stick)
        {
            Vector3 forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            return right * stick.x + forward * stick.y;
        }

        private WorldSite NearestSite(Vector3 origin)
        {
            WorldSite result = null;
            float nearest = float.PositiveInfinity;
            foreach (var site in world.InteractableSites)
            {
                if (!site || !site.gameObject.activeInHierarchy || !world.InReach(site))
                    continue;
                float distance = (site.transform.position - origin).sqrMagnitude;
                if (distance >= nearest)
                    continue;
                result = site;
                nearest = distance;
            }
            return result;
        }

        private RavenwatchEnemy PadTarget(Vector3 origin, Vector3 facing, float range, bool directional)
        {
            RavenwatchEnemy result = null;
            float best = float.PositiveInfinity;
            foreach (var enemy in FindObjectsByType<RavenwatchEnemy>(FindObjectsSortMode.None))
            {
                if (enemy.Vitals == null || !enemy.Vitals.IsAlive || enemy.HiddenByFog)
                    continue;
                Vector3 offset = Vector3.ProjectOnPlane(enemy.transform.position - origin, Vector3.up);
                float distance = offset.magnitude;
                float alignment = Vector3.Dot(offset.normalized, facing);
                if (distance > range || (directional && alignment < .55f) || !combat.CanAimAt(enemy.transform.position, range))
                    continue;
                float score = distance + (1f - alignment) * (directional ? 6f : 2f);
                if (score >= best)
                    continue;
                result = enemy;
                best = score;
            }
            return result;
        }

        private void UsePadSkill(SkillSlot slot, Vector3 origin, Vector3 facing, bool directional)
        {
            var skill = progression.SkillAt(slot);
            if (skill == ActiveSkill.Empty)
                return;
            float range = skill == ActiveSkill.VeilBurst ? combat.Vitals.Profile.Skill.Range :
                skill == ActiveSkill.VeilStep ? 8f : ClassSkills.Get(skill).Range;
            bool stepSkill = skill == ActiveSkill.VeilStep ||
                (ClassSkills.IsClassSkill(skill) && ClassSkills.Get(skill).Effect == SkillEffect.Step);
            var target = !stepSkill && range > 0f ? PadTarget(origin, facing, range, directional) : null;
            Vector3 point = target ? target.transform.position : origin + facing * range * .75f;
            if (combat.RequestSkill(skill, point))
                CancelPickup();
        }

        private void CycleTarget()
        {
            const float range = 8f;
            Vector3 origin = player.transform.position;
            int layers = targetSurfaces.value & ~walkableSurfaces.value;
            int count;
            while ((count = Physics.OverlapSphereNonAlloc(origin, range, aimHits, layers,
                       QueryTriggerInteraction.Ignore)) == aimHits.Length)
                System.Array.Resize(ref aimHits, aimHits.Length * 2);

            // Keep the order of previous candidates as they move past one another.
            var current = combat.Target;
            if (!current || !cycleTargets.Contains(current))
                cycleTargets.Clear();
            visibleTargets.Clear();
            RavenwatchEnemy nearest = null;
            float best = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var enemy = aimHits[i].GetComponentInParent<RavenwatchEnemy>();
                if (!CanTarget(enemy))
                    continue;
                var position = enemy.transform.position;
                var center = position + Vector3.up * .74f;
                var screen = view.WorldToViewportPoint(center);
                if (screen.z < view.nearClipPlane || screen.z > view.farClipPlane ||
                    screen.x < 0 || screen.x > 1 || screen.y < 0 || screen.y > 1 ||
                    Mathf.Abs(position.y - origin.y) > 1f || !combat.CanAimAt(position, range) ||
                    Occluded(center, targetSurfaces.value & ~(1 << enemy.gameObject.layer)))
                    continue;

                if (!visibleTargets.Add(enemy))
                    continue;
                if (!cycleTargets.Contains(enemy))
                    cycleTargets.Add(enemy);
                float distance = (position - origin).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = enemy;
                }
            }

            for (int i = cycleTargets.Count - 1; i >= 0; i--)
            {
                var enemy = cycleTargets[i];
                if (!visibleTargets.Contains(enemy))
                    cycleTargets.RemoveAt(i);
            }

            int index = cycleTargets.IndexOf(current);
            var next = index < 0 ? nearest : cycleTargets[(index + 1) % cycleTargets.Count];
            if (!next || next == current || !combat.SelectTarget(next))
                return;
            CancelPickup();
            keyboardTarget = true;
            keyboardCursor = Mouse.current?.position.ReadValue() ?? Vector2.zero;
        }

        private void OnClick(InputAction.CallbackContext context)
        {
            if (sheet.BlocksGameplay || world.Talking || context.control.device is not Mouse mouse)
                return;
            Vector2 point = mouse.position.ReadValue();
            if (isHudButton?.Invoke(point) == true)
                return;
            keyboardTarget = false;
            if (AttackOnly)
            {
                var forced = PrimaryTargetAt(point);
                if (forced && combat.SelectTarget(forced))
                    CancelPickup();
                return;
            }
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
            var target = PrimaryTargetAt(point);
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

        private void BindSlot(SkillSlot slot, string binding)
        {
            var action = new InputAction(binding: binding, type: InputActionType.Button);
            action.performed += context => OnSkill(slot, context.control.device as Mouse ?? Mouse.current);
            activeSlots[(int)slot] = action;
        }

        private void OnSkill(SkillSlot slot, Mouse mouse)
        {
            if (sheet.BlocksGameplay || world.Talking || mouse == null)
                return;
            UseAimedSkill(progression.SkillAt(slot), mouse.position.ReadValue());
        }

        private void UseAimedSkill(ActiveSkill skill, Vector2 point)
        {
            if (skill == ActiveSkill.Empty)
                return;
            if (ClassSkills.IsClassSkill(skill) && ClassSkills.Get(skill).Range == 0f)
            {
                if (combat.RequestSkill(skill, player.transform.position))
                    CancelPickup();
                return;
            }
            if (skill != ActiveSkill.VeilStep &&
                (!ClassSkills.IsClassSkill(skill) || ClassSkills.Get(skill).Effect != SkillEffect.Step))
            {
                var target = EnemyAt(point);
                if (target)
                {
                    if (combat.RequestSkill(skill, target.transform.position))
                        CancelPickup();
                    return;
                }
            }
            if (Physics.Raycast(view.ScreenPointToRay(point), out var hit, view.farClipPlane, walkableSurfaces) &&
                combat.RequestSkill(skill, hit.point))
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
                return world.IsSiteVisible(site) ? site : null;
            }
            return null;
        }

        private RavenwatchEnemy EnemyAt(Vector2 point)
        {
            var ray = view.ScreenPointToRay(point);
            float limit = view.farClipPlane;
            if (Physics.Raycast(ray, out var hit, limit, targetSurfaces, QueryTriggerInteraction.Ignore))
            {
                var direct = hit.collider.GetComponentInParent<RavenwatchEnemy>();
                if (CanTarget(direct))
                    return direct;
                if (!direct)
                    limit = hit.distance;
                else if (Physics.Raycast(ray, out var obstruction, limit,
                             targetSurfaces.value & ~(1 << hit.collider.gameObject.layer), QueryTriggerInteraction.Ignore))
                    limit = obstruction.distance;
            }

            // The body capsule misses animated extremities, especially hound heads.
            // Broad phase only: proximity to the ray does not count as a hit.
            int layers = targetSurfaces.value & ~walkableSurfaces.value;
            int count;
            while ((count = Physics.SphereCastNonAlloc(ray, 3f, modelHits, limit, layers,
                       QueryTriggerInteraction.Ignore)) == modelHits.Length)
                System.Array.Resize(ref modelHits, modelHits.Length * 2);

            RavenwatchEnemy result = null;
            for (int i = 0; i < count; i++)
            {
                var enemy = modelHits[i].collider.GetComponentInParent<RavenwatchEnemy>();
                if (!CanTarget(enemy) || enemy == result)
                    continue;

                enemy.GetComponentsInChildren<MeshRenderer>(false, parts);
                foreach (var part in parts)
                {
                    if (!part.enabled || part.forceRenderingOff ||
                        !part.bounds.IntersectRay(ray, out float entry) || entry >= limit ||
                        part.name == "Outline surface")
                        continue;

                    // Intersect in mesh space, then compare distances in world space.
                    var inverse = part.transform.worldToLocalMatrix;
                    var direction = inverse.MultiplyVector(ray.direction);
                    float scale = direction.magnitude;
                    if (scale < .00001f)
                        continue;
                    var local = new Ray(inverse.MultiplyPoint3x4(ray.origin), direction / scale);
                    if (!part.localBounds.IntersectRay(local, out float depth) || depth / scale >= limit)
                        continue;
                    result = enemy;
                    limit = depth / scale;
                }
            }
            return result;
        }

        private bool Occluded(Vector3 point, int obstacles)
        {
            // Orthographic rays are parallel and have different origins across the screen.
            var ray = view.ScreenPointToRay(view.WorldToScreenPoint(point));
            float depth = Vector3.Dot(point - ray.origin, ray.direction);
            return depth <= 0f || Physics.Raycast(ray, depth, obstacles, QueryTriggerInteraction.Ignore);
        }

        private RavenwatchEnemy PrimaryTargetAt(Vector2 point)
        {
            var direct = EnemyAt(point);
            float radius = GameBalance.Settings.attackClickRadius;
            if (direct || radius <= 0 ||
                !Physics.Raycast(view.ScreenPointToRay(point), out var ground, view.farClipPlane, walkableSurfaces,
                    QueryTriggerInteraction.Ignore) ||
                !Physics.Raycast(view.ScreenPointToRay(point), out var first, view.farClipPlane, targetSurfaces,
                    QueryTriggerInteraction.Ignore) || first.collider != ground.collider)
                return direct;

            int enemyLayers = targetSurfaces.value & ~walkableSurfaces.value;
            int count;
            while ((count = Physics.OverlapSphereNonAlloc(ground.point, radius + .6f, aimHits, enemyLayers,
                QueryTriggerInteraction.Ignore)) == aimHits.Length)
                System.Array.Resize(ref aimHits, aimHits.Length * 2);

            RavenwatchEnemy nearest = null;
            float closest = radius * radius;
            for (int i = 0; i < count; i++)
            {
                var enemy = aimHits[i].GetComponentInParent<RavenwatchEnemy>();
                if (!CanTarget(enemy))
                    continue;
                Vector3 position = enemy.transform.position;
                Vector3 offset = position - ground.point;
                if (Mathf.Abs(offset.y) > 1f)
                    continue;
                offset.y = 0;
                float distance = offset.sqrMagnitude;
                int obstacles = targetSurfaces.value & ~(1 << enemy.gameObject.layer);
                if (distance > closest ||
                    !CombatTargeting.CanReach(ground.point, position, radius, obstacles) ||
                    Occluded(position + Vector3.up * .74f, obstacles))
                    continue;
                nearest = enemy;
                closest = distance;
            }
            return nearest;
        }

        private bool CanTarget(RavenwatchEnemy enemy) =>
            enemy && enemy.isActiveAndEnabled && enemy.Vitals && enemy.Vitals.IsAlive && !enemy.HiddenByFog &&
            world.InSight(enemy.transform.position);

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
            if (!sheet.BlocksGameplay && !world.Talking)
                zoomTarget = Mathf.Clamp(zoomTarget - context.ReadValue<float>() * .8f, 4f, 15f);
        }

        public bool TryMoveAtScreenPoint(Vector2 screenPoint)
        {
            Ray ray = view.ScreenPointToRay(screenPoint);
            if (sheet.BlocksGameplay || world.Talking || !combat.CanMove || !Physics.Raycast(ray, out var hit, view.farClipPlane, walkableSurfaces)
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
