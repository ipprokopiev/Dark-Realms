using UnityEngine;
using UnityEngine.AI;
using static DarkRealms.LocomotionPose.EnemyMotion;

namespace DarkRealms
{
    [RequireComponent(typeof(RavenwatchEnemy))]
    public sealed class BossCombat : MonoBehaviour
    {
        [SerializeField] private BossDefinition definition;
        [SerializeField] private CombatVitals hero;
        [SerializeField] private CombatFeedback feedback;
        [SerializeField] private LayerMask obstacles;
        [SerializeField] private bool pursues;
        [SerializeField] private WorldSite[] wards = System.Array.Empty<WorldSite>();
        private NavMeshAgent agent;
        private LocomotionPose pose;
        private Vector3 origin, direction, home;
        private float due, ready, repathAt;
        private int next;
        private bool windingUp;
        public BossDefinition Definition => definition;

        private BossMove BalancedMove(BossMove move, int phase)
        {
            var rules = GetComponent<RavenwatchEnemy>().BalanceRule?.moves;
            if (rules == null)
                return move;
            var rule = System.Array.Find(rules, candidate => candidate != null && candidate.phase == phase &&
                candidate.name == move.Name);
            if (rule == null)
                return move;
            move.Damage = Mathf.Clamp(rule.damage, 0, 10000);
            move.Reach = Mathf.Clamp(rule.reach, .1f, 50f);
            move.Size = Mathf.Clamp(rule.size, .05f, 30f);
            move.Windup = Mathf.Clamp(rule.windup, .05f, 30f);
            move.Recovery = Mathf.Clamp(rule.recovery, .05f, 60f);
            return move;
        }
        private BossMove pending;
        public CombatVitals Vitals { get; private set; }
        public string Title => definition.Title;
        public string PhaseName => definition.PhaseName(Phase);
        public int Phase { get; private set; } = 1;
        public bool Engaged { get; private set; }
        public int WardsRemaining { get; private set; }
        public string TelegraphName => windingUp ? pending.Name : null;
        public float TelegraphRemaining => windingUp ? Mathf.Max(0f, due - Time.time) : 0f;
        public Vector3 TelegraphOrigin => origin;
        public Vector3 TelegraphDirection => direction;
        public BossMove TelegraphMove => pending;

        public void Configure(BossDefinition design, CombatVitals target, CombatFeedback effects, LayerMask walls, bool mobile)
        {
            definition = design;
            hero = target;
            feedback = effects;
            obstacles = walls;
            pursues = mobile;
        }

        public void ConfigureWards(WorldSite[] anchors) => wards = anchors;

        public int LimitDamage(int damage) => Phase != 1 || wards.Length == 0 ? damage :
            Mathf.Min(damage, Mathf.Max(0, Vitals.Health - Mathf.FloorToInt(Vitals.MaxHealth * definition.Threshold)));

        public bool BreakWard(WorldSite ward)
        {
            if (!Engaged || WardsRemaining == 0 || !ward.gameObject.activeSelf || System.Array.IndexOf(wards, ward) < 0)
                return false;

            ward.gameObject.SetActive(false);
            feedback.Burst(ward.transform.position, .95f);
            if (--WardsRemaining == 0)
                BeginSecondPhase();
            return true;
        }

        private void Awake()
        {
            Vitals = GetComponent<CombatVitals>();
            agent = GetComponent<NavMeshAgent>();
            pose = GetComponent<LocomotionPose>();
            home = transform.position;
        }

        private void Update()
        {
            Vector3 target = hero.transform.position;
            if (!Vitals.IsAlive || GetComponent<RavenwatchEnemy>().HiddenByFog || !hero.IsAlive || !agent.isOnNavMesh ||
                !CombatTargeting.InRange(home, target, Vitals.Profile.LeashRange))
            {
                if (Engaged)
                {
                    pose.CancelAttack();
                    feedback.CancelWarning(transform);
                    windingUp = false;
                    Engaged = false;
                    if (agent.isOnNavMesh)
                        agent.SetDestination(home);
                }
                return;
            }

            if (!Engaged)
            {
                if (!CombatTargeting.CanReach(transform.position, target, Vitals.Profile.DetectionRange, obstacles))
                    return;
                Engaged = true;
                ready = Time.time + 1.05f;
            }

            hero.MarkCombatActivity();
            if (windingUp)
            {
                if (Time.time >= due)
                    Strike(target);
                return;
            }
            if (Phase == 1 && Vitals.Health <= Vitals.MaxHealth * definition.Threshold)
            {
                if (wards.Length == 0)
                    BeginSecondPhase();
                else if (WardsRemaining == 0)
                {
                    WardsRemaining = wards.Length;
                    foreach (var ward in wards)
                        ward.gameObject.SetActive(true);
                    agent.ResetPath();
                    ready = Time.time + 1.65f;
                    feedback.Burst(transform.position, 2.3f);
                }
            }
            if (Time.time < ready)
                return;

            if (WardsRemaining > 0)
            {
                var pressure = BalancedMove(definition.Moves(2)[0], 2);
                if (CombatTargeting.CanReach(transform.position, target, pressure.Reach, obstacles))
                    Warn(pressure, target);
                return;
            }

            var moves = definition.Moves(Phase);
            for (int attempt = 0; attempt < moves.Length; attempt++)
            {
                int index = (next + attempt) % moves.Length;
                var attack = BalancedMove(moves[index], Phase);
                if (!CombatTargeting.CanReach(transform.position, target, attack.Reach, obstacles))
                    continue;
                next = (index + 1) % moves.Length;
                Warn(attack, target);
                return;
            }
            if (pursues && Time.time >= repathAt)
            {
                repathAt = Time.time + .2f;
                agent.SetDestination(target);
            }
        }

        public void ResetCycle()
        {
            Engaged = windingUp = false;
            Phase = 1;
            next = 0;
            ready = repathAt = 0f;
            WardsRemaining = 0;
            foreach (var ward in wards)
                ward.gameObject.SetActive(false);
        }

        private void BeginSecondPhase()
        {
            Phase = 2;
            next = 0;
            ready = Time.time + .85f;
            feedback.Burst(transform.position, 2.3f);
        }

        private void Warn(BossMove attack, Vector3 target)
        {
            agent.ResetPath();
            CombatTargeting.Face(transform, target);
            pending = attack;
            origin = attack.Shape == BossShape.AtTarget ? target : transform.position;
            direction = transform.forward;
            windingUp = true;
            due = Time.time + attack.Windup;
            var motion = (name == "Queen Elara", attack.Shape) switch
            {
                (true, BossShape.AroundCaster) => RoyalSweep,
                (true, BossShape.AtTarget) => RoyalCast,
                (true, _) => RoyalDrive,
                (_, BossShape.AroundCaster) => BossSweep,
                (_, BossShape.AtTarget) => BossCast,
                _ => BossDrive
            };
            if (attack.Name is "Funeral Toll" or "Last Toll")
                motion = Bell;
            pose.PlayEnemyAttack(motion, attack.Windup);
            feedback.BossMark(attack, origin, direction, attack.Windup, false, transform);
        }

        private void Strike(Vector3 target)
        {
            feedback.BossMark(pending, origin, direction, .3f, true);
            if (pending.Contains(origin, direction, target) &&
                CombatTargeting.CanReach(transform.position, target, pending.Reach + pending.Size, obstacles))
            {
                if (hero.TakeDamage(pending.Damage, out int dealt))
                    feedback.Hit(target, dealt, hero: true);
            }
            else if (pending.Damage > 0 && hero.TryGetComponent<PlayerCombat>(out var defender))
                defender.CheckDodge(due, pending.Windup, transform.position, pending.Reach + pending.Size,
                    origin, direction, pending);
            windingUp = false;
            ready = Time.time + pending.Recovery;
        }
    }
}
