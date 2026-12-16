using UnityEngine;
using UnityEngine.AI;
using static DarkRealms.LocomotionPose.EnemyMotion;

namespace DarkRealms
{
    [RequireComponent(typeof(NavMeshAgent), typeof(CombatVitals), typeof(LocomotionPose))]
    public sealed class RavenwatchEnemy : MonoBehaviour
    {
        private enum State { Idle, Pursue, Windup, Return }

        [SerializeField] private CombatVitals hero;
        [SerializeField] private CombatFeedback feedback;
        [SerializeField] private Collider targetCollider;
        private BoxCollider bowTarget;
        [SerializeField] private LayerMask obstacles;
        private NavMeshAgent agent;
        private LocomotionPose pose;
        private BossCombat boss;
        private Vector3 home, strikeOrigin, strikeForward;
        private Quaternion homeRotation;
        private float nextPath, hitAt, nextStrike, windupDuration;
        public bool PreparingAttack => state == State.Windup && !Frozen && !Stunned;
        public float WindupProgress => PreparingAttack && windupDuration > 0f
            ? Mathf.Clamp01(1f - (hitAt - Time.time) / windupDuration) : 0f;
        private readonly Collider[] neighbors = new Collider[24];
        private float normalStop, retreatUntil, retreatReady, nextSpecial;
        private bool eliteStrike, specialReady;
        public bool IsElite => !boss && (attackMotion == GuardBash || attackMotion == Crosscut);
        public bool Retreating => state == State.Pursue && Time.time < retreatUntil;
        public string Intent => state == State.Windup && eliteStrike ? EliteMove().Name :
            Retreating ? "RETREAT" : "";
        private float slowedUntil;
        private float respawnAt;
        private float disabledUntil, exposedUntil, poisonAt;
        private int poisonTicks, poisonDamage;
        private bool frozen;
        public bool Stunned => !frozen && Time.time < disabledUntil;
        public bool Frozen => frozen && Time.time < disabledUntil;
        public bool Poisoned => poisonTicks > 0;
        public bool Exposed => Time.time < exposedUntil;
        public string Condition => Frozen ? "FROZEN" : Stunned ? "STUN" :
            Poisoned ? "POISON" : Exposed ? "EXPOSED" : Time.time < slowedUntil ? "SLOW" : "";
        public bool HasBeenDefeated { get; private set; }
        public bool HiddenByFog { get; private set; }
        internal bool IsEngagingHero => isActiveAndEnabled && Vitals && Vitals.IsAlive && !HiddenByFog &&
            (boss ? boss.Engaged : state is State.Pursue or State.Windup);

        internal void SetFogVisible(bool visible)
        {
            if (HiddenByFog == !visible)
                return;
            HiddenByFog = !visible;
            if (!visible && !boss && agent && agent.enabled)
            {
                feedback.CancelWarning(transform);
                pose.CancelAttack();
                StopManeuver();
                state = State.Idle;
            }
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
                renderer.forceRenderingOff = HiddenByFog;
        }
        private State state;
        private LocomotionPose.EnemyMotion attackMotion;
        private const float ArrowHalfWidth = .55f;
        public CombatVitals Vitals { get; private set; }
        internal BalanceEnemy BalanceRule { get; private set; }
        private float MoveSpeed => BalanceRule != null && BalanceRule.health > 0 && BalanceRule.speed >= 0
            ? Mathf.Clamp(BalanceRule.speed, 0, 30) : Vitals.Profile.MoveSpeed;

        internal void ApplyBalance(BalanceEnemy rule)
        {
            BalanceRule = rule;
            if (rule.health > 0)
                GetComponent<CombatVitals>().SetBaseHealth(Mathf.Clamp(rule.health, 1, 100000));
            if (agent)
                agent.speed = MoveSpeed;
        }

        public void Configure(CombatVitals player, CombatFeedback effects, Collider target, LayerMask obstructionMask)
        {
            hero = player;
            feedback = effects;
            targetCollider = target;
            obstacles = obstructionMask;
        }

        private void Awake()
        {
            Vitals = GetComponent<CombatVitals>();
            agent = GetComponent<NavMeshAgent>();
            normalStop = agent.stoppingDistance;
            pose = GetComponent<LocomotionPose>();
            boss = GetComponent<BossCombat>();
            attackMotion = name switch
            {
                "Fallen Watchman" or "Crypt Castellan" => Cleave,
                "Crypt Sentry" => Thrust,
                "Grave Warden" => GuardBash,
                "Tomb Archer" => Bow,
                "Penitent Monk" => Hammer,
                "Bellkeeper" => Bell,
                "Blight Stalker" => Hooks,
                "Hollow Marauder" => Crosscut,
                "Cinder Acolyte" => EmberCast,
                "Ember Revenant" => Revenant,
                "Ash Hound" => Pounce,
                "Cinder Hound" => Maul,
                _ => Claw
            };
            if (attackMotion == Bow)
                ConfigureBowTarget();
            home = transform.position;
            homeRotation = transform.rotation;
            agent.speed = MoveSpeed;
            Vitals.Died += Die;
        }

        private void Start()
        {
            agent.enabled = true;
            if (!agent.isOnNavMesh)
                Debug.LogError($"Ravenwatch: {name} spawned outside the loaded NavMesh.", this);
        }

        private void ConfigureBowTarget()
        {
            foreach (var part in GetComponentsInChildren<Transform>())
            {
                if (part.name != "Tomb archer bow")
                    continue;
                part.gameObject.layer = targetCollider.gameObject.layer;
                if (!part.TryGetComponent(out bowTarget))
                    bowTarget = part.gameObject.AddComponent<BoxCollider>();
                bowTarget.center = new Vector3(0, 0, .065f);
                bowTarget.size = new Vector3(.26f, 1.25f, .29f);
                bowTarget.enabled = true;
                return;
            }
        }
        private void OnDestroy() => Vitals.Died -= Die;

        private void Update()
        {
            if (slowedUntil > 0f && Time.time >= slowedUntil)
            {
                slowedUntil = 0f;
                agent.speed = MoveSpeed;
            }
            if (!Vitals.IsAlive)
            {
                float radius = GameBalance.Settings.respawnDistance;
                if (!boss && Time.time >= respawnAt && !CombatTargeting.InRange(home, hero.transform.position, radius)
                    && !CombatTargeting.InRange(transform.position, hero.transform.position, radius))
                {
                    ResetEnemy();
                    HasBeenDefeated = true;
                }
                return;
            }
            if (Poisoned && (!hero.IsAlive || HiddenByFog ||
                !CombatTargeting.InRange(home, hero.transform.position, Vitals.Profile.LeashRange)))
                poisonTicks = 0;
            while (Poisoned && Time.time >= poisonAt && Vitals.IsAlive)
            {
                poisonTicks--;
                poisonAt += .75f;
                ReceiveHit(poisonDamage);
            }
            if (!Vitals.IsAlive || Stunned || Frozen)
                return;
            if (boss || HiddenByFog || !agent.isOnNavMesh)
                return;

            var primary = Vitals.Profile.Primary;
            Vector3 playerPosition = hero.transform.position;
            if (!hero.IsAlive || !CombatTargeting.InRange(home, playerPosition, Vitals.Profile.LeashRange))
            {
                if (state == State.Windup)
                {
                    pose.CancelAttack();
                    feedback.CancelWarning(transform);
                }
                if (state != State.Idle && state != State.Return)
                {
                    StopManeuver();
                    agent.stoppingDistance = .2f;
                    specialReady = false;
                    state = State.Return;
                }
            }
            if (state is State.Pursue or State.Windup)
                hero.MarkCombatActivity();

            switch (state)
            {
                case State.Idle:
                    if (hero.IsAlive && CombatTargeting.CanReach(transform.position, playerPosition,
                            Vitals.Profile.DetectionRange, obstacles))
                    {
                        state = State.Pursue;
                        hero.MarkCombatActivity();
                    }
                    break;
                case State.Pursue:
                    if (Retreating)
                        break;
                    if (retreatUntil > 0f)
                        StopManeuver();
                    bool useSpecial = IsElite && specialReady && Time.time >= nextSpecial;
                    var special = useSpecial ? EliteMove() : default;
                    float reach = useSpecial ? Mathf.Max(special.Reach, special.Size) : primary.Range;
                    if (CombatTargeting.CanReach(transform.position, playerPosition, reach, obstacles))
                    {
                        StopManeuver();
                        CombatTargeting.Face(transform, playerPosition);
                        float windup = useSpecial ? special.Windup : primary.Windup;
                        if (Time.time >= nextStrike && !WaitForOpening(windup))
                        {
                            eliteStrike = useSpecial;
                            windupDuration = windup;
                            hitAt = Time.time + windup;
                            strikeOrigin = transform.position;
                            strikeForward = transform.forward;
                            pose.PlayEnemyAttack(attackMotion, windup);
                            if (eliteStrike)
                            {
                                nextSpecial = Time.time + 6f;
                                feedback.BossMark(special, strikeOrigin, strikeForward, windup, false, transform);
                            }
                            else if (attackMotion == Bow)
                                feedback.ArrowWarning(transform, strikeOrigin, strikeForward, primary.Range, ArrowHalfWidth, windup);
                            else
                                feedback.MeleeWarning(strikeOrigin, strikeForward, primary.Range, windup, transform);
                            state = State.Windup;
                        }
                    }
                    else
                        Approach(playerPosition, reach);
                    break;
                case State.Windup:
                    if (Time.time >= hitAt)
                    {
                        bool inAttack;
                        BossMove? area = null;
                        float attackRange = primary.Range;
                        float attackWindup = primary.Windup;
                        float recovery = primary.Recovery;
                        if (eliteStrike)
                        {
                            var move = EliteMove();
                            area = move;
                            attackRange = Mathf.Max(move.Reach, move.Size) + (move.Shape == BossShape.Lane ? move.Size : 0f);
                            attackWindup = move.Windup;
                            recovery = Mathf.Max(recovery, move.Recovery);
                            feedback.BossMark(move, strikeOrigin, strikeForward, .26f, true);
                            inAttack = move.Contains(strikeOrigin, strikeForward, playerPosition);
                        }
                        else if (attackMotion == Bow)
                        {
                            feedback.Arrow(strikeOrigin, strikeForward, primary.Range, obstacles);
                            var lane = new BossMove(null, BossShape.Lane, primary.Range, ArrowHalfWidth, 0f, 0f, 0);
                            area = lane;
                            inAttack = lane.Contains(strikeOrigin, strikeForward, playerPosition);
                        }
                        else
                        {
                            feedback.Swing(strikeOrigin, strikeForward, primary.Range, false);
                            inAttack = CombatTargeting.InMeleeArc(strikeOrigin, strikeForward, playerPosition);
                        }
                        int damage = BalanceRule != null && BalanceRule.health > 0 && BalanceRule.damage >= 0
                            ? Mathf.Clamp(BalanceRule.damage, 0, 10000) : primary.Damage;
                        if (eliteStrike)
                            damage = Mathf.RoundToInt(damage * 1.25f);
                        if (inAttack && CombatTargeting.CanReach(strikeOrigin, playerPosition, attackRange, obstacles))
                        {
                            if (hero.TakeDamage(damage, out int dealt))
                                feedback.Hit(playerPosition, dealt, hero: true);
                        }
                        else if (damage > 0 && hero.TryGetComponent<PlayerCombat>(out var defender))
                            defender.CheckDodge(hitAt, attackWindup, strikeOrigin, attackRange,
                                strikeOrigin, strikeForward, area);
                        nextStrike = Time.time + recovery;
                        specialReady = !eliteStrike;
                        state = State.Pursue;
                        FallBack(playerPosition);
                    }
                    break;
                case State.Return:
                    if (CombatTargeting.InRange(transform.position, home, .45f))
                    {
                        agent.ResetPath();
                        agent.stoppingDistance = normalStop;
                        transform.rotation = homeRotation;
                        state = State.Idle;
                    }
                    else
                        Navigate(home);
                    break;
            }
        }

        // Only nearby enemies already fighting this hero can influence a decision.
        private int ScanAllies()
        {
            return Physics.OverlapSphereNonAlloc(transform.position, 6f, neighbors,
                1 << targetCollider.gameObject.layer, QueryTriggerInteraction.Ignore);
        }

        private RavenwatchEnemy Ally(int index)
        {
            var other = neighbors[index].GetComponentInParent<RavenwatchEnemy>();
            return other && other != this && other.hero == hero && !other.boss &&
                other.IsEngagingHero && !other.Stunned && !other.Frozen &&
                CombatTargeting.CanReach(transform.position, other.transform.position, 6f, obstacles)
                ? other : null;
        }

        private bool WaitForOpening(float windup)
        {
            int count = ScanAllies();
            float delay = 0f;
            for (int i = 0; i < count; i++)
            {
                var other = Ally(i);
                if (!other || other.state != State.Windup)
                    continue;
                float gap = other.hitAt - (Time.time + windup);
                if (Mathf.Abs(gap) < .32f)
                    delay = Mathf.Max(delay, gap + .33f);
            }
            if (delay <= 0f)
                return false;
            nextStrike = Time.time + delay;
            return true;
        }

        private bool SafePoint(Vector3 point, out Vector3 destination)
        {
            destination = default;
            if (!NavMesh.SamplePosition(point, out var hit, .55f, agent.areaMask) ||
                Mathf.Abs(hit.position.y - transform.position.y) > .65f ||
                !CombatTargeting.InRange(home, hit.position, Vitals.Profile.LeashRange) ||
                agent.Raycast(hit.position, out _) ||
                !CombatTargeting.CanReach(transform.position, hit.position, 8f, obstacles))
                return false;
            destination = hit.position;
            return true;
        }

        private void Approach(Vector3 player, float range)
        {
            if (Time.time < nextPath)
                return;
            Vector3 radial = Vector3.ProjectOnPlane(transform.position - player, Vector3.up);
            if (attackMotion != Bow && radial.magnitude < 6f)
            {
                int count = ScanAllies();
                for (int i = 0; i < count; i++)
                {
                    var ally = Ally(i);
                    if (!ally || ally.attackMotion == Bow)
                        continue;
                    Vector3 offset = Vector3.ProjectOnPlane(ally.transform.position - player, Vector3.up);
                    if (offset.sqrMagnitude < .01f || offset.sqrMagnitude >= radial.sqrMagnitude ||
                        Vector3.Dot(radial.normalized, offset.normalized) < .55f)
                        continue;
                    float side = Vector3.Cross(offset, radial).y >= 0f ? 1f : -1f;
                    Vector3 flank = player + Quaternion.Euler(0, 78f * side, 0) * offset.normalized * (.74f * range);
                    if (SafePoint(flank, out var goal) && CombatTargeting.CanReach(goal, player, range, obstacles))
                    {
                        agent.stoppingDistance = .12f;
                        Navigate(goal);
                        return;
                    }
                }
            }
            agent.stoppingDistance = normalStop;
            Navigate(player);
        }

        private void FallBack(Vector3 player)
        {
            if (Time.time < retreatReady || MoveSpeed <= 0f ||
                (attackMotion != Bow && Vitals.Health > Vitals.MaxHealth * .3f))
                return;
            Vector3 away = Vector3.ProjectOnPlane(transform.position - player, Vector3.up);
            if (away.magnitude > 2.6f || away.sqrMagnitude < .01f)
                return;
            retreatReady = Time.time + 5f;
            for (int i = 0; i < 3; i++)
            {
                var dir = Quaternion.Euler(0, i == 0 ? 0f : i == 1 ? 50f : -50f, 0) * away.normalized;
                if (!SafePoint(transform.position + dir * 2.4f, out var goal))
                    continue;
                if (!agent.SetDestination(goal))
                    continue;
                agent.stoppingDistance = .12f;
                retreatUntil = Time.time + .85f;
                return;
            }
        }

        private void StopManeuver()
        {
            retreatUntil = 0f;
            agent.stoppingDistance = normalStop;
            if (agent.enabled && agent.isOnNavMesh && (agent.hasPath || agent.pathPending))
                agent.ResetPath();
            nextPath = 0f;
        }

        private BossMove EliteMove() => attackMotion == GuardBash
            ? new BossMove("Grave shock", BossShape.AroundCaster, 0f, 2.75f, .95f, 1.5f, 0)
            : new BossMove("Rending wave", BossShape.Lane, 4.5f, .85f, .85f, 1.4f, 0);

        public void Slow(float seconds)
        {
            if (!Vitals.IsAlive)
                return;
            slowedUntil = Mathf.Max(slowedUntil, Time.time + seconds);
            agent.speed = MoveSpeed * (boss ? .82f : .52f);
        }

        internal void ApplyCondition(ActiveSkill source)
        {
            if (!Vitals.IsAlive || HiddenByFog)
                return;
            switch (source)
            {
                case ActiveSkill.ShieldBash:
                case ActiveSkill.Earthsplitter:
                    DisableMovement(false, source == ActiveSkill.ShieldBash ? 1.1f : .65f);
                    break;
                case ActiveSkill.FrostRing:
                case ActiveSkill.ColdSnap:
                    DisableMovement(true, source == ActiveSkill.FrostRing ? .65f : 1.25f);
                    break;
                case ActiveSkill.GraveMist:
                case ActiveSkill.Wither:
                case ActiveSkill.CorpseBloom:
                    int power = source == ActiveSkill.GraveMist ? 4 : 7;
                    if (boss || name is "Restless Dead" or "Fallen Watchman" or "Crypt Sentry" or "Grave Warden" or "Tomb Archer")
                        power = Mathf.CeilToInt(power * .5f);
                    // Refresh without postponing the next tick or stacking multiple timers.
                    if (!Poisoned)
                        poisonAt = Time.time + .75f;
                    poisonDamage = Poisoned ? Mathf.Max(power, poisonDamage) : power;
                    poisonTicks = 4;
                    break;
                default:
                    return;
            }
            exposedUntil = Time.time + 2.5f;
        }

        private void DisableMovement(bool ice, float duration)
        {
            if (boss)
            {
                Slow(duration);
                return;
            }
            if (ice ? name is "Cinder Acolyte" or "Ember Revenant" or "Cinder Hound" :
                name is "Grave Warden" or "Penitent Monk" or "Bellkeeper")
                duration *= .5f;
            if (disabledUntil <= Time.time + duration)
            {
                frozen = ice;
                disabledUntil = Time.time + duration;
            }
            if (state == State.Windup)
            {
                pose.CancelAttack();
                feedback.CancelWarning(transform);
            }
            StopManeuver();
            state = State.Pursue;
            nextStrike = Mathf.Max(nextStrike, disabledUntil + .12f);
        }

        private void ClearConditions()
        {
            disabledUntil = exposedUntil = poisonAt = 0f;
            poisonTicks = poisonDamage = 0;
            frozen = false;
        }

        public int ReceivePrimary(int damage)
        {
            bool critical = Exposed;
            int dealt = ReceiveHit(critical ? Mathf.RoundToInt(damage * 1.5f) : damage, critical);
            if (critical && dealt > 0)
                exposedUntil = 0f;
            return dealt;
        }

        public int ReceiveHit(int damage) => ReceiveHit(damage, false);

        private int ReceiveHit(int damage, bool critical)
        {
            if (boss)
                damage = boss.LimitDamage(damage);
            if (!Vitals.TakeDamage(damage, out int dealt))
                return 0;
            feedback.Hit(transform.position, dealt, critical: critical);
            if (Vitals.IsAlive && state != State.Windup
                && CombatTargeting.InRange(home, hero.transform.position, Vitals.Profile.LeashRange))
                state = State.Pursue;
            return dealt;
        }

        public void ResetEnemy()
        {
            ClearConditions();
            HasBeenDefeated = false;
            feedback.CancelWarning(transform);
            agent.enabled = false;
            transform.SetPositionAndRotation(home, homeRotation);
            Vitals.Restore();
            targetCollider.enabled = true;
            if (bowTarget)
                bowTarget.enabled = true;
            pose.SetFallen(false);
            state = State.Idle;
            nextPath = nextStrike = retreatUntil = retreatReady = nextSpecial = 0f;
            eliteStrike = specialReady = false;
            agent.stoppingDistance = normalStop;
            slowedUntil = 0f;
            agent.speed = MoveSpeed;
            if (boss)
                boss.ResetCycle();
            agent.enabled = true;
        }

        private void Navigate(Vector3 point)
        {
            if (Time.time < nextPath)
                return;
            nextPath = Time.time + .16f;
            agent.SetDestination(point);
        }

        private void Die()
        {
            ClearConditions();
            state = State.Idle;
            retreatUntil = 0f;
            HasBeenDefeated = true;
            respawnAt = Time.time + GameBalance.Settings.respawnSeconds;
            feedback.CancelWarning(transform);
            agent.enabled = false;
            targetCollider.enabled = false;
            if (bowTarget)
                bowTarget.enabled = false;
            pose.SetFallen(true);
            feedback.Fall(transform.position);
        }
    }
}
