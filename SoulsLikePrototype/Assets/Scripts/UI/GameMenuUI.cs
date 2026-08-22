using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Souls
{
    /// <summary>
    /// The pause menu: a container-driven vertical list (Resume / Equipment /
    /// Inventory / Map / Journal / Settings / Controls / Quit) with a page shown to
    /// the right of each entry. Fully navigable by mouse, keyboard and gamepad -
    /// the Xbox Menu button opens it, the stick/D-pad move the selection, A confirms,
    /// B closes. Opening it freezes time and owns the mouse cursor.
    /// </summary>
    public class GameMenuUI : MonoBehaviour
    {
        public const int RowResume = 0;
        public const int RowEquipment = 1;
        public const int RowInventory = 2;
        public const int RowMap = 3;
        public const int RowJournal = 4;
        public const int RowSettings = 5;
        public const int RowControls = 6;
        public const int RowQuit = 7;

        [System.Serializable]
        public class EquipEntry
        {
            public string godId;
            public Button button;
        }

        [Header("Root")]
        public CanvasGroup root;

        [Header("Menu list")]
        public Button[] rows;
        public Image[] rowBackings;

        [Header("Pages (one active at a time)")]
        public GameObject equipmentPanel;
        public GameObject inventoryPanel;
        public GameObject mapPanel;
        public GameObject journalPanel;
        public GameObject settingsPanel;
        public GameObject controlsPanel;
        public GameObject quitPanel;

        [Header("Content")]
        public Text inventoryText;
        public Text equipmentText;
        public Text settingsText;
        public Slider sensitivitySlider;

        [Header("Equip buttons (builder registers one per god shard)")]
        public List<EquipEntry> equipEntries = new List<EquipEntry>();

        public bool IsOpen { get; private set; }
        public string CurrentPage { get; private set; } = "inventory";

        private int selectedRow = RowInventory;
        private Vector2 navMemory;

        private void Start()
        {
            if (sensitivitySlider != null)
                sensitivitySlider.onValueChanged.AddListener(v =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetMouseSensitivity(v);
                });

            foreach (EquipEntry e in equipEntries)
            {
                if (e.button != null)
                    e.button.onClick.AddListener(() => Equip(e.godId));
            }

            if (rows != null && rows.Length > RowQuit + 1)
            {
                rows[RowResume].onClick.AddListener(Close);
                rows[RowEquipment].onClick.AddListener(() => ShowPage("equipment"));
                rows[RowInventory].onClick.AddListener(() => ShowPage("inventory"));
                rows[RowMap].onClick.AddListener(() => ShowPage("map"));
                rows[RowJournal].onClick.AddListener(() => ShowPage("journal"));
                rows[RowSettings].onClick.AddListener(() => ShowPage("settings"));
                rows[RowControls].onClick.AddListener(() => ShowPage("controls"));
                rows[RowQuit].onClick.AddListener(() => ShowPage("quit"));
            }

            if (root != null)
            {
                root.alpha = 0f;
                root.interactable = false;
                root.blocksRaycasts = false;
            }
        }

        private void Update()
        {
            if (!IsOpen)
            {
                // ESC or the Xbox Menu button opens the pause menu; the menu owns the cursor.
                if (SoulsInput.PausePressed && !GameManager.IsUILocked)
                {
                    // Don't steal the screen from the bonfire menu.
                    if (UIController.Instance != null && UIController.Instance.bonfireMenu != null && UIController.Instance.bonfireMenu.IsOpen)
                        return;
                    Open();
                }
                return;
            }

            Refresh();

            // ESC, the Xbox Menu button or B closes it again.
            if (SoulsInput.PausePressed || SoulsInput.MenuBackPressed)
            {
                Close();
                return;
            }

            HandleGamepadNav();
        }

        private void HandleGamepadNav()
        {
            Vector2 nav = SoulsInput.MenuNav;
            if (nav.y != 0f && nav != navMemory)
            {
                int step = (int)Mathf.Sign(nav.y);
                selectedRow = ((selectedRow - step) + rows.Length) % rows.Length;
            }
            navMemory = nav;

            if (SoulsInput.MenuConfirmPressed && rows != null && selectedRow >= 0 && selectedRow < rows.Length)
            {
                if (rows[selectedRow] != null) rows[selectedRow].onClick.Invoke();
                return;
            }
            UpdateRowHighlight();
        }

        private void UpdateRowHighlight()
        {
            if (rows == null) return;
            for (int i = 0; i < rows.Length; i++)
            {
                bool sel = i == selectedRow;
                if (rowBackings != null && i < rowBackings.Length && rowBackings[i] != null)
                    rowBackings[i].color = sel ? new Color(0.36f, 0.28f, 0.12f) : new Color(0.16f, 0.15f, 0.18f);
                Text label = rows[i] != null ? rows[i].GetComponentInChildren<Text>() : null;
                if (label != null)
                    label.color = sel ? new Color(1f, 0.85f, 0.5f) : new Color(0.92f, 0.92f, 0.92f);
            }
        }

        public void Open()
        {
            IsOpen = true;
            GameManager.IsUILocked = true;
            Time.timeScale = 0f;

            if (root != null)
            {
                root.alpha = 1f;
                root.interactable = true;
                root.blocksRaycasts = true;
            }
            Cursor.lockState = CursorLockMode.None;

            ShowPage("inventory");
            if (sensitivitySlider != null && SettingsManager.Instance != null)
                sensitivitySlider.value = SettingsManager.Instance.MouseSensitivity;
            Refresh();
        }

        public void Close()
        {
            IsOpen = false;
            GameManager.IsUILocked = false;
            Time.timeScale = 1f;
            navMemory = Vector2.zero;

            if (root != null)
            {
                root.alpha = 0f;
                root.interactable = false;
                root.blocksRaycasts = false;
            }
            Cursor.lockState = CursorLockMode.Locked;
        }

        public void ShowPage(string page)
        {
            CurrentPage = page;

            if (equipmentPanel != null) equipmentPanel.SetActive(page == "equipment");
            if (inventoryPanel != null) inventoryPanel.SetActive(page == "inventory");
            if (mapPanel != null) mapPanel.SetActive(page == "map");
            if (journalPanel != null) journalPanel.SetActive(page == "journal");
            if (settingsPanel != null) settingsPanel.SetActive(page == "settings");
            if (controlsPanel != null) controlsPanel.SetActive(page == "controls");
            if (quitPanel != null) quitPanel.SetActive(page == "quit");

            selectedRow = RowForPage(page);
            UpdateRowHighlight();
            Refresh();
        }

        private static int RowForPage(string page)
        {
            switch (page)
            {
                case "equipment": return RowEquipment;
                case "inventory": return RowInventory;
                case "map": return RowMap;
                case "journal": return RowJournal;
                case "settings": return RowSettings;
                case "controls": return RowControls;
                case "quit": return RowQuit;
            }
            return RowResume;
        }

        public void Equip(string godId)
        {
            if (ShardSystem.Instance == null) return;
            if (!ShardSystem.Instance.HasShard(godId)) return;

            ShardSystem.Instance.SetEquippedWeapon(godId);
            Refresh();
        }

        public void QuitToDesktop()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Refresh()
        {
            PlayerProgression prog = GameManager.Instance != null ? GameManager.Instance.progression : null;
            SoulWallet wallet = GameManager.Instance != null ? GameManager.Instance.wallet : null;

            // Inventory tab
            if (inventoryText != null)
            {
                string stats = prog != null
                    ? "Level " + prog.Level +
                      "   Souls " + (wallet != null ? wallet.Souls : 0) +
                      "\n\nVigor " + (GameManager.Instance.playerHealth != null ? GameManager.Instance.playerHealth.MaxHealth : 0) + " Max HP" +
                      "\nEndurance " + (GameManager.Instance.playerStamina != null ? GameManager.Instance.playerStamina.MaxStamina : 0) + " Max Stamina" +
                      "\nStrength x" + prog.MeleeDamageMultiplier.ToString("0.00") + " melee damage" +
                      "\n\nEquipped weapon: " + EquippedWeaponName()
                    : "";
                inventoryText.text = stats;
            }

            // Equipment page: the god shard roster + equip buttons (old Skills tab).
            ShardSystem shards = ShardSystem.Instance;
            if (equipmentText != null)
            {
                equipmentText.text = "";
                if (shards != null)
                {
                    equipmentText.text = "God Shards (the equipped one powers the R skill):\n\n";
                    foreach (EquipEntry e in equipEntries)
                    {
                        if (!shards.HasShard(e.godId)) continue;
                        GodShard def = shards.Def(e.godId);
                        bool equipped = shards.EquippedWeapon == e.godId;
                        equipmentText.text += def.shardName + "  Lv " + shards.ShardLevel(e.godId) + "/" + shards.MaxLevelFor(e.godId) +
                                              (equipped ? "   [EQUIPPED]" : "") + "\n";
                        if (e.button != null)
                        {
                            e.button.gameObject.SetActive(true);
                            Text label = e.button.GetComponentInChildren<Text>();
                            if (label != null) label.text = equipped ? "Equipped" : "Equip  (" + def.attackName + ")";
                            e.button.interactable = !equipped;
                        }
                    }
                }
                else
                {
                    equipmentText.text = "No god shards discovered yet.";
                }
            }

            // Settings page
            if (settingsText != null && SettingsManager.Instance != null)
                settingsText.text = "Mouse sensitivity  (" + SettingsManager.Instance.MouseSensitivity.ToString("0.00") + "x)";
        }

        private static string EquippedWeaponName()
        {
            ShardSystem s = ShardSystem.Instance;
            if (s == null || string.IsNullOrEmpty(s.EquippedWeapon)) return "Knight's Sword";
            GodShard def = s.Def(s.EquippedWeapon);
            return def != null ? def.shardName : "Knight's Sword";
        }
    }
}