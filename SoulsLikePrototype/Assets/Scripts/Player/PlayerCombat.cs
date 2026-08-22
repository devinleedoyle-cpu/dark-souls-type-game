using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Player melee attacks (3-hit light chain + Q heavy), blocking and a simple
    /// procedural sword swing. Swapping in real Mixamo animations later means
    /// replacing the swing math with Animator trigger calls - everything else stays.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCombat : MonoBehaviour
    {
        [System.Serializable]
        public class AttackData
        {
            [Tooltip("Damage applied while the hitbox is active.")]
            public float damage = 24f;
            [Tooltip("Stamina cost to start the attack.")]
            public float staminaCost = 10f;
            [Tooltip("Telegraph time before the hit can connect.")]
            public float windup = 0.22f;
            [Tooltip("Length of the actual hit window.")]
            public float activeTime = 0.18f;
            [Tooltip("Recovery before you can act again.")]
            public float recoveryTime = 0.35f;
            [Tooltip("Forward lunge speed while the hit is active.")]
            public float lungeSpeed = 3.5f;
        }

        [Header("Light combo (press attack repeatedly)")]
        public AttackData light1 = new AttackData { damage = 26f, staminaCost = 9f,  windup = 0.20f, activeTime = 0.16f, recoveryTime = 0.28f, lungeSpeed = 3.0f };
        public AttackData light2 = new AttackData { damage = 28f, staminaCost = 10f, windup = 0.18f, activeTime = 0.18f, recoveryTime = 0.30f, lungeSpeed = 3.2f };
        public AttackData light3 = new AttackData { damage = 34f, staminaCost = 12f, windup = 0.24f, activeTime = 0.20f, recoveryTime = 0.38f, lungeSpeed = 3.8f };

        [Header("Heavy attack (Q)")]
        public AttackData heavy = new AttackData { damage = 60f, staminaCost = 26f, windup = 0.50f, activeTime = 0.22f, recoveryTime = 0.55f, lungeSpeed = 4.0f };

        [Header("Tidefall (R - unlocked by crushing the god shard)")]
        [Tooltip("Ignore the shard requirement (debug/testing).")]
        public bool tidefallAlwaysUnlocked = false;
        public AttackData tidefall = new AttackData { damage = 70f, staminaCost = 32f, windup = 0.65f, activeTime = 0.5f, recoveryTime = 0.8f, lungeSpeed = 0f };
        [Tooltip("Base radius of the shockwave; overridden by the shard's current level.")]
        public float tidefallRadius = 6f;
        public Color tidefallColor = new Color(0.2f, 0.7f, 1f);

        /// <summary>True once the sea shard has been crushed.</summary>
        public bool TidefallUnlocked
        {
            get
            {
                if (tidefallAlwaysUnlocked) return true;
                return ShardSystem.Instance != null && ShardSystem.Instance.HasShard("sea");
            }
        }

        /// <summary>The god id whose stolen skill R fires ("" = plain sword).</summary>
        private string EquippedWeaponId =>
            ShardSystem.Instance != null ? ShardSystem.Instance.EquippedWeapon : string.Empty;

        [Header("Block (hold right mouse)")]
        public float damageMitigation = 0.15f;    // 15% damage gets through
        public float blockStaminaPerHit = 10f;

        [Header("Parry (tap right mouse)")]
        public float parryButtonWindow = 0.18f;   // press->release within this -> parry attempt
        public float parryActiveWindow = 0.4f;    // how long the parry "catches" an attack
        public float parryCooldown = 0.6f;
        public float parryStaminaCost = 12f;

        [Header("Sword visual")]
        public Transform swordPivot;                        // the empty that rotates to fake a swing
        public Hitbox hitbox;                              // the hit probe placed at the sword tip

        public bool IsAttacking { get; private set; }
        public bool IsBlocking  { get; private set; }

        /// <summary>True for a short window right after a tapped block - parries a frontal attack.</summary>
        public bool IsParrying  { get; private set; }

        private PlayerController controller;

        private readonly AttackData[] lightChain = new AttackData[3];
        private int comboIndex;
        private float comboIdleTimer = 1.2f;

        private AttackData current;
        private float phase;                     // time into the current attack
        private bool hitActive;
        private bool queuedLight;
        private bool queuedHeavy;
        private string weaponSkill;              // god id of the equipped R skill (null = sword swing)

        private bool wasRmbDown;
        private float rmbPressedAt;
        private bool possibleParry;
        private float parryTimer;
        private float parryCooldownTimer;

        // Accessed lazily so component Awake order doesn't matter.
        private PlayerStamina Stamina => controller != null ? controller.stamina : null;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            lightChain[0] = light1;
            lightChain[1] = light2;
            lightChain[2] = light3;
        }

        private void Update()
        {
            if (GameManager.IsUILocked)
            {
                IsBlocking = false;
                IsParrying = false;
                return;
            }

            UpdateBlocking();
            UpdateInputAndAttack();
        }

        private void UpdateBlocking()
        {
            if (controller != null && controller.mount != null && controller.mount.IsMounted)
            {
                IsBlocking = false;
                IsParrying = false;
                return;
            }

            // Tap vs hold: press starts blocking, releasing fast enough becomes a parry.
            bool rmb = Input.GetMouseButton(1) && !GameManager.IsPlayerDead;
            if (rmb && !wasRmbDown)
            {
                rmbPressedAt = Time.time;
                possibleParry = true;
            }
            if (rmb && Time.time - rmbPressedAt > parryButtonWindow)
            {
                possibleParry = false;   // held too long, it's just a block
            }
            wasRmbDown = rmb;

            if (parryCooldownTimer > 0f) parryCooldownTimer -= Time.deltaTime;
            if (IsParrying)
            {
                parryTimer -= Time.deltaTime;
                if (parryTimer <= 0f) IsParrying = false;
            }

            if (controller == null || controller.IsRolling || IsAttacking)
            {
                IsBlocking = false;
                return;
            }
            if (Stamina != null && Stamina.Exhausted)
            {
                IsBlocking = false;
                return;
            }

            if (rmb)
            {
                IsBlocking = !IsParrying;
            }
            else
            {
                IsBlocking = false;
                // Released the button fast enough -> attempt a parry.
                if (possibleParry && Time.time - rmbPressedAt <= parryButtonWindow + 0.05f)
                {
                    possibleParry = false;
                    TryStartParry();
                }
            }
        }

        private void TryStartParry()
        {
            if (parryCooldownTimer > 0f || IsAttacking || controller.IsRolling) return;
            if (Stamina != null && !Stamina.TrySpend(parryStaminaCost)) return;

            IsParrying = true;
            parryTimer = parryActiveWindow;
            parryCooldownTimer = parryActiveWindow + parryCooldown;

            // Small golden glint so the timing is readable.
            ImpactVfx.Spawn(transform.position + Vector3.up * 1.1f, transform.forward, new Color(1f, 0.85f, 0.3f));
        }

        /// <summary>
        /// Called by PlayerHealth before damage lands. If the attack comes from the
        /// front while the parry window is open, the enemy's swing is completely
        /// negated and the enemy is left wide open for a riposte.
        /// </summary>
        public bool TryParry(EnemyController attacker)
        {
            if (!IsParrying || attacker == null || !attacker.IsAlive) return false;

            // Parry only works on frontal attacks.
            Vector3 toAttacker = attacker.transform.position - transform.position;
            toAttacker.y = 0f;
            if (Vector3.Angle(transform.forward, toAttacker) > 105f) return false;

            IsParrying = false;
            attacker.OnParried();

            // Big, readable payoff.
            ImpactVfx.Spawn(attacker.transform.position + Vector3.up, transform.forward, new Color(1f, 0.9f, 0.4f));
            if (HitStop.Instance != null) HitStop.Instance.Play(0.12f, 0.05f);
            return true;
        }

        /// <summary>Applies Strength scaling to an attack's base damage.</summary>
        public float ScaledDamage(float baseDamage)
        {
            if (GameManager.Instance != null && GameManager.Instance.progression != null)
                return baseDamage * GameManager.Instance.progression.MeleeDamageMultiplier;
            return baseDamage;
        }

        /// <summary>Tidefall (or the equipped god skill) damage scales with the shard level.</summary>
        private int WeaponSkillDamage()
        {
            if (!string.IsNullOrEmpty(weaponSkill) && ShardSystem.Instance != null && ShardSystem.Instance.HasShard(weaponSkill))
                return ShardSystem.Instance.PlayerAttackDamage(weaponSkill);
            return Mathf.RoundToInt(tidefall.damage);
        }

        private float WeaponSkillRadius()
        {
            if (!string.IsNullOrEmpty(weaponSkill) && ShardSystem.Instance != null && ShardSystem.Instance.HasShard(weaponSkill))
                return ShardSystem.Instance.PlayerAttackRadius(weaponSkill);
            return tidefallRadius;
        }

        private void UpdateInputAndAttack()
        {
            if (controller != null && controller.mount != null && controller.mount.IsMounted) return;
            if (IsAttacking)
            {
                UpdateAttack();
                return;
            }

            // Timed out? Reset the combo.
            if (comboIdleTimer > 0f)
            {
                comboIdleTimer -= Time.deltaTime;
                if (comboIdleTimer <= 0f) comboIndex = 0;
            }

            if (SoulsInput.LightAttackRequested) TryLightAttack();
            else if (SoulsInput.HeavyAttackRequested) TryHeavyAttack();
            else if (SoulsInput.WeaponSkillRequested) TryWeaponSkill();
        }

        private void TryLightAttack()
        {
            if (!CanAct()) return;

            current = lightChain[comboIndex];
            if (!TrySpend(current.staminaCost)) return;

            weaponSkill = null;
            StartAttack();
            comboIndex = (comboIndex + 1) % lightChain.Length;
            comboIdleTimer = 1.2f;
        }

        private void TryHeavyAttack()
        {
            if (!CanAct()) return;

            current = heavy;
            if (!TrySpend(current.staminaCost)) return;

            weaponSkill = null;
            comboIndex = 0;
            comboIdleTimer = 1.2f;
            StartAttack();
        }

        /// <summary>R now fires whichever god shard is equipped, not hardwired to the sea one.</summary>
        private void TryWeaponSkill()
        {
            string weapon = EquippedWeaponId;

            if (string.IsNullOrEmpty(weapon))
            {
                if (UIController.Instance != null)
                    UIController.Instance.ShowPrompt("No god shard equipped. Equip one in the pause menu (Tab).", 3f);
                return;
            }

            if (weapon == "sea" && !TidefallUnlocked)
            {
                if (UIController.Instance != null)
                    UIController.Instance.ShowPrompt("The Sea Shard's power sleeps inside you. Crush the god's shard to wake it. [R]", 4f);
                return;
            }

            GodShard def = ShardSystem.Instance != null ? ShardSystem.Instance.Def(weapon) : null;
            if (def == null || !ShardSystem.Instance.HasShard(weapon))
            {
                if (UIController.Instance != null)
                    UIController.Instance.ShowPrompt("The ice is carved in the Tyrant's absence - no shard, no skill.", 3f);
                return;
            }

            if (!CanAct()) return;
            if (Stamina != null && !Stamina.TrySpend(tidefall.staminaCost)) return;

            current = tidefall;
            weaponSkill = weapon;
            comboIndex = 0;
            comboIdleTimer = 1.2f;
            StartAttack();
        }

        private void StartAttack()
        {
            IsAttacking = true;
            phase = 0f;
            hitActive = false;
            ResolveQueue(); // clear any stale queue
        }

        private bool CanAct()
        {
            return !IsAttacking && !controller.IsRolling && !IsBlocking && !GameManager.IsPlayerDead &&
                   (controller.mount == null || !controller.mount.IsMounted);
        }

        private bool TrySpend(float amount)
        {
            return Stamina != null && Stamina.TrySpend(amount);
        }

        private void UpdateAttack()
        {
            phase += Time.deltaTime;

            float total = current.windup + current.activeTime + current.recoveryTime;

            // --- Hit window ---
            if (phase >= current.windup && phase < current.windup + current.activeTime)
            {
                if (!hitActive)
                {
                    hitActive = true;
                    if (!string.IsNullOrEmpty(weaponSkill))
                    {
                        // The god's stolen power: an AoE wave instead of a blade swing.
                        Color skillColor = tidefallColor;
                        GodShard def = ShardSystem.Instance != null ? ShardSystem.Instance.Def(weaponSkill) : null;
                        if (def != null) skillColor = def.color;

                        int dmg = Mathf.RoundToInt(ScaledDamage(WeaponSkillDamage()));
                        float radius = WeaponSkillRadius();
                        WaveRing.Strike(transform.position, radius, dmg, Team.Player, skillColor, 0.5f);
                        controller.attackMotion = Vector3.zero;
                        if (ScreenShake.Current != null) ScreenShake.Current.Shake(0.5f, 0.4f);
                    }
                    else if (hitbox != null)
                    {
                        hitbox.Activate(ScaledDamage(current.damage));
                        // Give the swing a little forward lunge.
                        controller.attackMotion = transform.forward * current.lungeSpeed;
                    }
                }
            }
            else if (phase >= current.windup + current.activeTime && hitActive)
            {
                hitActive = false;
                if (hitbox != null) hitbox.Deactivate();
                controller.attackMotion = Vector3.zero;
            }

            // --- Procedural sword swing ---
            if (swordPivot != null) UpdateSwingVisual();

            // --- Buffered input only counts during recovery (feels good, prevents spam) ---
            if (phase >= current.windup + current.activeTime)
            {
                if (SoulsInput.LightAttackRequested) queuedLight = true;
                else if (SoulsInput.HeavyAttackRequested) queuedHeavy = true;
            }

            if (phase >= total)
            {
                CompleteAttack();
            }
        }

        private void UpdateSwingVisual()
        {
            float armTime   = Mathf.InverseLerp(0f, current.windup, phase);
            float strikeTime = Mathf.InverseLerp(current.windup, current.windup + current.activeTime, phase);
            float recoverTime = Mathf.InverseLerp(current.windup + current.activeTime, current.windup + current.activeTime + current.recoveryTime, phase);

            float angleY;
            if (armTime < 1f)     angleY = Mathf.Lerp(-60f, -12f, armTime);          // wind back
            else if (strikeTime < 1f) angleY = Mathf.Lerp(-12f, 70f, strikeTime);    // slice across
            else                  angleY = Mathf.Lerp(70f, 0f, recoverTime);         // return

            swordPivot.localRotation = Quaternion.Euler(0f, angleY, 0f);
        }

        /// <summary>Stops an in-progress swing instantly (steed leap, death, etc).</summary>
        public void CancelAttack()
        {
            IsAttacking = false;
            hitActive = false;
            weaponSkill = null;
            if (hitbox != null) hitbox.Deactivate();
            controller.attackMotion = Vector3.zero;
            if (swordPivot != null) swordPivot.localRotation = Quaternion.identity;
            ResolveQueue();
        }

        private void CompleteAttack()
        {
            CancelAttack();

            if (queuedHeavy)
            {
                ResolveQueue();
                TryHeavyAttack();
            }
            else if (queuedLight)
            {
                ResolveQueue();
                TryLightAttack();
            }
        }

        private void ResolveQueue()
        {
            queuedLight = false;
            queuedHeavy = false;
        }

        /// <summary>
        /// Called by PlayerHealth before damage applies. Returns true if the hit was
        /// meaningfully blocked; reduces the damage. Returns false on guard break.
        /// </summary>
        public bool TryBlockDamage(ref int damage)
        {
            if (!IsBlocking) return false;

            bool absorbed = Stamina != null && Stamina.TrySpend(blockStaminaPerHit);
            if (absorbed)
            {
                damage = Mathf.Max(1, Mathf.RoundToInt(damage * damageMitigation));
                return true;
            }

            // Guard break: full damage and the guard drops.
            IsBlocking = false;
            return false;
        }
    }
}