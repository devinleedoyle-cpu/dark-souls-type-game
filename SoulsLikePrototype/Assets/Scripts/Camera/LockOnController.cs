using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Lock-on targeting. Press C or the middle mouse button to toggle.
    /// Finds the nearest living enemy in front of you and holds onto it.
    /// </summary>
    public class LockOnController : MonoBehaviour
    {
        [Header("Lock-on")]
        public float range = 16f;
        public float viewAngle = 80f;

        public EnemyController CurrentTarget { get; private set; }
        public bool IsLockedOn => CurrentTarget != null && CurrentTarget.IsAlive;

        /// <summary>World point the camera focuses on while locked on.</summary>
        public Vector3? TargetPoint
        {
            get
            {
                if (!IsLockedOn) return null;
                return CurrentTarget.transform.position + Vector3.up * 1.4f;
            }
        }

        private void Update()
        {
            // No locking on while riding - you can't swing, so you can't focus either.
            PlayerMount mount = GetComponent<PlayerMount>();
            if (mount != null && mount.IsMounted) return;

            if (SoulsInput.LockOnRequested)
            {
                Toggle();
            }

            // Drop lock-on if the enemy died or walked away.
            if (CurrentTarget != null && (!CurrentTarget.IsAlive || TooFar(CurrentTarget)))
            {
                CurrentTarget = null;
                RefreshReticle();
            }
        }

        /// <summary>Drop the current lock-on without toggling (mounting, dying).</summary>
        public void ClearTarget()
        {
            if (CurrentTarget == null) return;
            CurrentTarget = null;
            RefreshReticle();
        }

        private void Toggle()
        {
            if (CurrentTarget != null)
            {
                CurrentTarget = null;
                RefreshReticle();
                return;
            }

            CurrentTarget = FindBestTarget();
            RefreshReticle();
        }

        private EnemyController FindBestTarget()
        {
            EnemyController best = null;
            float bestScore = float.MaxValue;

            foreach (EnemyController enemy in FindObjectsByType<EnemyController>())
            {
                if (!enemy.IsAlive) continue;

                Vector3 toEnemy = enemy.transform.position - transform.position;
                toEnemy.y = 0f;
                float dist = toEnemy.magnitude;
                if (dist > range) continue;

                // Prefer enemies roughly in front of the camera.
                Vector3 camForward = Camera.main != null ? Camera.main.transform.forward : transform.forward;
                camForward.y = 0f;
                camForward.Normalize();
                float angle = Vector3.Angle(camForward, toEnemy.normalized);
                if (angle > viewAngle) continue;

                float score = dist + angle * 0.05f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = enemy;
                }
            }

            return best;
        }

        private bool TooFar(EnemyController enemy)
        {
            Vector3 toEnemy = enemy.transform.position - transform.position;
            toEnemy.y = 0f;
            return toEnemy.magnitude > range + 3f;
        }

        private void RefreshReticle()
        {
            if (UIController.Instance != null)
            {
                UIController.Instance.SetLockReticle(IsLockedOn);
            }
        }
    }
}