using System.Collections;
using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Hooks onto Time.timeScale to make hits feel crunchy. Place one on the player.
    /// ImpactVfx calls this whenever a strike connects.
    /// </summary>
    public class HitStop : MonoBehaviour
    {
        public static HitStop Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
        }

        public void Play(float duration = 0.06f, float pausedScale = 0.02f)
        {
            StopAllCoroutines();
            StartCoroutine(Run(duration, pausedScale));
        }

        private IEnumerator Run(float duration, float pausedScale)
        {
            Time.timeScale = pausedScale;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = 1f;
        }
    }
}