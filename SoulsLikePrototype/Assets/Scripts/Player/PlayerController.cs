using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Camera-relative movement, sprinting and rolling for the player.
    /// Everything is committed through a CharacterController; combat/roll
    /// call stamina events and i-frames through the other player components.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float walkSpeed = 5f;
        public float sprintSpeed = 7.5f;
        public float rotationSpeed = 12f;

        [Header("Sprint")]
        public float sprintDrainPerSecond = 12f;

        [Header("Roll")]
        public float rollSpeed = 11f;
        public float rollDuration = 0.55f;
        public float rollStaminaCost = 18f;
        public float rollIFrameDuration = 0.45f;
        public float rollExtraCooldown = 0.15f;

        [Header("Gravity")]
        public float gravity = -30f;

        [Header("Jump")]
        [Tooltip("Impulse for the on-foot jump. With gravity -30 this clears ~1.4m,"
            + " enough for the gate steps, shore rocks and low field walls the level uses.")]
        public float jumpImpulse = 9.3f;
        [Tooltip("Air-control multiplier while airborne (0 = no steering, 1 = full).")]
        public float airControl = 0.85f;

        public CharacterController controller { get; private set; }

        public PlayerStamina stamina;
        public PlayerCombat combat;
        public PlayerHealth health;
        public LockOnController lockOn;
        public PlayerMount mount;
        public Camera cam;

        public bool IsGrounded => controller.isGrounded;
        public bool IsRolling { get; private set; }
        public bool IsSprinting => sprintHeld && moveInput.magnitude > 0.1f && !IsRolling && stamina != null && stamina.Current > 1f;

        /// <summary>Horizontal motion per second (used by the camera / future animation).</summary>
        public Vector3 currentVelocity { get; private set; }

        /// <summary>Set each frame by PlayerCombat to add an attack lunge.</summary>
        public Vector3 attackMotion { get; set; }

        private Vector3 rollDirection;
        private float rollTimer;
        private float rollCooldownTimer;
        private float verticalVelocity;
        private Vector2 moveInput;
        private bool sprintHeld;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();

            stamina = GetComponent<PlayerStamina>();
            combat   = GetComponent<PlayerCombat>();
            health   = GetComponent<PlayerHealth>();
            mount    = GetComponent<PlayerMount>();

            health.controller = this;
            health.combat = combat;
        }

        private void Start()
        {
            if (cam == null) cam = Camera.main;
            Cursor.lockState = CursorLockMode.Locked;
        }

        private void Update()
        {
            // While a menu owns the screen, drop all gameplay input.
            if (GameManager.IsUILocked)
            {
                moveInput = Vector2.zero;
                sprintHeld = false;
                HandleTimers();
                return;
            }

            HandleCursor();
            HandleTimers();
            HandleJumpRollInput();
            HandleSprintInput();
            HandleMovement();
        }

        private void HandleCursor()
        {
            // ESC is owned by the pause menu (GameMenuUI) - it locks/unlocks the cursor.
        }

        private void HandleTimers()
        {
            if (rollCooldownTimer > 0f) rollCooldownTimer -= Time.deltaTime;
            if (rollTimer > 0f)
            {
                rollTimer -= Time.deltaTime;
                if (rollTimer <= 0f) IsRolling = false;
            }
        }

        private void HandleSprintInput()
        {
            sprintHeld = SoulsInput.SprintHeld && !GameManager.IsPlayerDead;

            if (IsSprinting)
            {
                // Returning false here means we are out of stamina - sprint effectively stops itself.
                stamina.TrySpend(sprintDrainPerSecond * Time.deltaTime);
            }
        }

        private void HandleJumpRollInput()
        {
            bool spaceDown = Input.GetKeyDown(KeyCode.Space);
            bool padRoll = SoulsInput.RollRequested;
            bool padJump = SoulsInput.JumpRequested;

            // On the steed, Space / A / B all perform the leap; ground controls come back on dismount.
            if (mount != null && mount.IsMounted)
            {
                if (spaceDown || padRoll || padJump) TryMountLeap();
                return;
            }

            // Keyboard combo Shift+Space is the roll; the gamepad gets a dedicated B button.
            bool wantRoll = (spaceDown && sprintHeld) || padRoll;
            bool wantJump = spaceDown || padJump;

            if (!wantRoll && !wantJump) return;

            if (!IsGrounded || IsRolling || rollCooldownTimer > 0f || GameManager.IsPlayerDead) return;
            if (combat != null && combat.IsAttacking) return;

            if (wantRoll)
            {
                if (stamina != null && !stamina.TrySpend(rollStaminaCost)) return;

                Vector2 input = ReadMoveInput();
                Vector3 dir = input != Vector2.zero ? CameraRelativeDirection(input) : -transform.forward;
                dir.y = 0f;
                rollDirection = dir.normalized;

                IsRolling = true;
                rollTimer = rollDuration;
                rollCooldownTimer = rollDuration + rollExtraCooldown;
                health.GrantInvulnerability(rollIFrameDuration);
                return;
            }

            verticalVelocity = jumpImpulse;
        }

        /// <summary>Mounted leap: a real jump with floaty, lighter gravity.</summary>
        private void TryMountLeap()
        {
            if (!IsGrounded || GameManager.IsPlayerDead) return;
            if (stamina != null && !stamina.TrySpend(mount.leapStaminaCost)) return;

            verticalVelocity = mount.jumpImpulse;
            if (combat != null && combat.IsAttacking) combat.CancelAttack();
        }

        private void HandleMovement()
        {
            moveInput = ReadMoveInput();

            Vector3 horizontalMotion;
            if (IsRolling)
                horizontalMotion = rollDirection * rollSpeed;
            else if (combat != null && combat.IsAttacking)
                horizontalMotion = attackMotion;          // a short forward lunge during the swing
            else
            {
                float airFactor = IsGrounded ? 1f : airControl;
                horizontalMotion = CameraRelativeDirection(moveInput) * (CurrentMoveSpeed() * airFactor);
            }

            // Face the direction we are running (not while attacking/rolling).
            if (horizontalMotion.sqrMagnitude > 0.01f && !IsRolling && !combat.IsAttacking)
            {
                RotateToward(horizontalMotion);
            }

            // Gravity. The steed's leap floats a bit, so it uses lighter gravity.
            if (IsGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            bool riding = mount != null && mount.IsMounted;
            verticalVelocity += (riding ? mount.jumpGravity : gravity) * Time.deltaTime;

            Vector3 motion = horizontalMotion;
            motion.y = verticalVelocity;
            controller.Move(motion * Time.deltaTime);

            currentVelocity = horizontalMotion;
        }

        private float CurrentMoveSpeed()
        {
            if (mount != null && mount.IsMounted)
                return IsSprinting ? mount.sprintSpeed : mount.walkSpeed;
            return IsSprinting ? sprintSpeed : walkSpeed;
        }

        private Vector2 ReadMoveInput()
        {
            if (GameManager.IsPlayerDead) return Vector2.zero;

            Vector2 v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            return v.magnitude > 1f ? v.normalized : v;
        }

        private Vector3 CameraRelativeDirection(Vector2 input)
        {
            Vector3 forward = cam.transform.forward;
            forward.y = 0f;
            forward.Normalize();

            Vector3 right = cam.transform.right;
            right.y = 0f;
            right.Normalize();

            return (forward * input.y + right * input.x).normalized;
        }

        private void RotateToward(Vector3 direction)
        {
            if (direction.sqrMagnitude < 0.001f) return;

            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }
}