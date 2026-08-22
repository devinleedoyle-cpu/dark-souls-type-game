using System.Collections;
using UnityEngine;

namespace Souls
{
    /// <summary>
    /// A god boss. Extends the base enemy AI with an enrage phase and a signature
    /// "Tidefall" attack: a telegraphed slam that unleashes a damaging shockwave
    /// ring around the boss. When killed it drops a god shard; once the player
    /// crushes that shard the god stays permanently dead (the world changed).
    /// </summary>
    public class GodBoss : EnemyController
    {
        [Header("God - phases")]
        [Tooltip("HP fraction that triggers the enraged phase (faster + harder).")]
        public float enrageThreshold = 0.5f;
        public Color enrageGlow = new Color(0.9f, 0.4f, 0.3f);

        [Header("God - Tidefall signature")]
        public float tidefallCooldown = 11f;
        public float tidefallTriggerRange = 12f;
        public float tidefallDamage = 55f;
        public float tidefallRadius = 6.5f;
        public float tidefallWindup = 1.1f;
        public float tidefallRecovery = 1.4f;
        public Color tidefallColor = new Color(0.15f, 0.65f, 1f);

        private bool tidefallActive;
        private float tidefallTimer;
        private bool enraged;

        protected override void Start()
        {
            // A god whose shard was already crushed is gone for good, even on load.
            if (HasShard)
            {
                gameObject.SetActive(false);
                return;
            }

            base.Start();
            health.OnDamaged += CheckPhase;
        }

        protected override void OnDestroy()
        {
            if (health != null) health.OnDamaged -= CheckPhase;
            base.OnDestroy();
        }

        protected override void Update()
        {
            if (tidefallActive) return;   // the Tidefall coroutine owns the god
            base.Update();
        }

        protected override void ChaseUpdate()
        {
            tidefallTimer -= Time.deltaTime;

            if (!tidefallActive && tidefallTimer <= 0f && PlayerCloseEnough(tidefallTriggerRange))
            {
                StartCoroutine(TidefallRoutine());
                return;
            }

            base.ChaseUpdate();
        }

        // ---- Tidefall signature ----------------------------------------------

        private IEnumerator TidefallRoutine()
        {
            tidefallActive = true;
            tidefallTimer = tidefallCooldown;

            // Telegraph: face the player and hoist the glaive to the sky.
            if (playerTransform == null) FindPlayer();
            if (playerTransform != null)
            {
                Vector3 dir = playerTransform.position - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir.normalized);
            }

            float t = 0f;
            while (t < tidefallWindup)
            {
                t += Time.deltaTime;
                float pulse = Mathf.Abs(Mathf.Sin(t * 20f));
                SetGlow(Color.Lerp(enraged ? enrageGlow : baseGlow, tidefallColor, pulse));

                // Raised glaive during the windup.
                if (weaponPivot != null)
                    weaponPivot.localRotation = Quaternion.Euler(0f, Mathf.Lerp(0f, -150f, Mathf.Min(1f, t / tidefallWindup)), 0f);
                yield return null;
            }

            // CRASH - the wave detonates around the god.
            WaveRing.Strike(transform.position, tidefallRadius, Mathf.RoundToInt(tidefallDamage), Team.Enemy, tidefallColor, 0.45f);
            if (ScreenShake.Current != null) ScreenShake.Current.Shake(0.7f, 0.5f);

            // Recovery: let the wave pass, drop the glaive.
            yield return new WaitForSeconds(tidefallRecovery);

            if (weaponPivot != null) weaponPivot.localRotation = Quaternion.identity;
            SetGlow(enraged ? enrageGlow : baseGlow);
            tidefallActive = false;
        }

        // ---- Phase shift -----------------------------------------------------

        private void CheckPhase(Health hp, int amount)
        {
            if (enraged || hp == null || hp.MaxHealth <= 0) return;
            if ((float)hp.CurrentHealth / hp.MaxHealth > enrageThreshold) return;

            enraged = true;
            moveSpeed *= 1.35f;
            damage *= 1.25f;
            tidefallDamage *= 1.3f;
            tidefallCooldown *= 0.75f;
            baseGlow = enrageGlow;

            if (UIController.Instance != null)
                UIController.Instance.ShowPrompt(displayName + " bellows - the waters boil.", 3f);
            SetGlow(enrageGlow);
        }

        // ---- Death -----------------------------------------------------------

        protected override void OnDied(Health hp)
        {
            base.OnDied(hp);

            // The god's heartstone is left behind for the player to crush.
            GodDeathPickup.Spawn(transform.position + Vector3.up * 1.6f);
        }

        // ---- Permanent death / forced reset ----------------------------------

        public override void Restart(bool force = false)
        {
            if (!force && HasShard)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            enraged = false;
            tidefallActive = false;
            tidefallTimer = 0f;
            base.Restart();
        }

        private bool HasShard
        {
            get
            {
                PlayerProgression p = GameManager.Instance != null ? GameManager.Instance.progression : null;
                return p != null && p.HasSeaShard;
            }
        }

        private bool PlayerCloseEnough(float range)
        {
            if (playerTransform == null) FindPlayer();
            return playerTransform != null && HorizontalDistanceToPlayer() <= range;
        }
    }
}