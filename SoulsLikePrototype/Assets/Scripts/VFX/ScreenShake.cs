using System.Collections;
using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Tiny camera kick when the player takes damage. Attach to the main camera.
    /// </summary>
    public class ScreenShake : MonoBehaviour
    {
        public static ScreenShake Current { get; private set; }

        private Vector3 restPosition;
        private Coroutine active;

        private void Awake()
        {
            Current = this;
            restPosition = transform.localPosition;
        }

        public void Shake(float intensity = 0.25f, float duration = 0.12f)
        {
            if (active != null) StopCoroutine(active);
            active = StartCoroutine(Run(intensity, duration));
        }

        private IEnumerator Run(float intensity, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float amp = intensity * (1f - t / duration);
                transform.localPosition = restPosition + Random.insideUnitSphere * amp;
                yield return null;
            }

            transform.localPosition = restPosition;
            active = null;
        }
    }
}