using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// World-Space HUD floating directly above each 3D Booth:
    /// displays Guest Tier & Requested Type, Mood bar, live ◎/○/△/✕ compatibility,
    /// (!) Request Bubble, and Floating Cash.
    /// </summary>
    public class BoothWorldHUD : MonoBehaviour
    {
        public TableController table;
        public HostessBenchUI benchUI;
        public TableUI tableUI;
        public TMP_Text compatibilityBadge;
        public TMP_Text preferenceBadge;
        public TMP_Text affluenceBadge;
        public TMP_Text moodFaceBadge;
        public TMP_Text helpBannerText;
        public Image radialPieTimer;

        private Camera mainCam;
        private Club3DCameraController camCtrl;
        public GameObject hudPanelRoot;

        private void Start()
        {
            mainCam = Camera.main;
            if (mainCam != null) camCtrl = mainCam.GetComponent<Club3DCameraController>();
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

                if (table.currentState == TableState.Empty)
                {
                    if (preferenceBadge != null) { preferenceBadge.text = "Open"; preferenceBadge.color = new Color(0.75f, 0.75f, 0.78f); }
                    if (affluenceBadge != null)  { affluenceBadge.text = "Open";  affluenceBadge.color = new Color(0.75f, 0.75f, 0.78f); }
                    if (moodFaceBadge != null)   moodFaceBadge.text = "";
                    if (helpBannerText != null)  helpBannerText.gameObject.SetActive(false);
                    if (radialPieTimer != null)  radialPieTimer.gameObject.SetActive(false);
                    return;
                }

                if (radialPieTimer != null)
                {
                    bool showPie = table.currentState == TableState.ActiveService || table.currentState == TableState.NeedsAttention;
                    radialPieTimer.gameObject.SetActive(showPie);
                    if (showPie && table.sessionDuration > 0f)
                        radialPieTimer.fillAmount = Mathf.Clamp01(1f - (table.sessionTimer / table.sessionDuration));
                }

                if (helpBannerText != null)
                {
                    bool needHelp = table.currentState == TableState.NeedsAttention;
                    bool checkOut = table.currentState == TableState.ReadyToCheckout;
                    bool waiting  = table.currentState == TableState.WaitingForHostess;
                    helpBannerText.gameObject.SetActive(needHelp || checkOut || waiting);
                    if (checkOut)
                    {
                        helpBannerText.text = "Check please!";
                        helpBannerText.color = Mathf.PingPong(Time.time * 4f, 1f) > 0.5f ? new Color(1f, 0.86f, 0.15f) : Color.white;
                    }
                    else if (needHelp)
                    {
                        helpBannerText.text = table.isRowdyEvent ? "Trouble!" : "Help please!";
                        helpBannerText.color = table.isRowdyEvent
                            ? new Color(1f, 0.22f, 0.28f)
                            : (Mathf.PingPong(Time.time * 4f, 1f) > 0.5f ? new Color(1f, 0.86f, 0.15f) : Color.white);
                    }
                    else if (waiting && table.currentCustomer != null)
                    {
                        int sec = Mathf.Max(1, Mathf.CeilToInt(table.currentCustomer.patienceSeconds - table.sessionTimer));
                        helpBannerText.text = $"WAITING {sec}s";
                        helpBannerText.color = new Color(1f, 0.30f, 0.35f);
                    }
                }
            }

            if (table != null && table.currentCustomer != null)
            {
                var c = table.currentCustomer;
                if (preferenceBadge != null)
                {
                    preferenceBadge.text = c.preferredTrait.ToString().ToUpper();
                    preferenceBadge.color = c.preferredTrait switch
                    {
                        CabaretClub.Core.AppealTrait.Sexy   => new Color(1f, 0.18f, 0.34f),
                        CabaretClub.Core.AppealTrait.Beauty => new Color(1f, 0.84f, 0f),
                        CabaretClub.Core.AppealTrait.Cute   => new Color(0.22f, 0.72f, 1f),
                        CabaretClub.Core.AppealTrait.Funny  => new Color(1f, 0.62f, 0.11f),
                        CabaretClub.Core.AppealTrait.Classy => new Color(0.75f, 0.35f, 0.95f),
                        _                                   => new Color(0.18f, 0.86f, 0.45f)
                    };
                }
                if (affluenceBadge != null)
                {
                    affluenceBadge.text = c.tier switch
                    {
                        CabaretClub.Core.CustomerTier.MegaRich => "MEGA-RICH",
                        CabaretClub.Core.CustomerTier.Wealthy  => "WEALTHY",
                        CabaretClub.Core.CustomerTier.Poor     => "POOR",
                        _                                      => "AVERAGE"
                    };
                    affluenceBadge.color = c.tier switch
                    {
                        CabaretClub.Core.CustomerTier.MegaRich => new Color(1f, 0.84f, 0f),
                        CabaretClub.Core.CustomerTier.Wealthy  => new Color(0.25f, 0.90f, 1f),
                        CabaretClub.Core.CustomerTier.Poor     => new Color(0.7f, 0.7f, 0.75f),
                        _                                      => new Color(1f, 0.95f, 0.88f)
                    };
                }
                if (moodFaceBadge != null)
                {
                    float m = table.customerMood;
                    if (m >= 82f)      { moodFaceBadge.text = "PERFECT"; moodFaceBadge.color = new Color(0.75f, 0.35f, 0.95f); }
                    else if (m >= 55f) { moodFaceBadge.text = "HAPPY";   moodFaceBadge.color = new Color(1f, 0.84f, 0.12f); }
                    else if (m >= 32f) { moodFaceBadge.text = "OK";      moodFaceBadge.color = new Color(0.78f, 0.78f, 0.82f); }
                    else               { moodFaceBadge.text = "ANGRY";   moodFaceBadge.color = new Color(1f, 0.22f, 0.28f); }
                }
            }

            if (compatibilityBadge != null && table != null && benchUI != null)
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
    }
}
