using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Souls
{
    /// <summary>
    /// HUD reference hub. The scene builder wires the individual bar/reticle
    /// pieces into this one object so gameplay code only talks to UIController.
    /// </summary>
    public class UIController : MonoBehaviour
    {
        public static UIController Instance { get; private set; }

        public HealthBarUI healthBar;
        public StaminaBarUI staminaBar;
        public BossBarUI bossBar;

        public RectTransform lockReticle;
        public Text promptText;
        public Text flaskText;
        public Text soulsText;
        public Text levelText;
        public Text shardText;

        public CanvasGroup deathPanel;
        public CanvasGroup controlsPanel;
        public BonfireMenuUI bonfireMenu;

        private PlayerHealth playerHealth;
        private bool hookedFlask;
        private Coroutine promptRoutine;

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            if (!hookedFlask)
            {
                playerHealth = GameManager.Instance != null ? GameManager.Instance.playerHealth : null;
                if (playerHealth != null)
                {
                    playerHealth.OnFlaskChanged += UpdateFlaskText;
                    UpdateFlaskText(playerHealth.CurrentFlaskUses, PlayerHealth.MaxFlaskUses);
                    hookedFlask = true;
                }
            }
        }

        private void OnDestroy()
        {
            if (playerHealth != null) playerHealth.OnFlaskChanged -= UpdateFlaskText;
        }

        public bool InteractAvailable { get; private set; }

        /// <summary>Interactables report their availability here so the player's A-jump
        /// steps aside and lets A act as the interact button near bonfires/chests.</summary>
        public void SetInteractAvailable(bool available)
        {
            InteractAvailable = available;
        }

        public void SetLockReticle(bool visible)
        {
            if (lockReticle != null) lockReticle.gameObject.SetActive(visible);
        }

        public void ShowPrompt(string message, float duration = 2.5f)
        {
            if (promptText == null) return;
            promptText.text = message;
            if (promptRoutine != null) StopCoroutine(promptRoutine);
            promptRoutine = StartCoroutine(ClearPromptAfter(duration));
        }

        private IEnumerator ClearPromptAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (promptText != null) promptText.text = string.Empty;
            promptRoutine = null;
        }

        private void UpdateFlaskText(int current, int max)
        {
            if (flaskText != null)
            {
                flaskText.text = "Flask  " + current + " / " + max;
            }
        }

        public void SetProgressionHud(int level, int souls)
        {
            if (levelText != null) levelText.text = "Level " + level;
            if (soulsText != null) soulsText.text = souls.ToString();
        }

        public void SetShardHud(string text)
        {
            if (shardText != null) shardText.text = text;
        }

        public void ShowDeathScreen()
        {
            if (deathPanel == null) return;
            StopAllCoroutines();
            StartCoroutine(FadeGroup(deathPanel, 1f, 0.92f));
        }

        public void HideDeathScreen()
        {
            if (deathPanel == null) return;
            StartCoroutine(FadeGroup(deathPanel, 0f, 0f));
        }

        public void FadeOutControls(float delay = 6f)
        {
            if (controlsPanel == null) return;
            StartCoroutine(HideControlsAfter(delay));
        }

        private IEnumerator HideControlsAfter(float delay)
        {
            yield return new WaitForSeconds(delay);
            while (controlsPanel.alpha > 0.01f)
            {
                controlsPanel.alpha = Mathf.MoveTowards(controlsPanel.alpha, 0f, Time.deltaTime * 2f);
                yield return null;
            }
        }

        private IEnumerator FadeGroup(CanvasGroup group, float endAlpha, float duration)
        {
            float start = group.alpha;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.05f, duration);
                group.alpha = Mathf.Lerp(start, endAlpha, t);
                yield return null;
            }
            group.alpha = endAlpha;
            group.interactable = endAlpha > 0.5f;
            group.blocksRaycasts = endAlpha > 0.5f;
        }
    }
}