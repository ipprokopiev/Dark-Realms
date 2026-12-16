using System;
using UnityEngine;

namespace DarkRealms
{
    public sealed class CombatVitals : MonoBehaviour
    {
        [SerializeField] private CombatProfile profile;
        public CombatProfile Profile => profile;
        public int Health { get; private set; }
        public float Mana { get; private set; }
        public bool IsAlive => Health > 0;
        public int MaxHealth => (baseHealthOverride ?? profile.Health) + bonusHealth;
        private int? baseHealthOverride;
        internal void SetBaseHealth(int value)
        {
            baseHealthOverride = value;
            Restore();
        }
        public int MaxMana => profile.Mana + bonusMana;
        public float LifeRegeneration { get; private set; }
        public event Action Died;
        private float recoverManaAt;
        private float invulnerableUntil;
        private float lastCombatAt, lifeRecoveryDelay, fractionalLife;
        private int bonusHealth, bonusMana, armor;

        public void Configure(CombatProfile source) => profile = source;

        private void Awake() => Restore();

        private void Update()
        {
            if (IsAlive && Mana < MaxMana && Time.time >= recoverManaAt)
                Mana = Mathf.Min(MaxMana, Mana + profile.ManaPerSecond * Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (!IsAlive || LifeRegeneration <= 0f)
                return;
            if (Health >= MaxHealth)
            {
                fractionalLife = 0f;
                return;
            }

            float eligibleTime = Mathf.Min(Time.deltaTime, Time.time - lastCombatAt - lifeRecoveryDelay);
            if (eligibleTime <= 0f)
                return;
            fractionalLife += LifeRegeneration * eligibleTime;
            int recovered = Mathf.FloorToInt(fractionalLife);
            if (recovered > 0)
            {
                Heal(recovered);
                fractionalLife -= recovered;
            }
        }

        public void MarkCombatActivity()
        {
            lastCombatAt = Time.time;
            fractionalLife = 0f;
        }

        public bool TrySpendMana(int amount)
        {
            if (!IsAlive || amount < 0 || Mana < amount)
                return false;
            Mana -= amount;
            recoverManaAt = Time.time + profile.ManaRecoveryDelay;
            return true;
        }

        public bool TakeDamage(int amount) => TakeDamage(amount, out _);

        public bool TakeDamage(int amount, out int damage)
        {
            damage = 0;
            if (!IsAlive || amount <= 0)
                return false;
            MarkCombatActivity();
            if (Time.time < invulnerableUntil)
                return false;

            damage = Mathf.Min(Health, amount - Mathf.Min(armor, amount / 2));
            Health -= damage;
            if (IsAlive && TryGetComponent<LocomotionPose>(out var pose))
                pose.Flinch();
            if (!IsAlive)
                Died?.Invoke();
            return true;
        }

        public void Restore()
        {
            Health = MaxHealth;
            Mana = MaxMana;
            recoverManaAt = 0f;
            invulnerableUntil = 0f;
            lastCombatAt = float.NegativeInfinity;
            fractionalLife = 0f;
        }

        public void Protect(float seconds) => invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);

        public void Heal(int amount)
        {
            if (IsAlive && amount > 0)
                Health = Mathf.Min(MaxHealth, Health + amount);
        }

        public void RestoreMana(int amount)
        {
            if (IsAlive && amount > 0)
                Mana = Mathf.Min(MaxMana, Mana + amount);
        }

        public void SetBonuses(int health, int mana, int damageReduction, float regeneration = 0f, float recoveryDelay = 0f)
        {
            bonusHealth = health;
            bonusMana = mana;
            armor = damageReduction;
            LifeRegeneration = Mathf.Max(0f, regeneration);
            lifeRecoveryDelay = Mathf.Max(0f, recoveryDelay);
            Health = Mathf.Min(Health, MaxHealth);
            Mana = Mathf.Min(Mana, MaxMana);
        }
    }
}
