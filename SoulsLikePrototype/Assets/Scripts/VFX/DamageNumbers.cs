using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Floating damage numbers over hurt enemies (and the player). Static entry point:
    /// DamageNumbers.Spawn(pos, amount, color). The little text both floats up and fades.
    /// </summary>
    public static class DamageNumbers
    {
        public static void Spawn(Vector3 position, int amount, Color color)
        {
            GameObject go = new GameObject("DamageNumber");
            go.transform.position = position + Random.insideUnitSphere * 0.15f;

            TextMesh text = go.AddComponent<TextMesh>();
            text.text = amount.ToString();
            text.fontSize = 72;
            text.characterSize = 0.045f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;

            go.AddComponent<DamageNumberFloat>();
        }
    }

    /// <summary>Handles the float-up + fade + look-at-camera behaviour.</summary>
    public class DamageNumberFloat : MonoBehaviour
    {
        private float life = 0.75f;
        private float age;
        private Color startColor;
        private TextMesh text;

        private void Awake()
        {
            text = GetComponent<TextMesh>();
            startColor = text.color;
        }

        private void Update()
        {
            age += Time.deltaTime;

            // Face the camera.
            Camera cam = Camera.main;
            if (cam != null)
                transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);

            // Float up and fade out.
            float t = age / life;
            transform.position += Vector3.up * (0.9f * Time.deltaTime);

            if (text == null) return;
            Color c = startColor;
            c.a = Mathf.Lerp(1f, 0f, t);
            text.color = c;

            if (age >= life) Destroy(gameObject);
        }
    }
}