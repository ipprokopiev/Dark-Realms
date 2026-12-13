using UnityEngine;

namespace DarkRealms
{
    [RequireComponent(typeof(CombatVitals), typeof(PlayerMotor), typeof(LocomotionPose))]
    public sealed class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private CombatFeedback feedback;
        [SerializeField] private CombatEncounter encounter;
        [SerializeField] private LayerMask obstacles;
        [SerializeField, Min(.1f)] private float stepDistance = 3.4f, stepCooldown = 1.05f, stepProtection = .24f;
        private PlayerMotor motor;
        private LocomotionPose pose;
        private HeroStats stats;
        private RavenwatchEnemy target, strikeTarget;
        private bool casting;
        private Vector3 castPoint;
        private float nextPath, hitAt, readyAt;
        private float nextStep;
        public CombatVitals Vitals { get; private set; }
        public RavenwatchEnemy Target => target && target.Vitals.IsAlive ? target : null;
        public bool CanMove => Vitals.IsAlive && !casting;
        public bool SkillReady => CanMove && Time.time >= readyAt && Vitals.Mana >= Vitals.Profile.Skill.ManaCost;
        public bool StepReady => CanMove && Time.time >= nextStep;

        public void Configure(CombatFeedback effects, CombatEncounter battle, LayerMask obstructionMask)
        {
            feedback = effects;
            encounter = battle;
            obstacles = obstructionMask;
        }

        private void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            pose = GetComponent<LocomotionPose>();
            stats = GetComponent<HeroStats>();
            Vitals = GetComponent<CombatVitals>();
            Vitals.Died += Die;
        }

        private void OnDestroy() => Vitals.Died -= Die;

        private void Update()
        {
            if (!Vitals.IsAlive)
                return;

            if (casting)
            {
                if (Time.time >= hitAt)
                {
                    var skill = Vitals.Profile.Skill;
                    feedback.Burst(castPoint, skill.Radius);
                    encounter.HitArea(castPoint, skill.Radius, stats.SkillDamage, obstacles);
                    casting = false;
                }
                return;
            }

            var primary = Vitals.Profile.Primary;
            if (strikeTarget)
            {
                if (Time.time < hitAt)
                    return;

                feedback.Swing(transform.position, transform.forward, primary.Range, true);
                if (CanReach(strikeTarget, primary.Range))
                    strikeTarget.ReceiveHit(stats.MeleeDamage);
                strikeTarget = null;
            }

            if (!Target)
            {
                if (target)
                {
                    motor.Stop();
                    target = null;
                }
                return;
            }

            if (CanReach(target, primary.Range))
            {
                motor.Stop();
                CombatTargeting.Face(transform, target.transform.position);
                if (Time.time >= readyAt)
                {
                    strikeTarget = target;
                    hitAt = Time.time + primary.Windup;
                    readyAt = hitAt + primary.Recovery * stats.MeleeRecoveryFactor;
                    pose.PlayAttack(primary.Windup + .19f);
                }
            }
            else if (Time.time >= nextPath)
            {
                nextPath = Time.time + .16f;
                motor.TryMove(target.transform.position, out _);
            }
        }

        public bool SelectTarget(RavenwatchEnemy enemy)
        {
            if (!CanMove || !enemy || !enemy.Vitals.IsAlive)
                return false;
            target = enemy;
            nextPath = 0f;
            return true;
        }

        public bool TryCast(Vector3 point)
        {
            var skill = Vitals.Profile.Skill;
            if (!SkillReady || !CombatTargeting.CanReach(transform.position, point, skill.Range, obstacles)
                || !Vitals.TrySpendMana(skill.ManaCost))
                return false;

            CancelAttack();
            motor.Stop();
            CombatTargeting.Face(transform, point);
            casting = true;
            castPoint = point;
            hitAt = Time.time + skill.Windup;
            readyAt = hitAt + skill.Recovery;
            pose.PlayAttack(skill.Windup + .2f, true);
            feedback.Channel(point, skill.Radius, skill.Windup);
            return true;
        }

        public void CancelAttack()
        {
            target = null;
            strikeTarget = null;
        }

        public bool TryStep(Vector3 toward)
        {
            if (!StepReady)
                return false;
            Vector3 before = transform.position;
            if (!motor.StepToward(toward, stepDistance))
                return false;
            CancelAttack();
            feedback.Channel(before, .65f, .22f);
            feedback.Channel(transform.position, .49f, .23f);
            Vitals.Protect(stepProtection);
            nextStep = Time.time + stepCooldown;
            return true;
        }

        public void RecoverAtCheckpoint()
        {
            CancelAttack();
            casting = false;
            readyAt = 0f;
            nextStep = 0f;
            Vitals.Restore();
            pose.SetFallen(false);
            motor.ResetToSpawn();
            feedback.Clear();
        }

        private bool CanReach(RavenwatchEnemy enemy, float range) => enemy.Vitals.IsAlive &&
            CombatTargeting.CanReach(transform.position, enemy.transform.position, range, obstacles);

        private void Die()
        {
            CancelAttack();
            casting = false;
            motor.Stop();
            pose.SetFallen(true);
            feedback.Fall(transform.position);
        }
    }
}
