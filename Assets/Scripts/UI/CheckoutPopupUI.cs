using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// Yakuza 0 "Time for the check." 4-choice Checkout Menu:
    /// Extend session? / Give gift. / Thank you. / Our apologies.
    /// Pauses shift timer while open and displays guest preferences, mood, & charges.
    /// </summary>
    public class CheckoutPopupUI : MonoBehaviour
    {
        public GameObject panelRoot;
        public TMP_Text headerText;
        public TMP_Text guestInfoText;
        public Image guestPortraitImage;
        public TMP_Text toastText;
        public Button extendBtn;
        public Button giftBtn;
        public Button thankYouBtn;
        public Button apologizeBtn;

        public ClubGameManager gameManager;
        private TableController currentTable;

        private void Awake()
        {
            if (extendBtn != null)    extendBtn.onClick.AddListener(OnExtend);
            if (giftBtn != null)      giftBtn.onClick.AddListener(OnGiveGift);
            if (thankYouBtn != null)  thankYouBtn.onClick.AddListener(OnThankYou);
            if (apologizeBtn != null) apologizeBtn.onClick.AddListener(OnApologize);
        }

        private static readonly System.Collections.Generic.Dictionary<string, Sprite> CustomerPortraitCache = new System.Collections.Generic.Dictionary<string, Sprite>(16);

        private static Sprite LoadCustomerPortrait(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (CustomerPortraitCache.TryGetValue(key, out var cached)) return cached;
            var sp = Resources.Load<Sprite>($"Portraits/Customers/{key}");
            CustomerPortraitCache[key] = sp;
            return sp;
        }

        public void OpenForTable(TableController table)
        {
            if (table == null || table.currentCustomer == null) return;
            currentTable = table;
            if (panelRoot != null) panelRoot.SetActive(true);
            var bench = FindAnyObjectByType<HostessBenchUI>();
            if (bench != null) bench.gameObject.SetActive(false);
            // Keep the 3-minute shift clock & animations running live during Checkout (authentic Yakuza 0!)
            var camCtrl = FindAnyObjectByType<Club3DCameraController>();
            if (camCtrl != null) camCtrl.ZoomToBooth(table.transform);

            var c = table.currentCustomer;
            int estBill = table.EstimateCurrentBill();
            if (headerText != null) headerText.text = "Time for the check.";
            if (guestPortraitImage != null && !string.IsNullOrEmpty(c.portraitKey))
            {
                var sp = LoadCustomerPortrait(c.portraitKey);
                guestPortraitImage.gameObject.SetActive(sp != null);
                if (sp != null) guestPortraitImage.sprite = sp;
            }
            if (guestInfoText != null)
            {
                string len = c.isLongSession ? "Long session" : "Short session";
                guestInfoText.text =
                    $"<b>{c.customerName}</b>  ·  {c.ServiceDesireText}\n{len}  ·  Prefers {c.preferredTrait.ToString().ToLower()}\n" +
                    $"<color=#FFD700>Table No. {table.tableNumber}  ·  {c.tier}  ·  ¥{estBill:N0}</color>";
            }
            if (toastText != null) toastText.text = "";
        }

        private void OnExtend()
        {
            if (currentTable == null) return;
            currentTable.ExtendSession();
            Close();
        }

        private void OnGiveGift()
        {
            if (currentTable == null) return;
            currentTable.customerMood = Mathf.Clamp(currentTable.customerMood + 28f, 0f, 100f);
            if (gameManager != null && gameManager.progression != null)
                gameManager.progression.totalFans += 15;
            currentTable.FinalizeCheckout(1.20f);
            Close();
        }

        private void OnThankYou()
        {
            if (currentTable == null) return;
            currentTable.FinalizeCheckout(1.0f);
            Close();
        }

        private void OnApologize()
        {
            if (currentTable == null) return;
            if (currentTable.assignedHostess != null)
                currentTable.assignedHostess.currentStamina = Mathf.Min(
                    currentTable.assignedHostess.maxStamina,
                    currentTable.assignedHostess.currentStamina + 18f);
            currentTable.FinalizeCheckout(0.95f);
            Close();
        }

        public void Close()
        {
            var camCtrl = FindAnyObjectByType<Club3DCameraController>();
            if (camCtrl != null) camCtrl.ClearBoothZoom();
            var bench = FindAnyObjectByType<HostessBenchUI>(FindObjectsInactive.Include);
            if (bench != null) bench.gameObject.SetActive(true);
            currentTable = null;
            if (panelRoot != null) panelRoot.SetActive(false);
        }
    }
}
