using System;
using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Player hit points. Adds i-frames (roll + post-hit), an Estus-style heal flask,
    /// blocking mitigation and the death -> respawn hook into GameManager.
    /// </summary>
    public class PlayerHealth : Health
    {
        public const int MaxFlaskUses = 3;

        [SerializeField] private int healPerFlask = 180;

        public int CurrentFlaskUses { get; private set; }

        public event Action<int, int> OnFlaskChanged;   // (current, max)

        public PlayerController controller;
        public PlayerCombat combat;

        private float invulnerabilityTimer;

        protected override void Awake()
        {
            base.Awake();
            Team = Team.Player;
            CurrentFlaskUses = MaxFlaskUses;
        }

        private void Update()
        {
            if (invulnerabilityTimer > 0f) invulnerabilityTimer -= Time.deltaTime;

            // Estus-style heal: E or Left-Ctrl on keyboard, D-pad up on the gamepad.
            if (SoulsInput.FlaskRequested && !GameManager.IsUILocked)
                UseFlask();
        }

        public bool IsInvulnerable => invulnerabilityTimer > 0f;

        public void GrantInvulnerability(float seconds)
        {
            invulnerabilityTimer = Mathf.Max(invulnerabilityTimer, seconds);
        }

        /// <summary>
        /// Enemy damage entry point. Lets a well-timed parry negate the swing entirely
        /// before regular damage/blocking logic runs.
        /// </summary>
        public void TakeDamageFrom(EnemyController attacker, int amount, Vector3 hitPoint)
        {
            if (IsInvulnerable || IsDead) return;

            if (combat != null && combat.TryParry(attacker)) return;   // parried: no damage

            TakeDamage(amount, hitPoint);
        }

        public override void TakeDamage(int amount, Vector3 hitPoint)
        {
            if (IsInvulnerable || IsDead) return;

            // A solid hit knocks you clean off the spirit steed.
            if (controller != null && controller.mount != null && controller.mount.IsMounted)
                controller.mount.ForceDismount();

            // Hold right-mouse to block: most damage is mitigated but stamina is drained.
            if (combat != null && combat.IsBlocking && combat.TryBlockDamage(ref amount))
            {
                // absorbed
            }

            base.TakeDamage(amount, hitPoint);

            // Brief i-frames after a hit so enemies cannot stunlock you to death.
            GrantInvulnerability(0.35f);

            if (ScreenShake.Current != null) ScreenShake.Current.Shake(0.3f, 0.12f);
        }

        public void UseFlask()
        {
            if (IsDead || CurrentFlaskUses <= 0) return;

            GrantInvulnerability(0.4f); // a little safety while drinking
            CurrentFlaskUses--;
            OnFlaskChanged?.Invoke(CurrentFlaskUses, MaxFlaskUses);
            Heal(healPerFlask);
        }

        protected override void Die()
        {
            base.Die();
            GameManager.NotifyPlayerDied();
        }

        /// <summary>Full health, full flasks. Called by bonfires and respawn.</summary>
        public void FullRestore()
        {
            ResetHealth();
            CurrentFlaskUses = MaxFlaskUses;
            OnFlaskChanged?.Invoke(CurrentFlaskUses, MaxFlaskUses);
        }
    }
}