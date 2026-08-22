using System;
using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Lives on the player. Tracks which god shards have been crushed and how far
    /// they have been empowered. Crushing a shard unlocks the god's stolen attack
    /// (Tidefall) and kicks off the god's death consequence (world change).
    /// </summary>
    public class ShardSystem : MonoBehaviour
    {
        public static ShardSystem Instance { get; private set; }

        [Tooltip("Definition of the sea god's shard (this slice ships one god).")]
        public GodShard seaShard = new GodShard();

        [Tooltip("Definition of the fire god's shard. Reserved for the next zone (Ashen Peak).")]
        public GodShard fireShard = new GodShard
            {
                godId = "fire",
                godName = "The Ember Tyrant",
                shardName = "Shard of the Ember Tyrant",
                attackName = "Firestorm Nova",
                color = new Color(1f, 0.55f, 0.1f),
                empowerCosts = new int[] { 1500, 3000, 6000 },
                tierDamage = new float[] { 80f, 110f, 145f, 185f },
                tierRadius = new float[] { 7f, 8.5f, 10f, 12f }
            };

        public event Action<string> OnShardAcquired;
        public event Action<string> OnShardEmpowered;

        private void Awake()
        {
            Instance = this;
        }

        // ---- Query helpers ---------------------------------------------------

        public bool HasShard(string godId)
        {
            PlayerProgression p = Prog;
            if (p == null) return false;
            if (godId == "sea") return p.HasSeaShard;
            if (godId == "fire") return p.HasFireShard;
            return false;
        }

        public int ShardLevel(string godId)
        {
            PlayerProgression p = Prog;
            if (p == null) return 0;
            if (godId == "sea") return p.SeaShardLevel;
            if (godId == "fire") return p.FireShardLevel;
            return 0;
        }

        public GodShard Def(string godId)
        {
            if (godId == "sea") return seaShard;
            if (godId == "fire") return fireShard;
            return null;
        }

        public int MaxLevelFor(string godId)
        {
            GodShard def = Def(godId);
            return def != null ? def.MaxLevel : 0;
        }

        public bool IsMaxLevel(string godId)
        {
            return ShardLevel(godId) >= MaxLevelFor(godId);
        }

        public int EmpowerCostFor(string godId)
        {
            GodShard def = Def(godId);
            if (def == null || !HasShard(godId)) return int.MaxValue;
            return def.EmpowerCost(ShardLevel(godId));
        }

        public bool CanEmpower(string godId)
        {
            if (!HasShard(godId) || IsMaxLevel(godId)) return false;
            SoulWallet w = Wallet;
            return w != null && w.Souls >= EmpowerCostFor(godId);
        }

        /// <summary>Damage dealt by the player's stolen attack at the current level.</summary>
        public int PlayerAttackDamage(string godId)
        {
            GodShard def = Def(godId);
            return def != null ? def.DamageFor(Mathf.Max(1, ShardLevel(godId))) : 0;
        }

        /// <summary>Radius of the player's stolen attack at the current level.</summary>
        public float PlayerAttackRadius(string godId)
        {
            GodShard def = Def(godId);
            return def != null ? def.RadiusFor(Mathf.Max(1, ShardLevel(godId))) : 6f;
        }

        // ---- Equipped god weapon ------------------------------------------------

        /// <summary>The god id whose stolen skill R fires ("" = plain sword).</summary>
        public string EquippedWeapon => Prog != null ? Prog.EquippedWeapon : string.Empty;

        public void SetEquippedWeapon(string godId)
        {
            if (Prog != null) Prog.SetEquippedWeapon(godId);
        }

        // ---- Events ----------------------------------------------------------

        /// <summary>Called by GodDeathPickup when the player crushes a god shard.</summary>
        public void OnShardCrushed(string godId)
        {
            if (HasShard(godId)) return;
            GodShard def = Def(godId);
            if (def == null) return;

            PlayerProgression p = Prog;
            if (p != null) p.AcquireShard(godId);

            OnShardAcquired?.Invoke(godId);

            string hint = godId == "sea"
                ? "Sea Shard crushed - Tidefall unlocked. Press R."
                : def.shardName + " crushed - " + def.attackName + " unlocked. Press R.";
            if (UIController.Instance != null) UIController.Instance.ShowPrompt(hint, 4f);

            // Newly crushed shards equip themselves so the player can feel it now.
            if (EquippedWeapon != godId) SetEquippedWeapon(godId);

            if (HitStop.Instance != null) HitStop.Instance.Play(0.25f, 0.05f);
            if (ScreenShake.Current != null) ScreenShake.Current.Shake(0.6f, 0.4f);
        }

        /// <summary>Bonfire Empower button: spend souls to raise a shard's level.</summary>
        public bool TryEmpower(string godId)
        {
            if (!CanEmpower(godId)) return false;
            GodShard def = Def(godId);
            if (def == null) return false;

            int cost = EmpowerCostFor(godId);
            SoulWallet w = Wallet;
            if (w == null || !w.TrySpend(cost)) return false;

            PlayerProgression p = Prog;
            if (p != null) p.RaiseShardLevel(godId);

            OnShardEmpowered?.Invoke(godId);

            if (UIController.Instance != null)
                UIController.Instance.ShowPrompt(def.shardName + " empowered to level " + ShardLevel(godId) + ".", 3f);
            return true;
        }

        // ---- Wiring helpers ---------------------------------------------------

        private PlayerProgression Prog =>
            GameManager.Instance != null ? GameManager.Instance.progression : null;

        private SoulWallet Wallet =>
            GameManager.Instance != null ? GameManager.Instance.wallet : null;
    }
}