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
    public partial class CabaretMenuController : MonoBehaviour
    {
        // =====================================================================
        // SCREEN 2A: CAST ON DUTY INSPECTOR (45% | 27% | 28%)
        // =====================================================================
        private void DrawLineupInspect()
        {
            selectedSlotIdx = Mathf.Clamp(selectedSlotIdx, 0, 7);
            var left   = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Cast",    0.035f, 0.480f, "FLOOR LINEUP");
            var middle = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Profile", 0.488f, 0.720f, null);
            var right  = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Status",  0.728f, 0.965f, "CLUB LINEUP STATUS");

            var lineup = GetSlotHostessList();
            Draw2x4CastGrid(left, lineup, selectedSlotIdx, slotIdx =>
            {
                float now = Time.unscaledTime;
                if (slotIdx == _lastLineupTapSlot && (now - _lastLineupTapTime) <= 0.40f)
                {
                    _lastLineupTapSlot = -1;
                    selectedSlotIdx = slotIdx;
                    state = ScreenState.LineupSwap;
                    Redraw();
                    return;
                }
                _lastLineupTapSlot = slotIdx;
                _lastLineupTapTime = now;
                selectedSlotIdx = slotIdx;
                Redraw();
            }, onSlotReorder: (fromIdx, toIdx) =>
            {
                if (fromIdx == toIdx || fromIdx < 0 || fromIdx >= slotIds.Length || toIdx < 0 || toIdx >= slotIds.Length) return;
                if (string.IsNullOrEmpty(slotIds[fromIdx])) return;
                var packed = new List<string>(slotIds.Length);
                for (int i = 0; i < slotIds.Length; i++)
                    if (!string.IsNullOrEmpty(slotIds[i]) && !packed.Contains(slotIds[i]))
                        packed.Add(slotIds[i]);
                string moved = slotIds[fromIdx];
                int curPos = packed.IndexOf(moved);
                if (curPos < 0) return;
                packed.RemoveAt(curPos);
                int targetPos = Mathf.Clamp(toIdx, 0, packed.Count);
                packed.Insert(targetPos, moved);
                for (int i = 0; i < slotIds.Length; i++)
                    slotIds[i] = i < packed.Count ? packed[i] : "";
                selectedSlotIdx = targetPos;
                _lastLineupTapSlot = -1;
                PushSlotsToGameManager();
                Redraw();
            });

            HostessData sel = selectedSlotIdx >= 0 && selectedSlotIdx < lineup.Count ? lineup[selectedSlotIdx] : null;
            CabaretMenuChrome.BuildProfileCardContent(middle, sel);
            CabaretMenuChrome.BuildOverallStatusContent(right, lineup, progression != null ? progression.diamonds : 0);

            var prompts = new List<(string, Action)>();
            if (sel != null)
            {
                if (sel.IsHeadliner && sel.level < sel.MaxLevel)
                {
                    int lvDiaCost = 5 + sel.level;
                    prompts.Add(($"Lv+1 ({lvDiaCost} ◆)", () =>
                    {
                        if (progression != null && progression.diamonds >= lvDiaCost)
                        {
                            progression.diamonds -= lvDiaCost;
                            sel.level++;
                            sel.xp = 0;
                            sel.maxStamina = Mathf.Min(220f, sel.maxStamina + 4f);
                            sel.currentStamina = Mathf.Min(sel.maxStamina, sel.currentStamina + 4f);
                            if (sel.level == 10)
                                progression.AddNews($"st_{sel.id}_lv10", "SPECIAL TRAINING",
                                    $"{sel.displayName} Date 2 Unlocked!",
                                    $"{sel.displayName} reached Lv.10! Open SPECIAL TRAINING in the Hub Menu.");
                            else if (sel.level == 15)
                                progression.AddNews($"st_{sel.id}_lv15", "SPECIAL TRAINING",
                                    $"{sel.displayName} Date 3 Unlocked!",
                                    $"{sel.displayName} reached Lv.15! Open SPECIAL TRAINING in the Hub Menu.");
                            progression.SaveHostessState(sel);
                            sel.SaveProgressToPrefs();
                            progression.SaveGame();
                            Redraw();
                        }
                        else
                        {
                            OpenStore(ScreenState.LineupInspect);
                        }
                    }));
                }
                if (sel.currentStamina < sel.maxStamina * 0.99f)
                {
                    prompts.Add(("Spa (5 ◆)", () =>
                    {
                        if (progression != null && progression.diamonds >= 5)
                        {
                            progression.diamonds -= 5;
                            sel.currentStamina = sel.maxStamina;
                            progression.SaveHostessState(sel, 0);
                            progression.SaveGame();
                            Redraw();
                        }
                        else
                        {
                            OpenStore(ScreenState.LineupInspect);
                        }
                    }));
                }
                prompts.Add(("Remove", () =>
                {
                    slotIds[selectedSlotIdx] = "";
                    CompactSlotsLeft();
                    PushSlotsToGameManager();
                    Redraw();
                }));
            }
            prompts.Add(("Back", () => { state = ScreenState.Hub; Redraw(); }));
            DrawPromptBar(right, prompts.ToArray());
        }

        private int dressingHostessIdx = 0;
        private AccessorySlot dressingSlot = AccessorySlot.Glasses;
        private bool dressingCloseup = false;
        // SCREEN 2B: 3-COLUMN ROSTER SWAP (48% | 26% | 26%)
        // =====================================================================
        private void DrawLineupSwap()
        {
            var left   = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Roster", 0.035f, 0.495f, "CAST ROSTER");
            var middle = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Out",    0.503f, 0.730f, null);
            var right  = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_In",     0.738f, 0.965f, null);

            var all = GetSortedAllHostesses();
            if (all.Count > 0) swapRosterCursor = Mathf.Clamp(swapRosterCursor, 0, all.Count - 1);

            // Scrollable 3-column grid
            var svObj = new GameObject("RosterScroll", typeof(RectTransform));
            svObj.transform.SetParent(left, false);
            var svRt = svObj.GetComponent<RectTransform>();
            svRt.anchorMin = new Vector2(0.04f, 0.05f); svRt.anchorMax = new Vector2(0.96f, 0.88f);
            svRt.offsetMin = Vector2.zero; svRt.offsetMax = Vector2.zero;
            svObj.AddComponent<RectMask2D>();
            var sr = svObj.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.vertical = true; sr.scrollSensitivity = 35f;

            var contentObj = new GameObject("Content", typeof(RectTransform));
            contentObj.transform.SetParent(svObj.transform, false);
            var crt = contentObj.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var glg = contentObj.AddComponent<GridLayoutGroup>();
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            glg.spacing = new Vector2(8f, 8f);
            glg.cellSize = new Vector2(168f, 165f);
            var csf = contentObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = crt;

            for (int i = 0; i < all.Count; i++)
            {
                int idx = i;
                var h = all[i];
                int assignedSlot = Array.IndexOf(slotIds, h.id);
                bool isCursor = (i == swapRosterCursor);
                string code = CabaretMenuChrome.GetRarityCode(h);
                Color rCol = CabaretMenuChrome.GetRarityColor(code);

                var tile = new GameObject($"Tile_{h.id}", typeof(RectTransform));
                tile.transform.SetParent(contentObj.transform, false);
                tile.AddComponent<Image>().color = isCursor ? CabaretMenuChrome.MagentaSel : rCol;

                var inner = new GameObject("Inner", typeof(RectTransform));
                inner.transform.SetParent(tile.transform, false);
                var irt = inner.GetComponent<RectTransform>();
                irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
                float ins = isCursor ? 5f : 3f;
                irt.offsetMin = new Vector2(ins, ins); irt.offsetMax = new Vector2(-ins, -ins);
                inner.AddComponent<Image>().color = new Color(0.14f, 0.03f, 0.08f, 0.96f);

                var port = new GameObject("Portrait", typeof(RectTransform));
                port.transform.SetParent(inner.transform, false);
                var prt = port.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.05f, 0.16f); prt.anchorMax = new Vector2(0.95f, 0.94f);
                prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
                var pImg = port.AddComponent<Image>();
                pImg.preserveAspect = true;
                pImg.sprite = PortraitCache.Get(h.id, i);
                pImg.color = assignedSlot >= 0 ? new Color(0.55f, 0.55f, 0.55f, 1f) : Color.white;
                CabaretMenuChrome.ApplyFrameAndCrest(pImg, code, rCol);
                CabaretMenuChrome.MakeTMP(inner.transform, $"<b>{h.displayName}</b>", 15, Color.white, new Vector2(0.04f, 0.01f), new Vector2(0.96f, 0.18f), TextAlignmentOptions.Center);

                if (assignedSlot >= 0)
                {
                    var selBan = new GameObject("SelectedBadge", typeof(RectTransform));
                    selBan.transform.SetParent(inner.transform, false);
                    var sbrt = selBan.GetComponent<RectTransform>();
                    sbrt.anchorMin = new Vector2(0.04f, 0.76f); sbrt.anchorMax = new Vector2(0.96f, 0.96f);
                    sbrt.offsetMin = Vector2.zero; sbrt.offsetMax = Vector2.zero;
                    selBan.AddComponent<Image>().color = new Color(0.75f, 0.56f, 0.14f, 0.92f);
                    CabaretMenuChrome.MakeTMP(selBan.transform, $"<b>[{assignedSlot + 1}] SELECTED</b>", 15, Color.white, Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
                }

                var btn = tile.AddComponent<Button>();
                btn.onClick.AddListener(() => { swapRosterCursor = idx; Redraw(); });
            }

            var lineup = GetSlotHostessList();
            HostessData outH = selectedSlotIdx >= 0 && selectedSlotIdx < lineup.Count ? lineup[selectedSlotIdx] : null;
            HostessData inH  = all.Count > 0 ? all[swapRosterCursor] : null;

            CabaretMenuChrome.BuildProfileCardContent(middle, outH, "OUT · CURRENT", new Color(0.72f, 0.54f, 0.18f, 0.95f));
            CabaretMenuChrome.BuildProfileCardContent(right, inH, "IN · NEW", CabaretMenuChrome.MagentaSel);

            DrawPromptBar(right, new (string, Action)[] {
                ("Assign", () =>
                {
                    if (inH != null)
                    {
                        int oldSlot = Array.IndexOf(slotIds, inH.id);
                        if (oldSlot >= 0 && oldSlot != selectedSlotIdx)
                            slotIds[oldSlot] = slotIds[selectedSlotIdx];
                        slotIds[selectedSlotIdx] = inH.id;
                        CompactSlotsLeft();
                        PushSlotsToGameManager();
                    }
                    state = ScreenState.LineupInspect;
                    Redraw();
                }),
                ("Back", () => { state = ScreenState.LineupInspect; Redraw(); })
            });
        }

        private void RefreshInCardOnly(RectTransform rightPanel, HostessData inH)
        {
            for (int i = rightPanel.childCount - 1; i >= 0; i--)
                Destroy(rightPanel.GetChild(i).gameObject);
            CabaretMenuChrome.BuildProfileCardContent(rightPanel, inH, "IN · NEW", CabaretMenuChrome.MagentaSel);
            DrawPromptBar(rightPanel, new (string, Action)[] {
                ("Assign", () =>
                {
                    if (inH != null)
                    {
                        int oldSlot = Array.IndexOf(slotIds, inH.id);
                        if (oldSlot >= 0 && oldSlot != selectedSlotIdx)
                            slotIds[oldSlot] = slotIds[selectedSlotIdx];
                        slotIds[selectedSlotIdx] = inH.id;
                        CompactSlotsLeft();
                        PushSlotsToGameManager();
                    }
                    state = ScreenState.LineupInspect;
                    Redraw();
                }),
                ("Back", () => { state = ScreenState.LineupInspect; Redraw(); })
            });
            CabaretUITheme.ApplyToHierarchy(rightPanel);
        }

        // =====================================================================
        // SHARED WIDGETS (2x4 Grid, Menu Row, Prompt Bar)
        // =====================================================================
        private static void Draw2x4CastGrid(RectTransform parent, List<HostessData> slots8, int selectedIdx, Action<int> onSlotClick, float yMin = 0.05f, float gridWidth = 780f, bool showStylingBadges = false, Action<int> onSlotHover = null, Action onSlotHoverExit = null, Action<int, int> onSlotReorder = null)
        {
            var grid = new GameObject("CastGrid2x4", typeof(RectTransform));
            grid.transform.SetParent(parent, false);
            var grt = grid.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(0.03f, yMin); grt.anchorMax = new Vector2(0.97f, 0.88f);
            grt.offsetMin = Vector2.zero; grt.offsetMax = Vector2.zero;

            var glg = grid.AddComponent<GridLayoutGroup>();
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 4;
            glg.spacing = new Vector2(8f, 8f);
            float w = gridWidth;
            float h = yMin > 0.1f ? 515f : 640f;
            glg.cellSize = new Vector2((w - 24f) / 4f, (h - 8f) / 2f);

            for (int i = 0; i < 8; i++)
            {
                int slotIdx = i;
                HostessData hd = i < slots8.Count ? slots8[i] : null;
                bool isSel = (i == selectedIdx);
                string code = CabaretMenuChrome.GetRarityCode(hd);
                Color rCol = hd != null ? CabaretMenuChrome.GetRarityColor(code) : new Color(0.45f, 0.28f, 0.36f, 0.65f);

                var card = new GameObject($"Slot_{i + 1}", typeof(RectTransform));
                card.transform.SetParent(grid.transform, false);
                card.AddComponent<Image>().color = isSel ? Color.white : rCol;

                var inner = new GameObject("Inner", typeof(RectTransform));
                inner.transform.SetParent(card.transform, false);
                var irt = inner.GetComponent<RectTransform>();
                irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
                float ins = isSel ? 5f : 3f;
                irt.offsetMin = new Vector2(ins, ins); irt.offsetMax = new Vector2(-ins, -ins);
                inner.AddComponent<Image>().color = new Color(0.14f, 0.03f, 0.08f, 0.96f);

                // Top header: [1] Name
                CabaretMenuChrome.MakeTMP(inner.transform, $"<b>{i + 1}  {(hd != null ? hd.displayName : "EMPTY")}</b>", 17, Color.white, new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.98f), TextAlignmentOptions.MidlineLeft);

                if (hd != null)
                {
                    var port = new GameObject("Portrait", typeof(RectTransform));
                    port.transform.SetParent(inner.transform, false);
                    var prt = port.GetComponent<RectTransform>();
                    prt.anchorMin = new Vector2(0.06f, 0.18f); prt.anchorMax = new Vector2(0.94f, 0.81f);
                    prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
                    var pImg = port.AddComponent<Image>();
                    pImg.preserveAspect = true;
                    pImg.sprite = PortraitCache.Get(hd.id, i);
                    CabaretMenuChrome.ApplyFrameAndCrest(pImg, code, rCol);
                    if (showStylingBadges)
                    {
                        int eqCount = (!string.IsNullOrEmpty(hd.equippedDressId) ? 1 : 0)
                                    + (!string.IsNullOrEmpty(hd.equippedJewelryId) ? 1 : 0)
                                    + (!string.IsNullOrEmpty(hd.equippedPerfumeId) ? 1 : 0);
                        string badgeCol = eqCount == 3 ? "#66FF99" : eqCount > 0 ? "#FFD766" : "#B2A8B8";
                        CabaretMenuChrome.MakeTMP(inner.transform, $"<color={badgeCol}><b>{eqCount}/3</b></color>", 14, Color.white,
                            new Vector2(0.55f, 0.65f), new Vector2(0.94f, 0.81f), TextAlignmentOptions.TopRight);
                    }
                    var (smCol, smSym) = CabaretMenuChrome.GetSmiley(hd);
                    CabaretMenuChrome.MakeTMP(inner.transform, $"<color=#{ColorUtility.ToHtmlStringRGB(smCol)}><b>{smSym}</b></color>", 15, Color.white, new Vector2(0.06f, 0.02f), new Vector2(0.45f, 0.18f), TextAlignmentOptions.MidlineLeft);
                    CabaretMenuChrome.MakeTMP(inner.transform, $"Lv. <size=20><b>{hd.level}</b></size>", 15, Color.white, new Vector2(0.45f, 0.02f), new Vector2(0.94f, 0.18f), TextAlignmentOptions.MidlineRight);
                }
                else
                {
                    CabaretMenuChrome.MakeTMP(inner.transform, "[ EMPTY ]", 16, new Color(0.68f, 0.55f, 0.64f), new Vector2(0.06f, 0.20f), new Vector2(0.94f, 0.78f), TextAlignmentOptions.Center);
                }

                var btn = card.AddComponent<Button>();
                btn.onClick.AddListener(() => onSlotClick?.Invoke(slotIdx));

                if (onSlotReorder != null)
                {
                    var drag = card.AddComponent<LineupSlotDragHandler>();
                    drag.Init(slotIdx, hd != null, hd != null ? PortraitCache.Get(hd.id, i) : null, btn, onSlotReorder);
                }

                if (onSlotHover != null || onSlotHoverExit != null)
                {
                    var trig = card.AddComponent<EventTrigger>();
                    if (onSlotHover != null)
                    {
                        var ent = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                        ent.callback.AddListener(_ => onSlotHover.Invoke(slotIdx));
                        trig.triggers.Add(ent);
                    }
                    if (onSlotHoverExit != null)
                    {
                        var ex = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                        ex.callback.AddListener(_ => onSlotHoverExit.Invoke());
                        trig.triggers.Add(ex);
                    }
                }
            }
        }


        private sealed class LineupSlotDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
        {
            private int _slotIdx;
            private bool _hasHostess;
            private Sprite _portrait;
            private Button _button;
            private Action<int, int> _onReorder;
            private GameObject _ghost;
            private RectTransform _ghostRt;
            private Canvas _rootCanvas;

            public void Init(int slotIdx, bool hasHostess, Sprite portrait, Button button, Action<int, int> onReorder)
            {
                _slotIdx = slotIdx;
                _hasHostess = hasHostess;
                _portrait = portrait;
                _button = button;
                _onReorder = onReorder;
            }

            public void OnBeginDrag(PointerEventData eventData)
            {
                if (!_hasHostess) return;
                if (_button != null) _button.interactable = false;
                _rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
                if (_rootCanvas == null) return;

                _ghost = new GameObject("LineupDragGhost", typeof(RectTransform));
                _ghost.transform.SetParent(_rootCanvas.transform, false);
                _ghost.transform.SetAsLastSibling();
                _ghostRt = _ghost.GetComponent<RectTransform>();
                var srcRt = transform as RectTransform;
                _ghostRt.sizeDelta = srcRt != null ? srcRt.rect.size : new Vector2(160f, 220f);
                var bg = _ghost.AddComponent<Image>();
                bg.color = new Color(0.92f, 0.22f, 0.56f, 0.55f);
                bg.raycastTarget = false;

                if (_portrait != null)
                {
                    var imgGo = new GameObject("Portrait", typeof(RectTransform));
                    imgGo.transform.SetParent(_ghost.transform, false);
                    var irt = imgGo.GetComponent<RectTransform>();
                    irt.anchorMin = new Vector2(0.08f, 0.14f);
                    irt.anchorMax = new Vector2(0.92f, 0.88f);
                    irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;
                    var img = imgGo.AddComponent<Image>();
                    img.sprite = _portrait;
                    img.preserveAspect = true;
                    img.color = new Color(1f, 1f, 1f, 0.88f);
                    img.raycastTarget = false;
                }
                UpdateGhostPosition(eventData);
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (_ghostRt != null) UpdateGhostPosition(eventData);
            }

            public void OnDrop(PointerEventData eventData)
            {
                if (eventData.pointerDrag == null) return;
                var src = eventData.pointerDrag.GetComponent<LineupSlotDragHandler>();
                if (src != null && src._hasHostess && src._slotIdx != _slotIdx)
                    _onReorder?.Invoke(src._slotIdx, _slotIdx);
            }

            public void OnEndDrag(PointerEventData eventData)
            {
                if (_ghost != null) Destroy(_ghost);
                _ghost = null;
                _ghostRt = null;
                if (_button != null) _button.interactable = true;
            }

            private void UpdateGhostPosition(PointerEventData eventData)
            {
                if (_ghostRt == null || _rootCanvas == null) return;
                if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                    _rootCanvas.transform as RectTransform, eventData.position, eventData.pressEventCamera, out var worldPos))
                {
                    _ghostRt.position = worldPos;
                }
            }
        }
    }
}
