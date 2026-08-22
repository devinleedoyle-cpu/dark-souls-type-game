using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Souls
{
    /// <summary>
    /// The bonfire menu: spend souls on Vigor / Endurance / Strength, rest to reset
    /// enemies, fast-travel to discovered fires, or leave. Opening it locks the game
    /// UI and frees the mouse cursor. The scene builder creates the buttons and wires
    /// their onClick to these methods.
    /// </summary>
    public class BonfireMenuUI : MonoBehaviour
    {
        [System.Serializable]
        public class TravelEntry
        {
            public string bonfireId;
            public Button button;
        }

        public CanvasGroup root;
        public Text titleText;
        public Text statsText;
        public Text costText;
        public Text shardText;
        public Button vigorButton;
        public Button enduranceButton;
        public Button strengthButton;
        public Button restButton;
        public Button leaveButton;
        public Button empowerButton;

        [Header("Fast travel (builder registers one button per WorldDatabase bonfire)")]
        public List<TravelEntry> travelEntries = new List<TravelEntry>();

        public bool IsOpen { get; private set; }

        private WorldDatabase.BonfireInfo travelingTo;

        private void Start()
        {
            if (root != null) root.alpha = 0f;
            if (restButton != null) restButton.onClick.AddListener(Rest);
            if (leaveButton != null) leaveButton.onClick.AddListener(Leave);
            if (empowerButton != null) empowerButton.onClick.AddListener(EmpowerSeaShard);

            foreach (TravelEntry t in travelEntries)
            {
                if (t.button != null)
                    t.button.onClick.AddListener(() => TravelTo(t.bonfireId));
            }
        }

        private void Update()
        {
            if (!IsOpen) return;

            // ESC, gamepad B, or the Menu/Start button closes the menu.
            if (SoulsInput.MenuBackPressed || SoulsInput.PausePressed)
            {
                Close();
                return;
            }

            Refresh();   // keep affordability + stats live
        }

        public void Open()
        {
            if (GameManager.Instance == null) return;

            IsOpen = true;
            GameManager.IsUILocked = true;

            if (root != null)
            {
                root.alpha = 1f;
                root.interactable = true;
                root.blocksRaycasts = true;
            }
            Cursor.lockState = CursorLockMode.None;

            Refresh();
        }

        public void Close()
        {
            IsOpen = false;
            GameManager.IsUILocked = false;

            if (root != null)
            {
                root.alpha = 0f;
                root.interactable = false;
                root.blocksRaycasts = false;
            }
            Cursor.lockState = CursorLockMode.Locked;
        }

        public void BuyVigor()
        {
            Buy(PlayerProgression.StatType.Vigor);
        }

        public void BuyEndurance()
        {
            Buy(PlayerProgression.StatType.Endurance);
        }

        public void BuyStrength()
        {
            Buy(PlayerProgression.StatType.Strength);
        }

        private void Buy(PlayerProgression.StatType stat)
        {
            if (GameManager.Instance == null || GameManager.Instance.progression == null) return;

            if (GameManager.Instance.progression.LevelUp(stat))
            {
                Refresh();
            }
        }

        public void Rest()
        {
            if (GameManager.Instance != null) GameManager.Instance.RestPlayer();
            Refresh();
        }

        public void Leave()
        {
            Close();
        }

        public void EmpowerSeaShard()
        {
            if (ShardSystem.Instance != null && ShardSystem.Instance.TryEmpower("sea"))
                Refresh();
        }

        // ---- Fast travel ---------------------------------------------------------

        /// <summary>Called by the travel buttons. Waits for the target zone to load,
        /// then teleports the player to that bonfire and heals like touching it.</summary>
        public void TravelTo(string bonfireId)
        {
            if (GameManager.Instance == null || GameManager.Instance.streaming == null) return;

            WorldDatabase.BonfireInfo info = WorldDatabase.BonfireByID(bonfireId);
            if (info == null) return;

            travelingTo = info;
            if (root != null) root.interactable = false;   // stop re-clicks while loading
            if (costText != null) costText.text = "Seeking the flame...";
            GameManager.Instance.streaming.Travel(info, OnTravelArrived);
        }

        private void OnTravelArrived()
        {
            if (root != null) root.interactable = true;

            WorldDatabase.BonfireInfo info = travelingTo;
            travelingTo = null;
            if (info == null) { Refresh(); return; }

            Bonfire.MarkUsed(info.id);

            GameManager gm = GameManager.Instance;
            if (gm != null && gm.playerController != null)
            {
                gm.playerController.controller.enabled = false;
                gm.playerController.transform.position = info.position;
                gm.playerController.controller.enabled = true;

                if (gm.playerController.mount != null) gm.playerController.mount.Dismount();
            }
            if (gm != null && gm.playerHealth != null) gm.playerHealth.FullRestore();

            if (UIController.Instance != null)
                UIController.Instance.ShowPrompt("Arrived at " + info.displayName + ".", 2.5f);

            Refresh();
        }

        private void Refresh()
        {
            PlayerProgression prog = GameManager.Instance != null ? GameManager.Instance.progression : null;
            SoulWallet wallet = GameManager.Instance != null ? GameManager.Instance.wallet : null;
            if (prog == null) return;

            int cost = prog.NextLevelCost;
            bool afford = wallet != null && wallet.Souls >= cost;

            if (costText != null) costText.text = "Level Up: " + cost + " souls";
            if (statsText != null)
            {
                statsText.text =
                    "Level  " + prog.Level +
                    "\nVigor (+" + (GameManager.Instance.playerHealth != null ? GameManager.Instance.playerHealth.MaxHealth : 0) + " HP)" +
                    "\nEndurance (+" + (GameManager.Instance.playerStamina != null ? GameManager.Instance.playerStamina.MaxStamina : 0) + " SP)" +
                    "\nStrength (x" + prog.MeleeDamageMultiplier.ToString("0.00") + " dmg)";
            }
            if (vigorButton != null)     vigorButton.interactable = afford;
            if (enduranceButton != null) enduranceButton.interactable = afford;
            if (strengthButton != null)  strengthButton.interactable = afford;

            // ---- Fast travel: discovered fires only ----
            foreach (TravelEntry t in travelEntries)
            {
                if (t.button == null) continue;
                WorldDatabase.BonfireInfo info = WorldDatabase.BonfireByID(t.bonfireId);
                bool known = info != null && prog.IsBonfireDiscovered(t.bonfireId);
                t.button.gameObject.SetActive(known);
                if (info != null)
                {
                    Text label = t.button.GetComponentInChildren<Text>();
                    if (label != null) label.text = info.displayName;
                }
            }

            // ---- God shard section ----
            ShardSystem shards = ShardSystem.Instance;
            if (shards == null) return;

            if (shardText != null)
            {
                string info = "God Shards: none.";
                if (shards.HasShard("sea"))
                    info = "Sea Shard (Lv " + shards.ShardLevel("sea") + "/" + shards.MaxLevelFor("sea") + ")";
                shardText.text = info;
            }

            if (empowerButton != null)
            {
                bool show = shards.HasShard("sea") && !shards.IsMaxLevel("sea");
                empowerButton.gameObject.SetActive(show);
                if (show)
                {
                    Text label = empowerButton.GetComponentInChildren<Text>();
                    if (label != null)
                        label.text = "Empower Shard  (" + shards.EmpowerCostFor("sea") + " souls)";
                    empowerButton.interactable = shards.CanEmpower("sea");
                }
            }
        }
    }
}