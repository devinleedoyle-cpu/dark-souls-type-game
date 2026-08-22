using System;
using UnityEngine;

namespace Souls
{
    /// <summary>
    /// The spirit steed: whistle it in with M to gallop across the open world and
    /// leap gaps a foot-bound hunter can't reach. Leaps cost stamina; an enemy hit
    /// yanks you off the saddle. The horse itself is just gray-box primitives the
    /// scene builder hangs off the player (mountVisual); the on-foot capsule+soul
    /// bits hide while riding.
    /// </summary>
    public class PlayerMount : MonoBehaviour
    {
        [Header("Gallop")]
        [Tooltip("Match walkSpeed on the foot controller but faster - open-world travel.")]
        public float walkSpeed = 9f;
        [Tooltip("Sprint speed while riding.")]
        public float sprintSpeed = 15f;

        [Header("Leap (Space while riding)")]
        public float jumpImpulse = 11f;
        [Tooltip("Lighter gravity while airborne on the steed so leaps feel floaty.")]
        public float jumpGravity = -16f;
        public float leapStaminaCost = 16f;

        [Header("Visuals")]
        public Transform mountVisual;
        public Transform onFootVisual;

        public bool IsMounted { get; private set; }

        /// <summary>Lets other systems react to the saddle (HUD hint, combat lock).</summary>
        public event Action<bool> OnMountChanged;

        private PlayerController controller;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
        }

        private void Update()
        {
            if (GameManager.IsUILocked || GameManager.IsPlayerDead) return;
            if (SoulsInput.MountRequested)
            {
                if (IsMounted) Dismount();
                else Mount();
            }
        }

        private void Mount()
        {
            if (controller == null || !controller.IsGrounded) return;

            // No whistling while something's trying to gut you.
            Collider[] near = Physics.OverlapSphere(transform.position, 6f, Layers.EnemyMask, QueryTriggerInteraction.Ignore);
            foreach (Collider c in near)
            {
                if (c.GetComponentInParent<EnemyController>() is EnemyController enemy && enemy.IsAlive)
                    return;
            }

            IsMounted = true;
            if (controller.lockOn != null && controller.lockOn.IsLockedOn)
                controller.lockOn.ClearTarget();
            ApplyVisuals(true);
            OnMountChanged?.Invoke(true);
        }

        public void Dismount()
        {
            if (!IsMounted) return;
            IsMounted = false;
            ApplyVisuals(false);
            OnMountChanged?.Invoke(false);
        }

        /// <summary>Called by PlayerHealth when damage lands - you get knocked off.</summary>
        public void ForceDismount()
        {
            if (IsMounted) Dismount();
        }

        private void ApplyVisuals(bool mounted)
        {
            if (mountVisual != null) mountVisual.gameObject.SetActive(mounted);
            if (onFootVisual != null) onFootVisual.gameObject.SetActive(!mounted);
        }

        private void OnDisable()
        {
            ApplyVisuals(false);
        }
    }
}