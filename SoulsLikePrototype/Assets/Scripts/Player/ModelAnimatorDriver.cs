using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Drives the licensed knight model's Animator from gameplay state so the
    /// visible character walks, runs, rolls, jumps, attacks and dies in sync
    /// with the player. Attached to the model root under the "Rider" visual;
    /// the scene builder wires the references. Safe no-op if any hook is missing.
    /// </summary>
    public class ModelAnimatorDriver : MonoBehaviour
    {
        public Animator animator;
        public PlayerController controller;
        public PlayerCombat combat;
        public PlayerHealth health;
        public bool hasParams;

        private static readonly int Speed      = Animator.StringToHash("Speed");
        private static readonly int ClipSpeed  = Animator.StringToHash("ClipSpeed");
        private static readonly int Grounded   = Animator.StringToHash("Grounded");
        private static readonly int Rolling    = Animator.StringToHash("Rolling");
        private static readonly int Attacking  = Animator.StringToHash("Attacking");
        private static readonly int Dead       = Animator.StringToHash("Dead");

        private void Update()
        {
            if (animator == null || !hasParams) return;

            if (health != null && health.IsDead)
            {
                animator.SetBool(Dead, true);
                animator.SetBool(Attacking, false);
                return;
            }

            float speed = controller != null ? controller.currentVelocity.magnitude : 0f;
            float runFactor = Mathf.Clamp01(speed / 7.0f);

            animator.SetFloat(Speed, runFactor);
            animator.SetFloat(ClipSpeed, runFactor < 0.05f ? 1f : Mathf.Lerp(0.9f, 1.25f, runFactor));
            animator.SetBool(Grounded, controller == null || controller.IsGrounded);
            animator.SetBool(Rolling, controller != null && controller.IsRolling);
            animator.SetBool(Attacking, combat != null && combat.IsAttacking);
            animator.SetBool(Dead, false);
        }
    }
}