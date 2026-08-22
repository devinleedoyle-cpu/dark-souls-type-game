using System.Collections;
using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Enemy AI state machine: Idle -> Chase -> Attack -> (Stagger) -> Dead.
    /// Attacks have a telegraphed windup, an active hit window and a recovery.
    /// If "isBoss" is true the boss health bar is shown at the top of the screen.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class EnemyController : MonoBehaviour
    {
        public enum State { Idle, Chase, Attack, Stagger, Dead }

        [Header("Stats")]
        public string displayName = "Hollow Soldier";
        public bool isBoss = false;
        public int soulValue = 40;
        public float moveSpeed = 3.4f;
        public float turnSpeed = 7f;

        [Header("Detection")]
        public float aggroRange = 10f;
        public float deaggroRange = 16f;

        [Header("Attack")]
        public float damage = 18f;
        public float attackRange = 2.1f;
        public float windupTime = 0.65f;
        public float activeTime = 0.22f;
        public float recoveryTime = 0.6f;
        public float attackCooldown = 1.9f;
        public float lungeSpeed = 3.6f;
        public float hitRange = 2.2f;
        public float hitAngle = 100f;

        [Header("Ranged mode (optional)")]
        [Tooltip("When true this enemy keeps its distance and fires projectiles instead of charging in.")]
        public bool isRanged = false;
        [Tooltip("Muzzle point the arrow spawns from.")]
        public Transform projectileSpawn;
        [Tooltip("Scene instance that gets cloned per shot (kept disabled in the scene).")]
        public Projectile projectilePrefab;
        public float projectileDamage = 12f;
        [Tooltip("Comfortable firing distance.")]
        public float preferredRange = 9f;
        [Tooltip("Backs away if the player gets closer than this.")]
        public float minEngageRange = 4.5f;

        [Header("Stagger / knockback")]
        public float staggerDuration = 0.5f;
        [Tooltip("How long a successful parry stuns this enemy (riposte window).")]
        public float parryStaggerDuration = 2.2f;
        public float knockbackForce = 3.5f;

        [Header("Visual")]
        public Transform weaponPivot;   // empty that rotates to fake a swing
        public Color baseGlow = new Color(0.15f, 0.02f, 0.02f);
        public Color telegraphGlow = new Color(1f, 0.15f, 0.05f);
        public Color flashGlow = Color.white;

        public State CurrentState { get; private set; } = State.Idle;
        public bool IsAlive => health != null && !health.IsDead;

        public CharacterController controller { get; private set; }
        public Health health { get; private set; }

        private PlayerHealth playerHealth;
        protected Transform playerTransform;

        protected Vector3 spawnPosition;
        protected Quaternion spawnRotation;

        private Renderer bodyRenderer;
        private MaterialPropertyBlock glowBlock;

        private float attackTimer;      // cooldown between attacks
        private float phase;            // time inside the current attack
        private bool hitDelivered;
        private float staggerTimer;
        private Vector3 knockbackVelocity;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
        }

        protected virtual void Start()
        {
            health.Team = Team.Enemy;
            health.OnDamaged += OnDamaged;
            health.OnDied += OnDied;

            spawnPosition = transform.position;
            spawnRotation = transform.rotation;

            bodyRenderer = GetComponentInChildren<Renderer>();
            glowBlock = new MaterialPropertyBlock();
            bodyRenderer?.GetPropertyBlock(glowBlock);

            if (isBoss && UIController.Instance != null)
            {
                UIController.Instance.bossBar.ShowBoss(this);
            }
        }

        protected virtual void OnDestroy()
        {
            if (health != null)
            {
                health.OnDamaged -= OnDamaged;
                health.OnDied -= OnDied;
            }
        }

        protected virtual void Update()
        {
            if (CurrentState == State.Dead) return;

            if (staggerTimer > 0f)
            {
                staggerTimer -= Time.deltaTime;
                if (controller != null)
                    controller.Move(knockbackVelocity * Time.deltaTime);
                knockbackVelocity = Vector3.Lerp(knockbackVelocity, Vector3.zero, 8f * Time.deltaTime);
                if (staggerTimer <= 0f) SetState(State.Chase);
                return;
            }

            switch (CurrentState)
            {
                case State.Idle:
                    IdleUpdate();
                    break;
                case State.Chase:
                    ChaseUpdate();
                    break;
                case State.Attack:
                    AttackUpdate();
                    break;
            }
        }

        private void IdleUpdate()
        {
            if (PlayerInRange(aggroRange) && attackTimer <= 1.2f) SetState(State.Chase);
            attackTimer -= Time.deltaTime;
        }

        protected virtual void ChaseUpdate()
        {
            attackTimer -= Time.deltaTime;
            if (playerTransform == null) return;

            float dist = HorizontalDistanceToPlayer();

            if (dist > deaggroRange)
            {
                SetState(State.Idle);
                return;
            }

            if (isRanged)
            {
                // Keep a comfortable firing range.
                Vector3 dir = (playerTransform.position - transform.position);
                dir.y = 0f;
                dir.Normalize();

                bool inFiringZone = dist >= minEngageRange && dist <= preferredRange + 0.5f;
                if (inFiringZone && attackTimer <= 0f)
                {
                    SetState(State.Attack);
                    phase = 0f;
                    hitDelivered = false;
                    return;
                }

                RotateToward(dir);

                // Back away when crowded, close in when too far.
                if (dist < minEngageRange)      controller.Move(-dir * (moveSpeed * Time.deltaTime));
                else if (dist > preferredRange) controller.Move(dir * (moveSpeed * Time.deltaTime));
                return;
            }

            if (dist <= attackRange && attackTimer <= 0f)
            {
                SetState(State.Attack);
                phase = 0f;
                hitDelivered = false;
                return;
            }

            // Walk toward the player.
            Vector3 dirMelee = (playerTransform.position - transform.position);
            dirMelee.y = 0f;
            dirMelee.Normalize();
            RotateToward(dirMelee);

            controller.Move(dirMelee * (moveSpeed * Time.deltaTime));
        }

        private void AttackUpdate()
        {
            float total = windupTime + activeTime + recoveryTime;
            phase += Time.deltaTime;

            // Telegraph flash during the windup.
            float pulse = Mathf.Abs(Mathf.Sin(phase * 22f));
            SetGlow(Color.Lerp(baseGlow, telegraphGlow, pulse));

            if (phase >= windupTime && !hitDelivered)
            {
                hitDelivered = true;
                if (isRanged) FireProjectile();
                else TryDamagePlayer();

                // Small forward lunge as the hit lands (melee only).
                if (!isRanged && controller != null)
                    controller.Move(transform.forward * (lungeSpeed * Time.deltaTime));
            }

            if (weaponPivot != null) UpdateSwingVisual(total);

            if (phase >= total)
            {
                SetGlow(baseGlow);
                attackTimer = attackCooldown;
                SetState(State.Chase);
            }
        }

        private void FireProjectile()
        {
            if (projectilePrefab == null || playerTransform == null || playerHealth == null) return;

            Vector3 origin = projectileSpawn != null ? projectileSpawn.position : transform.position + Vector3.up * 1.4f;
            Vector3 aim = (playerTransform.position + Vector3.up * 0.9f) - origin;

            Projectile shot = Instantiate(projectilePrefab, origin, Quaternion.LookRotation(aim.normalized));
            shot.gameObject.SetActive(true);
            shot.damage = Mathf.RoundToInt(projectileDamage);
            shot.Fire(aim.normalized);
        }

        private void UpdateSwingVisual(float total)
        {
            float arm    = Mathf.InverseLerp(0f, windupTime + activeTime * 0.3f, phase);
            float strike = Mathf.InverseLerp(windupTime + activeTime * 0.3f, windupTime + activeTime, phase);
            float back   = Mathf.InverseLerp(windupTime + activeTime, total, phase);

            float angleY;
            if (arm < 1f)          angleY = Mathf.Lerp(-45f, -8f, arm);
            else if (strike < 1f)  angleY = Mathf.Lerp(-8f, 55f, strike);
            else                   angleY = Mathf.Lerp(55f, 0f, back);

            weaponPivot.localRotation = Quaternion.Euler(0f, angleY, 0f);
        }

        private void TryDamagePlayer()
        {
            if (playerHealth == null || playerHealth.IsDead) return;

            Vector3 toPlayer = playerTransform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            if (dist > hitRange) return;

            toPlayer.Normalize();
            if (Vector3.Angle(transform.forward, toPlayer) > hitAngle * 0.5f) return;

            playerHealth.TakeDamageFrom(this, Mathf.RoundToInt(damage), transform.position + Vector3.up);
        }

        /// <summary>Called when the player lands a parry - long stun for a riposte.</summary>
        public void OnParried()
        {
            if (CurrentState == State.Dead) return;

            SetState(State.Stagger);
            staggerTimer = parryStaggerDuration;
            knockbackVelocity = -transform.forward * 2f;
        }

        private void OnDamaged(Health hp, int amount)
        {
            // Small flash on the body.
            StartCoroutine(FlashRoutine());

            if (CurrentState == State.Dead) return;

            // Get knocked around.
            Vector3 away = Vector3.zero;
            if (playerTransform != null)
            {
                away = (transform.position - playerTransform.position).normalized;
                away.y = 0f;
            }
            knockbackVelocity = away * knockbackForce;

            // Getting hit interrupts whatever you were doing (including attacks).
            SetState(State.Stagger);
            staggerTimer = staggerDuration;
        }

        protected virtual void OnDied(Health hp)
        {
            CurrentState = State.Dead;
            SetGlow(baseGlow);

            if (weaponPivot != null) weaponPivot.localRotation = Quaternion.identity;

            // Drop souls that the player can scoop up.
            if (soulValue > 0)
            {
                SoulPickup.Spawn(transform.position + Vector3.up * 1.2f, soulValue);
            }

            if (isBoss && UIController.Instance != null)
            {
                UIController.Instance.bossBar.OnBossDefeated();
            }

            StartCoroutine(FallOverAndFade());
        }

        private IEnumerator FallOverAndFade()
        {
            yield return new WaitForSeconds(0.6f);

            float t = 0f;
            Quaternion start = transform.rotation;
            Quaternion fall = start * Quaternion.Euler(90f, 0f, 0f);
            while (t < 1f)
            {
                t += Time.deltaTime * 1.6f;
                transform.rotation = Quaternion.Slerp(start, fall, t);
                yield return null;
            }

            // Sink into the ground after a few seconds (keeps the arena clean).
            yield return new WaitForSeconds(4f);
            float sink = 0f;
            Vector3 pos = transform.position;
            while (sink < 1f)
            {
                sink += Time.deltaTime * 0.4f;
                transform.position = Vector3.Lerp(pos, pos + Vector3.down * 2f, sink);
                yield return null;
            }
        }

        private IEnumerator FlashRoutine()
        {
            SetGlow(flashGlow);
            yield return new WaitForSeconds(0.08f);
            if (IsAlive) SetGlow(baseGlow);
        }

        protected void SetGlow(Color color)
        {
            if (bodyRenderer == null) return;

            bodyRenderer.GetPropertyBlock(glowBlock);
            glowBlock.SetColor("_EmissionColor", color);
            bodyRenderer.SetPropertyBlock(glowBlock);
        }

        protected void SetState(State next)
        {
            if (CurrentState == State.Dead) return;
            CurrentState = next;
        }

        private bool PlayerInRange(float range)
        {
            if (playerTransform == null) FindPlayer();
            if (playerTransform == null) return false;
            return HorizontalDistanceToPlayer() <= range;
        }

        protected float HorizontalDistanceToPlayer()
        {
            if (playerTransform == null) return float.MaxValue;
            Vector3 toPlayer = playerTransform.position - transform.position;
            toPlayer.y = 0f;
            return toPlayer.magnitude;
        }

        protected void FindPlayer()
        {
            if (GameManager.Instance != null && GameManager.Instance.playerController != null)
            {
                playerTransform = GameManager.Instance.playerController.transform;
                playerHealth = GameManager.Instance.playerHealth;
            }
        }

        private void RotateToward(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(dir.normalized),
                turnSpeed * Time.deltaTime);
        }

        /// <summary>Called by bonfires and respawns: back to full HP, back home.</summary>
        public virtual void Restart(bool force = false)
        {
            StopAllCoroutines();
            health.ResetHealth();
            transform.position = spawnPosition;
            transform.rotation = spawnRotation;
            attackTimer = 0f;
            phase = 0f;
            hitDelivered = false;
            staggerTimer = 0f;
            knockbackVelocity = Vector3.zero;
            if (weaponPivot != null) weaponPivot.localRotation = Quaternion.identity;
            SetGlow(baseGlow);

            if (isBoss && UIController.Instance != null)
            {
                UIController.Instance.bossBar.ShowBoss(this);
            }

            SetState(State.Idle);
        }
    }
}