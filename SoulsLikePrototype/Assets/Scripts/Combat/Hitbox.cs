using System.Collections.Generic;
using UnityEngine;

namespace Souls
{
    /// <summary>
    /// A melee hit zone. While active it scans for targets with Physics.OverlapSphere,
    /// so it works reliably next to CharacterControllers (no trigger-collider juggling).
    /// Place it where your weapon strikes, activate it during the "active" phase of an attack.
    /// </summary>
    public class Hitbox : MonoBehaviour
    {
        [Header("Hit volume")]
        [SerializeField] private float radius = 1.1f;
        [SerializeField] private Vector3 offset = Vector3.zero;
        [SerializeField] private Color hitColor = new Color(1f, 0.85f, 0.3f);

        [Header("Who owns this weapon")]
        [SerializeField] private Team ownerTeam = Team.Player;

        private readonly HashSet<Health> hitThisActivation = new HashSet<Health>();
        private bool active;
        private float damage;

        public void Activate(float damageAmount)
        {
            damage = damageAmount;
            hitThisActivation.Clear();
            active = true;
        }

        public void Deactivate()
        {
            active = false;
        }

        public bool IsActive => active;

        private void Update()
        {
            if (!active) return;

            Collider[] hits = Physics.OverlapSphere(transform.TransformPoint(offset), radius, TargetMask());
            foreach (Collider col in hits)
            {
                Health hp = col.GetComponentInParent<Health>();
                if (hp == null || hitThisActivation.Contains(hp)) continue;
                if (hp.Team == ownerTeam || hp.Team == Team.Neutral) continue;

                hitThisActivation.Add(hp);
                hp.TakeDamage(Mathf.RoundToInt(damage), col.ClosestPointOnBounds(transform.position));

                ImpactVfx.Spawn(col.transform.position + Vector3.up * 0.5f, transform.forward, hitColor);
            }
        }

        private int TargetMask()
        {
            return ownerTeam == Team.Player ? Layers.EnemyMask : Layers.PlayerMask;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.TransformPoint(offset), radius);
        }
    }
}