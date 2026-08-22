using UnityEngine;

namespace Souls
{
    /// <summary>
    /// The checkpoint + heal spot. Touching it tops up health and flasks, remembers
    /// it as your respawn point, and pressing E opens the level-up menu. Resting
    /// (via the menu) revives the enemies so they can guard again.
    /// </summary>
    public class Bonfire : MonoBehaviour
    {
        public static Bonfire LastUsed { get; private set; }

        [Header("Bonfire")]
        [Tooltip("Unique id, matching an entry in WorldDatabase.Bonfires (fast-travel target).")]
        public string id = "shore";
        [Tooltip("Name shown in the fast-travel list.")]
        public string displayName = "Drowned Shore";
        [SerializeField] private LayerMask playerMask = 0;

        private bool playerInZone;

        public Vector3 RespawnPoint => transform.position + Vector3.up * 1.3f;

        /// <summary>Fast-travel arrival: mark the scene's bonfire with this id as the active checkpoint.</summary>
        public static void MarkUsed(string id)
        {
            foreach (Bonfire b in FindObjectsByType<Bonfire>())
            {
                if (b.id == id)
                {
                    LastUsed = b;
                    return;
                }
            }
        }

        private void Start()
        {
            // Only a single bonfire claims the default spawn (e.g. the tutorial arena);
            // once more bonfires exist, the player picks by touching one.
            if (FindObjectsByType<Bonfire>().Length == 1) LastUsed = this;
            if (playerMask.value == 0) playerMask = Layers.PlayerMask;
        }

        private void Update()
        {
            if (!playerInZone) return;

            if (SoulsInput.InteractRequested(KeyCode.E) && UIController.Instance != null && !UIController.Instance.bonfireMenu.IsOpen && !GameManager.IsUILocked)
            {
                UIController.Instance.bonfireMenu.Open();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
            if (health == null || !health.CompareTag("Player")) return;

            playerInZone = true;

            // Touching the fire instantly heals you (classic comfort).
            health.FullRestore();
            LastUsed = this;

            // Discovered bonfires unlock as fast-travel targets.
            if (!string.IsNullOrEmpty(id) && GameManager.Instance != null && GameManager.Instance.progression != null)
                GameManager.Instance.progression.DiscoverBonfire(id);

            if (UIController.Instance != null)
            {
                UIController.Instance.ShowPrompt("Press E to rest and level up.");
                UIController.Instance.SetInteractAvailable(true);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
            if (health == null || !health.CompareTag("Player")) return;

            playerInZone = false;
            if (UIController.Instance != null)
                UIController.Instance.SetInteractAvailable(false);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
            Gizmos.DrawSphere(transform.position, 2.2f);
        }
    }
}