using UnityEngine;

namespace Souls
{
    /// <summary>
    /// The world is shaped by dead gods. When the player crushes the sea god's
    /// shard, that god's influence truly ends and the arena floods. This component
    /// owns the water plane and shifts fog/ambient so the change reads instantly.
    /// State persists through PlayerProgression (worldChanged).
    /// </summary>
    public class WorldChange : MonoBehaviour
    {
        [Header("Water plane")]
        [Tooltip("The big translucent sheet that rises when the sea god dies.")]
        public Transform waterPlane;
        public float dryY = -3f;
        public float floodedY = 0.6f;

        [Header("Flooded mood")]
        public Color dryFog = new Color(0.02f, 0.02f, 0.05f);
        public float dryFogDensity = 0.015f;
        public Color floodedFog = new Color(0.02f, 0.12f, 0.16f);
        public float floodedFogDensity = 0.026f;

        private bool flooded;

        private void Start()
        {
            if (ShardSystem.Instance != null)
                ShardSystem.Instance.OnShardAcquired += OnShardAcquired;

            PlayerProgression p = GameManager.Instance != null ? GameManager.Instance.progression : null;
            ApplyFlood(p != null && p.WorldChanged);
        }

        private void OnDestroy()
        {
            if (ShardSystem.Instance != null)
                ShardSystem.Instance.OnShardAcquired -= OnShardAcquired;
        }

        private void OnShardAcquired(string godId)
        {
            if (godId == "sea") ApplyFlood(true);
        }

        public void ApplyFlood(bool on)
        {
            flooded = on;

            if (waterPlane != null)
                waterPlane.position = new Vector3(waterPlane.position.x, on ? floodedY : dryY, waterPlane.position.z);

            RenderSettings.fog = true;
            RenderSettings.fogColor = on ? floodedFog : dryFog;
            RenderSettings.fogDensity = on ? floodedFogDensity : dryFogDensity;
        }

        public bool IsFlooded => flooded;
    }
}