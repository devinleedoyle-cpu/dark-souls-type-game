using UnityEngine;

namespace Souls
{
    /// <summary>
    /// A glowing soul orb dropped by dead enemies (and left behind when you die).
    /// Floats and spins, magnetizes toward the player, and adds to the wallet on touch.
    /// </summary>
    public class SoulPickup : MonoBehaviour
    {
        [SerializeField] private int value;
        [SerializeField] private bool isDeathDrop;

        private Transform player;
        private float lifetime = 30f;
        private float bobPhase;

        private static readonly Color SoulColor = new Color(0.85f, 0.9f, 1f);
        private static readonly Color DeathColor = new Color(1f, 0.75f, 0.25f);

        private void Update()
        {
            lifetime -= Time.deltaTime;
            if (lifetime <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (player == null && GameManager.Instance != null && GameManager.Instance.playerController != null)
                player = GameManager.Instance.playerController.transform;

            // Idle float + spin.
            bobPhase += Time.deltaTime * 3f;
            transform.Rotate(0f, 80f * Time.deltaTime, 0f);

            if (player != null)
            {
                Vector3 toPlayer = player.position - transform.position;
                toPlayer.y = 0f;
                float dist = toPlayer.magnitude;

                if (dist < (isDeathDrop ? 3.5f : 2.2f) && dist > 0.01f)
                {
                    // Fly toward the player.
                    transform.position += toPlayer.normalized * (9f * Time.deltaTime);
                    transform.position = new Vector3(transform.position.x, transform.position.y + Mathf.Sin(bobPhase) * 0.002f, transform.position.z);

                    if (dist < 0.7f)
                    {
                        Collect();
                        return;
                    }
                }
                else
                {
                    transform.position = new Vector3(transform.position.x, transform.position.y + Mathf.Sin(bobPhase) * 0.01f, transform.position.z);
                }
            }
        }

        private void Collect()
        {
            if (GameManager.Instance != null && GameManager.Instance.wallet != null)
                GameManager.Instance.wallet.Add(value);

            // Bright pop so collection reads clearly.
            ImpactVfx.Spawn(transform.position, Vector3.up, isDeathDrop ? DeathColor : SoulColor);
            Destroy(gameObject);
        }

        public static void Spawn(Vector3 position, int soulValue, bool deathDrop = false)
        {
            GameObject go = new GameObject(deathDrop ? "SoulDrop" : "SoulPickup");

            // Sphere visual with a glow.
            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mesh.name = "Orb";
            mesh.transform.SetParent(go.transform, false);
            Object.DestroyImmediate(mesh.GetComponent<Collider>());
            MeshFilter mf = mesh.GetComponent<MeshFilter>();
            MeshRenderer mr = mesh.GetComponent<MeshRenderer>();
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = deathDrop ? DeathColor : SoulColor;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", (deathDrop ? DeathColor : SoulColor) * 1.4f);
            mr.sharedMaterial = mat;
            mesh.transform.localScale = Vector3.one * (deathDrop ? 0.35f : 0.22f);

            SoulPickup pickup = go.AddComponent<SoulPickup>();
            pickup.value = soulValue;
            pickup.isDeathDrop = deathDrop;

            go.transform.position = position;
        }
    }
}