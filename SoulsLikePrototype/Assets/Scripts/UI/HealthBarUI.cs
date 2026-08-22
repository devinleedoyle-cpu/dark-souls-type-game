using UnityEngine;
using UnityEngine.UI;

namespace Souls
{
    /// <summary>Fills a UI bar from the player's Health component.</summary>
    public class HealthBarUI : MonoBehaviour
    {
        public Image fill;

        private Health health;

        private void Start()
        {
            TryHook();
        }

        private void Update()
        {
            TryHook();
        }

        private void TryHook()
        {
            if (health == null)
            {
                health = GameManager.Instance != null ? GameManager.Instance.playerHealth : null;
                if (health != null)
                {
                    health.OnDamaged += Refresh;
                    health.OnHealed += OnHealed;
                    Refresh(health, 0);
                }
            }
        }

        private void OnHealed(Health h)
        {
            Refresh(h, 0);
        }

        private void Refresh(Health h, int amount)
        {
            if (fill != null && h != null)
                fill.fillAmount = Mathf.Clamp01((float)h.CurrentHealth / h.MaxHealth);
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnDamaged -= Refresh;
                health.OnHealed -= OnHealed;
            }
        }
    }
}