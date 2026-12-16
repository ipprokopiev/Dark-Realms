using UnityEngine;

namespace DarkRealms
{
    [RequireComponent(typeof(CombatVitals), typeof(PlayerMotor), typeof(LocomotionPose))]
    public sealed class PlayerCombat : MonoBehaviour
    {
        private const float ArcaneEchoRadius = 3.2f;
        private const float InputBufferWindow = .28f;
        [SerializeField] private CombatFeedback feedback;
        [SerializeField] private CombatEncounter encounter;
        [SerializeField] private LayerMask obstacles;
        [SerializeField, Min(.1f)] private float stepDistance = 3.4f, stepCooldown = 1.05f, stepProtection = .24f;
        private PlayerMotor motor;
        private LocomotionPose pose;
        private HeroStats stats;
        private HeroProgression progression;
        private HeroInventory inventory;
        private readonly float[] cooldowns = new float[3 + ActiveSkillsCount];
        private const int ActiveSkillsCount = ClassSkills.PerClass * 3;
        private ActiveSkill charging;
        private RavenwatchEnemy target, strikeTarget;
        private bool casting;
        private bool finishingStrike;
        private Vector3 castPoint;
        private float nextPath, hitAt, readyAt;
        private float abilityReadyAt, primaryAbilityReadyAt, bufferedUntil;
        private ActiveSkill bufferedSkill;
        private Vector3 bufferedPoint;
        internal const float PerfectWindow = .20f;
        private const float CounterDuration = 2.5f;
        private float dodgeAt = float.NegativeInfinity;
        private Vector3 dodgeFrom, dodgeTo;
        private float counterUntil;
        public float CounterRemaining => Mathf.Max(0f, counterUntil - Time.time);
        private float nextStep;
        private float nextPotion;
        private float comboUntil;
        private int comboHits;
        private HeroClass comboClass;
        public CombatVitals Vitals { get; private set; }
        public CombatFeedback Feedback => feedback;
        public int ComboHits => Target && progression.Class == comboClass && Time.time <= comboUntil ? comboHits : 0;
        public RavenwatchEnemy Target => target && target.Vitals.IsAlive ? target : null;
        public bool CanMove => Vitals.IsAlive && !casting;
        private float AbilityReadyAt => Mathf.Max(abilityReadyAt, primaryAbilityReadyAt);
        public float DefaultStepCooldown => stepCooldown;
        private int BurstMana => GameBalance.Mana(ActiveSkill.VeilBurst, Vitals.Profile.Skill.ManaCost);
        private int StepMana => GameBalance.Mana(ActiveSkill.VeilStep, 0);
        public bool SkillReady => CanMove && Time.time >= AbilityReadyAt && Vitals.Mana >= BurstMana;
        public bool StepReady => CanMove && Time.time >= nextStep && Vitals.Mana >= StepMana;
        public float PotionCooldown => Mathf.Max(0f, nextPotion - Time.time);
        public int PotionCount(PotionKind kind) => inventory.PotionCount(kind);
        internal bool CanAimAt(Vector3 point, float range) =>
            CombatTargeting.CanReach(transform.position, point, range, obstacles);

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
            inventory = GetComponent<HeroInventory>();
            Vitals = GetComponent<CombatVitals>();
            Vitals.Died += Die;
        }

        private void OnDestroy() => Vitals.Died -= Die;

        private void Update()
        {
            if (!Vitals.IsAlive || Time.deltaTime == 0f)
                return;
            if (Target || strikeTarget || casting)
                Vitals.MarkCombatActivity();

            if (casting)
            {
                if (Time.time < hitAt)
                    return;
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

            var primary = Vitals.Profile.Primary;
            if (strikeTarget)
            {
                if (Time.time < hitAt)
                {
                    TurnTowardsStrike(strikeTarget.transform.position);
                    return;
                }

                ResolvePrimaryStrike();
                strikeTarget = null;
            }

            if (TryBufferedSkill())
                return;

            if (!Target)
            {
                if (!target)
                    return;
                motor.Stop();
                var next = encounter.FindNearbyThreat(transform.position, 4f, obstacles);
                if (!next || !SelectTarget(next))
                {
                    target = null;
                    return;
                }
            }

            if (CanReach(target, stats.PrimaryRange))
            {
                motor.Stop();
                bool facing = TurnTowardsStrike(target.transform.position);
                if (facing && Time.time >= readyAt && bufferedSkill == ActiveSkill.Empty)
                {
                    comboHits = ComboHits;
                    finishingStrike = comboHits == 2;
                    strikeTarget = target;
                    var hero = progression.Class;
                    bool caster = hero != HeroClass.Warrior;
                    float tempo = hero == HeroClass.Sorcerer ? .83f : hero == HeroClass.Necromancer ? .92f : 1f;
                    float windup = primary.Windup * tempo + (finishingStrike ? .055f : 0f);
                    hitAt = Time.time + windup;
                    primaryAbilityReadyAt = hitAt + .055f;
                    readyAt = hitAt + primary.Recovery * stats.MeleeRecoveryFactor * tempo
                        + (finishingStrike ? (caster ? .06f : .12f) : 0f);
                    bool unarmed = !caster && inventory.Equipped(EquipmentSlot.Weapon) == null;
                    if (stats.BowRange > 0)
                        pose.PlayEnemyAttack(LocomotionPose.EnemyMotion.Bow, windup);
                    else if (finishingStrike)
                        pose.PlayFinisher(hero, windup, unarmed);
                    else
                        pose.PlayAttack(windup + .19f, caster, reverse: comboHits == 1, withBareHands: unarmed);
                }
            }
            else if (Time.time >= nextPath)
            {
                nextPath = Time.time + .16f;
                motor.TryMove(target.transform.position, out _);
            }
        }

        private bool TurnTowardsStrike(Vector3 position)
        {
            var direction = position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < .001f)
                return true;
            var desired = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, Time.deltaTime * 820f);
            return Quaternion.Angle(transform.rotation, desired) < 22f;
        }

        private void ResolvePrimaryStrike()
        {
            var hero = progression.Class;
            bool finisher = finishingStrike && strikeTarget == target && hero == comboClass;
            Vector3 impact = strikeTarget.transform.position;
            if (stats.BowRange > 0)
            {
                var direction = impact - transform.position;
                direction.y = 0f;
                feedback.Arrow(transform.position, direction.normalized, Mathf.Min(stats.BowRange, direction.magnitude), obstacles);
            }
            else if (hero == HeroClass.Warrior)
                feedback.Swing(transform.position, transform.forward, stats.PrimaryRange, true, finisher);
            else
                feedback.Channel(impact, .53f, .22f);

            int damage = stats.MeleeDamage;
            if (finisher && hero != HeroClass.Sorcerer)
                damage = Mathf.RoundToInt(damage * (hero == HeroClass.Warrior ? 1.5f : 1.25f));
            bool counter = CounterRemaining > 0f;
            if (counter)
                damage = Mathf.RoundToInt(damage * 1.35f);
            int dealt = CanReach(strikeTarget, stats.PrimaryRange) ? strikeTarget.ReceivePrimary(damage) : 0;
            if (counter && dealt > 0)
            {
                counterUntil = 0f;
                feedback.Channel(impact, .92f, .22f);
            }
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
            if (!Vitals.IsAlive || !enemy || !enemy.Vitals.IsAlive)
                return false;
            ClearBufferedSkill();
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
                || !Vitals.TrySpendMana(BurstMana))
                return false;

            InterruptForAbility();
            motor.Stop();
            CombatTargeting.Face(transform, point);
            casting = true;
            charging = ActiveSkill.VeilBurst;
            castPoint = point;
            hitAt = Time.time + skill.Windup;
            abilityReadyAt = hitAt + GameBalance.Cooldown(ActiveSkill.VeilBurst, skill.Recovery);
            readyAt = hitAt + .12f;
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
                Time.time >= AbilityReadyAt && Time.time >= cooldowns[(int)skill] && Vitals.Mana >= ClassSkills.Get(skill).Mana;
        }

        public float CooldownRemaining(ActiveSkill skill)
        {
            if (skill == ActiveSkill.VeilStep)
                return Mathf.Max(0f, nextStep - Time.time);
            if (skill == ActiveSkill.VeilBurst)
                return Mathf.Max(0f, AbilityReadyAt - Time.time);
            return ClassSkills.IsClassSkill(skill) ? Mathf.Max(0f, Mathf.Max(AbilityReadyAt, cooldowns[(int)skill]) - Time.time) : 0f;
        }

        public bool RequestSkill(ActiveSkill skill, Vector3 point)
        {
            ClearBufferedSkill();
            if (TryUse(skill, point))
                return true;
            if (!Vitals.IsAlive || (skill != ActiveSkill.VeilBurst && skill != ActiveSkill.VeilStep && !ClassSkills.IsClassSkill(skill)))
                return false;
            float wait = Mathf.Max(CooldownRemaining(skill), casting ? hitAt - Time.time : 0f);
            if (wait <= 0f || wait > InputBufferWindow)
                return false;
            if ((skill == ActiveSkill.VeilBurst && Vitals.Mana < BurstMana) ||
                (skill == ActiveSkill.VeilStep && Vitals.Mana < StepMana))
                return false;
            if (ClassSkills.IsClassSkill(skill) && (!ClassSkills.Available(skill, progression.Class, progression.Level) ||
                    Vitals.Mana < ClassSkills.Get(skill).Mana))
                return false;
            bufferedSkill = skill;
            bufferedPoint = point;
            bufferedUntil = Time.time + InputBufferWindow;
            return true;
        }

        public void ClearBufferedSkill() => bufferedSkill = ActiveSkill.Empty;
        public bool IsBuffered(ActiveSkill skill) => skill != ActiveSkill.Empty && skill == bufferedSkill;

        private bool TryBufferedSkill()
        {
            if (bufferedSkill == ActiveSkill.Empty)
                return false;
            if (Time.time > bufferedUntil)
            {
                ClearBufferedSkill();
                return false;
            }
            if (!TryUse(bufferedSkill, bufferedPoint))
                return false;
            ClearBufferedSkill();
            return true;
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
                InterruptForAbility();
                FinishStep(before, design.Radius);
                ApplyUtilityDamage(skill, transform.position, design.Radius);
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
                abilityReadyAt = hitAt + .38f;
                readyAt = hitAt + .12f;
                pose.PlayAttack(.4f, true);
                feedback.Channel(point, design.Radius, .21f);
            }
            cooldowns[(int)skill] = Time.time + progression.ClassCooldown(skill);
            return true;
        }

        private void ApplyClassSkill(ClassSkill skill)
        {
            feedback.Burst(castPoint, skill.Radius);
            if (!ClassSkills.DealsDamage(skill.Effect))
                ApplyUtilityDamage(charging, castPoint, skill.Radius);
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
                    skill.Effect == SkillEffect.Slow, source: charging);
                if (skill.Effect == SkillEffect.Drain)
                    Vitals.Heal(dealt / 2);
            }
        }

        private void ApplyUtilityDamage(ActiveSkill skill, Vector3 center, float radius)
        {
            int damage = GameBalance.Damage(skill, 0);
            if (damage > 0)
                encounter.HitArea(center, radius, damage, obstacles);
        }

        public void CancelAttack()
        {
            ClearBufferedSkill();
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
            primaryAbilityReadyAt = 0f;
        }

        public bool TryStep(Vector3 toward)
        {
            if (!StepReady)
                return false;
            Vector3 before = transform.position;
            if (!motor.StepToward(toward, stepDistance))
                return false;
            if (StepMana > 0)
                Vitals.TrySpendMana(StepMana);
            InterruptForAbility();
            dodgeAt = Time.time;
            dodgeFrom = before;
            dodgeTo = transform.position;
            FinishStep(before, .49f);
            Vitals.Protect(stepProtection);
            nextStep = Time.time + GameBalance.Cooldown(ActiveSkill.VeilStep, stepCooldown);
            ApplyUtilityDamage(ActiveSkill.VeilStep, transform.position, .49f);
            return true;
        }

        // Use the scheduled impact, independent of Update order and frame length.
        internal void CheckDodge(float impactTime, float windup, Vector3 attacker, float reach,
            Vector3 origin, Vector3 facing, BossMove? area)
        {
            float lead = impactTime - dodgeAt;
            if (!Vitals.IsAlive || lead < 0f || lead > Mathf.Min(PerfectWindow, windup) ||
                !Threatened(dodgeFrom) || Threatened(dodgeTo))
                return;

            dodgeAt = float.NegativeInfinity;
            counterUntil = Time.time + CounterDuration;
            feedback.Channel(transform.position, .82f, .32f);

            bool Threatened(Vector3 point) =>
                (area.HasValue ? area.Value.Contains(origin, facing, point) :
                    CombatTargeting.InMeleeArc(origin, facing, point)) &&
                CombatTargeting.CanReach(attacker, point, reach, obstacles);
        }

        internal void ResetCounter()
        {
            dodgeAt = float.NegativeInfinity;
            counterUntil = 0f;
        }

        private void FinishStep(Vector3 before, float radius)
        {
            CombatTargeting.Face(transform, transform.position + (transform.position - before));
            pose.PlayDodge(before);
            feedback.StepTrail(before, transform.position, radius);
            nextPath = Time.time + .18f;
            readyAt = Time.time + .12f;
        }

        public void RecoverAtCheckpoint()
        {
            ResetCounter();
            CancelAttack();
            casting = false;
            readyAt = abilityReadyAt = 0f;
            nextStep = nextPotion = 0f;
            System.Array.Clear(cooldowns, 0, cooldowns.Length);
            Vitals.Restore();
            pose.SetFallen(false);
            motor.ResetToSpawn();
            feedback.Clear();
        }

        public bool CanDrinkPotion(PotionKind kind) => PotionBlock(kind) == PotionUseBlock.None;

        internal PotionUseBlock PotionBlock(PotionKind kind)
        {
            if (!Vitals.IsAlive)
                return PotionUseBlock.Defeated;
            if (PotionCooldown > 0f)
                return PotionUseBlock.Cooldown;
            if (PotionCount(kind) == 0)
                return PotionUseBlock.Empty;
            bool full = kind == PotionKind.Life ? Vitals.Health >= Vitals.MaxHealth : Vitals.Mana >= Vitals.MaxMana;
            return full ? PotionUseBlock.Full : PotionUseBlock.None;
        }

        public bool TryDrinkPotion(PotionKind kind)
        {
            if (!CanDrinkPotion(kind) || !inventory.ConsumePotion(kind))
                return false;
            nextPotion = Time.time + Potions.Cooldown;
            int recovery = Potions.RecoveryAmount(kind, Vitals);
            int healed = 0;
            if (kind == PotionKind.Life)
            {
                int before = Vitals.Health;
                Vitals.Heal(recovery);
                healed = Vitals.Health - before;
            }
            else
                Vitals.RestoreMana(recovery);
            feedback.PotionSwell(transform.position, kind, healed);
            return true;
        }

        private bool CanReach(RavenwatchEnemy enemy, float range) => enemy.Vitals.IsAlive &&
            CombatTargeting.CanReach(transform.position, enemy.transform.position, range, obstacles);

        private void Die()
        {
            ResetCounter();
            CancelAttack();
            casting = false;
            motor.Stop();
            pose.SetFallen(true);
            feedback.Fall(transform.position);
        }
    }
}
