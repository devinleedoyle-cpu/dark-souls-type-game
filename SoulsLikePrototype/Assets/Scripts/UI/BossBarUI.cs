using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Souls
{
    /// <summary>
    /// Boss health bar at the top of the screen. EnemyController shows itself
    /// through ShowBoss() and this hides itself again on defeat.
    /// </summary>
    public class BossBarUI : MonoBehaviour
    {
        public CanvasGroup root;
        public Image fill;
        public Text nameText;

        private Health health;

        private void Start()
        {
            if (root != null) root.alpha = 0f;
        }

        public void ShowBoss(EnemyController boss)
        {
            if (root == null) return;

            if (health != null)
            {
                health.OnDamaged -= Refresh;
                health.OnDied -= OnBossDied;
            }

            health = boss.health;
            if (nameText != null) nameText.text = boss.displayName;

            health.OnDamaged += Refresh;
            health.OnDied += OnBossDied;

            Refresh(health, 0);
            root.alpha = 1f;
        }

        public void OnBossDefeated()
        {
            if (health != null)
            {
                health.OnDamaged -= Refresh;
                health.OnDied -= OnBossDied;
            }
            StartCoroutine(FadeOut());
        }

        private void OnBossDied(Health h)
        {
            OnBossDefeated();
        }

        private IEnumerator FadeOut()
        {
            while (root.alpha > 0.02f)
            {
                root.alpha = Mathf.MoveTowards(root.alpha, 0f, Time.deltaTime * 2f);
                yield return null;
            }
            root.alpha = 0f;
        }

        private void Refresh(Health h, int amount)
        {
            if (fill != null && h != null)
                fill.fillAmount = Mathf.Clamp01((float)h.CurrentHealth / h.MaxHealth);
        }
    }
}