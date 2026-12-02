using UnityEngine;
using UnityEngine.UI;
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
    public class BoothWorldHUD : MonoBehaviour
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

        private Camera mainCam;
        private Club3DCameraController camCtrl;
        private Sprite spPurple, spGreen, spOrange, spRed;
        private string lastPortraitId;
        private int lastWaitSec = -1;

        private void Start()
        {
            mainCam = Camera.main;
            if (mainCam != null) camCtrl = mainCam.GetComponent<Club3DCameraController>();
            spPurple = Resources.Load<Sprite>("UI/Icons/Mood_PurpleHappy");
            spGreen  = Resources.Load<Sprite>("UI/Icons/Mood_GreenHappy");
            spOrange = Resources.Load<Sprite>("UI/Icons/Mood_OrangeNeutral");
            spRed    = Resources.Load<Sprite>("UI/Icons/Mood_RedAngry");
        }

        private void LateUpdate()
        {
            if (mainCam != null)
                transform.rotation = mainCam.transform.rotation;

            if (hudPanelRoot != null && table != null)
            {
                bool showcase = camCtrl != null && camCtrl.cinematicShowcase;
                bool zoomed   = camCtrl != null && camCtrl.IsZoomedIntoBooth;
                bool active   = !showcase && !zoomed;
                if (hudPanelRoot.activeSelf != active)
                    hudPanelRoot.SetActive(active);
                if (!active) return;
            }
            if (table == null) return;

            bool isEmpty = table.currentState == TableState.Empty || table.currentCustomer == null;
            bool hasHostess = !isEmpty && table.assignedHostess != null;

            // 1. Bubble Tint & Service Desire Header (TALK teal / PARTY gold / LOVE magenta / SKILL lime)
            if (isEmpty)
            {
                if (bubbleBg != null) bubbleBg.color = new Color(1f, 1f, 1f, 0.85f);
                if (serviceHeaderText != null) serviceHeaderText.gameObject.SetActive(false);
            }
            else
            {
                Color svcCol = table.currentCustomer.preferredService switch
                {
                    ServiceStat.Party => new Color(1.00f, 0.84f, 0.20f),
                    ServiceStat.Love  => new Color(0.95f, 0.30f, 0.78f),
                    ServiceStat.Skill => new Color(0.32f, 0.92f, 0.30f),
                    _                 => new Color(0.22f, 0.86f, 0.92f)
                };
                if (bubbleBg != null) bubbleBg.color = Color.Lerp(Color.white, svcCol, 0.55f);
                if (serviceHeaderText != null)
                {
                    serviceHeaderText.gameObject.SetActive(true);
                    serviceHeaderText.text = table.currentCustomer.preferredService.ToString().ToUpper();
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

            // 4. Red Circular Radial Pie Timer
            if (radialPieTimer != null)
            {
                bool showPie = table.currentState == TableState.ActiveService || table.currentState == TableState.NeedsAttention;
                radialPieTimer.gameObject.SetActive(showPie);
                if (showPie && table.sessionDuration > 0f)
                    radialPieTimer.fillAmount = Mathf.Clamp01(1f - (table.sessionTimer / table.sessionDuration));
            }

            // 5. Flashing Alert Banner (Check please! / Trouble! / Help please! / WAITING Xs)
            if (helpBannerText != null)
            {
                bool checkOut = table.currentState == TableState.ReadyToCheckout;
                bool needHelp = table.currentState == TableState.NeedsAttention;
                bool waiting  = table.currentState == TableState.WaitingForHostess;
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
                    int sec = Mathf.Max(1, Mathf.CeilToInt(table.currentCustomer.patienceSeconds - table.sessionTimer));
                    if (sec != lastWaitSec)
                    {
                        lastWaitSec = sec;
                        helpBannerText.text = $"{sec}s";
                    }
                    helpBannerText.color = new Color(1f, 0.30f, 0.35f);
                }
            }

            // 6. Compatibility Match Grade Preview when a Standby hostess is selected
            if (compatibilityBadge != null && benchUI != null)
            {
                bool showCompat = table.currentState == TableState.WaitingForHostess && benchUI.selectedHostess != null;
                compatibilityBadge.gameObject.SetActive(showCompat);
                if (showCompat)
                {
                    string sym = benchUI.GetCompatibilitySymbol(benchUI.selectedHostess, table.currentCustomer);
                    compatibilityBadge.text = sym;
                    compatibilityBadge.color = sym == "S" ? new Color(1f, 0.84f, 0f) :
                                               sym == "A" ? Color.green :
                                               sym == "B" ? Color.cyan : Color.red;
                }
            }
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
