using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// Authentic Yakuza 0 2-Slot Visual Booth Speech Bubble:
    /// [Left Slot: Hostess Portrait or "Open"] | [Right Slot: Mood Face Icon + Affluence or "Open"]
    /// with color-coded Service header (TALK/PARTY/LOVE/SKILL), radial red pie timer, and Help/Trouble/Check banners.
    /// Automatically hides during Title/Office showcase and during Booth Zoom-In.
    /// </summary>
    public class BoothWorldHUD : MonoBehaviour, IPointerClickHandler
    {
        public TableController table;
        public HostessBenchUI benchUI;
        public TableUI tableUI;
        public GameObject hudPanelRoot;

        [Header("Yakuza 0 2-Slot Visual References")]
        public Image bubbleBg;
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
        public Vector3 worldOffset = new Vector3(0f, 2.38f, 0.55f); // Floats cleanly ABOVE characters' heads!
        public bool useScreenSpaceOverlay = false;

        private Camera mainCam;
        private Club3DCameraController camCtrl;
        private RectTransform selfRect;
        private RectTransform parentCanvasRect;
        private Sprite spPurple, spGreen, spOrange, spRed;
        private Sprite spMatchDouble, spMatchCircle, spMatchTri, spMatchCross;
        private Image matchPreviewIcon;
        private string lastPortraitId;
        private int lastWaitSec = -1;

        private void Start()
        {
            mainCam = Camera.main;
            if (mainCam != null) camCtrl = mainCam.GetComponent<Club3DCameraController>();
            selfRect = GetComponent<RectTransform>();
            if (transform.parent != null) parentCanvasRect = transform.parent.GetComponent<RectTransform>();
            if (worldAnchor == null && table != null) worldAnchor = table.transform;
            spPurple = Resources.Load<Sprite>("UI/Icons/Mood_PurpleHappy");
            spGreen  = Resources.Load<Sprite>("UI/Icons/Mood_GreenHappy");
            spOrange = Resources.Load<Sprite>("UI/Icons/Mood_OrangeNeutral");
            spRed    = Resources.Load<Sprite>("UI/Icons/Mood_RedAngry");

            spMatchDouble = Resources.Load<Sprite>("UI/Icons/Match_DoubleCircle");
            spMatchCircle = Resources.Load<Sprite>("UI/Icons/Match_Circle");
            spMatchTri    = Resources.Load<Sprite>("UI/Icons/Match_Triangle");
            spMatchCross  = Resources.Load<Sprite>("UI/Icons/Match_Cross");

            if (hudPanelRoot != null && spMatchDouble != null)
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

                bool showcase = camCtrl != null && camCtrl.cinematicShowcase;
                bool zoomed   = camCtrl != null && camCtrl.IsZoomedIntoBooth;
                bool active   = !showcase && !zoomed && table.gameObject.activeInHierarchy;

                if (active && useScreenSpaceOverlay && mainCam != null && worldAnchor != null && selfRect != null && parentCanvasRect != null)
                {
                    // Separate back-row vs front-row HUD heights & gently scale down when zoomed out so Booth 2 & 5 never collide!
                    bool isBackRow = worldAnchor.position.z >= 0.0f;
                    Vector3 effOffset = new Vector3(worldOffset.x, isBackRow ? 2.62f : 1.98f, worldOffset.z);
                    Vector3 sp = mainCam.WorldToScreenPoint(worldAnchor.position + effOffset);
                    if (sp.z < 0.1f) active = false;
                    else
                    {
                        // Clamp below the Top HUD bar (Standby / Time Left / Charges) so back-row bubbles never collide with header text
                        sp.y = Mathf.Min(sp.y, Screen.height * 0.845f);
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(parentCanvasRect, sp, null, out Vector2 localPt);
                        selfRect.anchoredPosition = localPt;
                        if (camCtrl != null)
                        {
                            float zoomOutT = Mathf.InverseLerp(0f, camCtrl.maxZoomOffset, camCtrl.zoomOffset);
                            float hudScale = Mathf.Lerp(1.0f, 0.85f, zoomOutT);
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

            bool isEmpty = table.currentState == TableState.Empty || table.currentCustomer == null || table.isGuestWalkingIn;
            bool hasHostess = !isEmpty && table.assignedHostess != null;

            // 1. Bubble Tint & Service Desire Header (TALK teal / PARTY gold / LOVE magenta / SKILL lime)
            if (isEmpty)
            {
                if (bubbleBg != null) bubbleBg.color = new Color(1f, 1f, 1f, 0.85f);
                if (serviceHeaderText != null) serviceHeaderText.gameObject.SetActive(false);
            }
            else
            {
                bool isReq = !string.IsNullOrEmpty(table.currentCustomer.requestedHostessName);
                bool isFocused = benchUI != null && benchUI.selectedWaitingTable == table;
                Color svcCol = isReq ? new Color(1.00f, 0.84f, 0.10f) : table.currentCustomer.preferredService switch
                {
                    ServiceStat.Party => new Color(1.00f, 0.84f, 0.20f),
                    ServiceStat.Love  => new Color(0.95f, 0.30f, 0.78f),
                    ServiceStat.Skill => new Color(0.32f, 0.92f, 0.30f),
                    _                 => new Color(0.22f, 0.86f, 0.92f)
                };
                if (bubbleBg != null)
                    bubbleBg.color = isFocused ? new Color(1f, 0.90f, 0.28f, 1f) : Color.Lerp(Color.white, svcCol, 0.55f);
                if (serviceHeaderText != null)
                {
                    serviceHeaderText.gameObject.SetActive(true);
                    serviceHeaderText.text = isReq
                        ? $"REQUEST! {table.currentCustomer.requestedHostessName}"
                        : table.currentCustomer.preferredService.ToString().ToUpper();
                    serviceHeaderText.color = svcCol;
                }
            }

            // 2. Left Slot (Hostess Portrait vs "Open" — zero-GC via PortraitCache)
            if (hostessPortrait != null)
            {
                if (hostessPortrait.gameObject.activeSelf != hasHostess)
                    hostessPortrait.gameObject.SetActive(hasHostess);
                if (hasHostess && table.assignedHostess.id != lastPortraitId)
                {
                    lastPortraitId = table.assignedHostess.id;
                    hostessPortrait.sprite = PortraitCache.Get(lastPortraitId);
                }
            }
            if (leftOpenText != null) leftOpenText.gameObject.SetActive(!hasHostess);

            // 3. Right Slot (Mood Face Icon + Affluence Pill vs "Open")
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
                        CustomerTier.MegaRich => "Mega-Rich",
                        CustomerTier.Wealthy  => "Wealthy",
                        CustomerTier.Poor     => "Poor",
                        _                     => "Average"
                    };
                }
            }

            // 4. Red Circular Radial Pie Timer (Patience countdown while Waiting, Session timer while Active)
            if (radialPieTimer != null)
            {
                bool waitingPie = !table.isGuestWalkingIn && table.currentState == TableState.WaitingForHostess && table.currentCustomer != null;
                bool activePie  = table.currentState == TableState.ActiveService || table.currentState == TableState.NeedsAttention;
                bool showPie    = waitingPie || activePie;
                radialPieTimer.gameObject.SetActive(showPie);
                if (waitingPie && table.currentCustomer.patienceSeconds > 0f)
                    radialPieTimer.fillAmount = Mathf.Clamp01(table.patienceRemaining / table.currentCustomer.patienceSeconds);
                else if (activePie && table.sessionDuration > 0f)
                    radialPieTimer.fillAmount = Mathf.Clamp01(1f - (table.sessionTimer / table.sessionDuration));
            }

            // 5. Flashing Alert Banner (Check please! / Trouble! / Help please! / WAITING Xs)
            if (helpBannerText != null)
            {
                bool checkOut = table.currentState == TableState.ReadyToCheckout;
                bool needHelp = table.currentState == TableState.NeedsAttention;
                bool waiting  = !table.isGuestWalkingIn && table.currentState == TableState.WaitingForHostess;
                helpBannerText.gameObject.SetActive(checkOut || needHelp || waiting);
                if (checkOut)
                {
                    helpBannerText.text = "Check please!";
                    helpBannerText.color = Mathf.PingPong(Time.time * 4f, 1f) > 0.5f ? new Color(1f, 0.86f, 0.15f) : Color.white;
                }
                else if (needHelp)
                {
                    helpBannerText.text = table.isRowdyEvent ? "Trouble!" : "Help please!";
                    helpBannerText.color = table.isRowdyEvent ? new Color(1f, 0.22f, 0.28f) : new Color(1f, 0.86f, 0.15f);
                }
                else if (waiting)
                {
                    int sec = Mathf.Max(1, Mathf.CeilToInt(table.patienceRemaining));
                    if (sec != lastWaitSec)
                    {
                        lastWaitSec = sec;
                        helpBannerText.text = $"<mspace=0.60em>{sec}</mspace>s";
                    }
                    helpBannerText.color = sec <= 5
                        ? (Mathf.PingPong(Time.time * 6f, 1f) > 0.5f ? new Color(1f, 0.20f, 0.25f) : Color.white)
                        : new Color(1f, 0.35f, 0.35f);
                }
            }

            // 6. Live Yakuza 0 Vector Match Quality Preview (DoubleCircle / Circle / Triangle / Cross)
            bool showCompat = benchUI != null && benchUI.selectedHostess != null &&
                              (table.currentState == TableState.WaitingForHostess || table.currentState == TableState.ActiveService) &&
                              table.currentCustomer != null;
            if (matchPreviewIcon != null)
            {
                matchPreviewIcon.gameObject.SetActive(showCompat);
                if (showCompat)
                {
                    float score = benchUI.GetMatchScore(benchUI.selectedHostess, table.currentCustomer);
                    matchPreviewIcon.sprite = score >= 82f ? spMatchDouble
                                            : score >= 62f ? spMatchCircle
                                            : score >= 40f ? spMatchTri
                                            : spMatchCross;
                }
            }
            if (compatibilityBadge != null)
                compatibilityBadge.gameObject.SetActive(false);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (table == null) return;
            if (table.currentState == TableState.ReadyToCheckout)
            {
                var checkout = FindAnyObjectByType<CheckoutPopupUI>(FindObjectsInactive.Include);
                if (checkout != null) { checkout.OpenForTable(table); return; }
            }
            if (table.currentState == TableState.NeedsAttention)
            {
                var sig = FindAnyObjectByType<HandSignalPopupUI>(FindObjectsInactive.Include);
                if (sig != null) { sig.OpenForTable(table); return; }
            }
            if (benchUI != null)
                benchUI.OnTableTapped(table);
        }

        private static string MapPortraitKey(string id)
        {
            if (string.IsNullOrEmpty(id)) return "h1";
            if (id.StartsWith("h") && !id.StartsWith("hos_")) return id;
            if (id.StartsWith("hos_") && int.TryParse(id.Substring(4), out int n))
                return $"h{((n - 1) % 8) + 1}";
            return "h1";
        }
    }
}
