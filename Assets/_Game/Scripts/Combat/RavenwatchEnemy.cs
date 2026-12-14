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
        [SerializeField] private LayerMask obstacles;
        private NavMeshAgent agent;
        private LocomotionPose pose;
        private BossCombat boss;
        private Vector3 home, strikeOrigin, strikeForward;
        private Quaternion homeRotation;
        private float nextPath, hitAt, nextStrike;
        private float slowedUntil;
        private float respawnAt;
        private const float RespawnSeconds = 60f;
        private const float RespawnDistance = 12f;
        public bool HasBeenDefeated { get; private set; }
        public bool HiddenByFog { get; private set; }

        internal void SetFogVisible(bool visible)
        {
            if (HiddenByFog == !visible)
                return;
            HiddenByFog = !visible;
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
                if (!boss && Time.time >= respawnAt && !CombatTargeting.InRange(home, hero.transform.position, RespawnDistance)
                    && !CombatTargeting.InRange(transform.position, hero.transform.position, RespawnDistance))
                {
                    ResetEnemy();
                    HasBeenDefeated = true;
                }
                return;
            }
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
                if (state != State.Idle)
                    state = State.Return;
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
                    if (CombatTargeting.CanReach(transform.position, playerPosition, primary.Range, obstacles))
                    {
                        agent.ResetPath();
                        CombatTargeting.Face(transform, playerPosition);
                        if (Time.time >= nextStrike)
                        {
                            hitAt = Time.time + primary.Windup;
                            strikeOrigin = transform.position;
                            strikeForward = transform.forward;
                            pose.PlayEnemyAttack(attackMotion, primary.Windup);
                            if (attackMotion == Bow)
                                feedback.ArrowWarning(transform, strikeOrigin, strikeForward, primary.Range, ArrowHalfWidth, primary.Windup);
                            else
                                feedback.MeleeWarning(strikeOrigin, strikeForward, primary.Range, primary.Windup, transform);
                            state = State.Windup;
                        }
                    }
                    else
                        Navigate(playerPosition);
                    break;
                case State.Windup:
                    if (Time.time >= hitAt)
                    {
                        bool inAttack;
                        if (attackMotion == Bow)
                        {
                            feedback.Arrow(strikeOrigin, strikeForward, primary.Range, obstacles);
                            var lane = new BossMove(null, BossShape.Lane, primary.Range, ArrowHalfWidth, 0f, 0f, 0);
                            inAttack = lane.Contains(strikeOrigin, strikeForward, playerPosition);
                        }
                        else
                        {
                            feedback.Swing(strikeOrigin, strikeForward, primary.Range, false);
                            inAttack = CombatTargeting.InMeleeArc(strikeOrigin, strikeForward, playerPosition);
                        }
                        if (inAttack &&
                            CombatTargeting.CanReach(strikeOrigin, playerPosition, primary.Range, obstacles) &&
                            hero.TakeDamage(BalanceRule != null && BalanceRule.health > 0 && BalanceRule.damage >= 0
                                ? Mathf.Clamp(BalanceRule.damage, 0, 10000) : primary.Damage, out int dealt))
                            feedback.Hit(playerPosition, dealt, hero: true);
                        nextStrike = Time.time + primary.Recovery;
                        state = State.Pursue;
                    }
                    break;
                case State.Return:
                    if (CombatTargeting.InRange(transform.position, home, .45f))
                    {
                        agent.ResetPath();
                        transform.rotation = homeRotation;
                        state = State.Idle;
                    }
                    else
                        Navigate(home);
                    break;
            }
        }

        public void Slow(float seconds)
        {
            if (!Vitals.IsAlive)
                return;
            slowedUntil = Mathf.Max(slowedUntil, Time.time + seconds);
            agent.speed = MoveSpeed * (boss ? .82f : .52f);
        }

        public int ReceiveHit(int damage)
        {
            if (boss)
                damage = boss.LimitDamage(damage);
            if (!Vitals.TakeDamage(damage, out int dealt))
                return 0;
            feedback.Hit(transform.position, dealt);
            if (Vitals.IsAlive && state != State.Windup
                && CombatTargeting.InRange(home, hero.transform.position, Vitals.Profile.LeashRange))
                state = State.Pursue;
            return dealt;
        }

        public void ResetEnemy()
        {
            HasBeenDefeated = false;
            feedback.CancelWarning(transform);
            agent.enabled = false;
            transform.SetPositionAndRotation(home, homeRotation);
            Vitals.Restore();
            targetCollider.enabled = true;
            pose.SetFallen(false);
            state = State.Idle;
            nextPath = nextStrike = 0f;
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
            HasBeenDefeated = true;
            respawnAt = Time.time + RespawnSeconds;
            feedback.CancelWarning(transform);
            agent.enabled = false;
            targetCollider.enabled = false;
            pose.SetFallen(true);
            feedback.Fall(transform.position);
        }
    }
}
