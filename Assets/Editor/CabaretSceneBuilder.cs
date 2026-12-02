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

namespace CabaretClub.Editor
{
    public static class CabaretSceneBuilder
    {
        [MenuItem("CabaretClub/Build Landscape Scene")]
        public static void BuildLandscapeScene()
        {
            // 1. Ensure ClubTierConfig asset exists
            string configPath = "Assets/ClubTierConfig.asset";
            var tierConfig = AssetDatabase.LoadAssetAtPath<ClubTierConfig>(configPath);
            if (tierConfig == null)
            {
                tierConfig = ScriptableObject.CreateInstance<ClubTierConfig>();
                AssetDatabase.CreateAsset(tierConfig, configPath);
                AssetDatabase.SaveAssets();
            }

            // 2. GameManager
            var gmObj = new GameObject("GameManager");
            var gm = gmObj.AddComponent<ClubGameManager>();
            gm.tierConfig = tierConfig;
            gm.progression = gmObj.AddComponent<ClubProgressionManager>();
            gmObj.AddComponent<SpecialTrainingManager>();
            gmObj.AddComponent<AudioSource>();
            gmObj.AddComponent<MusicManager>();

            // 3. EventSystem
            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            // 4. Landscape Canvas (1920x1080)
            var canvasObj = new GameObject("Canvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<GraphicRaycaster>();

            // 5. Top HUD
            var hudObj = CreatePanel(canvasObj.transform, "TopHUD", new Color(0.11f, 0.03f, 0.16f, 0.95f));
            SetAnchors(hudObj, new Vector2(0, 0.88f), new Vector2(1, 1));
            var hud = hudObj.AddComponent<ShiftHudUI>();
            hud.gameManager = gm;
            hud.moneyText = CreateText(hudObj.transform, "MoneyText", "¥0", 36, Color.yellow, new Vector2(0.02f, 0.1f), new Vector2(0.22f, 0.9f));
            hud.shiftTimerText = CreateText(hudObj.transform, "TimerText", "02:00", 28, Color.cyan, new Vector2(0.25f, 0.1f), new Vector2(0.35f, 0.9f));

            // 6. Scrollable 12-Table Floor
            var scrollObj = CreatePanel(canvasObj.transform, "FloorScroll", new Color(0.06f, 0.02f, 0.10f, 1f));
            SetAnchors(scrollObj, new Vector2(0, 0.18f), new Vector2(1, 0.88f));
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

            // Left Wing (Tables 1-6) & Right Wing (Tables 7-12)
            gm.tables = new List<TableController>();
            CreateWingTables(contentObj.transform, "LeftWing", ClubWing.Left, 1, 0f, 0.5f, gm.tables);
            CreateWingTables(contentObj.transform, "RightWing", ClubWing.Right, 7, 0.5f, 1f, gm.tables);

            // 7. Offscreen (!) Thought-Bubble Alerts
            var leftBubble = CreatePanel(canvasObj.transform, "LeftAlertBubble", Color.white);
            SetAnchors(leftBubble, new Vector2(0.01f, 0.48f), new Vector2(0.05f, 0.58f));
            CreateText(leftBubble.transform, "Bang", "!", 40, Color.red, Vector2.zero, Vector2.one);
            floorScroll.leftWingAlertBubble = leftBubble.GetComponent<RectTransform>();

            var rightBubble = CreatePanel(canvasObj.transform, "RightAlertBubble", Color.white);
            SetAnchors(rightBubble, new Vector2(0.95f, 0.48f), new Vector2(0.99f, 0.58f));
            CreateText(rightBubble.transform, "Bang", "!", 40, Color.red, Vector2.zero, Vector2.one);
            floorScroll.rightWingAlertBubble = rightBubble.GetComponent<RectTransform>();

            // 8. Bottom Hostess Bench
            var benchObj = CreatePanel(canvasObj.transform, "HostessBench", new Color(0.11f, 0.03f, 0.16f, 0.95f));
            SetAnchors(benchObj, new Vector2(0, 0), new Vector2(1, 0.18f));
            var bench = benchObj.AddComponent<HostessBenchUI>();
            bench.gameManager = gm;

            Selection.activeGameObject = gmObj;
            Debug.Log("[CabaretClub] Landscape Scene built! Press Play to test.");
        }

        private static void CreateWingTables(Transform parent, string name, ClubWing wing, int startNum, float minX, float maxX, List<TableController> list)
        {
            var wingObj = new GameObject(name);
            wingObj.transform.SetParent(parent, false);
            SetAnchors(wingObj, new Vector2(minX, 0), new Vector2(maxX, 1));
            var grid = wingObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(520, 300);
            grid.spacing = new Vector2(30, 30);
            grid.padding = new RectOffset(60, 60, 30, 30);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            for (int i = 0; i < 6; i++)
            {
                var tObj = CreatePanel(wingObj.transform, $"Table_{startNum + i}", new Color(0.17f, 0.06f, 0.24f, 1f));
                var tc = tObj.AddComponent<TableController>();
                tc.tableNumber = startNum + i;
                tc.wing = wing;
                var tui = tObj.AddComponent<TableUI>();
                tui.statusLabel = CreateText(tObj.transform, "Label", $"Table {tc.tableNumber}", 24, Color.white, new Vector2(0.05f, 0.2f), new Vector2(0.95f, 0.9f));
                list.Add(tc);
            }
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            var img = obj.AddComponent<Image>();
            img.color = color;
            return obj;
        }

        private static TMP_Text CreateText(Transform parent, string name, string text, float size, Color color, Vector2 min, Vector2 max)
        {
            var obj = new GameObject(name);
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
            var rt = obj.GetComponent<RectTransform>() ?? obj.AddComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
#endif
