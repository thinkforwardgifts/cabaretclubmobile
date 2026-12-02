#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;
using CabaretClub.Audio;
using CabaretClub.Monetization;
using CabaretClub.UI;
using CabaretClub.Hostesses;
using CabaretClub.Customization;

namespace CabaretClub.Editor
{
    public static class CabaretSceneBuilder
    {
        [MenuItem("CabaretClub/Build Landscape Scene")]
        public static void BuildLandscapeScene()
        {
            // Clean up previous generated objects so re-running is safe
            var oldGm = GameObject.Find("GameManager");
            if (oldGm != null) Object.DestroyImmediate(oldGm);
            var oldCanvas = GameObject.Find("Canvas");
            if (oldCanvas != null) Object.DestroyImmediate(oldCanvas);

            string configPath = "Assets/ClubTierConfig.asset";
            var tierConfig = AssetDatabase.LoadAssetAtPath<ClubTierConfig>(configPath);
            if (tierConfig == null)
            {
                tierConfig = ScriptableObject.CreateInstance<ClubTierConfig>();
                AssetDatabase.CreateAsset(tierConfig, configPath);
                AssetDatabase.SaveAssets();
            }

            // 1. GameManager & All Subsystems
            var gmObj = new GameObject("GameManager");
            var gm = gmObj.AddComponent<ClubGameManager>();
            gm.tierConfig = tierConfig;
            var prog = gmObj.AddComponent<ClubProgressionManager>();
            gm.progression = prog;
            gmObj.AddComponent<SpecialTrainingManager>();
            gmObj.AddComponent<DressUpController>();
            gmObj.AddComponent<AudioSource>();
            gmObj.AddComponent<MusicManager>();
            gmObj.AddComponent<HostessVoiceManager>();
            var ads = gmObj.AddComponent<AdAndIapManager>();
            ads.tierConfig = tierConfig;
            ads.progression = prog;

            // 2. EventSystem
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            // 3. Landscape Canvas (1920x1080)
            var canvasObj = new GameObject("Canvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<GraphicRaycaster>();

            // 4. Top HUD (Money, Timer Slider, Fever Slider + Button, Start Shift)
            var hudObj = CreatePanel(canvasObj.transform, "TopHUD", new Color(0.11f, 0.03f, 0.16f, 0.96f));
            SetAnchors(hudObj, new Vector2(0, 0.88f), new Vector2(1, 1));
            var hud = hudObj.AddComponent<ShiftHudUI>();
            hud.gameManager = gm;
            hud.moneyText = CreateText(hudObj.transform, "MoneyText", "¥0", 38, new Color(1f, 0.84f, 0f), new Vector2(0.02f, 0.1f), new Vector2(0.18f, 0.9f));

            hud.shiftTimerText = CreateText(hudObj.transform, "TimerText", "02:00", 24, Color.cyan, new Vector2(0.19f, 0.5f), new Vector2(0.32f, 0.95f));
            hud.shiftTimerBar = CreateSlider(hudObj.transform, "TimerBar", Color.cyan, new Vector2(0.19f, 0.15f), new Vector2(0.32f, 0.45f));

            hud.feverBar = CreateSlider(hudObj.transform, "FeverBar", new Color(1f, 0.18f, 0.58f), new Vector2(0.34f, 0.15f), new Vector2(0.50f, 0.55f));
            hud.feverButton = CreateButton(hudObj.transform, "FeverBtn", "FEVER!", new Color(1f, 0.72f, 0f), new Vector2(0.51f, 0.15f), new Vector2(0.61f, 0.85f));
            var feverBanner = CreatePanel(hudObj.transform, "FeverBanner", new Color(1f, 0.18f, 0.58f, 0.9f));
            SetAnchors(feverBanner, new Vector2(0.34f, 0.6f), new Vector2(0.50f, 0.92f));
            CreateText(feverBanner.transform, "Txt", "FEVER ACTIVE!", 18, Color.white, Vector2.zero, Vector2.one);
            feverBanner.SetActive(false);
            hud.feverActiveBanner = feverBanner;

            var startBtn = CreateButton(hudObj.transform, "StartShiftBtn", "Start Shift", new Color(0.9f, 0.15f, 0.5f), new Vector2(0.76f, 0.15f), new Vector2(0.88f, 0.85f));
            startBtn.onClick.AddListener(gm.StartShift);

            // Pause Menu & Pause Button
            var pausePanel = CreatePanel(canvasObj.transform, "PauseMenu", new Color(0.08f, 0.02f, 0.14f, 0.96f));
            SetAnchors(pausePanel, new Vector2(0.35f, 0.22f), new Vector2(0.65f, 0.78f));
            var pauseUI = pausePanel.AddComponent<PauseMenuUI>();
            pauseUI.panelRoot = pausePanel;
            pauseUI.gameManager = gm;
            pauseUI.musicManager = gmObj.GetComponent<MusicManager>();
            CreateText(pausePanel.transform, "Title", "PAUSED", 34, new Color(1f, 0.84f, 0f), new Vector2(0.1f, 0.80f), new Vector2(0.9f, 0.96f));
            pauseUI.resumeButton = CreateButton(pausePanel.transform, "Resume", "Resume Shift", new Color(0.9f, 0.15f, 0.5f), new Vector2(0.15f, 0.62f), new Vector2(0.85f, 0.76f));
            pauseUI.nextTrackButton = CreateButton(pausePanel.transform, "NextTrack", "Next Music Track", new Color(0.32f, 0.12f, 0.45f), new Vector2(0.15f, 0.45f), new Vector2(0.85f, 0.59f));
            pauseUI.volumeSlider = CreateSlider(pausePanel.transform, "Volume", Color.cyan, new Vector2(0.15f, 0.34f), new Vector2(0.85f, 0.41f));
            pauseUI.restartButton = CreateButton(pausePanel.transform, "Restart", "Restart Shift", new Color(0.85f, 0.60f, 0f), new Vector2(0.15f, 0.18f), new Vector2(0.85f, 0.31f));
            pauseUI.quitShiftButton = CreateButton(pausePanel.transform, "Quit", "End Shift Early", new Color(0.45f, 0.08f, 0.18f), new Vector2(0.15f, 0.03f), new Vector2(0.85f, 0.15f));
            pausePanel.SetActive(false);

            var pauseBtn = CreateButton(hudObj.transform, "PauseBtn", "Pause", new Color(0.32f, 0.12f, 0.45f), new Vector2(0.89f, 0.15f), new Vector2(0.98f, 0.85f));
            pauseBtn.onClick.AddListener(pauseUI.TogglePause);

            // 5. Scrollable 12-Table Floor
            var scrollObj = CreatePanel(canvasObj.transform, "FloorScroll", new Color(0.06f, 0.02f, 0.10f, 1f));
            SetAnchors(scrollObj, new Vector2(0, 0.20f), new Vector2(1, 0.88f));
            var scrollRect = scrollObj.AddComponent<ScrollRect>();
            scrollRect.vertical = false;
            scrollRect.horizontal = true;
            scrollObj.AddComponent<RectMask2D>();

            var contentObj = new GameObject("Content");
            contentObj.transform.SetParent(scrollObj.transform, false);
            var contentRect = contentObj.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 0);
            contentRect.anchorMax = new Vector2(2, 1);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;
            scrollRect.content = contentRect;

            var floorScroll = scrollObj.AddComponent<FloorScrollController>();
            floorScroll.tierConfig = tierConfig;
            floorScroll.floorScrollRect = scrollRect;
            gm.floorScrollController = floorScroll;

            // 6. Hand-Signal 6-Button Popup (created before tables so tables can open it)
            var signalPopupObj = CreatePanel(canvasObj.transform, "HandSignalPopup", new Color(0.12f, 0.03f, 0.20f, 0.96f));
            SetAnchors(signalPopupObj, new Vector2(0.30f, 0.26f), new Vector2(0.70f, 0.78f));
            var signalPopup = signalPopupObj.AddComponent<HandSignalPopupUI>();
            signalPopup.panelRoot = signalPopupObj;
            CreateText(signalPopupObj.transform, "Header", "Table Request!", 30, new Color(1f, 0.84f, 0f), new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.96f));
            signalPopup.guestGlassBtn = CreateButton(signalPopupObj.transform, "GuestGlass", "Guest Glass", new Color(0.32f, 0.12f, 0.45f), new Vector2(0.05f, 0.45f), new Vector2(0.34f, 0.74f));
            signalPopup.ladysGlassBtn = CreateButton(signalPopupObj.transform, "LadysGlass", "Lady's Glass", new Color(0.32f, 0.12f, 0.45f), new Vector2(0.36f, 0.45f), new Vector2(0.65f, 0.74f));
            signalPopup.iceBtn        = CreateButton(signalPopupObj.transform, "Ice",        "Ice",          new Color(0.32f, 0.12f, 0.45f), new Vector2(0.67f, 0.45f), new Vector2(0.95f, 0.74f));
            signalPopup.ashtrayBtn    = CreateButton(signalPopupObj.transform, "Ashtray",    "Ashtray",      new Color(0.32f, 0.12f, 0.45f), new Vector2(0.05f, 0.10f), new Vector2(0.34f, 0.39f));
            signalPopup.menuBtn       = CreateButton(signalPopupObj.transform, "Menu",       "Menu",         new Color(0.32f, 0.12f, 0.45f), new Vector2(0.36f, 0.10f), new Vector2(0.65f, 0.39f));
            signalPopup.towelBtn      = CreateButton(signalPopupObj.transform, "Towel",      "Towel",        new Color(0.32f, 0.12f, 0.45f), new Vector2(0.67f, 0.10f), new Vector2(0.95f, 0.39f));
            signalPopupObj.SetActive(false);

            // 7. Bottom Hostess Bench (8 Cards with Portraits + Stamina + Drag-and-Drop)
            var benchObj = CreatePanel(canvasObj.transform, "HostessBench", new Color(0.11f, 0.03f, 0.16f, 0.96f));
            SetAnchors(benchObj, new Vector2(0, 0), new Vector2(1, 0.20f));
            var bench = benchObj.AddComponent<HostessBenchUI>();
            bench.gameManager = gm;
            bench.benchSlots = new List<HostessBenchSlot>();

            var benchGrid = benchObj.AddComponent<HorizontalLayoutGroup>();
            benchGrid.spacing = 14;
            benchGrid.padding = new RectOffset(20, 20, 12, 12);
            benchGrid.childForceExpandWidth = true;
            benchGrid.childForceExpandHeight = true;

            string[] portraitIds = { "h1", "h3", "h5", "h2", "h6", "h4", "h7", "h8" };
            for (int i = 0; i < 8; i++)
            {
                var cardObj = CreatePanel(benchObj.transform, $"BenchCard_{i + 1}", new Color(0.20f, 0.07f, 0.30f, 1f));
                var btn = cardObj.AddComponent<Button>();

                // Portrait Image
                var portObj = new GameObject("Portrait");
                portObj.transform.SetParent(cardObj.transform, false);
                SetAnchors(portObj, new Vector2(0.06f, 0.28f), new Vector2(0.38f, 0.92f));
                var portImg = portObj.AddComponent<Image>();
                portImg.preserveAspect = true;
                var sprite = Resources.Load<Sprite>($"Portraits/{portraitIds[i]}");
                if (sprite != null) portImg.sprite = sprite;

                var nameTxt = CreateText(cardObj.transform, "Name", $"Hostess {i + 1}", 20, Color.white, new Vector2(0.40f, 0.45f), new Vector2(0.95f, 0.92f));
                var stamBar = CreateSlider(cardObj.transform, "Stamina", Color.green, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.22f));
                var hl = CreatePanel(cardObj.transform, "SelectedHighlight", new Color(0f, 0.94f, 1f, 0.25f));
                SetAnchors(hl, Vector2.zero, Vector2.one);
                hl.SetActive(false);

                var drag = cardObj.AddComponent<HostessDragHandler>();
                drag.benchUI = bench;

                bench.benchSlots.Add(new HostessBenchSlot
                {
                    selectButton = btn,
                    nameText = nameTxt,
                    staminaBar = stamBar,
                    selectedHighlight = hl
                });
            }

            // 8. Left & Right Wings (Tables 1-12)
            gm.tables = new List<TableController>();
            CreateWingTables(contentObj.transform, "LeftWing", ClubWing.Left, 1, 0f, 0.5f, gm.tables, bench, signalPopup);
            CreateWingTables(contentObj.transform, "RightWing", ClubWing.Right, 7, 0.5f, 1f, gm.tables, bench, signalPopup);

            // 9. Offscreen (!) Thought-Bubble Alerts
            var leftBubble = CreatePanel(canvasObj.transform, "LeftAlertBubble", Color.white);
            SetAnchors(leftBubble, new Vector2(0.01f, 0.48f), new Vector2(0.05f, 0.58f));
            CreateText(leftBubble.transform, "Bang", "!", 40, Color.red, Vector2.zero, Vector2.one);
            floorScroll.leftWingAlertBubble = leftBubble.GetComponent<RectTransform>();

            var rightBubble = CreatePanel(canvasObj.transform, "RightAlertBubble", Color.white);
            SetAnchors(rightBubble, new Vector2(0.95f, 0.48f), new Vector2(0.99f, 0.58f));
            CreateText(rightBubble.transform, "Bang", "!", 40, Color.red, Vector2.zero, Vector2.one);
            floorScroll.rightWingAlertBubble = rightBubble.GetComponent<RectTransform>();

            // 10. First-Shift Tutorial Banner
            var tutObj = CreatePanel(canvasObj.transform, "FirstShiftTutorial", new Color(0.9f, 0.15f, 0.5f, 0.92f));
            SetAnchors(tutObj, new Vector2(0.25f, 0.81f), new Vector2(0.75f, 0.87f));
            var tut = tutObj.AddComponent<FirstShiftTutorial>();
            tut.tutorialBanner = tutObj;
            tut.instructionText = CreateText(tutObj.transform, "TutText", "Step 1: Tap or drag a Hostess!", 22, Color.white, Vector2.zero, Vector2.one);

            Selection.activeGameObject = gmObj;
            Debug.Log("[CabaretClub] Full Landscape Scene (Bench Cards, Hand-Signal Popup, 12 Tables, HUD, Tutorial) built!");
        }

        private static void CreateWingTables(Transform parent, string name, ClubWing wing, int startNum, float minX, float maxX, List<TableController> list, HostessBenchUI bench, HandSignalPopupUI signalPopup)
        {
            var wingObj = new GameObject(name);
            wingObj.transform.SetParent(parent, false);
            SetAnchors(wingObj, new Vector2(minX, 0), new Vector2(maxX, 1));
            var grid = wingObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(520, 290);
            grid.spacing = new Vector2(30, 26);
            grid.padding = new RectOffset(70, 70, 24, 24);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            for (int i = 0; i < 6; i++)
            {
                var tObj = CreatePanel(wingObj.transform, $"Table_{startNum + i}", new Color(0.17f, 0.06f, 0.24f, 1f));
                var tBtn = tObj.AddComponent<Button>();
                var tc = tObj.AddComponent<TableController>();
                tc.tableNumber = startNum + i;
                tc.wing = wing;

                tBtn.onClick.AddListener(() =>
                {
                    if (tc.currentState == TableState.NeedsAttention)
                        signalPopup.OpenForTable(tc);
                    else
                        bench.OnTableTapped(tc);
                });

                var tui = tObj.AddComponent<TableUI>();
                tui.statusLabel = CreateText(tObj.transform, "Label", $"Table {tc.tableNumber}", 24, Color.white, new Vector2(0.05f, 0.35f), new Vector2(0.95f, 0.90f));
                tui.moodBar = CreateSlider(tObj.transform, "MoodBar", Color.green, new Vector2(0.06f, 0.16f), new Vector2(0.94f, 0.26f));
                tui.sessionProgressBar = CreateSlider(tObj.transform, "SessionBar", Color.cyan, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.13f));
                tui.floatingCashText = CreateText(tObj.transform, "FloatingCash", "+¥0", 30, new Color(1f, 0.85f, 0.2f), new Vector2(0.1f, 0.4f), new Vector2(0.9f, 0.8f));

                var badge = CreatePanel(tObj.transform, "UrgentBadge", Color.red);
                SetAnchors(badge, new Vector2(0.86f, 0.80f), new Vector2(0.96f, 0.95f));
                CreateText(badge.transform, "Bang", "!", 22, Color.white, Vector2.zero, Vector2.one);
                tui.urgentBadge = badge;

                list.Add(tc);
            }
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var img = obj.AddComponent<Image>();
            img.color = color;
            return obj;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color bg, Vector2 min, Vector2 max)
        {
            var obj = CreatePanel(parent, name, bg);
            SetAnchors(obj, min, max);
            var btn = obj.AddComponent<Button>();
            CreateText(obj.transform, "Label", label, 20, Color.white, Vector2.zero, Vector2.one);
            return btn;
        }

        private static Slider CreateSlider(Transform parent, string name, Color fillColor, Vector2 min, Vector2 max)
        {
            var obj = CreatePanel(parent, name, new Color(0.05f, 0.02f, 0.08f, 1f));
            SetAnchors(obj, min, max);
            var slider = obj.AddComponent<Slider>();
            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(obj.transform, false);
            SetAnchors(fillArea, Vector2.zero, Vector2.one);
            var fill = CreatePanel(fillArea.transform, "Fill", fillColor);
            SetAnchors(fill, Vector2.zero, Vector2.one);
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.value = 1f;
            return slider;
        }

        private static TMP_Text CreateText(Transform parent, string name, string text, float size, Color color, Vector2 min, Vector2 max)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            SetAnchors(obj, min, max);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            return tmp;
        }

        private static void SetAnchors(GameObject obj, Vector2 min, Vector2 max)
        {
            if (!obj.TryGetComponent<RectTransform>(out var rt))
                rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
#endif
