using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// 4-choice quick-response popup for resolving a table's hand-signal request
    /// (Guest Glass, Lady's Glass, Ice, Ashtray, Menu, Towel) or Rowdy Trouble event.
    /// - Opens AUTOMATICALLY on the first click/tap on the booth (zero second tap ever needed).
    /// - Shows a crisp Red X (Cross) + "Wrong order!" feedback stamp on wrong answers,
    ///   and Concentric Circle + "Got a bonus order!" feedback on correct answers before zooming out.
    /// </summary>
    public class HandSignalPopupUI : MonoBehaviour
    {
        public GameObject panelRoot;
        public TMP_Text headerText;
        public Button guestGlassBtn;
        public Button ladysGlassBtn;
        public Button iceBtn;
        public Button ashtrayBtn;
        public Button menuBtn;
        public Button towelBtn;
        public Button serveDrinkBtn;
        public Button scoldRowdyBtn;   // Choice 0: Scold girl
        public Button apologyGiftBtn;  // Choice 1: Give apology gift
        public Button protectGirlBtn;  // Choice 2: Protect girl
        public Button securityBtn;     // Choice 3: Send guest home

        public CabaretClub.Core.ClubProgressionManager progression;
        private TableController targetTable;
        private Club3DCameraController cachedCamCtrl;
        private ClubGameManager cachedGm;
        private HostessBenchUI cachedBench;

        private ClubGameManager GetGm() => cachedGm != null ? cachedGm : (cachedGm = ClubSceneServices.Get<ClubGameManager>());
        private HostessBenchUI GetBench() => cachedBench != null ? cachedBench : (cachedBench = ClubSceneServices.Get<HostessBenchUI>(true));
        private Club3DCameraController GetCamCtrl() => cachedCamCtrl != null ? cachedCamCtrl : (cachedCamCtrl = ClubSceneServices.Get<Club3DCameraController>());

        // Result feedback overlay (Red X on wrong answer / Pink Double-Circle on correct answer)
        private GameObject resultOverlayRoot;
        private Image resultIconImage;
        private TMP_Text resultSymbolFallback;
        private TMP_Text resultBannerText;
        private Sprite spDoubleCircle;
        private Sprite spRedCross;
        private float resultHoldTimer = -1f;
        private CanvasGroup menuCanvasGroup;

        private void Awake()
        {
            if (panelRoot != null && panelRoot.GetComponent<PanelSpringReveal>() == null)
                panelRoot.AddComponent<PanelSpringReveal>();
            Bind(guestGlassBtn, HandSignalType.GuestGlass);
            Bind(ladysGlassBtn, HandSignalType.LadysGlass);
            Bind(iceBtn, HandSignalType.Ice);
            Bind(ashtrayBtn, HandSignalType.Ashtray);
            Bind(menuBtn, HandSignalType.Menu);
            Bind(towelBtn, HandSignalType.Towel);

            if (serveDrinkBtn != null)
                serveDrinkBtn.onClick.AddListener(() => { targetTable?.ResolveDrinkOrder(true); Close(); });
            if (scoldRowdyBtn != null)
                scoldRowdyBtn.onClick.AddListener(() => HandleRowdyChoice(0));
            if (apologyGiftBtn != null)
                apologyGiftBtn.onClick.AddListener(() => HandleRowdyChoice(1));
            if (protectGirlBtn != null)
                protectGirlBtn.onClick.AddListener(() => HandleRowdyChoice(2));
            if (securityBtn != null)
                securityBtn.onClick.AddListener(() => HandleRowdyChoice(3));

            NormalizeButtonSprites();
            EnsureResultFeedbackOverlay();
            CabaretUITheme.ApplyToHierarchy(transform);

            // IMPORTANT: panelRoot IS this GameObject, and the scene builder saves it inactive.
            // Awake therefore only runs on the FIRST OpenForTable() -> panelRoot.SetActive(true).
            // Hiding it here would instantly re-close the menu we are opening (camera zooms, no menu).
            if (panelRoot != null && panelRoot != gameObject && targetTable == null)
                panelRoot.SetActive(false);
        }

        private void NormalizeButtonSprites()
        {
            // Ensure no signal/trouble button looks falsely pre-highlighted before player hover/click
            Sprite boxSprite = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            Button[] btns = {
                guestGlassBtn, ladysGlassBtn, iceBtn, ashtrayBtn, menuBtn, towelBtn,
                scoldRowdyBtn, apologyGiftBtn, protectGirlBtn, securityBtn
            };
            for (int i = 0; i < btns.Length; i++)
            {
                if (btns[i] == null) continue;
                CabaretIconCatalog.EnforceMinTouchTarget(btns[i].GetComponent<RectTransform>(), 48f);
                var img = btns[i].GetComponent<Image>();
                if (img != null && boxSprite != null)
                {
                    img.sprite = boxSprite;
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = 1f;
                }
                ApplyCompactRowTypography(btns[i].transform);
            }
            AttachSignalIcon(guestGlassBtn, HandSignalType.GuestGlass);
            AttachSignalIcon(ladysGlassBtn, HandSignalType.LadysGlass);
            AttachSignalIcon(iceBtn,        HandSignalType.Ice);
            AttachSignalIcon(ashtrayBtn,    HandSignalType.Ashtray);
            AttachSignalIcon(menuBtn,       HandSignalType.Menu);
            AttachSignalIcon(towelBtn,      HandSignalType.Towel);
            if (serveDrinkBtn != null)
                ApplyCompactRowTypography(serveDrinkBtn.transform);

            if (headerText != null)
                CabaretUITheme.StylePromptHeaderBox(transform, headerText, addGapSpacer: true);
        }

        private static void AttachSignalIcon(Button btn, HandSignalType sig)
        {
            if (btn == null || btn.transform.Find("SignalIcon") != null) return;
            var sp = CabaretIconCatalog.GetHandSignalIcon(sig);
            if (sp == null) return;
            var go = new GameObject("SignalIcon", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(btn.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.04f, 0.14f);
            rt.anchorMax = new Vector2(0.20f, 0.86f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        private static void ApplyCompactRowTypography(Transform rowTransform)
        {
            if (rowTransform == null) return;
            var iconTr = rowTransform.Find("Icon");
            bool hasIcon = iconTr != null && iconTr.gameObject.activeSelf;
            if (hasIcon && iconTr.TryGetComponent<RectTransform>(out var irt))
            {
                irt.anchorMin = new Vector2(0.04f, 0.14f);
                irt.anchorMax = new Vector2(0.18f, 0.86f);
                irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;
            }
            var lbl = rowTransform.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null)
            {
                var lrt = lbl.rectTransform;
                lrt.anchorMin = new Vector2(hasIcon ? 0.21f : 0.05f, 0.04f);
                lrt.anchorMax = new Vector2(0.96f, 0.96f);
                lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
                lbl.fontSize = 27f;
                lbl.enableAutoSizing = true;
                lbl.fontSizeMin = 20f;
                lbl.fontSizeMax = 28f;
                lbl.margin = new Vector4(4f, 1f, 4f, 1f);
            }
        }

        private void ApplyCompactMenuLayout(int activeRowCount)
        {
            if (TryGetComponent<VerticalLayoutGroup>(out var vlg))
            {
                vlg.spacing = 4f;
                vlg.padding = new RectOffset(0, 0, 0, 0);
            }
            if (TryGetComponent<RectTransform>(out var popupRt))
            {
                float yMin = activeRowCount >= 6 ? 0.54f : 0.605f;
                popupRt.anchorMin = new Vector2(0.03f, yMin);
                popupRt.anchorMax = new Vector2(0.285f, 0.935f);
                popupRt.offsetMin = Vector2.zero; popupRt.offsetMax = Vector2.zero;
            }
        }

        private void EnsureResultFeedbackOverlay()
        {
            if (resultOverlayRoot != null) return;
            Canvas rootCanvas = GetComponentInParent<Canvas>();
            if (rootCanvas == null) return;

            spDoubleCircle = Resources.Load<Sprite>("UI/Icons/Match_DoubleCircle");
            spRedCross     = Resources.Load<Sprite>("UI/Icons/Match_Cross");

            resultOverlayRoot = new GameObject("HandSignalResultOverlay", typeof(RectTransform));
            resultOverlayRoot.transform.SetParent(rootCanvas.transform, false);
            var rootRt = resultOverlayRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Prominent Classic Cabaret judgment stamp (Red X or Pink Double-Circle) centered next to hostess!
            var stampObj = new GameObject("JudgmentStamp", typeof(RectTransform));
            stampObj.transform.SetParent(resultOverlayRoot.transform, false);
            var srt = stampObj.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.42f, 0.44f);
            srt.anchorMax = new Vector2(0.58f, 0.72f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;
            resultIconImage = stampObj.AddComponent<Image>();
            resultIconImage.preserveAspect = true;
            resultIconImage.raycastTarget = false;

            var symObj = new GameObject("FallbackSymbol", typeof(RectTransform));
            symObj.transform.SetParent(stampObj.transform, false);
            var symRt = symObj.GetComponent<RectTransform>();
            symRt.anchorMin = Vector2.zero;
            symRt.anchorMax = Vector2.one;
            symRt.offsetMin = Vector2.zero;
            symRt.offsetMax = Vector2.zero;
            resultSymbolFallback = symObj.AddComponent<TextMeshProUGUI>();
            resultSymbolFallback.fontSize = 110f;
            resultSymbolFallback.fontStyle = FontStyles.Bold;
            resultSymbolFallback.alignment = TextAlignmentOptions.Center;
            resultSymbolFallback.raycastTarget = false;

            // Crisp centered outcome toast banner above GuestThoughtCard (Headline + exact stat/cash/trouble deltas)
            var bannerObj = new GameObject("ResultBanner", typeof(RectTransform));
            bannerObj.transform.SetParent(resultOverlayRoot.transform, false);
            var brt = bannerObj.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.31f, 0.285f);
            brt.anchorMax = new Vector2(0.69f, 0.368f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            var bImg = bannerObj.AddComponent<Image>();
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            if (boxSp != null)
            {
                bImg.sprite = boxSp;
                bImg.type = Image.Type.Sliced;
                bImg.pixelsPerUnitMultiplier = 1f;
                bImg.color = Color.white;
            }
            else
            {
                bImg.color = new Color(0.06f, 0.03f, 0.05f, 0.92f);
            }
            bImg.raycastTarget = false;

            var txtObj = new GameObject("BannerText", typeof(RectTransform));
            txtObj.transform.SetParent(bannerObj.transform, false);
            var trt = txtObj.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.03f, 0.05f);
            trt.anchorMax = new Vector2(0.97f, 0.95f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            resultBannerText = txtObj.AddComponent<TextMeshProUGUI>();
            resultBannerText.fontSize = 27f;
            resultBannerText.enableAutoSizing = true;
            resultBannerText.fontSizeMin = 18f;
            resultBannerText.fontSizeMax = 28f;
            resultBannerText.margin = new Vector4(4f, 2f, 4f, 2f);
            resultBannerText.lineSpacing = 2f;
            resultBannerText.alignment = TextAlignmentOptions.Center;
            resultBannerText.raycastTarget = false;

            CabaretUITheme.ApplyToHierarchy(resultOverlayRoot.transform);
            resultOverlayRoot.SetActive(false);
        }

        public void OpenForTable(TableController table)
        {
            var shiftGm = GetGm();
            if (shiftGm != null && (!shiftGm.isShiftRunning || shiftGm.isClosingShift))
                return;
            if (table == null || table.currentState != TableState.NeedsAttention)
                return;

            // Cancel any lingering post-answer result hold from a previous booth
            if (resultHoldTimer > 0f)
            {
                resultHoldTimer = -1f;
                if (resultOverlayRoot != null) resultOverlayRoot.SetActive(false);
            }
            if (targetTable != null && targetTable != table)
                targetTable.isPopupOpen = false;

            if (table == null) return;
            bool isRowdy = table.isRowdyEvent;
            bool showSignals = !isRowdy && table.activeSignal.HasValue;
            bool hasDrink = !isRowdy && table.activeDrinkOrder != null && serveDrinkBtn != null;
            if (!isRowdy && !showSignals && !hasDrink) return;

            targetTable = table;
            targetTable.isPopupOpen = true;

            // Authentic Classic Cabaret 4-Choice Randomized Hand Signal Menu (1 correct signal + 3 random decoys, shuffled!)
            Button[] allSignalBtns = { guestGlassBtn, ladysGlassBtn, iceBtn, ashtrayBtn, menuBtn, towelBtn };
            if (showSignals)
            {
                int correctIdx = Mathf.Clamp((int)table.activeSignal.Value, 0, allSignalBtns.Length - 1);
                var decoys = new List<int>(5);
                for (int i = 0; i < allSignalBtns.Length; i++)
                    if (i != correctIdx) decoys.Add(i);

                var chosenList = new List<int>(4) { correctIdx };
                for (int k = 0; k < 3 && decoys.Count > 0; k++)
                {
                    int r = Random.Range(0, decoys.Count);
                    chosenList.Add(decoys[r]);
                    decoys.RemoveAt(r);
                }

                // Fisher-Yates shuffle so the correct signal isn't stuck in predictable top/bottom slots
                for (int s = chosenList.Count - 1; s > 0; s--)
                {
                    int swap = Random.Range(0, s + 1);
                    (chosenList[s], chosenList[swap]) = (chosenList[swap], chosenList[s]);
                }

                var chosenSet = new HashSet<int>(chosenList);
                for (int i = 0; i < allSignalBtns.Length; i++)
                {
                    if (allSignalBtns[i] != null)
                        allSignalBtns[i].gameObject.SetActive(chosenSet.Contains(i));
                }
                int optionStartIdx = transform.Find("HeaderSpacer") != null ? 2 : 1; // Index 0 = HeaderBox, 1 = HeaderSpacer
                for (int order = 0; order < chosenList.Count; order++)
                {
                    var btn = allSignalBtns[chosenList[order]];
                    if (btn != null) btn.transform.SetSiblingIndex(order + optionStartIdx);
                }
            }
            else
            {
                for (int i = 0; i < allSignalBtns.Length; i++)
                    if (allSignalBtns[i] != null) allSignalBtns[i].gameObject.SetActive(false);
            }
            if (serveDrinkBtn != null)  serveDrinkBtn.gameObject.SetActive(!isRowdy && table.activeDrinkOrder != null);
            if (scoldRowdyBtn != null)  scoldRowdyBtn.gameObject.SetActive(isRowdy);
            if (apologyGiftBtn != null)
            {
                apologyGiftBtn.gameObject.SetActive(isRowdy);
                if (isRowdy)
                {
                    int giftCost = table.GetApologyGiftCost();
                    var gm = GetGm();
                    bool canAfford = gm == null || gm.CanAffordShiftExpense(giftCost);
                    apologyGiftBtn.interactable = canAfford;
                    var cb = apologyGiftBtn.colors;
                    cb.disabledColor = new Color(0.28f, 0.28f, 0.32f, 0.55f);
                    apologyGiftBtn.colors = cb;
                    var lbl = apologyGiftBtn.GetComponentInChildren<TMP_Text>(true);
                    if (lbl != null)
                    {
                        lbl.text = $"Give apology gift (¥{giftCost:N0})";
                        lbl.color = canAfford ? Color.white : new Color(0.50f, 0.50f, 0.54f, 0.65f);
                    }
                }
            }
            if (protectGirlBtn != null) protectGirlBtn.gameObject.SetActive(isRowdy);
            if (securityBtn != null)    securityBtn.gameObject.SetActive(isRowdy);

            if (headerText != null)
            {
                headerText.text = isRowdy
                    ? "Looks like trouble."
                    : "She's giving a signal.";
            }

            var bench = GetBench();
            if (bench != null) bench.SetZoomedPopupContext(table, showGuestCard: true);

            // Keep top-left Classic Cabaret choice menu compact around crisp large text
            int activeRows = 1 + (showSignals ? 4 : 0) + (!isRowdy && table.activeDrinkOrder != null && serveDrinkBtn != null ? 1 : 0) + (isRowdy ? 4 : 0);
            ApplyCompactMenuLayout(activeRows);

            // Pop up the menu of options AUTOMATICALLY & IMMEDIATELY on the first click!
            SetMenuVisibleForHold(true);
            if (panelRoot != null)
                panelRoot.SetActive(true);

            StartHostessSignalPlayback(table, showSignals);
            if (isRowdy)
                CabaretClub.Audio.ClubAudioEvents.Instance?.PlayTroubleZoomCue();

            GetCamCtrl();
            if (cachedCamCtrl != null)
            {
                cachedCamCtrl.ZoomToBooth(table.transform, isHandSignal: showSignals, onArrived: () =>
                {
                    if (targetTable == table && showSignals)
                        StartHostessSignalPlayback(table, true);
                });
            }
        }

        private static void StartHostessSignalPlayback(TableController table, bool showSignals)
        {
            if (!showSignals || table == null) return;
            var vis = table.GetComponent<Booth3DVisuals>();
            if (vis != null && vis.hostessMover != null)
            {
                var hPose = vis.hostessMover.GetComponent<CabaretVrmPoseDriver>();
                if (hPose != null) hPose.TriggerHandSignalTwoPass();
            }
        }

        private void Update()
        {
            if (resultHoldTimer > 0f)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                resultHoldTimer -= dt;
                if (resultOverlayRoot != null && resultIconImage != null)
                {
                    float pop = resultHoldTimer > 0.77f
                        ? Mathf.Lerp(1.28f, 1.0f, (0.95f - resultHoldTimer) / 0.18f)
                        : 1.0f;
                    resultIconImage.rectTransform.localScale = Vector3.one * pop;
                }
                if (resultHoldTimer <= 0.72f && Input.GetMouseButtonDown(0))
                    resultHoldTimer = 0f;
                if (resultHoldTimer <= 0f)
                {
                    resultHoldTimer = -1f;
                    if (resultOverlayRoot != null) resultOverlayRoot.SetActive(false);
                    Close();
                }
                return;
            }

            if (targetTable == null) return;
            if (panelRoot == null || !panelRoot.activeSelf) return;

            if (targetTable.currentState != TableState.NeedsAttention)
                Close();
        }

        public void Close()
        {
            resultHoldTimer = -1f;
            if (resultOverlayRoot != null)
                resultOverlayRoot.SetActive(false);

            if (targetTable != null)
            {
                targetTable.isPopupOpen = false;
                var vis = targetTable.GetComponent<Booth3DVisuals>();
                if (vis != null && vis.hostessMover != null)
                {
                    var hPose = vis.hostessMover.GetComponent<CabaretVrmPoseDriver>();
                    if (hPose != null) hPose.StopHandSignalTwoPass();
                }
            }

            GetCamCtrl();
            if (cachedCamCtrl != null) cachedCamCtrl.ClearBoothZoom();

            var bench = GetBench();
            if (bench != null)
            {
                if (!bench.gameObject.activeSelf) bench.gameObject.SetActive(true);
                bench.SetZoomedPopupContext(null, false);
            }

            targetTable = null;
            SetMenuVisibleForHold(true);
            if (panelRoot != null)
                panelRoot.SetActive(false);
        }

        private void SetMenuVisibleForHold(bool visible)
        {
            if (menuCanvasGroup == null)
            {
                GameObject target = panelRoot != null ? panelRoot : gameObject;
                menuCanvasGroup = target.GetComponent<CanvasGroup>();
                if (menuCanvasGroup == null) menuCanvasGroup = target.AddComponent<CanvasGroup>();
            }
            if (menuCanvasGroup != null)
            {
                menuCanvasGroup.alpha = visible ? 1f : 0f;
                menuCanvasGroup.blocksRaycasts = visible;
                menuCanvasGroup.interactable = visible;
            }
        }

        private void HandleRowdyChoice(int choiceIndex)
        {
            if (targetTable == null)
            {
                Close();
                return;
            }
            int tNum = targetTable.tableNumber;
            int apologyCost = choiceIndex == 1 ? targetTable.GetApologyGiftCost() : 0;
            var gm = ClubSceneServices.Get<ClubGameManager>();
            if (choiceIndex == 1 && gm != null && !gm.SpendShiftExpense(apologyCost, ClubGameManager.ShiftExpenseCategory.GuestGift))
                return;

            targetTable.ResolveRowdy(choiceIndex);

            string headline;
            string detail;
            bool isPositive = true;
            string logMsg;
            switch (choiceIndex)
            {
                case 0: // Scold girl
                    headline = "Guest calmed down!";
                    detail = "<color=#88FFAA>Mood +22</color>  ·  <color=#FF8866>Girl HP -14</color>  ·  <color=#88DDFF>Trouble Cleared</color>";
                    logMsg = $"Table No. {tNum}: Scolded girl (Mood +22, Girl HP -14).";
                    break;
                case 1: // Give apology gift (deducts real club/shift funds)
                    headline = "Apology gift accepted!";
                    detail = $"<color=#FF9966>-¥{apologyCost:N0}</color>  ·  <color=#88FFAA>Mood +30</color>  ·  <color=#FF99CC>Girl HP Protected</color>";
                    logMsg = $"Table No. {tNum}: Apology gift calmed guest (-¥{apologyCost:N0}, Mood +30).";
                    break;
                case 2: // Protect girl
                    headline = "Protected hostess!";
                    detail = "<color=#88FFAA>Girl HP Protected</color>  ·  <color=#FFE066>Guest Sent Away</color>  ·  <color=#88DDFF>Trouble Cleared</color>";
                    logMsg = $"Table No. {tNum}: Protected hostess (No HP lost, guest left).";
                    break;
                default: // 3 = Send guest home
                    isPositive = false;
                    headline = "Security escorted guest out.";
                    detail = "<color=#88DDFF>Trouble Cleared</color>  ·  <color=#CCCCCC>Table Emptied</color>";
                    logMsg = $"Table No. {tNum}: Guest escorted out by security.";
                    break;
            }

            GetGm()?.LogClubEvent(logMsg);
            SetMenuVisibleForHold(false);
            ShowOutcomeFeedback(showStamp: true, isPositive: isPositive, headline: headline, deltaDetail: detail);
        }

        private void Bind(Button btn, HandSignalType signal)
        {
            if (btn == null) return;
            btn.onClick.AddListener(() =>
            {
                if (targetTable == null || !targetTable.activeSignal.HasValue)
                {
                    Close();
                    return;
                }

                int tNum = targetTable.tableNumber;
                float ecoScale = GetGm()?.GetEconomyScale() ?? 0.068f;
                int bonusOrder = TableController.GetBonusOrderPayout(targetTable.currentCustomer, ecoScale);

                bool isCorrect = targetTable.activeSignal.Value == signal;
                targetTable.ResolveHandSignal(signal);

                string headline = isCorrect ? "Got a bonus order!" : "Wrong order!";
                string detail = isCorrect
                    ? $"<color=#FFE066>+¥{bonusOrder:N0}</color>  ·  <color=#88FFAA>Mood +20</color>  ·  <color=#88DDFF>Champagne +12%</color>"
                    : "";
                string logMsg = isCorrect
                    ? $"<color=#88FFAA>Table No. {tNum}: Bonus order! (+¥{bonusOrder:N0}, Mood +20)</color>"
                    : $"<color=#FF6677>Table No. {tNum}: Wrong order!</color>";

                GetGm()?.LogClubEvent(logMsg);
                SetMenuVisibleForHold(false);
                ShowOutcomeFeedback(showStamp: true, isPositive: isCorrect, headline: headline, deltaDetail: detail);
            });
        }

        private void ShowOutcomeFeedback(bool showStamp, bool isPositive, string headline, string deltaDetail)
        {
            EnsureResultFeedbackOverlay();
            if (resultOverlayRoot == null)
            {
                Close();
                return;
            }

            resultOverlayRoot.transform.SetAsLastSibling();
            resultOverlayRoot.SetActive(true);
            resultHoldTimer = 0.95f;

            Sprite icon = isPositive ? spDoubleCircle : spRedCross;
            if (resultIconImage != null)
            {
                resultIconImage.sprite = showStamp ? icon : null;
                resultIconImage.color = (showStamp && icon != null) ? Color.white : Color.clear;
                resultIconImage.rectTransform.localScale = Vector3.one * 1.28f;
            }
            if (resultSymbolFallback != null)
            {
                resultSymbolFallback.gameObject.SetActive(showStamp && icon == null);
                resultSymbolFallback.text = isPositive ? "★" : "×";
                resultSymbolFallback.color = isPositive
                    ? new Color(1.00f, 0.843f, 0.00f, 1f)
                    : new Color(0.906f, 0.298f, 0.235f, 1f);
            }
            if (resultBannerText != null)
            {
                resultBannerText.text = $"<b>{headline}</b>\n<size=20>{deltaDetail}</size>";
                resultBannerText.color = isPositive
                    ? new Color(1f, 0.96f, 0.84f, 1f)
                    : new Color(1f, 0.56f, 0.58f, 1f);
            }
        }
    }
}
