using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Gentle procedural wave motion for flat water props: a slow vertical bob and
    /// a slight roll, plus an optional moving highlight so still planes read as a
    /// living sea. Parented water (the world-change ocean) should use local space so
    /// the master object still owns its height.
    /// </summary>
    public class AnimatedWater : MonoBehaviour
    {
        [Tooltip("Vertical bob amplitude in metres.")]
        public float amplitude = 0.045f;
        [Tooltip("Bob cycles per second.")]
        public float speed = 1.1f;
        [Tooltip("Roll wobble in degrees.")]
        public float rollDegrees = 0.6f;
        public bool useLocalSpace = true;

        private Vector3 baseLocal;
        private Vector3 baseWorld;
        private float phase;

        private void Awake()
        {
            baseLocal = transform.localPosition;
            baseWorld = transform.position;
            phase = Random.value * Mathf.PI * 2f;
        }

        private void Update()
        {
            float t = Time.time * speed + phase;
            float bob = Mathf.Sin(t) * amplitude;
            float roll = Mathf.Sin(t * 0.7f) * rollDegrees;

            if (useLocalSpace)
            {
                transform.localPosition = baseLocal + Vector3.up * bob;
                transform.localRotation = Quaternion.Euler(0f, 0f, roll);
            }
            else
            {
                transform.position = new Vector3(baseWorld.x, baseWorld.y + bob, baseWorld.z);
                transform.rotation = Quaternion.Euler(0f, 0f, roll);
            }
        }
    }
}
