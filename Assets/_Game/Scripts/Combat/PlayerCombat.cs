using UnityEngine;

namespace DarkRealms
{
    [RequireComponent(typeof(CombatVitals), typeof(PlayerMotor), typeof(LocomotionPose))]
    public sealed class PlayerCombat : MonoBehaviour
    {
        private const float ArcaneEchoRadius = 3.2f;
        [SerializeField] private CombatFeedback feedback;
        [SerializeField] private CombatEncounter encounter;
        [SerializeField] private LayerMask obstacles;
        [SerializeField, Min(.1f)] private float stepDistance = 3.4f, stepCooldown = 1.05f, stepProtection = .24f;
        private PlayerMotor motor;
        private LocomotionPose pose;
        private HeroStats stats;
        private HeroProgression progression;
        private readonly float[] cooldowns = new float[3 + ActiveSkillsCount];
        private const int ActiveSkillsCount = ClassSkills.PerClass * 3;
        private ActiveSkill charging;
        private RavenwatchEnemy target, strikeTarget;
        private bool casting;
        private bool finishingStrike;
        private Vector3 castPoint;
        private float nextPath, hitAt, readyAt;
        private float nextStep;
        private float comboUntil;
        private int comboHits;
        private HeroClass comboClass;
        public CombatVitals Vitals { get; private set; }
        public CombatFeedback Feedback => feedback;
        public int ComboHits => Target && progression.Class == comboClass && Time.time <= comboUntil ? comboHits : 0;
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
            progression = GetComponent<HeroProgression>();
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
                    if (charging == ActiveSkill.VeilBurst)
                    {
                        var skill = Vitals.Profile.Skill;
                        feedback.Burst(castPoint, skill.Radius);
                        encounter.HitArea(castPoint, skill.Radius, stats.SkillDamage, obstacles);
                    }
                    else
                        ApplyClassSkill(ClassSkills.Get(charging));
                    casting = false;
                }
                return;
            }

            var primary = Vitals.Profile.Primary;
            if (strikeTarget)
            {
                if (Time.time < hitAt)
                    return;

                ResolvePrimaryStrike();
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

            if (CanReach(target, stats.PrimaryRange))
            {
                motor.Stop();
                CombatTargeting.Face(transform, target.transform.position);
                if (Time.time >= readyAt)
                {
                    comboHits = ComboHits;
                    finishingStrike = comboHits == 2;
                    strikeTarget = target;
                    var hero = progression.Class;
                    bool caster = hero != HeroClass.Warrior;
                    float tempo = hero == HeroClass.Sorcerer ? .83f : hero == HeroClass.Necromancer ? .92f : 1f;
                    float windup = primary.Windup * tempo;
                    hitAt = Time.time + windup;
                    readyAt = hitAt + primary.Recovery * stats.MeleeRecoveryFactor * tempo
                        + (finishingStrike ? (caster ? .06f : .12f) : 0f);
                    pose.PlayAttack(windup + .19f, caster, reverse: comboHits == 1);
                }
            }
            else if (Time.time >= nextPath)
            {
                nextPath = Time.time + .16f;
                motor.TryMove(target.transform.position, out _);
            }
        }

        private void ResolvePrimaryStrike()
        {
            var hero = progression.Class;
            bool finisher = finishingStrike && strikeTarget == target && hero == comboClass;
            Vector3 impact = strikeTarget.transform.position;
            if (hero == HeroClass.Warrior)
                feedback.Swing(transform.position, transform.forward, stats.PrimaryRange, true, finisher);
            else
                feedback.Channel(impact, .53f, .22f);

            int damage = stats.MeleeDamage;
            if (finisher && hero != HeroClass.Sorcerer)
                damage = Mathf.RoundToInt(damage * (hero == HeroClass.Warrior ? 1.5f : 1.25f));
            int dealt = CanReach(strikeTarget, stats.PrimaryRange) ? strikeTarget.ReceiveHit(damage) : 0;
            if (dealt > 0 && finisher)
                ApplyFinisher(hero, impact, dealt);

            int previousHits = hero == comboClass ? comboHits : 0;
            comboHits = dealt > 0 && strikeTarget == target && !finisher ? previousHits + 1 : 0;
            comboClass = hero;
            comboUntil = Time.time + (hero == HeroClass.Warrior ? 1.15f : 1.8f);
        }

        private void ApplyFinisher(HeroClass hero, Vector3 impact, int dealt)
        {
            if (hero == HeroClass.Sorcerer)
            {
                feedback.ArcaneEcho(impact, ArcaneEchoRadius);
                encounter.HitArea(impact, ArcaneEchoRadius, Mathf.Max(1, Mathf.RoundToInt(stats.MeleeDamage * .65f)),
                    obstacles, except: strikeTarget);
            }
            else if (hero == HeroClass.Necromancer)
            {
                int before = Vitals.Health;
                Vitals.Heal(dealt / 2);
                feedback.SoulSiphon(impact, transform.position, Vitals.Health - before);
            }
        }

        public bool SelectTarget(RavenwatchEnemy enemy)
        {
            if (!CanMove || !enemy || !enemy.Vitals.IsAlive)
                return false;
            if (target != enemy)
                comboHits = 0;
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

            InterruptForAbility();
            motor.Stop();
            CombatTargeting.Face(transform, point);
            casting = true;
            charging = ActiveSkill.VeilBurst;
            castPoint = point;
            hitAt = Time.time + skill.Windup;
            readyAt = hitAt + skill.Recovery;
            pose.PlayAttack(skill.Windup + .2f, true);
            feedback.Channel(point, skill.Radius, skill.Windup);
            return true;
        }

        public bool IsReady(ActiveSkill skill)
        {
            if (skill == ActiveSkill.VeilBurst)
                return SkillReady;
            if (skill == ActiveSkill.VeilStep)
                return StepReady;
            return CanMove && ClassSkills.IsClassSkill(skill) && ClassSkills.Available(skill, progression.Class, progression.Level) &&
                Time.time >= readyAt && Time.time >= cooldowns[(int)skill] && Vitals.Mana >= ClassSkills.Get(skill).Mana;
        }

        public float CooldownRemaining(ActiveSkill skill)
        {
            if (skill == ActiveSkill.VeilStep)
                return Mathf.Max(0f, nextStep - Time.time);
            if (skill == ActiveSkill.VeilBurst)
                return Mathf.Max(0f, readyAt - Time.time);
            return ClassSkills.IsClassSkill(skill) ? Mathf.Max(0f, Mathf.Max(readyAt, cooldowns[(int)skill]) - Time.time) : 0f;
        }

        public bool TryUse(ActiveSkill skill, Vector3 point)
        {
            if (skill == ActiveSkill.VeilBurst)
                return TryCast(point);
            if (skill == ActiveSkill.VeilStep)
                return TryStep(point);
            if (!IsReady(skill))
                return false;
            var design = ClassSkills.Get(skill);
            if (design.Effect == SkillEffect.Step)
            {
                Vector3 before = transform.position;
                if (!motor.StepToward(point, design.Range))
                    return false;
                Vitals.TrySpendMana(design.Mana);
                Vitals.Protect(.28f);
                feedback.Channel(before, .65f, .25f);
                feedback.Channel(transform.position, design.Radius, .28f);
                InterruptForAbility();
                nextPath = Time.time + .2f;
            }
            else
            {
                if (design.Range == 0f)
                    point = transform.position;
                else if (!CombatTargeting.CanReach(transform.position, point, design.Range, obstacles))
                    return false;
                Vitals.TrySpendMana(design.Mana);
                InterruptForAbility();
                motor.Stop();
                CombatTargeting.Face(transform, point);
                casting = true;
                charging = skill;
                castPoint = point;
                hitAt = Time.time + .21f;
                readyAt = hitAt + .38f;
                pose.PlayAttack(.4f, true);
                feedback.Channel(point, design.Radius, .21f);
            }
            cooldowns[(int)skill] = Time.time + design.Cooldown;
            return true;
        }

        private void ApplyClassSkill(ClassSkill skill)
        {
            feedback.Burst(castPoint, skill.Radius);
            if (skill.Effect == SkillEffect.Ward)
                Vitals.Protect(skill.Power);
            else if (skill.Effect == SkillEffect.Heal)
                Vitals.Heal(skill.Power + progression.Attribute(HeroAttribute.Vitality));
            else
            {
                int bonus = progression.Class == HeroClass.Warrior
                    ? progression.Attribute(HeroAttribute.Strength)
                    : progression.Attribute(HeroAttribute.Intelligence);
                int dealt = encounter.HitArea(castPoint, skill.Radius, skill.Power + bonus * 2, obstacles,
                    skill.Effect == SkillEffect.Slow);
                if (skill.Effect == SkillEffect.Drain)
                    Vitals.Heal(dealt / 2);
            }
        }

        public void CancelAttack()
        {
            InterruptStrike();
            target = null;
            comboHits = 0;
        }

        private void InterruptForAbility()
        {
            if (progression.Class == HeroClass.Warrior)
                CancelAttack();
            else
                InterruptStrike();
        }

        private void InterruptStrike()
        {
            if (strikeTarget)
                pose.CancelAttack();
            strikeTarget = null;
        }

        public bool TryStep(Vector3 toward)
        {
            if (!StepReady)
                return false;
            Vector3 before = transform.position;
            if (!motor.StepToward(toward, stepDistance))
                return false;
            InterruptForAbility();
            nextPath = Time.time + .2f;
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
            System.Array.Clear(cooldowns, 0, cooldowns.Length);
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
