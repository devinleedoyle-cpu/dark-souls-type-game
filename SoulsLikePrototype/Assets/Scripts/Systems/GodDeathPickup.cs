using System.Collections;
using UnityEngine;

namespace Souls
{
    /// <summary>
    /// The god's heartstone left where it fell. Walk up and press F to crush it:
    /// this infuses your weapon with the god's power (unlocks its attack) and
    /// makes the world react - the god is truly dead now. Stays where it is
    /// across death/respawns until the player actually crushes it.
    /// </summary>
    public class GodDeathPickup : MonoBehaviour
    {
        public string godId = "sea";
        public string promptLabel = "Press F to crush the Sea Shard";

        private Transform player;
        private float bobPhase;
        private float promptTimer;
        private bool interacted;
        private float baseY;

        private static readonly Color ShardColor = new Color(0.25f, 0.75f, 1f);

        private void Awake()
        {
            baseY = transform.position.y;
        }

        private void Update()
        {
            // Already acquired elsewhere (save load / forced reset) - clean up.
            if (ShardSystem.Instance != null && ShardSystem.Instance.HasShard(godId))
            {
                Destroy(gameObject);
                return;
            }

            bobPhase += Time.deltaTime * 2.5f;
            transform.Rotate(0f, 55f * Time.deltaTime, 0f);
            transform.position = new Vector3(transform.position.x,
                baseY + Mathf.Sin(bobPhase) * 0.08f,
                transform.position.z);

            if (interacted || GameManager.IsUILocked) return;

            if (player == null && GameManager.Instance != null && GameManager.Instance.playerController != null)
                player = GameManager.Instance.playerController.transform;
            if (player == null) return;

            float dist = Vector3.Distance(player.position, transform.position);
            bool inRange = dist <= 2.6f;
            if (UIController.Instance != null)
                UIController.Instance.SetInteractAvailable(inRange && !interacted);

            if (!inRange) return;

            promptTimer -= Time.deltaTime;
            if (promptTimer <= 0f)
            {
                if (UIController.Instance != null) UIController.Instance.ShowPrompt(promptLabel + " [F]", 0.6f);
                promptTimer = 0.45f;
            }

            if (SoulsInput.InteractRequested(KeyCode.F)) Crush();
        }

        private void Crush()
        {
            interacted = true;
            StartCoroutine(DivineBeamRoutine());

            if (ShardSystem.Instance != null) ShardSystem.Instance.OnShardCrushed(godId);
        }

        /// <summary>A rising pillar of divine light where the shard was crushed.</summary>
        private IEnumerator DivineBeamRoutine()
        {
            // Can no longer be interacted with.
            foreach (Collider col in GetComponentsInChildren<Collider>()) col.enabled = false;

            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            beam.name = "DivineBeam";
            Material mat = WaveRing.MakeTransparent(new Color(ShardColor.r, ShardColor.g, ShardColor.b, 0.6f), ShardColor * 2f);
            beam.GetComponent<MeshRenderer>().sharedMaterial = mat;
            beam.transform.position = transform.position + Vector3.up * 1.5f;

            float t = 0f;
            while (t < 0.9f)
            {
                t += Time.deltaTime;
                float k = Mathf.Min(1f, t / 0.9f);
                Vector3 scale = new Vector3(
                    Mathf.Lerp(0.4f, 1.4f, k),
                    Mathf.Lerp(0.3f, 10f, k),
                    Mathf.Lerp(0.4f, 1.4f, k));
                beam.transform.localScale = scale;

                if (mat != null)
                {
                    Color c = mat.color;
                    c.a = 0.6f * (1f - k);
                    mat.color = c;
                }
                yield return null;
            }

            Destroy(beam);
            Destroy(gameObject, 0.3f);
        }

        /// <summary>Spawn the crushable shard at a god's death spot.</summary>
        public static void Spawn(Vector3 position)
        {
            if (ShardSystem.Instance != null && ShardSystem.Instance.HasShard("sea")) return;

            GameObject go = new GameObject("GodShardDrop");
            go.transform.position = position;

            // Glowing crystal core.
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(core.GetComponent<Collider>());
            core.name = "Crystal";
            core.transform.SetParent(go.transform, false);
            core.transform.localScale = Vector3.one * 0.55f;

            Material mat = new Material(Shader.Find("Standard"));
            mat.color = ShardColor;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", ShardColor * 1.5f);
            core.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // Crossed shard blades so it reads as a "shard", not an orb.
            for (int i = 0; i < 2; i++)
            {
                GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(blade.GetComponent<Collider>());
                blade.name = "Blade" + i;
                blade.transform.SetParent(go.transform, false);
                blade.transform.localScale = new Vector3(0.6f, 0.12f, 0.08f);
                blade.transform.localRotation = Quaternion.Euler(0f, 45f + i * 90f, 35f + i * 25f);
                blade.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }

            // Waiting point-light so it stands out in the fog.
            GameObject lightGO = new GameObject("Light");
            lightGO.transform.SetParent(go.transform, false);
            Light light = lightGO.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 5f;
            light.intensity = 2.5f;
            light.color = ShardColor;

            SphereCollider zone = go.AddComponent<SphereCollider>();
            zone.isTrigger = true;
            zone.radius = 2.6f;

            go.AddComponent<GodDeathPickup>();
        }
    }
}