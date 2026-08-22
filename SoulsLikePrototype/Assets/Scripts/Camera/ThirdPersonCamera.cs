using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Simple orbit camera with collision. Mouse controls yaw/pitch; when the player
    /// locks onto an enemy the camera smoothly turns toward it (souls-style focus).
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Follow")]
        public Transform target;
        public LockOnController lockOn;
        public LayerMask obstructionMask = ~0;

        [Header("Distance / height")]
        public float distance = 4.2f;
        public float height = 1.55f;
        public float collisionRadius = 0.3f;

        [Header("Mouse")]
        public float yawSpeed = 3.2f;
        public float pitchSpeed = 2.2f;
        [Tooltip("Gamepad camera degrees per second (right stick drives the same orbit).")]
        public float padLookSpeed = 130f;
        public float defaultPitch = 10f;
        public float minPitch = -35f;
        public float maxPitch = 55f;

        private float yaw;
        private float pitch;

        /// <summary>The camera's forward flattened to a horizontal plane (for player movement).</summary>
        public Vector3 ForwardFlat
        {
            get
            {
                Vector3 f = transform.forward;
                f.y = 0f;
                return f.normalized;
            }
        }

        public void Init(Transform followTarget, LockOnController lockController)
        {
            target = followTarget;
            lockOn = lockController;

            // Place the camera behind the player at the start.
            if (target != null)
            {
                yaw = target.eulerAngles.y;
                pitch = defaultPitch;
                ApplyTransform();
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (Time.timeScale == 0f) return;

            bool cursorFree = Cursor.lockState != CursorLockMode.Locked || GameManager.IsUILocked;
            if (!cursorFree)
            {
                yaw += Input.GetAxis("Mouse X") * yawSpeed;
                pitch -= Input.GetAxis("Mouse Y") * pitchSpeed;
            }
            Vector2 padLook = SoulsInput.RightStickLook;
            if (padLook != Vector2.zero)
            {
                yaw += padLook.x * padLookSpeed * Time.deltaTime;
                pitch -= padLook.y * padLookSpeed * Time.deltaTime;
            }
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            // Lock-on: pull yaw (and a little pitch) toward the enemy.
            if (lockOn != null && lockOn.IsLockedOn && lockOn.TargetPoint != null)
            {
                Vector3 toTarget = lockOn.TargetPoint.Value - target.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.01f)
                {
                    float desiredYaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
                    yaw = Mathf.MoveTowards(yaw, desiredYaw, 110f * Time.deltaTime);
                }
            }

            // Lock-on pitch: ease toward the enemy's head height.
            if (lockOn != null && lockOn.IsLockedOn && lockOn.TargetPoint != null)
            {
                Vector3 toTarget = lockOn.TargetPoint.Value - target.position;
                float dy = toTarget.y - height * 0.5f;
                toTarget.y = dy;
                float targetPitch = Mathf.Atan2(dy, Vector2.Distance(new Vector2(toTarget.x, toTarget.z), Vector2.zero)) * Mathf.Rad2Deg;
                targetPitch = Mathf.Clamp(targetPitch, minPitch, maxPitch);
                pitch = Mathf.MoveTowards(pitch, targetPitch, 40f * Time.deltaTime);
            }

            ApplyTransform();
        }

        private void ApplyTransform()
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desired = target.position + rotation * new Vector3(0f, height, -distance);

            // Pull the camera in if something blocks the view.
            Vector3 origin = target.position + Vector3.up * height * 0.5f;
            Vector3 offset = desired - origin;
            if (Physics.Raycast(origin, offset.normalized, out RaycastHit hit, offset.magnitude, obstructionMask))
            {
                desired = hit.point - offset.normalized * collisionRadius;
            }

            transform.position = desired;
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}