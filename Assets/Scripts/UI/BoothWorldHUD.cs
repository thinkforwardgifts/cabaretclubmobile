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
                bool active = !showcase && table.currentState != TableState.Empty;
                if (hudPanelRoot.activeSelf != active)
                    hudPanelRoot.SetActive(active);
            }

            if (compatibilityBadge != null && table != null && benchUI != null)
            {
                bool showCompat = table.currentState == TableState.WaitingForHostess && benchUI.selectedHostess != null;
                compatibilityBadge.gameObject.SetActive(showCompat);
                if (showCompat)
                {
                    string sym = benchUI.GetCompatibilitySymbol(benchUI.selectedHostess, table.currentCustomer);
                    compatibilityBadge.text = sym;
                    compatibilityBadge.color = sym == "◎" ? new Color(1f, 0.84f, 0f) :
                                               sym == "○" ? Color.green :
                                               sym == "△" ? Color.cyan : Color.red;
                }
            }
        }
    }
}
