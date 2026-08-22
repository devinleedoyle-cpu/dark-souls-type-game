using System;
using UnityEngine;

namespace Souls
{
    /// <summary>
    /// The player's stamina pool. Used by rolling, sprinting, attacking and blocking.
    /// </summary>
    public class PlayerStamina : MonoBehaviour
    {
        [Header("Stamina")]
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float regenPerSecond = 26f;
        [SerializeField] private float regenDelay = 0.35f;
        [SerializeField] private float exhaustedRegenDelay = 1.4f;

        public float Current { get; private set; }
        public bool Exhausted { get; private set; }
        public float MaxStamina => maxStamina;

        public event Action<float, float> OnChanged;   // (current, max)

        private float delayTimer;

        private void Awake()
        {
            Current = maxStamina;
        }

        private void Update()
        {
            if (delayTimer > 0f)
            {
                delayTimer -= Time.deltaTime;
                return;
            }

            float rate = Exhausted ? regenPerSecond * 0.55f : regenPerSecond;
            Current = Mathf.Min(maxStamina, Current + rate * Time.deltaTime);
            if (Current >= maxStamina) Exhausted = false;

            OnChanged?.Invoke(Current, maxStamina);
        }

        /// <summary>Spend stamina if possible. Returns false (and stops you) when exhausted.</summary>
        public bool TrySpend(float amount)
        {
            if (Exhausted || Current < amount) return false;

            Current -= amount;
            if (Current <= 0f)
            {
                Current = 0f;
                Exhausted = true;
            }

            delayTimer = Exhausted ? exhaustedRegenDelay : regenDelay;
            OnChanged?.Invoke(Current, maxStamina);
            return true;
        }

        public void RestoreFull()
        {
            Current = maxStamina;
            Exhausted = false;
            delayTimer = 0f;
            OnChanged?.Invoke(Current, maxStamina);
        }

        /// <summary>Change the stamina ceiling at runtime (used by progression).</summary>
        public void SetMaxStamina(float newMax)
        {
            bool wasFull = Current >= maxStamina;
            maxStamina = Mathf.Max(1f, newMax);
            if (wasFull) Current = maxStamina;
            else Current = Mathf.Min(Current, maxStamina);
            OnChanged?.Invoke(Current, maxStamina);
        }
    }
}