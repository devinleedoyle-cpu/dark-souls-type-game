using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Global game state: holds the player, the souls wallet and progression,
    /// handles death -> respawn at the last bonfire and resets enemies afterwards.
    /// Also applies sane physics rules.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public static bool IsPlayerDead => Instance != null && Instance.playerDead;

        /// <summary>True while a menu (e.g. the bonfire) owns the screen - gameplay input is ignored.</summary>
        public static bool IsUILocked { get; set; }

        [SerializeField] private float deathRespawnDelay = 3.5f;

        public PlayerController playerController;
        public PlayerHealth playerHealth;
        public PlayerStamina playerStamina;
        public SoulWallet wallet;
        public PlayerProgression progression;
        public WorldStreaming streaming;

        private bool playerDead;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Players don't bump into each other (only one player, but be safe).
            Physics.IgnoreLayerCollision(Layers.PlayerLayer, Layers.PlayerLayer, true);
        }

        private void Start()
        {
            if (playerController == null) playerController = FindAnyObjectByType<PlayerController>();
            if (playerHealth == null) playerHealth = FindAnyObjectByType<PlayerHealth>();
            if (playerStamina == null) playerStamina = FindAnyObjectByType<PlayerStamina>();
            if (wallet == null) wallet = FindAnyObjectByType<SoulWallet>();
            if (progression == null) progression = FindAnyObjectByType<PlayerProgression>();
            if (streaming == null) streaming = FindAnyObjectByType<WorldStreaming>();

            if (progression != null) progression.ApplyStats();
        }

        private void LateUpdate()
        {
            // Keep the HUD counters in sync (cheap enough to do every frame).
            if (UIController.Instance != null)
            {
                int level = progression != null ? progression.Level : 1;
                int souls = wallet != null ? wallet.Souls : 0;
                UIController.Instance.SetProgressionHud(level, souls);

                string shard = string.Empty;
                if (ShardSystem.Instance != null && ShardSystem.Instance.HasShard("sea"))
                    shard = "Sea Shard [Lv " + ShardSystem.Instance.ShardLevel("sea") + "]" +
                            (ShardSystem.Instance.IsMaxLevel("sea") ? " [MAX]" : "") +
                            "   [R] Tidefall";
                UIController.Instance.SetShardHud(shard);
            }
        }

        public static void NotifyPlayerDied()
        {
            if (Instance == null) return;
            Instance.playerDead = true;

            // Classic souls rule: your carried souls are left at the death spot.
            if (Instance.wallet != null && Instance.playerController != null)
                Instance.wallet.DropAtDeath(Instance.playerController.transform.position);

            if (UIController.Instance != null) UIController.Instance.ShowDeathScreen();

            Instance.Invoke(nameof(RespawnPlayer), Instance.deathRespawnDelay);
        }

        private void RespawnPlayer()
        {
            playerDead = false;

            if (playerController != null)
            {
                Vector3 spawn = Bonfire.LastUsed != null ? Bonfire.LastUsed.RespawnPoint : playerController.transform.position;

                // Never resurrect over unloaded geometry: force the spawn cell in.
                if (streaming != null) streaming.EnsureCellForPosition(spawn);

                playerController.controller.enabled = false;
                playerController.transform.position = spawn;
                playerController.controller.enabled = true;
            }

            if (playerHealth != null) playerHealth.FullRestore();

            if (UIController.Instance != null) UIController.Instance.HideDeathScreen();

            // Enemies come back when you die, souls-style.
            ResetEnemies();
        }

        /// <summary>Bonfire "Rest": full health/flasks and enemies back on guard.</summary>
        public void RestPlayer()
        {
            if (playerHealth != null) playerHealth.FullRestore();
            ResetEnemies();
            if (progression != null) progression.Save();
        }

        public void ResetEnemies()
        {
            foreach (EnemyController enemy in FindObjectsByType<EnemyController>())
                enemy.Restart();
        }

        /// <summary>
        /// Debug/force reset: ressurrects god bosses that were permanently killed
        /// by a crushed shard (used by developer tools, not normal gameplay).
        /// </summary>
        public void ForceRespawnGods()
        {
            GodBoss[] bosses = FindObjectsByType<GodBoss>(FindObjectsInactive.Include);
            foreach (GodBoss boss in bosses)
                boss.Restart(true);

            if (UIController.Instance != null)
                UIController.Instance.ShowPrompt("The dead gods stir once more.", 3f);
        }
    }
}