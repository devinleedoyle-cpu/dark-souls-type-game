using System;
using UnityEngine;

namespace Souls
{
    public enum Team { Player, Enemy, Neutral }

    /// <summary>
    /// Generic hit-point container used by both the player and enemies.
    /// Raises events that the UI, VFX and AI listen to.
    /// </summary>
    public class Health : MonoBehaviour
    {
        [SerializeField] protected int maxHealth = 100;

        public int CurrentHealth { get; protected set; }
        public int MaxHealth => maxHealth;
        public bool IsDead => CurrentHealth <= 0;

        public Team Team = Team.Neutral;

        public event Action<Health, int> OnDamaged;       // (health component, amount taken)
        public event Action<Health> OnHealed;
        public event Action<Health> OnDied;

        protected virtual void Awake()
        {
            CurrentHealth = maxHealth;
        }

        public virtual void TakeDamage(int amount, Vector3 hitPoint)
        {
            if (IsDead || amount <= 0) return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);

            // Feedback: enemies flash gold numbers, the player flashes red.
            DamageNumbers.Spawn(
                hitPoint + Vector3.up, amount,
                Team == Team.Enemy ? new Color(1f, 0.9f, 0.35f) : new Color(1f, 0.45f, 0.35f));

            OnDamaged?.Invoke(this, amount);

            if (IsDead) Die();
        }

        public virtual void Heal(int amount)
        {
            if (IsDead || amount <= 0) return;

            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            OnHealed?.Invoke(this);
        }

        protected virtual void Die()
        {
            OnDied?.Invoke(this);
        }

        public void ResetHealth()
        {
            CurrentHealth = maxHealth;
        }

        /// <summary>Change the health ceiling at runtime (used by progression).</summary>
        public void SetMaxHealth(int newMax)
        {
            bool wasFull = CurrentHealth >= maxHealth;
            maxHealth = Mathf.Max(1, newMax);
            if (wasFull) CurrentHealth = maxHealth;
            else CurrentHealth = Mathf.Min(CurrentHealth, maxHealth);
        }
    }
}