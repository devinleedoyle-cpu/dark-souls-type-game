using UnityEngine;
using UnityEngine.UI;

namespace Souls
{
    /// <summary>Fills a UI bar from the player's stamina pool.</summary>
    public class StaminaBarUI : MonoBehaviour
    {
        public Image fill;

        private PlayerStamina stamina;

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
            if (stamina == null)
            {
                stamina = FindAnyObjectByType<PlayerStamina>();
                if (stamina != null)
                {
                    stamina.OnChanged += Refresh;
                    Refresh(stamina.Current, stamina.MaxStamina);
                }
            }
        }

        private void Refresh(float current, float max)
        {
            if (fill != null)
                fill.fillAmount = Mathf.Clamp01(current / max);
        }

        private void OnDestroy()
        {
            if (stamina != null) stamina.OnChanged -= Refresh;
        }
    }
}