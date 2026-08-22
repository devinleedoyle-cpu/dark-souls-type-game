using System.Collections.Generic;
using UnityEngine;

namespace Souls
{
    /// <summary>
    /// An expanding AoE shockwave ring - the signature melee wave attack used by
    /// god bosses (Tidefall) and by the player once they crush the god's shard.
    /// Damages every Health chunk inside the radius that isn't on the caster's team.
    /// </summary>
    public static class WaveRing
    {
        public static void Strike(Vector3 center, float radius, int damage, Team ownerTeam, Color color, float expandDuration = 0.4f)
        {
            // ---- Damage ----
            Collider[] hits = Physics.OverlapSphere(center, radius);
            bool hitSomething = false;
            HashSet<Health> hitThisStrike = new HashSet<Health>();
            foreach (Collider col in hits)
            {
                Health hp = col.GetComponentInParent<Health>();
                if (hp == null || hitThisStrike.Contains(hp)) continue;
                if (hp.Team == ownerTeam || hp.Team == Team.Neutral) continue;

                // A god's wave only crushes the player; the stolen Tidefall only
                // hits enemies.
                if (ownerTeam == Team.Enemy && !(hp is PlayerHealth)) continue;
                if (ownerTeam == Team.Player && hp is PlayerHealth) continue;

                hitThisStrike.Add(hp);
                Vector3 hitPoint = col.ClosestPointOnBounds(center);
                hp.TakeDamage(damage, hitPoint);
                hitSomething = true;
                ImpactVfx.Spawn(hitPoint, (hitPoint - center).normalized, color);
            }

            // ---- Visual expanding ring ----
            SpawnRingVisual(center, radius, color, expandDuration);

            if (hitSomething && HitStop.Instance != null) HitStop.Instance.Play(0.1f, 0.04f);
            if (hitSomething && ScreenShake.Current != null) ScreenShake.Current.Shake(0.5f, 0.35f);
        }

        private static void SpawnRingVisual(Vector3 center, float radius, Color color, float duration)
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.name = "WaveRing";
            ring.transform.position = center + Vector3.up * 0.05f;

            Material mat = MakeTransparent(new Color(color.r, color.g, color.b, 0.5f), color * 1.4f);
            ring.GetComponent<MeshRenderer>().sharedMaterial = mat;

            WaveRingVisual visual = ring.AddComponent<WaveRingVisual>();
            visual.Init(radius, duration, mat);
        }

        public static Material MakeTransparent(Color albedo, Color? emission = null)
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.SetFloat("_Mode", 3f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            mat.color = albedo;
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            return mat;
        }
    }

    /// <summary>Scales + fades a spawned wave ring outward, then cleans itself up.</summary>
    public class WaveRingVisual : MonoBehaviour
    {
        private float targetRadius = 1f;
        private float duration = 0.4f;
        private float t;
        private Material mat;

        public void Init(float radius, float time, Material material)
        {
            targetRadius = radius;
            duration = time;
            mat = material;
        }

        private void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Min(1f, t / Mathf.Max(0.01f, duration));

            float eased = 1f - Mathf.Pow(1f - k, 3f);
            float scale = Mathf.Lerp(0.3f, targetRadius * 2f, eased);
            transform.localScale = new Vector3(scale, 0.06f, scale);

            if (mat != null)
            {
                Color c = mat.color;
                c.a = 0.5f * (1f - k);
                mat.color = c;
            }

            if (t >= duration) Destroy(gameObject);
        }
    }
}