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
        public event Action Died;
        private float recoverManaAt;

        public void Configure(CombatProfile source) => profile = source;

        private void Awake() => Restore();

        private void Update()
        {
            if (IsAlive && Mana < profile.Mana && Time.time >= recoverManaAt)
                Mana = Mathf.Min(profile.Mana, Mana + profile.ManaPerSecond * Time.deltaTime);
        }

        public bool TrySpendMana(int amount)
        {
            if (!IsAlive || amount < 0 || Mana < amount)
                return false;
            Mana -= amount;
            recoverManaAt = Time.time + profile.ManaRecoveryDelay;
            return true;
        }

        public bool TakeDamage(int amount)
        {
            if (!IsAlive || amount <= 0)
                return false;

            Health = Mathf.Max(0, Health - amount);
            if (!IsAlive)
                Died?.Invoke();
            return true;
        }

        public void Restore()
        {
            Health = profile.Health;
            Mana = profile.Mana;
            recoverManaAt = 0f;
        }
    }
}
