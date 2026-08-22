using UnityEngine;

namespace Souls
{
    /// <summary>
    /// A treasure chest scattered around the world: walk up, press E, take its
    /// souls. Consumed once and gone for the run. Placed by the scene builder.
    /// </summary>
    public class LootChest : MonoBehaviour
    {
        public int souls = 50;
        public string promptLabel = "Open the chest";

        private Transform player;
        private float promptTimer;
        private bool opened;

        private void Update()
        {
            if (opened) return;
            if (GameManager.IsUILocked || GameManager.IsPlayerDead) return;

            if (player == null && GameManager.Instance != null && GameManager.Instance.playerController != null)
                player = GameManager.Instance.playerController.transform;
            if (player == null) return;

            float dist = Vector3.Distance(player.position, transform.position);
            bool inRange = dist <= 2.4f;
            if (UIController.Instance != null)
                UIController.Instance.SetInteractAvailable(inRange && !opened);

            if (!inRange) return;

            promptTimer -= Time.deltaTime;
            if (promptTimer <= 0f)
            {
                if (UIController.Instance != null) UIController.Instance.ShowPrompt(promptLabel + " [E]", 0.6f);
                promptTimer = 0.45f;
            }

            if (SoulsInput.InteractRequested(KeyCode.E))
            {
                opened = true;
                if (GameManager.Instance != null && GameManager.Instance.wallet != null)
                    GameManager.Instance.wallet.Add(souls);

                ImpactVfx.Spawn(transform.position + Vector3.up * 0.8f, Vector3.up, new Color(1f, 0.9f, 0.5f));
                if (UIController.Instance != null) UIController.Instance.ShowPrompt("+" + souls + " souls", 1.2f);
                Destroy(gameObject, 0.4f);
            }
        }
    }
}