using System;
using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Data describing one crushed god shard: which god it came from, the divine
    /// attack it grants, and its empower tiers (level 1..maxLevel). The player
    /// crushes the god's dropped shard to acquire it, then raises its level with
    /// souls at the bonfire like any other stat.
    /// </summary>
    [Serializable]
    public class GodShard
    {
        public string godId = "sea";
        public string godName = "The Tide Father";
        public string shardName = "Shard of the Tide Father";
        public string attackName = "Tidefall";
        public Color color = new Color(0.2f, 0.7f, 1f);

        [Header("Empower tiers (level 1..maxLevel)")]
        [Tooltip("Souls cost to raise the shard from level n to n+1 (index n-1).")]
        public int[] empowerCosts = { 1200, 2400, 4800 };
        [Tooltip("Tidefall damage at each shard level (index level-1).")]
        public float[] tierDamage = { 70f, 95f, 125f, 160f };
        [Tooltip("Tidefall radius at each shard level.")]
        public float[] tierRadius = { 6f, 7f, 8.5f, 10f };

        public int MaxLevel => Mathf.Max(1, tierDamage.Length);

        public int EmpowerCost(int currentLevel)
        {
            if (currentLevel >= 1 && currentLevel <= empowerCosts.Length)
                return empowerCosts[currentLevel - 1];
            return int.MaxValue;
        }

        public int DamageFor(int level)
        {
            if (level >= 1 && level <= tierDamage.Length) return Mathf.RoundToInt(tierDamage[level - 1]);
            return Mathf.RoundToInt(tierDamage[tierDamage.Length - 1]);
        }

        public float RadiusFor(int level)
        {
            if (level >= 1 && level <= tierRadius.Length) return tierRadius[level - 1];
            return tierRadius[tierRadius.Length - 1];
        }
    }
}