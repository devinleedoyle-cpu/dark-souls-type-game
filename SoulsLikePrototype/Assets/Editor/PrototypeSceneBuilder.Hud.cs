using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Souls.EditorTools
{
    /// <summary>
    /// HUD + menu construction for the overworld scene: status bars, HUD texts,
    /// the bonfire menu (with fast-travel list) and the Tab pause menu.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        private static void BuildHud()
        {
            GameObject hud = new GameObject("HUD", typeof(RectTransform));
            Canvas canvas = hud.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = hud.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            hud.AddComponent<GraphicRaycaster>();
            UIController ui = hud.AddComponent<UIController>();

            // --- Status bars (bottom-center) ---
            var healthBarParts = BuildStatusBar(hud, "HealthBar", Color.red, new Vector2(0.5f, 0.06f), 420f);
            HealthBarUI healthBar = healthBarParts.bar.AddComponent<HealthBarUI>();
            healthBar.fill = healthBarParts.fill;
            ui.healthBar = healthBar;

            var staminaBarParts = BuildStatusBar(hud, "StaminaBar", new Color(0.15f, 0.7f, 0.25f), new Vector2(0.5f, 0.02f), 340f);
            StaminaBarUI staminaBar = staminaBarParts.bar.AddComponent<StaminaBarUI>();
            staminaBar.fill = staminaBarParts.fill;
            ui.staminaBar = staminaBar;

            ui.flaskText = BuildText(hud, "FlaskText", "Flask  0 / 0", new Vector2(0.5f, 0.0f), 20, new Color(0.9f, 0.85f, 0.7f));

            // --- God shard indicator (above the bars) ---
            ui.shardText = BuildText(hud, "ShardText", "", new Vector2(0.5f, 0.115f), 18, new Color(0.6f, 0.9f, 1f));

            // --- Progression HUD (top corners) ---
            ui.levelText = BuildText(hud, "LevelText", "Level 1", new Vector2(0.02f, 0.96f), 22, new Color(0.9f, 0.9f, 0.9f));
            ui.soulsText = BuildText(hud, "SoulsText", "0", new Vector2(0.98f, 0.96f), 28, new Color(1f, 0.95f, 0.8f));

            // --- Boss bar (top-center) ---
            ui.bossBar = BuildBossBar(hud);

            // --- Lock-on reticle ---
            GameObject reticle = new GameObject("LockReticle", typeof(RectTransform));
            reticle.transform.SetParent(hud.transform, false);
            Image reticleImg = reticle.AddComponent<Image>();
            reticleImg.sprite = whiteSprite;
            reticleImg.color = Color.white;
            RectTransform retRect = (RectTransform)reticle.transform;
            retRect.anchorMin = retRect.anchorMax = new Vector2(0.5f, 0.5f);
            retRect.sizeDelta = new Vector2(14f, 14f);
            reticle.SetActive(false);
            ui.lockReticle = retRect;

            // --- Floating prompt ---
            ui.promptText = BuildText(hud, "PromptText", "", new Vector2(0.5f, 0.9f), 24, new Color(1f, 0.9f, 0.7f));

            // --- Death overlay ---
            GameObject deathPanel = new GameObject("DeathPanel", typeof(RectTransform));
            deathPanel.transform.SetParent(hud.transform, false);
            FillRect(deathPanel.transform);
            CanvasGroup deathGroup = deathPanel.AddComponent<CanvasGroup>();
            deathGroup.blocksRaycasts = false;
            deathGroup.alpha = 0f;
            MakeImage(deathPanel, new Color(0f, 0f, 0f, 0.92f));
            Text deathText = SetText(MakeChild(deathPanel, "YOU DIED"), "YOU DIED", 64, new Color(0.85f, 0.18f, 0.18f));
            FillRect(deathText.transform);
            deathText.alignment = TextAnchor.MiddleCenter;
            ui.deathPanel = deathGroup;

            // --- Controls overlay ---
            GameObject controls = new GameObject("ControlsPanel", typeof(RectTransform));
            controls.transform.SetParent(hud.transform, false);
            RectTransform ctr = (RectTransform)controls.transform;
            ctr.anchorMin = ctr.anchorMax = new Vector2(0f, 1f);
            ctr.pivot = new Vector2(0f, 1f);
            ctr.anchoredPosition = new Vector2(24f, -24f);
            ctr.sizeDelta = new Vector2(580f, 200f);
            Text controlsText = SetText(controls,
                "WASD move   Shift sprint   Space jump   Shift+Space roll\n" +
                "M summon/dismount the spirit steed (leap = Space while riding)\n" +
                "LMB light attack   Q heavy   R weapon skill   RMB hold block\n" +
                "E / L-Ctrl flask   C / middle-mouse lock-on   E interact\n" +
                "Xbox: LS move / RS camera, LB sprint, A jump/interact, B roll,\n" +
                "X light, Y heavy, RB skill, D-pad up flask, L3 mount, R3 lock-on\n" +
                "Menu / Start or Esc - pause",
                20, new Color(0.85f, 0.85f, 0.85f));
            ui.controlsPanel = controls.AddComponent<CanvasGroup>();

            // --- Bonfire menu (level up + fast travel) ---
            ui.bonfireMenu = BuildBonfireMenu(hud);

            // --- Tab pause menu (Inventory / Items / Skills / Settings) ---
            BuildGameMenu(hud);

            // --- EventSystem ---
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private static (Image fill, GameObject bar) BuildStatusBar(GameObject hud, string name, Color color, Vector2 anchor, float width)
        {
            GameObject bar = new GameObject(name, typeof(RectTransform));
            bar.transform.SetParent(hud.transform, false);
            RectTransform rect = (RectTransform)bar.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, 18f);

            MakeImage(MakeChild(bar, "Bg"), new Color(0f, 0f, 0f, 0.7f));
            Image fill = MakeImage(MakeChild(bar, "Fill"), color);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 1f;

            return (fill, bar);
        }

        private static BossBarUI BuildBossBar(GameObject hud)
        {
            GameObject bossBarGO = new GameObject("BossBar", typeof(RectTransform));
            bossBarGO.transform.SetParent(hud.transform, false);
            RectTransform bossRect = (RectTransform)bossBarGO.transform;
            bossRect.anchorMin = bossRect.anchorMax = new Vector2(0.5f, 0.92f);
            bossRect.pivot = new Vector2(0.5f, 0.5f);
            bossRect.sizeDelta = new Vector2(700f, 26f);

            CanvasGroup group = bossBarGO.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            MakeImage(MakeChild(bossBarGO, "Bg"), new Color(0f, 0f, 0f, 0.7f));

            Image fill = MakeImage(MakeChild(bossBarGO, "Fill"), new Color(0.8f, 0.1f, 0.12f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;

            Text name = SetText(MakeChild(bossBarGO, "Name"), "Blood Knight", 20, new Color(0.9f, 0.9f, 0.9f));
            name.alignment = TextAnchor.MiddleCenter;

            BossBarUI comp = bossBarGO.AddComponent<BossBarUI>();
            comp.root = group;
            comp.fill = fill;
            comp.nameText = name;
            return comp;
        }

        // ---------------------------------------------------------------- UI text helpers

        private static Text BuildText(GameObject parent, string name, string content, Vector2 anchor, int size, Color color)
        {
            Text text = SetText(MakeChild(parent, name), content, size, color);
            RectTransform rect = (RectTransform)text.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(560f, 26f);
            text.alignment = TextAnchor.MiddleCenter;
            return text;
        }

        private static GameObject MakeChild(GameObject parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        private static Button BuildMenuButton(GameObject parent, string name, string label, Vector2 offset, Vector2? size = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size ?? new Vector2(390f, 44f);
            rt.anchoredPosition = offset;

            Image img = go.AddComponent<Image>();
            img.sprite = whiteSprite;
            img.color = new Color(0.2f, 0.19f, 0.22f);

            Text labelText = SetText(MakeChild(go, "Label"), label, 18, new Color(0.95f, 0.95f, 0.95f));
            FillRect(labelText.transform);
            labelText.alignment = TextAnchor.MiddleCenter;

            return go.AddComponent<Button>();
        }

        private static Text BuildPanelText(GameObject parent, string name, string content, int size, Color color, Vector2 offset)
        {
            GameObject go = MakeChild(parent, name);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(560f, 360f);
            rt.anchoredPosition = offset;
            Text text = go.AddComponent<Text>();
            text.text = content;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.UpperCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static void PlaceCentered(GameObject go, Vector2 offset)
        {
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(520f, 30f);
            rt.anchoredPosition = offset;
        }

        private static Image MakeImage(GameObject go, Color color)
        {
            Image img = go.AddComponent<Image>();
            img.sprite = whiteSprite;
            img.color = color;
            FillRect(go.transform);
            return img;
        }

        private static void FillRect(Transform t)
        {
            RectTransform r = (RectTransform)t;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        private static Text SetText(GameObject go, string content, int size, Color color)
        {
            Text text = go.AddComponent<Text>();
            text.text = content;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        // ---------------------------------------------------------------- bonfire menu

        private static BonfireMenuUI BuildBonfireMenu(GameObject hud)
        {
            GameObject menuRoot = new GameObject("BonfireMenu", typeof(RectTransform));
            menuRoot.transform.SetParent(hud.transform, false);
            FillRect(menuRoot.transform);

            CanvasGroup group = menuRoot.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            GameObject dim = MakeChild(menuRoot, "Dim");
            Image dimImg = dim.AddComponent<Image>();
            dimImg.sprite = whiteSprite;
            dimImg.color = new Color(0f, 0f, 0f, 0.6f);

            GameObject panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(menuRoot.transform, false);
            RectTransform panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(560f, 900f);
            Image panelImg = panel.AddComponent<Image>();
            panelImg.sprite = whiteSprite;
            panelImg.color = new Color(0.08f, 0.07f, 0.09f, 0.94f);

            BonfireMenuUI menu = menuRoot.AddComponent<BonfireMenuUI>();
            menu.root = group;

            Text title = SetText(MakeChild(panel, "Title"), "BONFIRE", 32, new Color(0.95f, 0.75f, 0.4f));
            PlaceCentered(title.gameObject, new Vector2(0f, 340f));
            title.alignment = TextAnchor.MiddleCenter;
            menu.titleText = title;

            Text stats = SetText(MakeChild(panel, "Stats"), "Level 1", 20, new Color(0.9f, 0.9f, 0.9f));
            PlaceCentered(stats.gameObject, new Vector2(0f, 130f));
            stats.alignment = TextAnchor.MiddleCenter;
            menu.statsText = stats;

            Text cost = SetText(MakeChild(panel, "Cost"), "Level Up: 300 souls", 18, new Color(1f, 0.85f, 0.6f));
            PlaceCentered(cost.gameObject, new Vector2(0f, 40f));
            cost.alignment = TextAnchor.MiddleCenter;
            menu.costText = cost;

            Button vigor = BuildMenuButton(panel, "VigorButton", "Vigor         (+Max HP)", new Vector2(0f, -40f));
            vigor.onClick.AddListener(menu.BuyVigor);
            menu.vigorButton = vigor;

            Button endurance = BuildMenuButton(panel, "EnduranceButton", "Endurance  (+Stamina)", new Vector2(0f, -95f));
            endurance.onClick.AddListener(menu.BuyEndurance);
            menu.enduranceButton = endurance;

            Button strength = BuildMenuButton(panel, "StrengthButton", "Strength    (+Melee DMG)", new Vector2(0f, -150f));
            strength.onClick.AddListener(menu.BuyStrength);
            menu.strengthButton = strength;

            menu.restButton = BuildMenuButton(panel, "RestButton", "Rest", new Vector2(-120f, -215f), new Vector2(180f, 44f));
            menu.leaveButton = BuildMenuButton(panel, "LeaveButton", "Leave", new Vector2(120f, -215f), new Vector2(180f, 44f));

            Text shards = SetText(MakeChild(panel, "ShardInfo"), "God Shards: none.", 18, new Color(0.6f, 0.9f, 1f));
            PlaceCentered(shards.gameObject, new Vector2(0f, -295f));
            shards.alignment = TextAnchor.MiddleCenter;
            menu.shardText = shards;

            Button empower = BuildMenuButton(panel, "EmpowerButton", "Empower Shard", new Vector2(0f, -360f));
            empower.gameObject.SetActive(false);
            menu.empowerButton = empower;

            // Fast travel: one button per WorldDatabase bonfire, revealed once discovered.
            Text travelTitle = SetText(MakeChild(panel, "TravelTitle"), "Fast Travel (discovered fires)", 18, new Color(0.95f, 0.75f, 0.4f));
            PlaceCentered(travelTitle.gameObject, new Vector2(0f, -440f));
            travelTitle.alignment = TextAnchor.MiddleCenter;

            float y = -500f;
            foreach (WorldDatabase.BonfireInfo info in WorldDatabase.Bonfires)
            {
                Button travel = BuildMenuButton(panel, "Travel_" + info.id, "Travel", new Vector2(0f, y));
                travel.gameObject.SetActive(false);
                menu.travelEntries.Add(new BonfireMenuUI.TravelEntry { bonfireId = info.id, button = travel });
                y -= 60f;
            }

            return menu;
        }

        // ---------------------------------------------------------------- pause menu

        private static void BuildGameMenu(GameObject hud)
        {
            GameObject menuRoot = new GameObject("GameMenu", typeof(RectTransform));
            menuRoot.transform.SetParent(hud.transform, false);
            FillRect(menuRoot.transform);

            CanvasGroup group = menuRoot.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            GameObject dim = MakeChild(menuRoot, "Dim");
            Image dimImg = dim.AddComponent<Image>();
            dimImg.sprite = whiteSprite;
            dimImg.color = new Color(0f, 0f, 0f, 0.55f);

            GameObject panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(menuRoot.transform, false);
            RectTransform panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(1000f, 740f);
            Image panelImg = panel.AddComponent<Image>();
            panelImg.sprite = whiteSprite;
            panelImg.color = new Color(0.08f, 0.07f, 0.09f, 0.95f);

            GameMenuUI menu = menuRoot.AddComponent<GameMenuUI>();
            menu.root = group;

            Text title = SetText(MakeChild(panel, "Title"), "PAUSED", 30, new Color(0.95f, 0.75f, 0.4f));
            RectTransform titleRect = (RectTransform)title.transform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.offsetMin = new Vector2(0f, -44f);
            titleRect.offsetMax = new Vector2(0f, -10f);
            title.alignment = TextAnchor.UpperCenter;

            // ---- Left column: the menu list, placed by a VerticalLayoutGroup ----
            GameObject menuList = MakeChild(panel, "MenuList");
            RectTransform listRect = (RectTransform)menuList.transform;
            listRect.anchorMin = new Vector2(0f, 0f);
            listRect.anchorMax = new Vector2(0f, 1f);
            listRect.offsetMin = new Vector2(28f, 30f);
            listRect.offsetMax = new Vector2(340f, -60f);
            VerticalLayoutGroup vlg = menuList.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            string[] rowNames = { "Resume", "Equipment", "Inventory", "Map", "Journal", "Settings", "Controls", "Quit" };
            menu.rows = new Button[rowNames.Length];
            menu.rowBackings = new Image[rowNames.Length];
            for (int i = 0; i < rowNames.Length; i++)
            {
                GameObject rowGO = new GameObject("Row_" + rowNames[i], typeof(RectTransform));
                rowGO.transform.SetParent(menuList.transform, false);
                LayoutElement le = rowGO.AddComponent<LayoutElement>();
                le.preferredHeight = 46f;
                RectTransform rowRect = (RectTransform)rowGO.transform;
                rowRect.anchorMin = new Vector2(0f, 1f);
                rowRect.anchorMax = new Vector2(1f, 1f);
                rowRect.pivot = new Vector2(0.5f, 1f);
                rowRect.sizeDelta = new Vector2(0f, 46f);

                Image back = rowGO.AddComponent<Image>();
                back.sprite = whiteSprite;
                back.color = new Color(0.16f, 0.15f, 0.18f);
                Button rowButton = rowGO.AddComponent<Button>();
                rowButton.targetGraphic = back;
                rowButton.transition = Selectable.Transition.None;

                Text rowLabel = SetText(MakeChild(rowGO, "Label"), rowNames[i], 19, new Color(0.92f, 0.92f, 0.92f));
                rowLabel.alignment = TextAnchor.MiddleCenter;

                menu.rows[i] = rowButton;
                menu.rowBackings[i] = back;
            }

            // ---- Right side: one page per menu entry, swapped by ShowPage ----
            GameObject pages = MakeChild(panel, "Pages");
            RectTransform pagesRect = (RectTransform)pages.transform;
            pagesRect.anchorMin = new Vector2(1f, 0f);
            pagesRect.anchorMax = new Vector2(1f, 1f);
            pagesRect.offsetMin = new Vector2(-680f, 30f);
            pagesRect.offsetMax = new Vector2(-30f, -60f);

            // Equipment: god shard roster + equip buttons.
            GameObject equipPanel = MakeChild(pages, "EquipmentPage");
            BuildPageTitle(equipPanel, "EQUIPMENT");
            menu.equipmentText = BuildPanelText(equipPanel, "EquipmentText", "", 19, new Color(0.7f, 0.9f, 1f), new Vector2(0f, 120f));
            equipPanel.SetActive(false);

            string[] gods = { "sea", "fire" };
            float ex = -100f;
            foreach (string godId in gods)
            {
                Button equip = BuildMenuButton(equipPanel, "Equip_" + godId, "Equip", new Vector2(ex, -30f), new Vector2(200f, 44f));
                menu.equipEntries.Add(new GameMenuUI.EquipEntry { godId = godId, button = equip });
                ex += 200f;
            }
            menu.equipmentPanel = equipPanel;

            // Inventory: character stats.
            GameObject invPanel = MakeChild(pages, "InventoryPage");
            BuildPageTitle(invPanel, "INVENTORY");
            menu.inventoryText = BuildPanelText(invPanel, "InventoryText", "", 21, new Color(0.9f, 0.9f, 0.9f), new Vector2(0f, 90f));
            invPanel.SetActive(false);
            menu.inventoryPanel = invPanel;

            // Map: cartography placeholder.
            GameObject mapPanel = MakeChild(pages, "MapPage");
            BuildPageTitle(mapPanel, "MAP");
            menu.mapPanel = mapPanel;
            SetText(MakeChild(mapPanel, "MapText"),
                "A proper chart of Shorehaven, the countryside and the Sea-God Shrine " +
                "headland arrives with the map item system.\n\nFor now, follow the road north from the bonfire.",
                21, new Color(0.9f, 0.9f, 0.9f)).alignment = TextAnchor.MiddleCenter;

            // Journal: lore placeholder.
            GameObject journalPanel = MakeChild(pages, "JournalPage");
            BuildPageTitle(journalPanel, "JOURNAL");
            menu.journalPanel = journalPanel;
            SetText(MakeChild(journalPanel, "JournalText"),
                "The hunt journal - god shards, discovered bonfires and the fables of the dead gods - " +
                "unfolds here as you explore.",
                21, new Color(0.9f, 0.9f, 0.9f)).alignment = TextAnchor.MiddleCenter;

            // Settings: mouse sensitivity.
            GameObject settingsPanel = MakeChild(pages, "SettingsPage");
            BuildPageTitle(settingsPanel, "SETTINGS");
            menu.settingsText = BuildPanelText(settingsPanel, "SettingsText", "", 18, new Color(0.9f, 0.9f, 0.9f), new Vector2(0f, 80f));
            menu.sensitivitySlider = BuildSlider(settingsPanel, "SensitivitySlider", new Vector2(0f, -20f));
            settingsPanel.SetActive(false);
            menu.settingsPanel = settingsPanel;

            // Controls: keyboard + Xbox bindings, the dedicated screen.
            GameObject controlsPanel = MakeChild(pages, "ControlsPage");
            BuildPageTitle(controlsPanel, "CONTROLS");
            Text controlsText = BuildPanelText(controlsPanel, "ControlsText",
                "KEYBOARD & MOUSE\n\n" +
                "WASD / Arrows ...... Move\n" +
                "Left Shift ............ Sprint\n" +
                "Space ................. Jump\n" +
                "Shift + Space ...... Roll (dodge)\n" +
                "Left Mouse ......... Light Attack\n" +
                "Q ....................... Heavy Attack\n" +
                "R ....................... Weapon Skill (god shard)\n" +
                "Right Mouse (hold) Block\n" +
                "E / Left Ctrl ....... Estus Flask\n" +
                "E ....................... Interact\n" +
                "M ....................... Summon / Dismount Steed\n" +
                "C / Middle Mouse . Lock-On\n" +
                "Esc .................... Pause Menu\n\n\n" +
                "XBOX CONTROLLER\n\n" +
                "Left Stick ........... Move\n" +
                "Right Stick .......... Camera\n" +
                "LB ..................... Sprint\n" +
                "A ....................... Jump / Interact\n" +
                "B ....................... Roll / Back\n" +
                "X ....................... Light Attack\n" +
                "Y ....................... Heavy Attack\n" +
                "RB ..................... Weapon Skill\n" +
                "D-Pad Up ............ Estus Flask\n" +
                "L3 ...................... Summon / Dismount Steed\n" +
                "R3 ...................... Lock-On\n" +
                "Menu / Start ........ Pause Menu\n",
                18, new Color(0.85f, 0.85f, 0.85f), new Vector2(0f, 40f));
            controlsText.alignment = TextAnchor.UpperLeft;
            controlsPanel.SetActive(false);
            menu.controlsPanel = controlsPanel;

            // Quit: confirm back to the menu or leave the game.
            GameObject quitPanel = MakeChild(pages, "QuitPage");
            BuildPageTitle(quitPanel, "QUIT GAME");
            menu.quitPanel = quitPanel;
            SetText(MakeChild(quitPanel, "QuitText"),
                "You are about to leave the world. Your progress is lost for now.",
                20, new Color(0.9f, 0.9f, 0.9f)).alignment = TextAnchor.MiddleCenter;
            Button quitReturn = BuildMenuButton(quitPanel, "QuitReturn", "Keep Playing", new Vector2(-140f, -40f), new Vector2(220f, 44f));
            quitReturn.onClick.AddListener(() => menu.ShowPage("inventory"));
            Button quitDesktop = BuildMenuButton(quitPanel, "QuitDesktop", "Quit to Desktop", new Vector2(140f, -40f), new Vector2(220f, 44f));
            quitDesktop.onClick.AddListener(menu.QuitToDesktop);
            quitPanel.SetActive(false);
        }

        private static Text BuildPageTitle(GameObject page, string text)
        {
            Text t = SetText(MakeChild(page, "Title"), text, 26, new Color(0.95f, 0.75f, 0.4f));
            RectTransform rt = (RectTransform)t.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(0f, -36f);
            rt.offsetMax = new Vector2(0f, -8f);
            t.alignment = TextAnchor.UpperCenter;
            return t;
        }

        /// <summary>A minimal horizontal slider (fill rect only; click/drag on the bar works).</summary>
        private static Slider BuildSlider(GameObject parent, string name, Vector2 offset)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(420f, 30f);
            rt.anchoredPosition = offset;

            Image bg = go.AddComponent<Image>();
            bg.sprite = whiteSprite;
            bg.color = new Color(0f, 0f, 0f, 0.7f);

            GameObject fillArea = MakeChild(go, "Fill Area");
            RectTransform faRect = (RectTransform)fillArea.transform;
            faRect.anchorMin = new Vector2(0.02f, 0f);
            faRect.anchorMax = new Vector2(0.98f, 1f);
            faRect.offsetMin = Vector2.zero;
            faRect.offsetMax = Vector2.zero;

            GameObject fill = MakeChild(fillArea, "Fill");
            FillRect(fill.transform);
            Image fillImg = fill.AddComponent<Image>();
            fillImg.sprite = whiteSprite;
            fillImg.color = new Color(0.95f, 0.6f, 0.2f);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;

            Slider slider = go.AddComponent<Slider>();
            slider.fillRect = (RectTransform)fill.transform;
            slider.minValue = 0.2f;
            slider.maxValue = 2.5f;
            slider.value = 1f;
            slider.direction = Slider.Direction.LeftToRight;
            slider.interactable = true;
            return slider;
        }
    }
}