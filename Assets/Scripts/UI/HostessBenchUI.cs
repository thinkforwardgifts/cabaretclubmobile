using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    [Serializable]
    public class HostessBenchSlot
    {
        public Button selectButton;
        public TMP_Text nameText;
        public TMP_Text rankBadgeText;
        public TMP_Text miniStatsText;
        public Slider staminaBar;
        public GameObject selectedHighlight;
        public GameObject busyOverlay;
        public TMP_Text busyBadgeText;
        public Image matchPreviewBadge;
    }

    /// <summary>
    /// Bottom hostess bench for landscape shifts.
    /// Tap a hostess to select her, preview compatibility (◎ / ○ / △ / ✕) against waiting tables,
    /// and tap a table to assign her.
    /// </summary>
    public class HostessBenchUI : MonoBehaviour
    {
        [Header("References")]
        public ClubGameManager gameManager;
        public List<HostessBenchSlot> benchSlots = new List<HostessBenchSlot>();

        [Header("Selection State")]
        [NonSerialized] public HostessData selectedHostess;
        [NonSerialized] public HostessData hoveredBenchHostess;
        [NonSerialized] public TableController selectedWaitingTable;
        [NonSerialized] public TableController hoveredFloorTable;
        [NonSerialized] public TableController zoomedPopupTable;
        private HostessData zoomedHostessSnapshot;
        private bool showZoomedGuestCard = true;
        private CanvasGroup standbyCanvasGroup;
        private Image waitingGuestPortrait;
        private readonly Dictionary<string, Sprite> guestPortraitCache = new Dictionary<string, Sprite>(16);
        private string lastWaitingGuestText;
        private string lastWaitingPortraitKey;
        private bool hudGeometryApplied = false;

        [Header("Selected Hostess Detail Panel (5 Color-Coded Bars + Looks)")]
        public GameObject selectedDetailRoot;
        public Image detailPortrait;
        public TMP_Text detailRankText;
        public TMP_Text detailNameText;
        public TMP_Text detailLooksText;
        public Slider detailHpBar;
        public Slider detailTalkBar;
        public Slider detailPartyBar;
        public Slider detailLoveBar;
        public Slider detailSkillBar;

        [Header("Floor-Overview Olive-Gold Guest Preference Preview")]
        public GameObject waitingGuestPreviewRoot;
        public TMP_Text waitingGuestPreviewText;
        private HostessData lastDetailHostess;
        private Sprite spMatchDouble, spMatchCircle, spMatchTri, spMatchCross;
        private Sprite spMoodPurple, spMoodGreen, spMoodOrange;
        private Image detailConditionIcon;
        private readonly Image[] detailLookSymbolIcons = new Image[4];
        private readonly TMP_Text[] detailStatValueTexts = new TMP_Text[5];
        private bool fiveCellGridBuilt = false;

        private void Start()
        {
            spMatchDouble = Resources.Load<Sprite>("UI/Icons/Match_DoubleCircle");
            spMatchCircle = Resources.Load<Sprite>("UI/Icons/Match_Circle");
            spMatchTri    = Resources.Load<Sprite>("UI/Icons/Match_Triangle");
            spMatchCross  = Resources.Load<Sprite>("UI/Icons/Match_Cross");
            spMoodPurple  = Resources.Load<Sprite>("UI/Icons/Mood_PurpleHappy");
            spMoodGreen   = Resources.Load<Sprite>("UI/Icons/Mood_GreenHappy");
            spMoodOrange  = Resources.Load<Sprite>("UI/Icons/Mood_OrangeNeutral");

            EnsureFiveCellLooksGrid();
            EnsurecabaretBottomHudGeometry();
            RefreshBenchBindings();
            if (transform.root != null)
                CabaretUITheme.ApplyToHierarchy(transform.root);
        }

        private void EnsurecabaretBottomHudGeometry()
        {
            hudGeometryApplied = true;
            // Ensure all 8 standby slots fit cleanly in the left column without clipping
            if (TryGetComponent<RectTransform>(out var benchRt))
            {
                benchRt.anchorMin = new Vector2(0.012f, 0.02f);
                benchRt.anchorMax = new Vector2(0.098f, 0.90f);
                benchRt.offsetMin = Vector2.zero; benchRt.offsetMax = Vector2.zero;
            }
            if (TryGetComponent<VerticalLayoutGroup>(out var benchVlg))
            {
                benchVlg.childControlWidth = true;
                benchVlg.childControlHeight = true;
                benchVlg.childForceExpandWidth = true;
                benchVlg.childForceExpandHeight = true;
                benchVlg.spacing = 4f;
                benchVlg.padding = new RectOffset(6, 6, 6, 6);
            }
            // Match Classic Cabaret exact non-overlapping bottom layout:
            // - Left (0.110..0.370, y:0.02..0.27): SelectedHostessDetail
            // - Center (0.380..0.655): ClubEventLog (y:0.02..0.135 on Floor; hidden on Zoom!)
            //                          FloorGuestPreview (y:0.145..0.275 on Floor; expands to y:0.02..0.255 on Zoom!)
            // - Right (0.665..0.985): Fever gauge + FEVER!
            if (selectedDetailRoot != null)
            {
                var drt = selectedDetailRoot.GetComponent<RectTransform>();
                if (drt != null)
                {
                    drt.anchorMin = new Vector2(0.110f, 0.02f);
                    drt.anchorMax = new Vector2(0.370f, 0.270f);
                    drt.offsetMin = Vector2.zero; drt.offsetMax = Vector2.zero;
                }
                if (detailNameText != null)
                {
                    detailNameText.fontSize = 27f;
                    detailNameText.enableAutoSizing = true;
                    detailNameText.fontSizeMin = 20f;
                    detailNameText.fontSizeMax = 28f;
                    detailNameText.margin = new Vector4(2f, 0f, 2f, 0f);
                }
                if (detailRankText != null)
                {
                    detailRankText.fontSize = 24f;
                    detailRankText.enableAutoSizing = true;
                    detailRankText.fontSizeMin = 18f;
                    detailRankText.fontSizeMax = 25f;
                    detailRankText.margin = Vector4.zero;
                }
                string[] statLblNames = { "LblHP", "LblTalk", "LblParty", "LblLove", "LblSkill" };
                for (int i = 0; i < statLblNames.Length; i++)
                {
                    float yTop = 0.765f - i * 0.098f;
                    float yBot = yTop - 0.088f;
                    var tr = selectedDetailRoot.transform.Find(statLblNames[i]);
                    if (tr != null)
                    {
                        if (tr.TryGetComponent<RectTransform>(out var lrt))
                        {
                            lrt.anchorMin = new Vector2(0.305f, yBot);
                            lrt.anchorMax = new Vector2(0.465f, yTop);
                            lrt.offsetMin = Vector2.zero;
                            lrt.offsetMax = Vector2.zero;
                        }
                        if (tr.TryGetComponent<TMP_Text>(out var statLbl))
                        {
                            statLbl.fontSize = 18f;
                            statLbl.enableAutoSizing = true;
                            statLbl.fontSizeMin = 12f;
                            statLbl.fontSizeMax = 19f;
                            statLbl.margin = new Vector4(1f, 0f, 1f, 0f);
                        }
                    }
                }
                EnsureDetailStatValueTexts();
            }

            if (transform.root != null)
            {
                var logTr = transform.root.Find("ClubEventLog");
                if (logTr != null && logTr.TryGetComponent<RectTransform>(out var lrt))
                {
                    lrt.anchorMin = new Vector2(0.380f, 0.02f);
                    lrt.anchorMax = new Vector2(0.655f, 0.116f);
                    lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
                }
            }

            if (waitingGuestPreviewRoot != null)
            {
                var grt = waitingGuestPreviewRoot.GetComponent<RectTransform>();
                if (grt != null)
                {
                    bool zoomed = zoomedPopupTable != null;
                    grt.anchorMin = new Vector2(0.380f, zoomed ? 0.02f : 0.125f);
                    grt.anchorMax = new Vector2(0.655f, zoomed ? 0.220f : 0.255f);
                    grt.offsetMin = Vector2.zero; grt.offsetMax = Vector2.zero;
                }
                if (waitingGuestPreviewRoot.TryGetComponent<Image>(out var gImg))
                {
                    var oliveSp = Resources.Load<Sprite>("UI/Cabaret_BubbleGold");
                    if (oliveSp != null)
                    {
                        gImg.sprite = oliveSp;
                        gImg.type = Image.Type.Sliced;
                        gImg.pixelsPerUnitMultiplier = 1f;
                        gImg.color = Color.white;
                    }
                    gImg.raycastTarget = false;
                }

                // Add a crisp left-side Guest Portrait frame inside FloorGuestPreview (just like Classic Cabaret!)
                if (waitingGuestPortrait == null)
                {
                    var existingFrame = waitingGuestPreviewRoot.transform.Find("GuestPortraitFrame");
                    if (existingFrame != null)
                    {
                        waitingGuestPortrait = existingFrame.GetComponentInChildren<Image>(true);
                    }
                    else
                    {
                        var frameObj = new GameObject("GuestPortraitFrame", typeof(RectTransform));
                        frameObj.transform.SetParent(waitingGuestPreviewRoot.transform, false);
                        var frt = frameObj.GetComponent<RectTransform>();
                        frt.anchorMin = new Vector2(0.03f, 0.10f);
                        frt.anchorMax = new Vector2(0.24f, 0.90f);
                        frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
                        var fImg = frameObj.AddComponent<Image>();
                        var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
                        if (boxSp != null) { fImg.sprite = boxSp; fImg.type = Image.Type.Sliced; fImg.pixelsPerUnitMultiplier = 1f; }
                        fImg.color = Color.white;
                        fImg.raycastTarget = false;

                        var imgObj = new GameObject("GuestPortraitImg", typeof(RectTransform));
                        imgObj.transform.SetParent(frameObj.transform, false);
                        var irt = imgObj.GetComponent<RectTransform>();
                        irt.anchorMin = new Vector2(0.06f, 0.06f);
                        irt.anchorMax = new Vector2(0.94f, 0.94f);
                        irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;
                        waitingGuestPortrait = imgObj.AddComponent<Image>();
                        waitingGuestPortrait.preserveAspect = true;
                        waitingGuestPortrait.raycastTarget = false;
                    }
                }

                if (waitingGuestPreviewText != null)
                {
                    var trt = waitingGuestPreviewText.rectTransform;
                    trt.anchorMin = new Vector2(0.255f, 0.05f);
                    trt.anchorMax = new Vector2(0.975f, 0.95f);
                    trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
                    waitingGuestPreviewText.raycastTarget = false;
                    waitingGuestPreviewText.fontSize = 21f;
                    waitingGuestPreviewText.enableAutoSizing = true;
                    waitingGuestPreviewText.fontSizeMin = 15f;
                    waitingGuestPreviewText.fontSizeMax = 22f;
                    waitingGuestPreviewText.margin = new Vector4(4f, 2f, 4f, 2f);
                    waitingGuestPreviewText.lineSpacing = 2f;
                }
            }
        }

        /// <summary>
        /// Keeps HostessBenchUI active (updating bottom Hostess & Guest Thought Cards) while hiding ONLY the left Standby column during booth zoom popups.
        /// </summary>
        public void SetZoomedPopupContext(TableController table, bool showGuestCard = true)
        {
            zoomedPopupTable = table;
            zoomedHostessSnapshot = table != null ? table.assignedHostess : null;
            showZoomedGuestCard = showGuestCard;
            EnsureFiveCellLooksGrid();
            EnsurecabaretBottomHudGeometry();
            if (table != null)
            {
                hoveredFloorTable = null;
                hoveredBenchHostess = null;
                selectedWaitingTable = null;
            }
            if (standbyCanvasGroup == null)
            {
                standbyCanvasGroup = GetComponent<CanvasGroup>();
                if (standbyCanvasGroup == null) standbyCanvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
            bool showStandby = table == null;
            standbyCanvasGroup.alpha = showStandby ? 1f : 0f;
            standbyCanvasGroup.blocksRaycasts = showStandby;
            standbyCanvasGroup.interactable = showStandby;
        }

        public void SetHoveredTable(TableController table)
        {
            if (zoomedPopupTable != null) return;
            hoveredFloorTable = table;
        }

        public void ClearHoveredTable(TableController table)
        {
            if (hoveredFloorTable == table)
                hoveredFloorTable = null;
        }

        public void SetHoveredBenchSlot(int slotIndex)
        {
            if (zoomedPopupTable != null || gameManager == null) return;
            var standby = gameManager.GetActiveStandbyRoster();
            if (slotIndex < 0 || slotIndex >= standby.Count) return;
            hoveredBenchHostess = standby[slotIndex];
        }

        public void ClearHoveredBenchSlot(int slotIndex)
        {
            if (gameManager == null)
            {
                hoveredBenchHostess = null;
                return;
            }
            var standby = gameManager.GetActiveStandbyRoster();
            if (slotIndex < 0 || slotIndex >= standby.Count)
            {
                hoveredBenchHostess = null;
                return;
            }
            if (hoveredBenchHostess == standby[slotIndex])
                hoveredBenchHostess = null;
        }

        private void OnDisable()
        {
            hoveredFloorTable = null;
            hoveredBenchHostess = null;
            selectedWaitingTable = null;
            selectedHostess = null;
            zoomedPopupTable = null;
            if (selectedDetailRoot != null) selectedDetailRoot.SetActive(false);
            if (waitingGuestPreviewRoot != null) waitingGuestPreviewRoot.SetActive(false);
        }

        private Sprite LoadGuestPortrait(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (guestPortraitCache.TryGetValue(key, out var cached)) return cached;
            var sp = Resources.Load<Sprite>($"Portraits/Customers/{key}");
            guestPortraitCache[key] = sp;
            return sp;
        }

        private void EnsureFiveCellLooksGrid()
        {
            if (fiveCellGridBuilt || selectedDetailRoot == null) return;
            fiveCellGridBuilt = true;

            if (detailLooksText != null)
                detailLooksText.gameObject.SetActive(false);

            var existingGrid = selectedDetailRoot.transform.Find("cabaretLooksGrid5");
            if (existingGrid != null) Destroy(existingGrid.gameObject);

            var thinCell = Resources.Load<Sprite>("UI/Studio_ThinCell") ?? Resources.Load<Sprite>("UI/Studio_HairlineBox");
            var gridRoot = new GameObject("cabaretLooksGrid5", typeof(RectTransform));
            gridRoot.transform.SetParent(selectedDetailRoot.transform, false);
            var grt = gridRoot.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(0.02f, 0.02f);
            grt.anchorMax = new Vector2(0.98f, 0.25f);
            grt.offsetMin = Vector2.zero; grt.offsetMax = Vector2.zero;

            // Cell 0: Hostess Condition Face Icon (exact Classic Cabaret bottom-left corner cell!)
            var condCell = CreateThinCell(gridRoot.transform, "CondCell", new Vector2(0.00f, 0f), new Vector2(0.16f, 1f), thinCell);
            var condIconObj = new GameObject("CondIcon", typeof(RectTransform));
            condIconObj.transform.SetParent(condCell.transform, false);
            var crt = condIconObj.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.16f, 0.14f); crt.anchorMax = new Vector2(0.84f, 0.86f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            detailConditionIcon = condIconObj.AddComponent<Image>();
            detailConditionIcon.preserveAspect = true;
            detailConditionIcon.raycastTarget = false;
            if (spMoodPurple != null) detailConditionIcon.sprite = spMoodPurple;

            // Cells 1..4: Sexy | Beauty | Cute | Funny with crisp 1px thin vertical separators + vector ◎/○/△/✕ icons!
            string[] lookNames = { "Bold", "Elegant", "Sweet", "Playful" };
            for (int li = 0; li < 4; li++)
            {
                float x0 = 0.16f + li * 0.21f;
                float x1 = x0 + 0.21f;
                var cell = CreateThinCell(gridRoot.transform, $"LookCell_{lookNames[li]}", new Vector2(x0, 0f), new Vector2(x1, 1f), thinCell);

                var lblObj = new GameObject("Lbl", typeof(RectTransform));
                lblObj.transform.SetParent(cell.transform, false);
                var lrt = lblObj.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0.02f, 0.50f); lrt.anchorMax = new Vector2(0.98f, 0.98f);
                lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
                var tmp = lblObj.AddComponent<TextMeshProUGUI>();
                tmp.text = lookNames[li];
                tmp.fontSize = 19f;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 14f;
                tmp.fontSizeMax = 20f;
                tmp.margin = Vector4.zero;
                tmp.color = new Color(0.98f, 0.96f, 0.92f, 1f);
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.raycastTarget = false;
                if (CabaretUITheme.CleanSansFont != null) tmp.font = CabaretUITheme.CleanSansFont;

                var symObj = new GameObject("SymIcon", typeof(RectTransform));
                symObj.transform.SetParent(cell.transform, false);
                var srt = symObj.GetComponent<RectTransform>();
                srt.anchorMin = new Vector2(0.26f, 0.05f); srt.anchorMax = new Vector2(0.74f, 0.52f);
                srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
                var symImg = symObj.AddComponent<Image>();
                symImg.preserveAspect = true;
                symImg.raycastTarget = false;
                detailLookSymbolIcons[li] = symImg;
            }
        }

        private static GameObject CreateThinCell(Transform parent, string name, Vector2 min, Vector2 max, Sprite cellSprite)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            if (cellSprite != null) { img.sprite = cellSprite; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; img.color = Color.white; }
            else img.color = new Color(0.05f, 0.04f, 0.06f, 0.78f);
            img.raycastTarget = false;
            return go;
        }

        private void EnsureDetailStatValueTexts()
        {
            if (selectedDetailRoot == null) return;
            Slider[] bars = { detailHpBar, detailTalkBar, detailPartyBar, detailLoveBar, detailSkillBar };
            string[] keys = { "ValHP", "ValTalk", "ValParty", "ValLove", "ValSkill" };
            for (int i = 0; i < bars.Length; i++)
            {
                if (bars[i] == null) continue;
                float yTop = 0.765f - i * 0.098f;
                float yBot = yTop - 0.088f;
                var brt = bars[i].GetComponent<RectTransform>();
                if (brt != null)
                {
                    brt.anchorMin = new Vector2(0.47f, yBot + 0.020f);
                    brt.anchorMax = new Vector2(0.845f, yTop - 0.020f);
                    brt.offsetMin = Vector2.zero;
                    brt.offsetMax = Vector2.zero;
                }
                if (detailStatValueTexts[i] == null)
                {
                    var existing = selectedDetailRoot.transform.Find(keys[i]);
                    if (existing != null && existing.TryGetComponent<TMP_Text>(out var exTxt))
                    {
                        detailStatValueTexts[i] = exTxt;
                    }
                    else if (brt != null)
                    {
                        var valGo = new GameObject(keys[i], typeof(RectTransform));
                        valGo.transform.SetParent(selectedDetailRoot.transform, false);
                        var tmp = valGo.AddComponent<TextMeshProUGUI>();
                        tmp.fontSize = 17f;
                        tmp.enableAutoSizing = true;
                        tmp.fontSizeMin = 12f;
                        tmp.fontSizeMax = 18f;
                        tmp.color = new Color(1f, 0.96f, 0.88f, 1f);
                        tmp.alignment = TextAlignmentOptions.Right;
                        tmp.fontStyle = FontStyles.Bold;
                        tmp.raycastTarget = false;
                        if (CabaretUITheme.CleanSansFont != null) tmp.font = CabaretUITheme.CleanSansFont;
                        detailStatValueTexts[i] = tmp;
                    }
                }
                if (detailStatValueTexts[i] != null && detailStatValueTexts[i].TryGetComponent<RectTransform>(out var vrt))
                {
                    vrt.anchorMin = new Vector2(0.855f, yBot);
                    vrt.anchorMax = new Vector2(0.975f, yTop);
                    vrt.offsetMin = Vector2.zero;
                    vrt.offsetMax = Vector2.zero;
                }
            }
        }

        private Sprite GetLookSymbolSprite(int val) =>
            val >= 76 ? spMatchDouble :
            val >= 56 ? spMatchCircle :
            val >= 38 ? spMatchTri    : spMatchCross;

        public void RefreshBenchBindings()
        {
            if (gameManager == null) return;
            var standby = gameManager.GetActiveStandbyRoster();

            for (int i = 0; i < benchSlots.Count; i++)
            {
                HostessBenchSlot slot = benchSlots[i];
                bool hasHostess = i < standby.Count;

                if (slot.selectButton != null)
                {
                    slot.selectButton.gameObject.SetActive(hasHostess);
                    slot.selectButton.onClick.RemoveAllListeners();
                    if (hasHostess)
                    {
                        HostessData hostess = standby[i];
                        slot.selectButton.onClick.AddListener(() => SelectHostess(hostess));
                        var dragHandler = slot.selectButton.GetComponent<BenchSlotDragHandler>();
                        if (dragHandler == null)
                            dragHandler = slot.selectButton.gameObject.AddComponent<BenchSlotDragHandler>();
                        dragHandler.benchUI = this;
                        dragHandler.slotIndex = i;

                        // Keep pointer enter/exit on the slot root rock-solid (no child graphic stealing raycasts)
                        var rootGraphic = slot.selectButton.targetGraphic;
                        if (rootGraphic != null) rootGraphic.raycastTarget = true;
                        var childGraphics = slot.selectButton.GetComponentsInChildren<Graphic>(true);
                        for (int gi = 0; gi < childGraphics.Length; gi++)
                        {
                            if (childGraphics[gi] != rootGraphic)
                                childGraphics[gi].raycastTarget = false;
                        }

                        // Sync Bench Slot portrait 1:1 with PortraitCache so Bench & Booth Bubble NEVER mismatch!
                        var portTr = slot.selectButton.transform.Find("Portrait");
                        if (portTr != null && portTr.TryGetComponent<Image>(out var portImg))
                        {
                            var sp = PortraitCache.Get(hostess.id, i);
                            if (sp != null) portImg.sprite = sp;
                            CabaretMenuChrome.ApplyFrameAndCrest(portImg, hostess);
                        }
                    }
                }
            }
        }

        private void Update()
        {
            if (gameManager == null) return;
            if (!hudGeometryApplied)
            {
                EnsureFiveCellLooksGrid();
                EnsurecabaretBottomHudGeometry();
            }

            var standby = gameManager.GetActiveStandbyRoster();
            for (int i = 0; i < benchSlots.Count && i < standby.Count; i++)
            {
                HostessBenchSlot slot = benchSlots[i];
                HostessData hostess = standby[i];
                TableController assignedTable = FindAssignedTable(hostess);
                int assignedTableNum = assignedTable != null ? assignedTable.tableNumber : 0;
                bool isBusy = assignedTableNum > 0;
                bool isResting = !isBusy && hostess.currentStamina <= 10f;

                if (slot.nameText != null)
                    slot.nameText.text = hostess.displayName;

                if (slot.rankBadgeText != null)
                {
                    string rank = i < 5 ? "PLAT" : i < 10 ? "GOLD" : i < 16 ? "SILV" : "BRNZ";
                    slot.rankBadgeText.text = rank;
                    slot.rankBadgeText.color = i < 5 ? new Color(0.85f, 0.96f, 1f) : i < 10 ? new Color(1f, 0.84f, 0f) : new Color(0.82f, 0.82f, 0.88f);
                }

                if (slot.miniStatsText != null && hostess.stats != null)
                {
                    int tEff = hostess.GetEffectiveServiceStat(ServiceStat.Talk);
                    int pEff = hostess.GetEffectiveServiceStat(ServiceStat.Party);
                    int lEff = hostess.GetEffectiveServiceStat(ServiceStat.Love);
                    int sEff = hostess.GetEffectiveServiceStat(ServiceStat.Skill);
                    slot.miniStatsText.text = $"<color=#38B6FF>T:{tEff}</color> <color=#FF9F1C>P:{pEff}</color> <color=#FF2D55>L:{lEff}</color> <color=#22C55E>S:{sEff}</color>";
                }

                if (slot.staminaBar != null && hostess.maxStamina > 0f)
                    slot.staminaBar.value = hostess.currentStamina / hostess.maxStamina;

                TableController focusTable = GetActivePreviewTable();
                bool waitingTableFocused = focusTable != null &&
                                           !focusTable.isGuestWalkingIn &&
                                           focusTable.currentState == TableState.WaitingForHostess &&
                                           focusTable.currentCustomer != null;

                if (slot.selectedHighlight != null)
                    slot.selectedHighlight.SetActive(selectedHostess == hostess || (waitingTableFocused && !isBusy && !isResting));

                if (slot.matchPreviewBadge != null)
                {
                    bool showBenchMatch = waitingTableFocused && !isBusy && !isResting;
                    slot.matchPreviewBadge.gameObject.SetActive(showBenchMatch);
                    if (showBenchMatch)
                    {
                        float score = TableController.EvaluateMatchScore(hostess, focusTable.currentCustomer, i);
                        slot.matchPreviewBadge.sprite = score >= 76f ? spMatchDouble
                                                      : score >= 60f ? spMatchCircle
                                                      : score >= 42f ? spMatchTri
                                                      : spMatchCross;
                    }
                }

                if (slot.busyOverlay != null)
                    slot.busyOverlay.SetActive(isBusy || isResting);

                if (slot.busyBadgeText != null)
                    slot.busyBadgeText.text = isBusy ? $"No.{assignedTableNum}" : isResting ? "Rest" : "";

                if (slot.selectButton != null)
                {
                    bool canSwapFromBench = !isBusy || (assignedTable != null && assignedTable.currentState == TableState.ActiveService);
                    slot.selectButton.interactable = !isResting && canSwapFromBench;
                    if (slot.selectButton.targetGraphic != null)
                        slot.selectButton.targetGraphic.color = Color.white;
                }
            }

            TableController previewTable = GetActivePreviewTable();
            HostessData displayHostess = zoomedPopupTable != null
                ? (zoomedPopupTable.assignedHostess ?? zoomedHostessSnapshot)
                : (hoveredBenchHostess != null
                    ? hoveredBenchHostess
                    : (selectedHostess != null
                        ? selectedHostess
                        : (previewTable != null ? previewTable.assignedHostess : null)));

            if (selectedDetailRoot != null)
            {
                bool showDetail = displayHostess != null;
                if (selectedDetailRoot.activeSelf != showDetail)
                    selectedDetailRoot.SetActive(showDetail);
                if (showDetail && displayHostess.stats != null)
                {
                    int tEff = displayHostess.GetEffectiveServiceStat(ServiceStat.Talk);
                    int pEff = displayHostess.GetEffectiveServiceStat(ServiceStat.Party);
                    int lEff = displayHostess.GetEffectiveServiceStat(ServiceStat.Love);
                    int sEff = displayHostess.GetEffectiveServiceStat(ServiceStat.Skill);
                    if (displayHostess != lastDetailHostess)
                    {
                        lastDetailHostess = displayHostess;
                        int rosterIdx = gameManager.roster.IndexOf(displayHostess);
                        if (detailPortrait != null)
                        {
                            detailPortrait.sprite = PortraitCache.Get(displayHostess.id, Mathf.Max(0, rosterIdx));
                            CabaretMenuChrome.ApplyFrameAndCrest(detailPortrait, displayHostess);
                        }
                        if (detailRankText != null)
                        {
                            detailRankText.text = rosterIdx < 5 ? "P" : rosterIdx < 10 ? "G" : rosterIdx < 16 ? "S" : "B";
                            detailRankText.color = rosterIdx < 5 ? new Color(0.88f, 0.96f, 1f) : rosterIdx < 10 ? new Color(1f, 0.84f, 0f) : Color.white;
                        }
                        if (detailNameText != null)
                        {
                            detailNameText.text = $"{displayHostess.displayName}  <size=19><color=#E8DFC8>Lv.{displayHostess.level}</color></size>";
                        }
                        int fat = gameManager != null && gameManager.progression != null
                            ? gameManager.progression.GetHostessFatigue(displayHostess.id)
                            : PlayerPrefs.GetInt($"KOC_Fatigue_{displayHostess.id}", 0);
                        if (detailConditionIcon != null)
                        {
                            detailConditionIcon.sprite = fat >= 2 ? spMoodOrange : fat == 1 ? spMoodGreen : spMoodPurple;
                        }
                        int[] effLooks = {
                            displayHostess.GetEffectiveLookAppeal(AppealTrait.Sexy),
                            displayHostess.GetEffectiveLookAppeal(AppealTrait.Beauty),
                            displayHostess.GetEffectiveLookAppeal(AppealTrait.Cute),
                            displayHostess.GetEffectiveLookAppeal(AppealTrait.Funny)
                        };
                        for (int li = 0; li < 4; li++)
                        {
                            if (detailLookSymbolIcons[li] != null)
                                detailLookSymbolIcons[li].sprite = GetLookSymbolSprite(effLooks[li]);
                        }
                        if (detailTalkBar != null)  detailTalkBar.value  = Mathf.Clamp01(tEff / 100f);
                        if (detailPartyBar != null) detailPartyBar.value = Mathf.Clamp01(pEff / 100f);
                        if (detailLoveBar != null)  detailLoveBar.value  = Mathf.Clamp01(lEff / 100f);
                        if (detailSkillBar != null) detailSkillBar.value = Mathf.Clamp01(sEff / 100f);
                        if (detailStatValueTexts[1] != null) detailStatValueTexts[1].text = tEff.ToString();
                        if (detailStatValueTexts[2] != null) detailStatValueTexts[2].text = pEff.ToString();
                        if (detailStatValueTexts[3] != null) detailStatValueTexts[3].text = lEff.ToString();
                        if (detailStatValueTexts[4] != null) detailStatValueTexts[4].text = sEff.ToString();
                    }
                    if (detailHpBar != null && displayHostess.maxStamina > 0f)
                        detailHpBar.value = displayHostess.currentStamina / displayHostess.maxStamina;
                    if (detailStatValueTexts[0] != null)
                        detailStatValueTexts[0].text = Mathf.RoundToInt(displayHostess.currentStamina).ToString();
                }
                else if (!showDetail)
                {
                    lastDetailHostess = null;
                }
            }

            // Authentic Classic Cabaret Olive-Gold Guest Thought Card (visible on Floor hover/select AND while zoomed into Help/Trouble!)
            if (waitingGuestPreviewRoot != null)
            {
                bool allowCard = zoomedPopupTable == null || showZoomedGuestCard;
                bool showGuestPrev = allowCard &&
                                     previewTable != null &&
                                     !previewTable.isGuestWalkingIn &&
                                     previewTable.currentCustomer != null &&
                                     previewTable.currentState != TableState.Empty;
                if (waitingGuestPreviewRoot.activeSelf != showGuestPrev)
                    waitingGuestPreviewRoot.SetActive(showGuestPrev);
                if (showGuestPrev)
                {
                    var c = previewTable.currentCustomer;
                    if (waitingGuestPortrait != null && c.portraitKey != lastWaitingPortraitKey)
                    {
                        lastWaitingPortraitKey = c.portraitKey;
                        var gsp = LoadGuestPortrait(c.portraitKey);
                        waitingGuestPortrait.gameObject.SetActive(gsp != null);
                        if (gsp != null) waitingGuestPortrait.sprite = gsp;
                    }
                    if (waitingGuestPreviewText != null)
                    {
                        string statusNote = previewTable.isRowdyEvent
                            ? "<color=#FF6E78>Trouble! Calm guest!</color>"
                            : (previewTable.currentState == TableState.NeedsAttention && previewTable.activeSignal.HasValue)
                                ? "<color=#FFE066>Giving a hand signal!</color>"
                                : !string.IsNullOrEmpty(c.requestedHostessName)
                                    ? $"<color=#FFE066>Asks for {c.requestedHostessName}</color>"
                                    : (c.isLongSession ? "Long session" : "Short session");

                        string billStr = previewTable.assignedHostess != null
                            ? $"  ·  ¥{previewTable.EstimateCurrentBill():N0}"
                            : "";

                        string txt =
                            $"{c.ServiceDesireText}.\n" +
                            $"{statusNote}\n" +
                            $"Prefers <b>{c.preferredTrait.GetDisplayName().ToLower()}</b>\n" +
                            $"<color=#FFD700>Table No. {previewTable.tableNumber}  ·  {c.tier}{billStr}</color>";

                        if (txt != lastWaitingGuestText)
                        {
                            lastWaitingGuestText = txt;
                            waitingGuestPreviewText.text = txt;
                        }
                    }
                }
                else
                {
                    lastWaitingGuestText = null;
                    lastWaitingPortraitKey = null;
                }
            }
        }

        private TableController GetActivePreviewTable()
        {
            if (zoomedPopupTable != null) return zoomedPopupTable;
            if (hoveredFloorTable != null && !hoveredFloorTable.isGuestWalkingIn && hoveredFloorTable.currentCustomer != null && hoveredFloorTable.currentState != TableState.Empty)
                return hoveredFloorTable;
            return selectedWaitingTable;
        }

        public void SelectHostess(HostessData hostess)
        {
            if (hostess == null) return;
            // Table-First Flow: if a seated waiting table is already locked in focus, assign immediately!
            if (selectedWaitingTable != null && AssignOrSwapHostess(hostess, selectedWaitingTable))
            {
                selectedWaitingTable = null;
                selectedHostess = null;
                return;
            }
            selectedHostess = (selectedHostess == hostess) ? null : hostess;
        }

        /// <summary>
        /// Supports BOTH Bench-First (hostess selected -> tap table) AND Table-First (tap waiting table -> tap hostess),
        /// plus Mid-Session Swap (bench-to-table or table-to-table).
        /// </summary>
        public void OnTableTapped(TableController table)
        {
            if (table == null) return;

            // One-tap direct entry into Checkout / Help / Trouble options (zero double-clicking!)
            if (table.currentState == TableState.ReadyToCheckout)
            {
                var checkout = FindAnyObjectByType<CheckoutPopupUI>(FindObjectsInactive.Include);
                if (checkout != null) { checkout.OpenForTable(table); return; }
            }
            else if (table.currentState == TableState.NeedsAttention)
            {
                var sig = FindAnyObjectByType<HandSignalPopupUI>(FindObjectsInactive.Include);
                if (sig != null) { sig.OpenForTable(table); return; }
            }

            if (selectedHostess != null)
            {
                if (table.assignedHostess == selectedHostess)
                {
                    selectedHostess = null;
                    selectedWaitingTable = null;
                    return;
                }
                if (AssignOrSwapHostess(selectedHostess, table))
                {
                    selectedHostess = null;
                    selectedWaitingTable = null;
                }
                return;
            }

            // Table-First Flow: tapping a waiting table locks it in focus, or tapping an active table selects its hostess to swap!
            if (table.currentState == TableState.WaitingForHostess && !table.isGuestWalkingIn)
                selectedWaitingTable = (selectedWaitingTable == table) ? null : table;
            else if (table.currentState == TableState.ActiveService && table.assignedHostess != null)
            {
                selectedHostess = table.assignedHostess;
                selectedWaitingTable = null;
            }
            else
                selectedWaitingTable = null;
        }

        public float GetMatchScore(HostessData hostess, CustomerData customer)
        {
            int idx = (gameManager != null && hostess != null) ? Mathf.Max(0, gameManager.roster.IndexOf(hostess)) : 0;
            return TableController.EvaluateMatchScore(hostess, customer, idx);
        }

        /// <summary>
        /// Returns cabaret-style compatibility tier using the exact 55% Service / 45% Looks formula.
        /// </summary>
        public string GetCompatibilitySymbol(HostessData hostess, CustomerData customer)
        {
            float score = GetMatchScore(hostess, customer);
            if (score >= 82f) return "S";
            if (score >= 62f) return "A";
            if (score >= 40f) return "B";
            return "C";
        }

        public bool IsHostessBusy(HostessData hostess) => GetAssignedTableNumber(hostess) > 0;

        public bool CanSwapHostess(HostessData hostess)
        {
            var t = FindAssignedTable(hostess);
            return t == null || t.currentState == TableState.ActiveService;
        }

        public TableController FindAssignedTable(HostessData hostess)
        {
            if (hostess == null || gameManager == null) return null;
            foreach (var table in gameManager.tables)
            {
                if (table != null && table.gameObject.activeInHierarchy &&
                    table.currentState != TableState.Empty &&
                    table.assignedHostess == hostess)
                {
                    return table;
                }
            }
            return null;
        }

        public bool AssignOrSwapHostess(HostessData hostess, TableController targetTable)
        {
            if (hostess == null || targetTable == null || !targetTable.CanAcceptHostess) return false;
            var srcTable = FindAssignedTable(hostess);
            if (srcTable == targetTable) return false;
            if (srcTable != null && srcTable.currentState != TableState.ActiveService) return false;

            var targetPrev = targetTable.assignedHostess;
            int idxA = gameManager != null ? Mathf.Max(0, gameManager.roster.IndexOf(hostess)) : 0;
            if (srcTable != null)
                srcTable.RemoveHostessToStandby();

            bool assigned = targetTable.AssignHostess(hostess, idxA);
            if (assigned && srcTable != null && targetPrev != null)
            {
                int idxB = gameManager != null ? Mathf.Max(0, gameManager.roster.IndexOf(targetPrev)) : 0;
                srcTable.AssignHostess(targetPrev, idxB);
            }
            return assigned;
        }

        private int GetAssignedTableNumber(HostessData hostess)
        {
            var t = FindAssignedTable(hostess);
            return t != null ? t.tableNumber : 0;
        }
    }
}
