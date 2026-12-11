using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// Authentic Classic Cabaret Club 2-Slot Visual Booth Speech Bubble:
    /// - Crisp 1px hairline border + downward speech-bubble V-tail ("▼").
    /// - Separate thin-bordered dark-rose alert pill ("Check please!" / "Help please!" / "Trouble!") above Service header.
    /// - High-contrast Flare-Sans header (TALK / PARTY / LOVE / SKILL) + Clean Sans numerals/labels.
    /// - Bottom indicator strip: [Red Pie Moon] + [Red-Circle White Hand-Up Icon ✋] + [Crimson 7..1 Countdown Box].
    /// </summary>
    public class BoothWorldHUD : MonoBehaviour, IPointerClickHandler
    {
        public TableController table;
        public HostessBenchUI benchUI;
        public GameObject hudPanelRoot;

        [Header("Classic Cabaret 2-Slot Visual References")]
        public Image bubbleBg;
        public Image bubbleTailImage;
        public GameObject alertPillRoot;
        public Image handUpAlertIcon;
        public GameObject countdownBadgeRoot;
        public TMP_Text countdownBadgeText;
        public TMP_Text serviceHeaderText;
        public Image hostessPortrait;
        public TMP_Text leftOpenText;
        public Image guestMoodIcon;
        public TMP_Text rightOpenText;
        public TMP_Text affluenceBadge;
        public TMP_Text compatibilityBadge;
        public TMP_Text helpBannerText;
        public Image radialPieTimer;

        [Header("Screen-Space Tracking")]
        public Transform worldAnchor;
        public Vector3 worldOffset = new Vector3(0f, 2.38f, 0.55f);
        public bool useScreenSpaceOverlay = false;

        private Camera mainCam;
        private Club3DCameraController camCtrl;
        private RectTransform selfRect;
        private RectTransform parentCanvasRect;
        private Sprite spPurple, spGreen, spOrange, spRed;
        private Sprite spMatchDouble, spMatchCircle, spMatchTri, spMatchCross;
        private Sprite spBubbleNormal, spBubbleGold;
        private Image matchPreviewIcon;
        private TMP_Text floatingPopupText;
        private float floatingPopupTimer = -1f;
        private ClubGameManager cachedGm;
        private string lastPortraitId;
        private float swapPunchTimer = -1f;
        private int lastDisplayedCountdown = -1;

        private GameObject drinkOrderRoot;
        private Image drinkOrderBg;
        private TMP_Text drinkOrderLabel;
        private TMP_Text drinkOrderTimerTxt;

        public void ShowFloatingBonus(string text, Color color)
        {
            if (floatingPopupText == null) return;
            floatingPopupText.text = text;
            floatingPopupText.color = color;
            floatingPopupText.gameObject.SetActive(true);
            floatingPopupTimer = 1.15f;
        }

        private void Start()
        {
            if (countdownBadgeRoot != null && countdownBadgeRoot.GetComponent<Canvas>() == null)
            {
                var c = countdownBadgeRoot.AddComponent<Canvas>();
                c.overrideSorting = false;
                c.pixelPerfect = false;
            }
            if (radialPieTimer != null && radialPieTimer.gameObject.GetComponent<Canvas>() == null)
            {
                var c = radialPieTimer.gameObject.AddComponent<Canvas>();
                c.overrideSorting = false;
                c.pixelPerfect = false;
            }
            mainCam = Camera.main;
            if (mainCam != null) camCtrl = mainCam.GetComponent<Club3DCameraController>();
            cachedGm = ClubSceneServices.Get<ClubGameManager>();
            selfRect = GetComponent<RectTransform>();
            if (transform.parent != null) parentCanvasRect = transform.parent.GetComponent<RectTransform>();
            if (worldAnchor == null && table != null) worldAnchor = table.transform;

            spPurple = Resources.Load<Sprite>("UI/Icons/Mood_PurpleHappy");
            spGreen  = Resources.Load<Sprite>("UI/Icons/Mood_GreenHappy");
            spOrange = Resources.Load<Sprite>("UI/Icons/Mood_OrangeNeutral");
            spRed    = Resources.Load<Sprite>("UI/Icons/Mood_RedAngry");

            spMatchDouble  = Resources.Load<Sprite>("UI/Icons/Match_DoubleCircle");
            spMatchCircle  = Resources.Load<Sprite>("UI/Icons/Match_Circle");
            spMatchTri     = Resources.Load<Sprite>("UI/Icons/Match_Triangle");
            spMatchCross   = Resources.Load<Sprite>("UI/Icons/Match_Cross");
            spBubbleNormal = Resources.Load<Sprite>("UI/Cabaret_Bubble");
            spBubbleGold   = Resources.Load<Sprite>("UI/Cabaret_BubbleGold");

            EnsureCabaretBubbleChrome();
            CabaretUITheme.ApplyToHierarchy(transform);
        }

        private void EnsureCabaretBubbleChrome()
        {
            if (hudPanelRoot == null) return;

            if (bubbleBg != null && spBubbleNormal != null)
            {
                bubbleBg.sprite = spBubbleNormal;
                bubbleBg.type = Image.Type.Sliced;
                bubbleBg.pixelsPerUnitMultiplier = 1f;
            }

            // 1. Downward speech-bubble pointer tail ("▼") at bottom-center (exact Classic Cabaret silhouette!)
            if (bubbleTailImage == null)
            {
                var tailTr = hudPanelRoot.transform.Find("BubbleTail");
                if (tailTr != null) bubbleTailImage = tailTr.GetComponent<Image>();
            }
            if (bubbleTailImage == null)
            {
                var tailSp = Resources.Load<Sprite>("UI/Cabaret_TailDown");
                if (tailSp != null)
                {
                    var tailObj = new GameObject("BubbleTail", typeof(RectTransform));
                    tailObj.transform.SetParent(hudPanelRoot.transform, false);
                    var trt = tailObj.GetComponent<RectTransform>();
                    trt.anchorMin = new Vector2(0.43f, -0.19f);
                    trt.anchorMax = new Vector2(0.57f, 0.02f);
                    trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
                    bubbleTailImage = tailObj.AddComponent<Image>();
                    bubbleTailImage.sprite = tailSp;
                    bubbleTailImage.preserveAspect = true;
                    bubbleTailImage.raycastTarget = false;
                }
            }

            // 2. Crisp 1px thin-bordered dark-rose Alert Pill behind "Check please!" / "Help please!" / "Trouble!"
            if (alertPillRoot == null && helpBannerText != null)
            {
                var existingPill = hudPanelRoot.transform.Find("AlertPillBox");
                if (existingPill != null)
                {
                    alertPillRoot = existingPill.gameObject;
                }
                else
                {
                    var pillSp = Resources.Load<Sprite>("UI/Cabaret_AlertPill") ?? Resources.Load<Sprite>("UI/Studio_HairlineBox");
                    alertPillRoot = new GameObject("AlertPillBox", typeof(RectTransform));
                    alertPillRoot.transform.SetParent(hudPanelRoot.transform, false);
                    var prt = alertPillRoot.GetComponent<RectTransform>();
                    prt.anchorMin = new Vector2(0.02f, 1.32f);
                    prt.anchorMax = new Vector2(0.98f, 1.63f);
                    prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
                    var pImg = alertPillRoot.AddComponent<Image>();
                    if (pillSp != null) { pImg.sprite = pillSp; pImg.type = Image.Type.Sliced; pImg.pixelsPerUnitMultiplier = 1f; }
                    pImg.color = Color.white;
                    pImg.raycastTarget = false;

                    helpBannerText.transform.SetParent(alertPillRoot.transform, false);
                    var hrt = helpBannerText.rectTransform;
                    hrt.anchorMin = new Vector2(0.03f, 0.03f);
                    hrt.anchorMax = new Vector2(0.97f, 0.97f);
                    hrt.offsetMin = Vector2.zero; hrt.offsetMax = Vector2.zero;
                    helpBannerText.fontSize = 21f;
                    helpBannerText.enableAutoSizing = true;
                    helpBannerText.fontSizeMin = 15f;
                    helpBannerText.fontSizeMax = 22f;
                    helpBannerText.margin = new Vector4(2f, 0f, 2f, 0f);
                    alertPillRoot.SetActive(false);
                }
            }

            // 3. Red-Circle White Raised-Hand ("✋") Icon right beside the Red Pie Moon!
            if (handUpAlertIcon == null)
            {
                var existingHand = hudPanelRoot.transform.Find("HandUpIcon");
                if (existingHand != null) handUpAlertIcon = existingHand.GetComponent<Image>();
            }
            if (handUpAlertIcon == null)
            {
                var handSp = Resources.Load<Sprite>("UI/Icons/Icon_HandUp");
                if (handSp != null)
                {
                    var handObj = new GameObject("HandUpIcon", typeof(RectTransform));
                    handObj.transform.SetParent(hudPanelRoot.transform, false);
                    var hrt = handObj.GetComponent<RectTransform>();
                    hrt.anchorMin = new Vector2(0.24f, -0.35f);
                    hrt.anchorMax = new Vector2(0.41f, -0.02f);
                    hrt.offsetMin = Vector2.zero; hrt.offsetMax = Vector2.zero;
                    handUpAlertIcon = handObj.AddComponent<Image>();
                    handUpAlertIcon.sprite = handSp;
                    handUpAlertIcon.preserveAspect = true;
                    handUpAlertIcon.raycastTarget = false;
                    handObj.SetActive(false);
                }
            }

            // 4. Crimson Thin-Bordered [7]..[1] Countdown Box (right next to Hand-Up icon or centered when Waiting!)
            if (countdownBadgeRoot == null)
            {
                var existingBadge = hudPanelRoot.transform.Find("CountdownBadge");
                if (existingBadge != null)
                {
                    countdownBadgeRoot = existingBadge.gameObject;
                    countdownBadgeText = countdownBadgeRoot.GetComponentInChildren<TMP_Text>(true);
                }
            }
            if (countdownBadgeRoot == null)
            {
                var badgeSp = Resources.Load<Sprite>("UI/Cabaret_CountBadge") ?? Resources.Load<Sprite>("UI/Studio_HairlineBox");
                countdownBadgeRoot = new GameObject("CountdownBadge", typeof(RectTransform));
                countdownBadgeRoot.transform.SetParent(hudPanelRoot.transform, false);
                var brt = countdownBadgeRoot.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.42f, -0.34f);
                brt.anchorMax = new Vector2(0.60f, -0.03f);
                brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
                var bImg = countdownBadgeRoot.AddComponent<Image>();
                if (badgeSp != null) { bImg.sprite = badgeSp; bImg.type = Image.Type.Sliced; bImg.pixelsPerUnitMultiplier = 1f; }
                bImg.color = Color.white;
                bImg.raycastTarget = false;

                var cTxtObj = new GameObject("CountTxt", typeof(RectTransform));
                cTxtObj.transform.SetParent(countdownBadgeRoot.transform, false);
                var crt = cTxtObj.GetComponent<RectTransform>();
                crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one;
                crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
                countdownBadgeText = cTxtObj.AddComponent<TextMeshProUGUI>();
                countdownBadgeText.fontSize = 19f;
                countdownBadgeText.enableAutoSizing = true;
                countdownBadgeText.fontSizeMin = 14f;
                countdownBadgeText.fontSizeMax = 20f;
                countdownBadgeText.margin = Vector4.zero;
                countdownBadgeText.color = Color.white;
                countdownBadgeText.alignment = TextAlignmentOptions.Center;
                countdownBadgeText.raycastTarget = false;
                countdownBadgeRoot.SetActive(false);
            }

            if (serviceHeaderText != null)
            {
                serviceHeaderText.fontSize = 25f;
                serviceHeaderText.enableAutoSizing = true;
                serviceHeaderText.fontSizeMin = 18f;
                serviceHeaderText.fontSizeMax = 26f;
                serviceHeaderText.margin = Vector4.zero;
            }
            if (affluenceBadge != null)
            {
                affluenceBadge.fontSize = 16f;
                affluenceBadge.enableAutoSizing = true;
                affluenceBadge.fontSizeMin = 12f;
                affluenceBadge.fontSizeMax = 17f;
                affluenceBadge.margin = Vector4.zero;
            }
            if (leftOpenText != null) { leftOpenText.fontSize = 18f; leftOpenText.fontSizeMax = 18f; leftOpenText.margin = Vector4.zero; }
            if (rightOpenText != null) { rightOpenText.fontSize = 18f; rightOpenText.fontSizeMax = 18f; rightOpenText.margin = Vector4.zero; }

            // Style table number badge like Classic Cabaret (clean white square in top-left of LeftSlot with dark numeral)
            var leftSlot = hudPanelRoot.transform.Find("LeftSlot");
            if (leftSlot != null)
            {
                var lImg = leftSlot.GetComponent<Image>();
                var thinCell = Resources.Load<Sprite>("UI/Studio_ThinCell");
                if (lImg != null && thinCell != null) { lImg.sprite = thinCell; lImg.pixelsPerUnitMultiplier = 1f; }
                var numBadge = leftSlot.Find("NumBadge");
                if (numBadge != null)
                {
                    var nbImg = numBadge.GetComponent<Image>();
                    if (nbImg != null) { nbImg.sprite = null; nbImg.color = new Color(0.95f, 0.95f, 0.96f, 0.94f); }
                    var nbTxt = numBadge.GetComponentInChildren<TMP_Text>(true);
                    if (nbTxt != null) { nbTxt.color = new Color(0.10f, 0.10f, 0.12f, 1f); nbTxt.fontSize = 13f; nbTxt.fontStyle = FontStyles.Bold; }
                }
            }
            var rightSlot = hudPanelRoot.transform.Find("RightSlot");
            if (rightSlot != null)
            {
                var rImg = rightSlot.GetComponent<Image>();
                var thinCell = Resources.Load<Sprite>("UI/Studio_ThinCell");
                if (rImg != null && thinCell != null) { rImg.sprite = thinCell; rImg.pixelsPerUnitMultiplier = 1f; }
            }

            if (radialPieTimer != null)
                radialPieTimer.raycastTarget = false;

            // 5. Match Preview Icon (◎ / ○ / △ / ✕)
            if (spMatchDouble != null && matchPreviewIcon == null)
            {
                var iconObj = new GameObject("MatchPreviewIcon", typeof(RectTransform));
                iconObj.transform.SetParent(hudPanelRoot.transform, false);
                var rt = iconObj.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.06f, 0.14f);
                rt.anchorMax = new Vector2(0.46f, 0.86f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                matchPreviewIcon = iconObj.AddComponent<Image>();
                matchPreviewIcon.preserveAspect = true;
                matchPreviewIcon.raycastTarget = false;
                iconObj.SetActive(false);
            }

            // 6. Floating "+♥" / "✕ Missed!" bonus text
            if (floatingPopupText == null)
            {
                var popObj = new GameObject("FloatingBonusText", typeof(RectTransform));
                popObj.transform.SetParent(hudPanelRoot.transform, false);
                var prt = popObj.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.76f, 0.32f);
                prt.anchorMax = new Vector2(1.60f, 0.96f);
                prt.offsetMin = Vector2.zero;
                prt.offsetMax = Vector2.zero;
                floatingPopupText = popObj.AddComponent<TextMeshProUGUI>();
                floatingPopupText.fontSize = 20f;
                floatingPopupText.fontStyle = FontStyles.Bold;
                floatingPopupText.alignment = TextAlignmentOptions.Left;
                floatingPopupText.raycastTarget = false;
                popObj.SetActive(false);
            }

            // 7. Top-Right Drink Order Bubble (non-colliding with NeedsAttention / Mood ring)
            if (drinkOrderRoot == null)
            {
                drinkOrderRoot = new GameObject("DrinkOrderBubble", typeof(RectTransform));
                drinkOrderRoot.transform.SetParent(hudPanelRoot.transform, false);
                var drt = drinkOrderRoot.GetComponent<RectTransform>();
                drt.anchorMin = new Vector2(0.76f, 0.72f);
                drt.anchorMax = new Vector2(1.18f, 1.15f);
                drt.offsetMin = Vector2.zero;
                drt.offsetMax = Vector2.zero;
                drinkOrderBg = drinkOrderRoot.AddComponent<Image>();
                drinkOrderBg.color = new Color(0.18f, 0.08f, 0.24f, 0.96f);
                drinkOrderBg.raycastTarget = false;

                var lblGo = new GameObject("DrinkLbl", typeof(RectTransform));
                lblGo.transform.SetParent(drinkOrderRoot.transform, false);
                var lrt = lblGo.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0.06f, 0.40f); lrt.anchorMax = new Vector2(0.94f, 0.94f);
                lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
                drinkOrderLabel = lblGo.AddComponent<TextMeshProUGUI>();
                drinkOrderLabel.fontSize = 12f;
                drinkOrderLabel.fontStyle = FontStyles.Bold;
                drinkOrderLabel.color = Color.white;
                drinkOrderLabel.alignment = TextAlignmentOptions.Center;
                drinkOrderLabel.raycastTarget = false;

                var tmGo = new GameObject("DrinkTimer", typeof(RectTransform));
                tmGo.transform.SetParent(drinkOrderRoot.transform, false);
                var trt = tmGo.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0.06f, 0.04f); trt.anchorMax = new Vector2(0.94f, 0.44f);
                trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
                drinkOrderTimerTxt = tmGo.AddComponent<TextMeshProUGUI>();
                drinkOrderTimerTxt.fontSize = 12f;
                drinkOrderTimerTxt.fontStyle = FontStyles.Bold;
                drinkOrderTimerTxt.color = Color.white;
                drinkOrderTimerTxt.alignment = TextAlignmentOptions.Center;
                drinkOrderTimerTxt.raycastTarget = false;
                drinkOrderRoot.SetActive(false);
            }
            }
        }

        private void LateUpdate()
        {
            if (hudPanelRoot != null)
            {
                if (table == null)
                {
                    if (hudPanelRoot.activeSelf) hudPanelRoot.SetActive(false);
                    return;
                }

                bool shiftActive  = cachedGm == null || cachedGm.isShiftRunning;
                bool showcase     = camCtrl != null && camCtrl.cinematicShowcase;
                bool zoomed       = camCtrl != null && camCtrl.IsZoomedIntoBooth;
                bool zoomedTarget = zoomed && camCtrl.ZoomTargetBooth == table.transform;
                bool active       = shiftActive && !showcase && (!zoomed || zoomedTarget) && table.gameObject.activeInHierarchy;

                if (active && useScreenSpaceOverlay && mainCam != null && worldAnchor != null && selfRect != null && parentCanvasRect != null)
                {
                    bool isBackRow = worldAnchor.position.z >= 0.0f;
                    Vector3 effOffset = zoomedTarget
                        ? new Vector3(worldOffset.x, 2.25f, worldOffset.z)
                        : new Vector3(worldOffset.x, isBackRow ? 2.60f : 1.96f, worldOffset.z);
                    Vector3 sp = mainCam.WorldToScreenPoint(worldAnchor.position + effOffset);
                    if (sp.z < 0.1f) active = false;
                    else
                    {
                        if (zoomedTarget)
                        {
                            // Keep zoomed booth bubble crisp near top-center below Time Left (matching Classic Cabaret!)
                            sp.x = Mathf.Clamp(sp.x, Screen.width * 0.36f, Screen.width * 0.76f);
                            sp.y = Mathf.Clamp(sp.y, Screen.height * 0.62f, Screen.height * 0.80f);
                        }
                        else
                        {
                            sp.x = Mathf.Clamp(sp.x, Screen.width * 0.155f, Screen.width * 0.925f);
                            sp.y = Mathf.Min(sp.y, Screen.height * 0.835f);
                        }
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(parentCanvasRect, sp, null, out Vector2 localPt);
                        selfRect.anchoredPosition = localPt;
                        if (camCtrl != null)
                        {
                            float zoomOutT = Mathf.InverseLerp(0f, camCtrl.maxZoomOffset, camCtrl.zoomOffset);
                            float hudScale = zoomedTarget ? 0.94f : Mathf.Lerp(1.0f, 0.86f, zoomOutT);
                            selfRect.localScale = Vector3.one * hudScale;
                        }
                    }
                }
                else if (!useScreenSpaceOverlay && mainCam != null)
                {
                    transform.rotation = mainCam.transform.rotation;
                }

                if (hudPanelRoot.activeSelf != active)
                    hudPanelRoot.SetActive(active);
                if (!active) return;
            }
            if (table == null) return;

            bool isEmpty    = table.currentState == TableState.Empty || table.currentCustomer == null || table.isGuestWalkingIn;
            bool hasHostess = !isEmpty && table.assignedHostess != null;
            bool needHelp   = !isEmpty && table.currentState == TableState.NeedsAttention;
            bool checkOut   = !isEmpty && table.currentState == TableState.ReadyToCheckout;
            bool waiting    = !isEmpty && table.currentState == TableState.WaitingForHostess;

            // 1. Bubble Tint & Service Desire Header (Classic Cabaret: dark smoky charcoal when Open; emerald/olive-gold/magenta/teal when Seated; glowing gold on Help/Fever!)
            if (isEmpty)
            {
                if (bubbleBg != null)
                {
                    if (spBubbleNormal != null && bubbleBg.sprite != spBubbleNormal) bubbleBg.sprite = spBubbleNormal;
                    bubbleBg.color = new Color(0.82f, 0.82f, 0.85f, 0.86f);
                }
                if (bubbleTailImage != null) bubbleTailImage.color = new Color(0.82f, 0.82f, 0.85f, 0.86f);
                if (serviceHeaderText != null) serviceHeaderText.gameObject.SetActive(false);
            }
            else
            {
                bool isReq = !string.IsNullOrEmpty(table.currentCustomer.requestedHostessName);
                bool isFocused = benchUI != null && benchUI.selectedWaitingTable == table;
                Color svcHdrCol = isReq ? new Color(1.00f, 0.88f, 0.45f) : table.currentCustomer.preferredService switch
                {
                    ServiceStat.Party => new Color(0.98f, 0.90f, 0.56f),
                    ServiceStat.Love  => new Color(1.00f, 0.58f, 0.84f),
                    ServiceStat.Skill => new Color(0.56f, 0.98f, 0.66f),
                    _                 => new Color(0.56f, 0.90f, 1.00f)
                };
                Color svcBubbleCol = table.currentCustomer.preferredService switch
                {
                    ServiceStat.Party => new Color(0.76f, 0.72f, 0.34f, 0.94f),
                    ServiceStat.Love  => new Color(0.78f, 0.36f, 0.62f, 0.94f),
                    ServiceStat.Skill => new Color(0.26f, 0.78f, 0.42f, 0.94f),
                    _                 => new Color(0.28f, 0.66f, 0.82f, 0.94f)
                };

                bool feverActive = cachedGm != null && cachedGm.isFeverActive && table.isInFever && hasHostess;
                Color finalBubbleCol;
                bool useGoldSprite = feverActive || needHelp || isFocused;
                if (feverActive)
                {
                    float shimmer = 0.5f + 0.5f * Mathf.Sin(Time.time * 10f + table.tableNumber * 1.1f);
                    finalBubbleCol = Color.Lerp(new Color(1.00f, 0.88f, 0.35f, 1f), new Color(1.00f, 0.98f, 0.72f, 1f), shimmer);
                }
                else if (needHelp)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 7.5f);
                    finalBubbleCol = table.isRowdyEvent
                        ? Color.Lerp(new Color(1.00f, 0.38f, 0.42f, 0.98f), new Color(1.00f, 0.75f, 0.65f, 1f), pulse)
                        : Color.Lerp(new Color(0.98f, 0.92f, 0.48f, 0.98f), new Color(1.00f, 1.00f, 0.84f, 1f), pulse);
                }
                else
                {
                    finalBubbleCol = isFocused ? new Color(1f, 0.94f, 0.48f, 0.98f) : svcBubbleCol;
                }

                if (bubbleBg != null)
                {
                    Sprite targetSp = (useGoldSprite && spBubbleGold != null) ? spBubbleGold : spBubbleNormal;
                    if (targetSp != null && bubbleBg.sprite != targetSp) bubbleBg.sprite = targetSp;
                    bubbleBg.color = finalBubbleCol;
                }
                if (bubbleTailImage != null) bubbleTailImage.color = finalBubbleCol;

                if (serviceHeaderText != null)
                {
                    if (feverActive)
                    {
                        serviceHeaderText.gameObject.SetActive(false);
                    }
                    else
                    {
                        serviceHeaderText.gameObject.SetActive(true);
                        serviceHeaderText.text = isReq
                            ? $"REQUEST! {table.currentCustomer.requestedHostessName}"
                            : table.currentCustomer.preferredService.GetDisplayName().ToUpper();
                        serviceHeaderText.color = svcHdrCol;
                    }
                }
            }

            // 2. Left Slot (Hostess Portrait vs "Open" + crisp punch & swap callout on rotation!)
            if (hostessPortrait != null)
            {
                if (hostessPortrait.gameObject.activeSelf != hasHostess)
                    hostessPortrait.gameObject.SetActive(hasHostess);
                if (hasHostess && table.assignedHostess.id != lastPortraitId)
                {
                    bool wasSwapped = !string.IsNullOrEmpty(lastPortraitId);
                    lastPortraitId = table.assignedHostess.id;
                    hostessPortrait.sprite = PortraitCache.Get(lastPortraitId);
                    CabaretMenuChrome.ApplyFrameAndCrest(hostessPortrait, table.assignedHostess, showCrest: false);
                    swapPunchTimer = 0.32f;
                    if (wasSwapped)
                    {
                        string mark = table.currentMatchScore >= 76f ? "★"
                                    : table.currentMatchScore >= 60f ? "●"
                                    : table.currentMatchScore >= 42f ? "▲" : "×";
                        Color col = table.currentMatchScore >= 76f ? new Color(1.00f, 0.843f, 0.00f)
                                  : table.currentMatchScore >= 60f ? new Color(0.180f, 0.800f, 0.443f)
                                  : table.currentMatchScore >= 42f ? new Color(0.945f, 0.769f, 0.059f)
                                  : new Color(0.906f, 0.298f, 0.235f);
                        ShowFloatingBonus($"⇄ {table.assignedHostess.displayName} {mark}", col);
                    }
                }
                else if (!hasHostess && !string.IsNullOrEmpty(lastPortraitId))
                {
                    lastPortraitId = null;
                    CabaretMenuChrome.HideFrameAndCrest(hostessPortrait);
                }
                if (swapPunchTimer > 0f)
                {
                    swapPunchTimer -= Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(swapPunchTimer / 0.32f);
                    hostessPortrait.rectTransform.localScale = Vector3.one * (1f + 0.28f * k);
                }
                else if (hostessPortrait.rectTransform.localScale != Vector3.one)
                {
                    hostessPortrait.rectTransform.localScale = Vector3.one;
                }
            }
            if (leftOpenText != null) leftOpenText.gameObject.SetActive(!hasHostess);

            // 3. Right Slot (Mood Face Icon + Affluence Label vs "Open")
            if (guestMoodIcon != null)
            {
                guestMoodIcon.gameObject.SetActive(!isEmpty);
                if (!isEmpty)
                {
                    float m = table.customerMood;
                    guestMoodIcon.sprite = m >= 80f ? spPurple : m >= 58f ? spGreen : m >= 38f ? spOrange : spRed;
                }
            }
            if (rightOpenText != null) rightOpenText.gameObject.SetActive(isEmpty);
            if (affluenceBadge != null)
            {
                affluenceBadge.gameObject.SetActive(!isEmpty);
                if (!isEmpty)
                {
                    affluenceBadge.text = table.currentCustomer.tier switch
                    {
                        CustomerTier.VIP      => "VIP",
                CustomerTier.MegaRich => "Mega-Rich",
                        CustomerTier.Wealthy  => "Wealthy",
                        CustomerTier.Poor     => "Poor",
                        _                     => "Average"
                    };
                }
            }

            // 4. Red Circular Radial Pie Moon (Session moon while Active/NeedsAttention)
            if (radialPieTimer != null)
            {
                bool activePie = !isEmpty && (table.currentState == TableState.ActiveService || table.currentState == TableState.NeedsAttention);
                if (radialPieTimer.gameObject.activeSelf != activePie)
                    radialPieTimer.gameObject.SetActive(activePie);
                if (activePie && table.sessionDuration > 0f)
                    radialPieTimer.fillAmount = Mathf.Clamp01(1f - (table.sessionTimer / table.sessionDuration));
            }

            // 5. Top Thin-Bordered Dark-Rose Alert Pill ("Check please!" / "Help please!" / "Trouble!")
            bool showAlertPill = !table.isPopupOpen && (checkOut || needHelp);
            if (alertPillRoot != null && alertPillRoot.activeSelf != showAlertPill)
                alertPillRoot.SetActive(showAlertPill);
            if (helpBannerText != null)
            {
                if (alertPillRoot == null)
                    helpBannerText.gameObject.SetActive(showAlertPill);
                else if (!helpBannerText.gameObject.activeSelf)
                    helpBannerText.gameObject.SetActive(true);

                if (checkOut)
                {
                    helpBannerText.text = "Check please!";
                    helpBannerText.color = new Color(1f, 0.96f, 0.92f, 1f);
                }
                else if (needHelp)
                {
                    helpBannerText.text = table.isRowdyEvent ? "Trouble!" : "Help please!";
                    helpBannerText.color = table.isRowdyEvent ? new Color(1f, 0.42f, 0.46f, 1f) : new Color(1f, 0.96f, 0.92f, 1f);
                }
            }

            // 6. Raised-Hand Icon ("✋") + Crimson [7]..[1] Countdown Badge (Exact Classic Cabaret Table 2 & Table 3!)
            bool showHandAlert = needHelp && !table.isPopupOpen;
            if (handUpAlertIcon != null)
            {
                if (handUpAlertIcon.gameObject.activeSelf != showHandAlert)
                    handUpAlertIcon.gameObject.SetActive(showHandAlert);
                if (showHandAlert)
                {
                    float bob = 1f + Mathf.Sin(Time.time * 8f) * 0.08f;
                    handUpAlertIcon.rectTransform.localScale = Vector3.one * bob;
                }
            }

            bool showSignalCountdown = needHelp && !table.isPopupOpen && !table.isRowdyEvent && table.activeSignal.HasValue;
            bool showWaitCountdown   = waiting && !table.isPopupOpen;
            bool showAnyBadge        = showSignalCountdown || showWaitCountdown;
            if (countdownBadgeRoot != null)
            {
                if (countdownBadgeRoot.activeSelf != showAnyBadge)
                    countdownBadgeRoot.SetActive(showAnyBadge);
                if (showAnyBadge)
                {
                    var brt = countdownBadgeRoot.GetComponent<RectTransform>();
                    if (showSignalCountdown)
                    {
                        brt.anchorMin = new Vector2(0.42f, -0.34f);
                        brt.anchorMax = new Vector2(0.60f, -0.03f);
                    }
                    else
                    {
                        // Centered below Open/Waiting bubble just like Table 3 in Classic Cabaret!
                        brt.anchorMin = new Vector2(0.41f, -0.36f);
                        brt.anchorMax = new Vector2(0.59f, -0.05f);
                    }

                    int sec = showSignalCountdown
                        ? Mathf.Max(1, Mathf.CeilToInt(table.signalTimeRemaining))
                        : Mathf.Max(1, Mathf.CeilToInt(table.patienceRemaining));
                    if (sec != lastDisplayedCountdown && countdownBadgeText != null)
                    {
                        lastDisplayedCountdown = sec;
                        countdownBadgeText.text = sec.ToString();
                    }
                    if (countdownBadgeText != null)
                        countdownBadgeText.color = sec <= 3 ? new Color(1f, 0.72f, 0.68f, 1f) : Color.white;
                }
            }

            // 7. Live Custom Match Ring Preview (Gold Double / Emerald Solid / Amber Dashed / Coral Broken)
            bool showCompat = benchUI != null && benchUI.selectedHostess != null && table.CanAcceptHostess;
            if (matchPreviewIcon != null)
            {
                matchPreviewIcon.gameObject.SetActive(showCompat);
                if (showCompat)
                {
                    float score = benchUI.GetMatchScore(benchUI.selectedHostess, table.currentCustomer);
                    matchPreviewIcon.sprite = score >= 76f ? spMatchDouble
                                            : score >= 60f ? spMatchCircle
                                            : score >= 42f ? spMatchTri
                                            : spMatchCross;
                    if (score >= 76f)
                    {
                        float pulse = 1.0f + 0.09f * Mathf.Sin(Time.unscaledTime * 5.2f);
                        matchPreviewIcon.rectTransform.localScale = Vector3.one * pulse;
                        matchPreviewIcon.color = Color.white;
                    }
                    else if (score < 42f)
                    {
                        matchPreviewIcon.rectTransform.localScale = Vector3.one;
                        float blink = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 7.5f);
                        matchPreviewIcon.color = new Color(1f, 1f, 1f, blink);
                    }
                    else
                    {
                        matchPreviewIcon.rectTransform.localScale = Vector3.one;
                        matchPreviewIcon.color = Color.white;
                    }
                }
            }
            if (compatibilityBadge != null)
                compatibilityBadge.gameObject.SetActive(false);

            // 8. Live Drink Order Bubble (Top-Right of Booth)
            bool showDrink = table.drinkOrderState == DrinkOrderState.Requested && table.activeDrinkOrder != null && !table.isPopupOpen;
            if (drinkOrderRoot != null)
            {
                if (drinkOrderRoot.activeSelf != showDrink)
                    drinkOrderRoot.SetActive(showDrink);
                if (showDrink)
                {
                    BarDrinkTrayUI.GetVisualSpec(table.activeDrinkOrder.id, out string dLbl, out Color dCol);
                    if (drinkOrderLabel != null) drinkOrderLabel.text = dLbl;
                    float frac = table.drinkOrderDuration > 0f ? Mathf.Clamp01(table.drinkOrderTimeRemaining / table.drinkOrderDuration) : 1f;
                    Color ringCol = frac > 0.60f ? dCol : frac > 0.30f ? new Color(1f, 0.72f, 0.20f, 1f) : new Color(1f, 0.26f, 0.32f, 1f);
                    if (drinkOrderBg != null) drinkOrderBg.color = new Color(ringCol.r * 0.45f, ringCol.g * 0.45f, ringCol.b * 0.45f, 0.96f);
                    if (drinkOrderTimerTxt != null)
                    {
                        drinkOrderTimerTxt.text = $"{Mathf.Max(1, Mathf.CeilToInt(table.drinkOrderTimeRemaining))}s";
                        drinkOrderTimerTxt.color = frac <= 0.30f ? new Color(1f, 0.45f, 0.45f, 1f) : Color.white;
                    }
                    bool dragOrArmed = BarDrinkTrayUI.IsDraggingDrink || !string.IsNullOrEmpty(BarDrinkTrayUI.ArmedDrinkItemId);
                    float pulse = dragOrArmed ? (1.12f + 0.08f * Mathf.Sin(Time.unscaledTime * 8f))
                                              : (frac <= 0.30f ? 1.0f + 0.08f * Mathf.Sin(Time.unscaledTime * 9f) : 1.0f);
                    drinkOrderRoot.transform.localScale = Vector3.one * pulse;
                }
            }

            // Animate rising "+♥" / "✕ Missed!" bonus popup
            if (floatingPopupTimer > 0f && floatingPopupText != null)
            {
                floatingPopupTimer -= Time.unscaledDeltaTime;
                float norm = 1f - Mathf.Clamp01(floatingPopupTimer / 1.15f);
                var rt = floatingPopupText.rectTransform;
                rt.anchoredPosition = new Vector2(0f, norm * 36f);
                var c = floatingPopupText.color;
                c.a = norm < 0.7f ? 1f : Mathf.Lerp(1f, 0f, (norm - 0.7f) / 0.3f);
                floatingPopupText.color = c;
                if (floatingPopupTimer <= 0f)
                    floatingPopupText.gameObject.SetActive(false);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (table == null) return;
            if (table.currentState == TableState.ReadyToCheckout)
            {
                var checkout = ClubSceneServices.Get<CheckoutPopupUI>(true);
                if (checkout != null) { checkout.OpenForTable(table); return; }
            }
            if (table.currentState == TableState.NeedsAttention)
            {
                var sig = ClubSceneServices.Get<HandSignalPopupUI>(true);
                if (sig != null) { sig.OpenForTable(table); return; }
            }
            if (benchUI != null)
                benchUI.OnTableTapped(table);
        }
    }
}
