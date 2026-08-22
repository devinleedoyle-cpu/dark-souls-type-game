using System;
using System.Collections.Generic;
using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Character progression: level + three upgrade stats bought with souls at the bonfire.
    /// Vigor raises max health, Endurance raises stamina, Strength raises melee damage.
    /// State is saved to PlayerPrefs so progress survives quitting.
    /// </summary>
    [Serializable]
    public class PlayerProgression : MonoBehaviour
    {
        [Serializable]
        public class ProgressData
        {
            public int level = 1;
            public int vigor = 1;
            public int endurance = 1;
            public int strength = 1;
            public int souls = 0;

            // God shards. seaShardLevel 0 = not acquired yet; 1..N = can be
            // empowered at the bonfire after the god's shard is crushed.
            public bool hasSeaShard = false;
            public int seaShardLevel = 0;
            public bool hasFireShard = false;
            public int fireShardLevel = 0;

            // Set the first time a god dies for good - the world reacts (Sea = flood).
            public bool worldChanged = false;

            // Open world. Equipped weapon: "" = the knight's sword, or a god id
            // ("sea" / "fire") meaning R uses that stolen god skill.
            public string equippedWeapon = "";

            // Bonfire ids discovered; used to build the fast-travel list.
            public List<string> discoveredBonfires = new List<string>();
        }

        [SerializeField] private ProgressData data = new ProgressData();
        [SerializeField] private int baseMaxHealth = 300;
        [SerializeField] private int healthPerVigor = 25;
        [SerializeField] private int baseMaxStamina = 100;
        [SerializeField] private int staminaPerEndurance = 8;

        private static readonly string SaveKey = "souls.progress.v1";

        public int Level => data.level;

        public int NextLevelCost => 300 + (data.level - 1) * 150;

        public int MaxHealth => baseMaxHealth + data.vigor * healthPerVigor;
        public int MaxStamina => baseMaxStamina + data.endurance * staminaPerEndurance;
        public float MeleeDamageMultiplier => 1f + data.strength * 0.05f;

        // ---- God shard state -------------------------------------------------

        public bool HasSeaShard => data.hasSeaShard;
        public int SeaShardLevel => data.seaShardLevel;
        public bool HasFireShard => data.hasFireShard;
        public int FireShardLevel => data.fireShardLevel;
        public bool WorldChanged => data.worldChanged;

        // ---- Equipped god weapon --------------------------------------------------

        /// <summary>The god id whose stolen skill R fires ("" = plain sword).</summary>
        public string EquippedWeapon => data.equippedWeapon ?? string.Empty;

        public void SetEquippedWeapon(string godId)
        {
            data.equippedWeapon = godId ?? string.Empty;
            Save();
        }

        // ---- Bonfire discovery ----------------------------------------------------

        public bool IsBonfireDiscovered(string id)
        {
            return data.discoveredBonfires != null && data.discoveredBonfires.Contains(id);
        }

        public void DiscoverBonfire(string id)
        {
            if (id == null) return;
            if (data.discoveredBonfires == null) data.discoveredBonfires = new List<string>();
            if (data.discoveredBonfires.Contains(id)) return;
            data.discoveredBonfires.Add(id);
            Save();
        }

        /// <summary>Called when the player crushes a crushed god shard.</summary>
        public void AcquireShard(string godId)
        {
            if (godId == "sea" && !data.hasSeaShard)
            {
                data.hasSeaShard = true;
                data.seaShardLevel = 1;
                data.worldChanged = true;   // the sea god's death changes the world
            }
            else if (godId == "fire" && !data.hasFireShard)
            {
                data.hasFireShard = true;
                data.fireShardLevel = 1;
            }
            Save();
        }

        /// <summary>Raise a shard's empower level at the bonfire. Clamped silently.</summary>
        public void RaiseShardLevel(string godId)
        {
            if (godId == "sea" && data.hasSeaShard) data.seaShardLevel++;
            else if (godId == "fire" && data.hasFireShard) data.fireShardLevel++;
            Save();
        }

        private SoulWallet wallet;

        private void Awake()
        {
            Load();
        }

        private void Start()
        {
            if (GameManager.Instance != null) wallet = GameManager.Instance.wallet;
            if (wallet != null) wallet.SetSouls(data.souls);
        }

        public void ApplyStats()
        {
            PlayerHealth ph = GameManager.Instance != null ? GameManager.Instance.playerHealth : null;
            PlayerStamina ps = GameManager.Instance != null ? GameManager.Instance.playerStamina : null;

            if (ph != null) ph.SetMaxHealth(MaxHealth);
            if (ps != null) ps.SetMaxStamina(MaxStamina);
        }

        /// <summary>True if the wallet can cover the current level-up price.</summary>
        public bool CanAffordLevel()
        {
            wallet = GameManager.Instance != null ? GameManager.Instance.wallet : null;
            return wallet != null && wallet.Souls >= NextLevelCost;
        }

        private bool TryPayLevelCost()
        {
            if (!CanAffordLevel()) return false;
            wallet.TrySpend(NextLevelCost);
            data.souls = wallet.Souls;
            return true;
        }

        public enum StatType { Vigor, Endurance, Strength }

        public bool LevelUp(StatType stat)
        {
            if (!TryPayLevelCost()) return false;

            switch (stat)
            {
                case StatType.Vigor:     data.vigor++;     break;
                case StatType.Endurance: data.endurance++; break;
                case StatType.Strength:  data.strength++;  break;
            }

            data.level++;
            ApplyStats();
            Save();
            return true;
        }

        public void Save()
        {
            if (wallet != null) data.souls = wallet.Souls;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public void Load()
        {
            string json = PlayerPrefs.GetString(SaveKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                data = JsonUtility.FromJson<ProgressData>(json);
            }
            catch (Exception)
            {
                data = new ProgressData();
            }

            // Older saves predate the open-world fields; repair nulls defensively.
            if (data.discoveredBonfires == null) data.discoveredBonfires = new List<string>();
            if (data.equippedWeapon == null) data.equippedWeapon = string.Empty;
        }
    }
}