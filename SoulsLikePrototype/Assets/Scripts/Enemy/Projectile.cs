using UnityEngine;

namespace Souls
{
    /// <summary>
    /// A simple enemy projectile. Moves forward each frame and raycasts its next
    /// step so it reliably hits the player's character controller. Fired by ranged
    /// enemies during their attack's active window.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        public float speed = 11f;
        public int damage = 12;
        public float lifetime = 4f;
        public LayerMask hitMask = ~0;

        private Vector3 direction;
        private float age;
        private static readonly Color ArrowColor = new Color(0.9f, 0.3f, 0.2f);

        public void Fire(Vector3 dir)
        {
            direction = dir.normalized;
            transform.rotation = Quaternion.LookRotation(direction);
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 step = direction * (speed * Time.deltaTime);

            if (Physics.Raycast(transform.position, direction, out RaycastHit hit, step.magnitude + 0.05f, hitMask))
            {
                OnHit(hit);
                return;
            }

            transform.position += step;
        }

        private void OnHit(RaycastHit hit)
        {
            PlayerHealth ph = hit.collider.GetComponentInParent<PlayerHealth>();
            if (ph != null && !ph.IsDead)
            {
                ph.TakeDamage(damage, hit.point);
            }

            ImpactVfx.Spawn(hit.point, hit.normal, ArrowColor);
            Destroy(gameObject);
        }

        /// <summary>The muzzle visual is a glowing arrow orb (scaled down in the scene).</summary>
        public static void CreateVisual(GameObject owner)
        {
            GameObject arrow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(arrow.GetComponent<Collider>());
            arrow.name = "ArrowOrb";
            arrow.transform.SetParent(owner.transform, false);

            Material mat = new Material(Shader.Find("Standard"));
            mat.color = ArrowColor;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", ArrowColor * 1.6f);
            arrow.GetComponent<MeshRenderer>().sharedMaterial = mat;
            arrow.transform.localScale = new Vector3(0.18f, 0.08f, 0.18f);
        }
    }
}