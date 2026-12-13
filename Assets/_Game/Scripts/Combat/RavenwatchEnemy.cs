using UnityEngine;
using UnityEngine.AI;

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
        private State state;
        public CombatVitals Vitals { get; private set; }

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
            home = transform.position;
            homeRotation = transform.rotation;
            agent.speed = Vitals.Profile.MoveSpeed;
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
                agent.speed = Vitals.Profile.MoveSpeed;
            }
            if (boss || !Vitals.IsAlive || !agent.isOnNavMesh)
                return;

            var primary = Vitals.Profile.Primary;
            Vector3 playerPosition = hero.transform.position;
            if (!hero.IsAlive || !CombatTargeting.InRange(home, playerPosition, Vitals.Profile.LeashRange))
            {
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
                            pose.PlayAttack(primary.Windup + .22f);
                            feedback.MeleeWarning(strikeOrigin, strikeForward, primary.Range, primary.Windup);
                            state = State.Windup;
                        }
                    }
                    else
                        Navigate(playerPosition);
                    break;
                case State.Windup:
                    if (Time.time >= hitAt)
                    {
                        feedback.Swing(strikeOrigin, strikeForward, primary.Range, false);
                        if (CombatTargeting.InMeleeArc(strikeOrigin, strikeForward, playerPosition) &&
                            CombatTargeting.CanReach(strikeOrigin, playerPosition, primary.Range, obstacles) &&
                            hero.TakeDamage(primary.Damage, out int dealt))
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
            agent.speed = Vitals.Profile.MoveSpeed * (boss ? .82f : .52f);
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
            agent.enabled = false;
            transform.SetPositionAndRotation(home, homeRotation);
            Vitals.Restore();
            targetCollider.enabled = true;
            pose.SetFallen(false);
            state = State.Idle;
            nextPath = nextStrike = 0f;
            slowedUntil = 0f;
            agent.speed = Vitals.Profile.MoveSpeed;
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
            agent.enabled = false;
            targetCollider.enabled = false;
            pose.SetFallen(true);
            feedback.Fall(transform.position);
        }
    }
}
