using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// Bottom-right Bar Drink Tray supporting Drag-to-Booth and Tap-Drink -> Tap-Booth service.
    /// Docks cleanly at (0.675..0.985, 0.02..0.22) clear of HostessBenchUI and top ShiftHudUI.
    /// </summary>
    public class BarDrinkTrayUI : MonoBehaviour
    {
        public static BarDrinkTrayUI Instance { get; private set; }
        public static bool IsDraggingDrink { get; private set; }
        public static string ArmedDrinkItemId { get; private set; }

        private struct DrinkVisualSpec
        {
            public string shortLabel;
            public Color badgeColor;
        }

        private static readonly Dictionary<string, DrinkVisualSpec> VisualSpecs = new Dictionary<string, DrinkVisualSpec>
        {
            { "sake",      new DrinkVisualSpec { shortLabel = "SAKE",  badgeColor = new Color(0.28f, 0.72f, 0.96f, 1f) } },
            { "wine",      new DrinkVisualSpec { shortLabel = "WINE",  badgeColor = new Color(0.76f, 0.20f, 0.40f, 1f) } },
            { "tequila",   new DrinkVisualSpec { shortLabel = "TEQ",   badgeColor = new Color(0.95f, 0.72f, 0.18f, 1f) } },
            { "champagne", new DrinkVisualSpec { shortLabel = "CHAMP", badgeColor = new Color(0.98f, 0.85f, 0.35f, 1f) } },
            { "clove",     new DrinkVisualSpec { shortLabel = "CLOVE", badgeColor = new Color(0.70f, 0.42f, 0.25f, 1f) } },
            { "cuban",     new DrinkVisualSpec { shortLabel = "CUBAN", badgeColor = new Color(0.82f, 0.28f, 0.22f, 1f) } },
        };

        private class TraySlot
        {
            public string itemId;
            public GameObject root;
            public Image bg;
            public Image armRing;
            public TMP_Text labelTxt;
            public TMP_Text stockTxt;
            public CanvasGroup group;
        }

        private readonly List<TraySlot> slots = new List<TraySlot>();
        private TMP_Text streakTxt;
        private GameObject restockAlertBadge;
        private GameObject ghostObj;
        private Image ghostBg;
        private TMP_Text ghostTxt;
        private string draggingItemId;
        private int activePointerId = int.MinValue;
        private ClubGameManager cachedGm;
        private Canvas rootCanvas;
        private float refreshTimer;

        public static void GetVisualSpec(string itemId, out string shortLabel, out Color badgeColor)
        {
            if (!string.IsNullOrEmpty(itemId) && VisualSpecs.TryGetValue(itemId, out var spec))
            {
                shortLabel = spec.shortLabel;
                badgeColor = spec.badgeColor;
                return;
            }
            shortLabel = string.IsNullOrEmpty(itemId) ? "BAR" : itemId.ToUpperInvariant();
            if (shortLabel.Length > 5) shortLabel = shortLabel.Substring(0, 5);
            badgeColor = new Color(0.85f, 0.65f, 0.28f, 1f);
        }

        public static BarDrinkTrayUI EnsureMounted(Transform canvasTransform)
        {
            if (Instance != null) return Instance;
            if (canvasTransform == null) return null;

            var root = new GameObject("BarDrinkTrayUI", typeof(RectTransform));
            root.transform.SetParent(canvasTransform, false);
            var rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.675f, 0.02f);
            rt.anchorMax = new Vector2(0.985f, 0.22f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bg = root.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.02f, 0.08f, 0.88f);
            bg.raycastTarget = true;

            var tray = root.AddComponent<BarDrinkTrayUI>();
            tray.rootCanvas = canvasTransform.GetComponentInParent<Canvas>();
            tray.BuildLayout();
            return tray;
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            cachedGm = ClubSceneServices.Get<ClubGameManager>();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                IsDraggingDrink = false;
                ArmedDrinkItemId = null;
            }
        }

        private void BuildLayout()
        {
            // Top strip: "BAR TRAY" + Streak badge + Restock alert
            var hdr = new GameObject("Header", typeof(RectTransform));
            hdr.transform.SetParent(transform, false);
            var hrt = hdr.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.02f, 0.72f);
            hrt.anchorMax = new Vector2(0.98f, 0.96f);
            hrt.offsetMin = Vector2.zero; hrt.offsetMax = Vector2.zero;

            var titleGo = new GameObject("Title", typeof(RectTransform));
            titleGo.transform.SetParent(hdr.transform, false);
            var trt = titleGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0f); trt.anchorMax = new Vector2(0.55f, 1f);
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var tTmp = titleGo.AddComponent<TextMeshProUGUI>();
            tTmp.text = "BAR SERVICE";
            tTmp.fontSize = 13f;
            tTmp.fontStyle = FontStyles.Bold;
            tTmp.color = new Color(1f, 0.86f, 0.48f, 1f);
            tTmp.alignment = TextAlignmentOptions.MidlineLeft;
            tTmp.raycastTarget = false;

            var stkGo = new GameObject("StreakTxt", typeof(RectTransform));
            stkGo.transform.SetParent(hdr.transform, false);
            var srt = stkGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.55f, 0f); srt.anchorMax = new Vector2(1f, 1f);
            srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
            streakTxt = stkGo.AddComponent<TextMeshProUGUI>();
            streakTxt.text = "";
            streakTxt.fontSize = 13f;
            streakTxt.fontStyle = FontStyles.Bold;
            streakTxt.color = new Color(0.40f, 1f, 0.65f, 1f);
            streakTxt.alignment = TextAlignmentOptions.MidlineRight;
            streakTxt.raycastTarget = false;

            // Row container for up to 6 unlocked bar items
            var row = new GameObject("SlotsRow", typeof(RectTransform));
            row.transform.SetParent(transform, false);
            var rrt = row.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.02f, 0.06f);
            rrt.anchorMax = new Vector2(0.98f, 0.70f);
            rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;

            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            // Restock banner overlay when all stock == 0
            restockAlertBadge = new GameObject("RestockAlert", typeof(RectTransform));
            restockAlertBadge.transform.SetParent(transform, false);
            var rart = restockAlertBadge.GetComponent<RectTransform>();
            rart.anchorMin = new Vector2(0.18f, 0.15f);
            rart.anchorMax = new Vector2(0.82f, 0.62f);
            rart.offsetMin = Vector2.zero; rart.offsetMax = Vector2.zero;
            var raImg = restockAlertBadge.AddComponent<Image>();
            raImg.color = new Color(0.75f, 0.14f, 0.22f, 0.94f);
            var raBtn = restockAlertBadge.AddComponent<Button>();
            raBtn.targetGraphic = raImg;
            raBtn.onClick.AddListener(() => OpenRestockPopup(null));

            var raTxtGo = new GameObject("Txt", typeof(RectTransform));
            raTxtGo.transform.SetParent(restockAlertBadge.transform, false);
            var ratrt = raTxtGo.GetComponent<RectTransform>();
            ratrt.anchorMin = Vector2.zero; ratrt.anchorMax = Vector2.one;
            ratrt.offsetMin = Vector2.zero; ratrt.offsetMax = Vector2.zero;
            var raTmp = raTxtGo.AddComponent<TextMeshProUGUI>();
            raTmp.text = "RESTOCK BAR";
            raTmp.fontSize = 14f;
            raTmp.fontStyle = FontStyles.Bold;
            raTmp.color = Color.white;
            raTmp.alignment = TextAlignmentOptions.Center;
            raTmp.raycastTarget = false;
            restockAlertBadge.SetActive(false);

            RebuildSlots(row.transform);
            BuildGhost();
        }

        private void RebuildSlots(Transform rowParent)
        {
            foreach (var s in slots)
                if (s.root != null) Destroy(s.root);
            slots.Clear();

            var gm = cachedGm != null ? cachedGm : ClubSceneServices.Get<ClubGameManager>();
            if (gm == null || gm.progression == null || gm.progression.inventory == null) return;

            foreach (var item in gm.progression.inventory)
            {
                if (item == null || !item.unlocked) continue;
                GetVisualSpec(item.id, out string lbl, out Color col);

                var slotGo = new GameObject($"BarSlot_{item.id}", typeof(RectTransform));
                slotGo.transform.SetParent(rowParent, false);
                var bg = slotGo.AddComponent<Image>();
                bg.color = new Color(col.r * 0.35f, col.g * 0.35f, col.b * 0.35f, 0.95f);
                var cg = slotGo.AddComponent<CanvasGroup>();

                var ringGo = new GameObject("ArmRing", typeof(RectTransform));
                ringGo.transform.SetParent(slotGo.transform, false);
                var rrt = ringGo.GetComponent<RectTransform>();
                rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
                rrt.offsetMin = new Vector2(-2f, -2f); rrt.offsetMax = new Vector2(2f, 2f);
                var ringImg = ringGo.AddComponent<Image>();
                ringImg.color = new Color(1f, 0.88f, 0.30f, 0.95f);
                ringImg.raycastTarget = false;
                ringGo.SetActive(false);

                var lblGo = new GameObject("Label", typeof(RectTransform));
                lblGo.transform.SetParent(slotGo.transform, false);
                var lrt = lblGo.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0.05f, 0.42f); lrt.anchorMax = new Vector2(0.95f, 0.94f);
                lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
                var lTmp = lblGo.AddComponent<TextMeshProUGUI>();
                lTmp.text = lbl;
                lTmp.fontSize = 12f;
                lTmp.fontStyle = FontStyles.Bold;
                lTmp.color = Color.Lerp(col, Color.white, 0.45f);
                lTmp.alignment = TextAlignmentOptions.Center;
                lTmp.raycastTarget = false;

                var stkGo = new GameObject("Stock", typeof(RectTransform));
                stkGo.transform.SetParent(slotGo.transform, false);
                var srt = stkGo.GetComponent<RectTransform>();
                srt.anchorMin = new Vector2(0.05f, 0.04f); srt.anchorMax = new Vector2(0.95f, 0.44f);
                srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
                var sTmp = stkGo.AddComponent<TextMeshProUGUI>();
                sTmp.fontSize = 13f;
                sTmp.fontStyle = FontStyles.Bold;
                sTmp.alignment = TextAlignmentOptions.Center;
                sTmp.raycastTarget = false;

                var handler = slotGo.AddComponent<DrinkSlotInput>();
                handler.Init(this, item.id);

                slots.Add(new TraySlot
                {
                    itemId = item.id,
                    root = slotGo,
                    bg = bg,
                    armRing = ringImg,
                    labelTxt = lTmp,
                    stockTxt = sTmp,
                    group = cg
                });
            }
        }

        private void BuildGhost()
        {
            if (rootCanvas == null) rootCanvas = GetComponentInParent<Canvas>();
            if (rootCanvas == null) return;

            ghostObj = new GameObject("DrinkDragGhost", typeof(RectTransform));
            ghostObj.transform.SetParent(rootCanvas.transform, false);
            var grt = ghostObj.GetComponent<RectTransform>();
            grt.sizeDelta = new Vector2(72f, 72f);
            ghostBg = ghostObj.AddComponent<Image>();
            ghostBg.raycastTarget = false;

            var txtGo = new GameObject("Txt", typeof(RectTransform));
            txtGo.transform.SetParent(ghostObj.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            ghostTxt = txtGo.AddComponent<TextMeshProUGUI>();
            ghostTxt.fontSize = 15f;
            ghostTxt.fontStyle = FontStyles.Bold;
            ghostTxt.color = Color.white;
            ghostTxt.alignment = TextAlignmentOptions.Center;
            ghostTxt.raycastTarget = false;

            ghostObj.SetActive(false);
        }

        private void Update()
        {
            if (cachedGm == null) cachedGm = ClubSceneServices.Get<ClubGameManager>();
            bool show = cachedGm != null && cachedGm.isShiftRunning && !cachedGm.isClosingShift && !SpecialTrainingCinemaPlayer.IsPlaying;
            if (slots.Count == 0 && show)
            {
                var row = transform.Find("SlotsRow");
                if (row != null) RebuildSlots(row);
            }

            if (IsDraggingDrink && (MidShiftRestockPopupUI.IsOpen || SpecialTrainingCinemaPlayer.IsPlaying || !show))
                CancelActiveDrag();

            refreshTimer -= Time.deltaTime;
            if (refreshTimer <= 0f)
            {
                refreshTimer = 0.15f;
                RefreshSlotVisuals();
            }
        }

        private void RefreshSlotVisuals()
        {
            if (cachedGm == null) return;
            int totalStock = 0;
            foreach (var s in slots)
            {
                var item = cachedGm.FindBarItem(s.itemId);
                int stk = item != null ? item.stock : 0;
                totalStock += Mathf.Max(0, stk);
                if (stk <= 0)
                {
                    s.stockTxt.text = "OUT";
                    s.stockTxt.color = new Color(1f, 0.42f, 0.45f, 1f);
                    s.group.alpha = 0.45f;
                }
                else
                {
                    s.stockTxt.text = $"x{stk}";
                    s.stockTxt.color = stk == 1 ? new Color(1f, 0.80f, 0.25f, 1f) : Color.white;
                    s.group.alpha = 1f;
                }
                if (s.armRing != null)
                    s.armRing.gameObject.SetActive(ArmedDrinkItemId == s.itemId && stk > 0);
            }

            if (restockAlertBadge != null)
                restockAlertBadge.SetActive(totalStock == 0 && slots.Count > 0);

            if (streakTxt != null)
            {
                int streak = cachedGm.GetDrinkServeStreak();
                streakTxt.text = streak > 0 ? $"x{cachedGm.GetDrinkStreakMultiplier():0.##} ({streak})" : "";
            }
        }

        private static void OpenRestockPopup(string itemId)
        {
            var gm = ClubSceneServices.Get<ClubGameManager>();
            var item = !string.IsNullOrEmpty(itemId) ? gm?.FindBarItem(itemId) : null;
            if (item == null && gm?.progression?.inventory != null)
                item = gm.progression.inventory.Find(i => i != null && i.unlocked && i.stock <= 0);
            if (item != null && gm != null && gm.progression != null)
                MidShiftRestockPopupUI.Open(gm.progression, item, () => Instance?.RefreshSlotVisuals());
        }

        public void OnSlotClicked(string itemId)
        {
            var item = cachedGm?.FindBarItem(itemId);
            if (item == null || item.stock <= 0)
            {
                ArmedDrinkItemId = null;
                OpenRestockPopup(itemId);
                return;
            }
            ArmedDrinkItemId = (ArmedDrinkItemId == itemId) ? null : itemId;
            if (!string.IsNullOrEmpty(ArmedDrinkItemId))
                CabaretClub.Audio.ClubAudioEvents.Instance?.PlayDrinkPickup();
            CabaretHaptics.LightTap();
            RefreshSlotVisuals();
        }

        public void BeginSlotDrag(string itemId, PointerEventData eventData)
        {
            if (IsDraggingDrink || activePointerId != int.MinValue) return;
            var item = cachedGm?.FindBarItem(itemId);
            if (item == null || item.stock <= 0) return;

            activePointerId = eventData.pointerId;
            draggingItemId = itemId;
            IsDraggingDrink = true;
            ArmedDrinkItemId = null;

            if (ghostObj != null)
            {
                GetVisualSpec(itemId, out string lbl, out Color col);
                ghostBg.color = new Color(col.r, col.g, col.b, 0.92f);
                ghostTxt.text = lbl;
                ghostObj.transform.localScale = Vector3.one * 1.15f;
                ghostObj.transform.position = eventData.position;
                ghostObj.SetActive(true);
            }
            CabaretClub.Audio.ClubAudioEvents.Instance?.PlayDrinkPickup();
            CabaretHaptics.LightTap();
        }

        public void UpdateSlotDrag(PointerEventData eventData)
        {
            if (!IsDraggingDrink || eventData.pointerId != activePointerId) return;
            if (ghostObj != null)
                ghostObj.transform.position = eventData.position;

            // 8-table horizontal edge auto-pan when holding a dragged drink near screen edges
            if (cachedGm != null && cachedGm.GetActiveTableCountForRegion() >= 8)
            {
                float normX = Screen.width > 0 ? eventData.position.x / Screen.width : 0.5f;
                if (normX < 0.06f || normX > 0.94f)
                {
                    var cam = Camera.main != null ? Camera.main.GetComponent<Club3DCameraController>() : null;
                    if (cam != null)
                        cam.transform.position += Vector3.right * ((normX > 0.94f ? 1f : -1f) * 8f * Time.unscaledDeltaTime);
                }
            }
        }

        public void EndSlotDrag(PointerEventData eventData)
        {
            if (!IsDraggingDrink || eventData.pointerId != activePointerId) return;
            string itemId = draggingItemId;
            CancelActiveDrag();

            var target = ResolveBestDropTable(eventData.position, itemId);
            if (target != null)
                ExecuteServe(target, itemId);
        }

        public void CancelActiveDrag()
        {
            IsDraggingDrink = false;
            draggingItemId = null;
            activePointerId = int.MinValue;
            if (ghostObj != null) ghostObj.SetActive(false);
        }

        public static bool CompleteDropOnTable(TableController table)
        {
            if (Instance == null || !IsDraggingDrink || string.IsNullOrEmpty(Instance.draggingItemId)) return false;
            string itemId = Instance.draggingItemId;
            Instance.CancelActiveDrag();
            return ExecuteServe(table, itemId);
        }

        public static bool TryServeArmedToTable(TableController table)
        {
            if (string.IsNullOrEmpty(ArmedDrinkItemId) || table == null) return false;
            string itemId = ArmedDrinkItemId;
            ArmedDrinkItemId = null;
            if (Instance != null) Instance.RefreshSlotVisuals();
            return ExecuteServe(table, itemId);
        }

        private TableController ResolveBestDropTable(Vector2 screenPos, string itemId)
        {
            // 1. Magnetic snap across active BoothWorldHUD bubbles (+40px snap radius), preferring matching Requested orders
            var huds = FindObjectsByType<BoothWorldHUD>(FindObjectsSortMode.None);
            TableController bestMatch = null;
            TableController bestAnyReq = null;
            TableController bestSeated = null;
            float bestMatchDist = float.MaxValue;
            float bestReqDist = float.MaxValue;
            float bestSeatDist = float.MaxValue;

            foreach (var hud in huds)
            {
                if (hud == null || hud.table == null || !hud.gameObject.activeInHierarchy) continue;
                var rt = hud.GetComponent<RectTransform>();
                if (rt == null) continue;
                float dist = Vector2.Distance(screenPos, (Vector2)rt.position);
                if (dist > 115f) continue;

                var t = hud.table;
                if (t.drinkOrderState == DrinkOrderState.Requested && t.activeDrinkOrder != null)
                {
                    if (t.activeDrinkOrder.id == itemId && dist < bestMatchDist)
                    {
                        bestMatch = t; bestMatchDist = dist;
                    }
                    else if (dist < bestReqDist)
                    {
                        bestAnyReq = t; bestReqDist = dist;
                    }
                }
                else if (t.currentState == TableState.ActiveService && !t.isRowdyEvent && dist < bestSeatDist)
                {
                    bestSeated = t; bestSeatDist = dist;
                }
            }

            if (bestMatch != null) return bestMatch;
            if (bestAnyReq != null) return bestAnyReq;
            if (bestSeated != null) return bestSeated;

            // 2. 3D Booth collider raycast fallback
            var cam = Camera.main;
            if (cam != null)
            {
                Ray ray = cam.ScreenPointToRay(screenPos);
                if (Physics.Raycast(ray, out RaycastHit hit, 60f))
                {
                    var tc = hit.collider.GetComponentInParent<TableController>();
                    if (tc != null && tc.currentState == TableState.ActiveService)
                        return tc;
                }
            }
            return null;
        }

        private static bool ExecuteServe(TableController table, string itemId)
        {
            if (table == null || string.IsNullOrEmpty(itemId)) return false;
            var res = table.TryServeBarItem(itemId);
            if (res.outcome == DrinkServeOutcome.OutOfStock)
            {
                OpenRestockPopup(itemId);
                return false;
            }

            var hud = FindHudForTable(table);
            if (res.outcome == DrinkServeOutcome.PerfectMatch)
            {
                var bartender = FindFirstObjectByType<BartenderPatrol>();
                if (bartender != null) bartender.TriggerPourAtStation(itemId);
                CabaretClub.Audio.ClubAudioEvents.Instance?.PlayDrinkServedPerfect(res.newStreak, itemId);

                if (hud != null)
                {
                    string streakTag = res.newStreak >= 2 ? $" x{res.newStreak}!" : "";
                    hud.ShowFloatingBonus($"+¥{res.payoutAmount:N0}{streakTag}", new Color(0.45f, 1f, 0.65f, 1f));
                }
                CabaretHaptics.MediumImpact();
            }
            else if (res.outcome == DrinkServeOutcome.WrongItem)
            {
                CabaretClub.Audio.ClubAudioEvents.Instance?.PlayDrinkServedWrong();
                if (hud != null)
                    hud.ShowFloatingBonus("Wrong Pour!", new Color(1f, 0.35f, 0.38f, 1f));
                CabaretHaptics.MediumImpact();
            }
            else if (res.outcome == DrinkServeOutcome.NoOrder && table.currentState == TableState.ActiveService)
            {
                var bartender = FindFirstObjectByType<BartenderPatrol>();
                if (bartender != null) bartender.TriggerPourAtStation(itemId);
                CabaretClub.Audio.ClubAudioEvents.Instance?.PlayDrinkPickup();
                if (hud != null)
                    hud.ShowFloatingBonus("Complimentary +4♥", new Color(0.85f, 0.85f, 1f, 1f));
                CabaretHaptics.LightTap();
            }

            if (Instance != null) Instance.RefreshSlotVisuals();
            return true;
        }

        private static BoothWorldHUD FindHudForTable(TableController table)
        {
            var huds = FindObjectsByType<BoothWorldHUD>(FindObjectsSortMode.None);
            foreach (var h in huds)
                if (h != null && h.table == table) return h;
            return null;
        }

        private class DrinkSlotInput : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            private BarDrinkTrayUI owner;
            private string itemId;

            public void Init(BarDrinkTrayUI tray, string id)
            {
                owner = tray;
                itemId = id;
            }

            public void OnPointerClick(PointerEventData eventData)
            {
                if (IsDraggingDrink) return;
                owner?.OnSlotClicked(itemId);
            }

            public void OnBeginDrag(PointerEventData eventData) => owner?.BeginSlotDrag(itemId, eventData);
            public void OnDrag(PointerEventData eventData) => owner?.UpdateSlotDrag(eventData);
            public void OnEndDrag(PointerEventData eventData) => owner?.EndSlotDrag(eventData);
        }
    }
}
