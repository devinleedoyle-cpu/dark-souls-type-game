using UnityEngine;

namespace Souls
{
    /// <summary>
    /// The player's souls wallet. Souls are picked up from enemies, spent at the
    /// bonfire, and - the classic souls rule - dropped at your death spot.
    /// </summary>
    public class SoulWallet : MonoBehaviour
    {
        [System.Serializable]
        public class WalletData
        {
            public int souls;
        }

        public int Souls { get; private set; }

        public event System.Action<int> OnChanged;   // (new total)

        public void Add(int amount)
        {
            if (amount <= 0) return;
            Souls += amount;
            OnChanged?.Invoke(Souls);
        }

        /// <summary>Set the wallet outright (used when loading a save).</summary>
        public void SetSouls(int amount)
        {
            Souls = Mathf.Max(0, amount);
            OnChanged?.Invoke(Souls);
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || Souls < amount) return false;
            Souls -= amount;
            OnChanged?.Invoke(Souls);
            return true;
        }

        /// <summary>
        /// On death, all carried souls are left at the death spot as a pickup you
        /// can run back to. Called by GameManager when the player dies.
        /// </summary>
        public void DropAtDeath(Vector3 position)
        {
            if (Souls <= 0) return;
            SoulPickup.Spawn(position + Vector3.up * 0.4f, Souls, true);
            Souls = 0;
            OnChanged?.Invoke(Souls);
        }
    }
}