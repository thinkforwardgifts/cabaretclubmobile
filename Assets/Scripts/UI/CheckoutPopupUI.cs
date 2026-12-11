using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// Authentic Classic Cabaret 2-Tier "Time for the check." Checkout & Send-Off Menu:
    /// Tier 1: Extend session? / Give gift. / Thank you. / Our apologies.
    /// Tier 2 (Send-off): Give expensive gift / Gracious send off / Give girl a reward / Praise girl.
    /// Triggers Pink Hearts VFX on rewards/extensions and displays centered Classic Cabaret toast banners!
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
        private bool isTier2SendOff = false;
        private float checkoutHoldTimer = -1f;
        private CanvasGroup stackCanvasGroup;
        private HostessBenchUI cachedBench;
        private Club3DCameraController cachedCamCtrl;
        private ClubVFXManager cachedVfx;

        private ClubGameManager GetGm() => gameManager != null ? gameManager : (gameManager = ClubSceneServices.Get<ClubGameManager>());
        private HostessBenchUI GetBench() => cachedBench != null ? cachedBench : (cachedBench = ClubSceneServices.Get<HostessBenchUI>(true));
        private Club3DCameraController GetCamCtrl() => cachedCamCtrl != null ? cachedCamCtrl : (cachedCamCtrl = ClubSceneServices.Get<Club3DCameraController>());
        private ClubVFXManager GetVfx() => cachedVfx != null ? cachedVfx : (cachedVfx = ClubSceneServices.Get<ClubVFXManager>());

        private void Awake()
        {
            if (panelRoot != null && panelRoot.GetComponent<PanelSpringReveal>() == null)
                panelRoot.AddComponent<PanelSpringReveal>();
            if (extendBtn != null)    extendBtn.onClick.AddListener(OnSlot1);
            if (giftBtn != null)      giftBtn.onClick.AddListener(OnSlot2);
            if (thankYouBtn != null)  thankYouBtn.onClick.AddListener(OnSlot3);
            if (apologizeBtn != null) apologizeBtn.onClick.AddListener(OnSlot4);

            // Normalize checkout row sprites and apply compact Classic Cabaret text-to-box proportions
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            foreach (var b in new[] { extendBtn, giftBtn, thankYouBtn, apologizeBtn })
            {
                if (b == null) continue;
                var img = b.GetComponent<Image>();
                if (img != null && boxSp != null)
                {
                    img.sprite = boxSp;
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = 1f;
                }
                var lbl = b.GetComponentInChildren<TMP_Text>(true);
                if (lbl != null)
                {
                    var lrt = lbl.rectTransform;
                    lrt.anchorMin = new Vector2(0.05f, 0.04f);
                    lrt.anchorMax = new Vector2(0.96f, 0.96f);
                    lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
                    lbl.fontSize = 27f;
                    lbl.enableAutoSizing = true;
                    lbl.fontSizeMin = 20f;
                    lbl.fontSizeMax = 28f;
                    lbl.margin = new Vector4(4f, 1f, 4f, 1f);
                }
            }
            if (headerText != null)
            {
                Transform root = panelRoot != null ? panelRoot.transform : transform;
                Transform stack = root.Find("CheckoutStack") ?? headerText.transform.parent?.parent;
                CabaretUITheme.StylePromptHeaderBox(stack, headerText, addGapSpacer: true);
            }
            CabaretUITheme.ApplyToHierarchy(transform);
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

        private static void SetBtnLabel(Button btn, string label)
        {
            if (btn == null) return;
            var txt = btn.GetComponentInChildren<TMP_Text>(true);
            if (txt != null) txt.text = label;
        }

        public void OpenForTable(TableController table)
        {
            if (gameManager == null) gameManager = ClubSceneServices.Get<ClubGameManager>();
            if (gameManager != null && (!gameManager.isShiftRunning || gameManager.isClosingShift)) return;
            if (table == null || table.currentCustomer == null) return;
            checkoutHoldTimer = -1f;
            SetStackVisible(true);
            currentTable = table;
            // Authentic Classic Cabaret rule:
            // - First session end -> Tier 1 ("Extend session? / Give gift. / Thank you. / Our apologies.")
            // - Post-Extension session end (extensionsUsed > 0) -> Tier 2 Send-Off ("Give expensive gift / Gracious send off / Give girl a reward / Praise girl")!
            isTier2SendOff = table.extensionsUsed > 0;
            ApplyCheckoutOptionLabelsAndAffordability();

            if (panelRoot != null) panelRoot.SetActive(true);
            EnsureCabaretCheckoutCardGeometry();
            var bench = GetBench();
            if (bench != null) bench.SetZoomedPopupContext(table, showGuestCard: false);

            var camCtrl = GetCamCtrl();
            if (camCtrl != null) camCtrl.ZoomToBooth(table.transform, isHandSignal: false);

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
                    $"{c.ServiceDesireText}.  ·  {len}\n" +
                    $"Prefers <b>{c.preferredTrait.ToString().ToLower()}</b>\n" +
                    $"<color=#FFD700>Table No. {table.tableNumber}  ·  {c.tier}  ·  ¥{estBill:N0}</color>";
            }
            SetToast("");
        }

        private void EnsureCabaretCheckoutCardGeometry()
        {
            Transform root = panelRoot != null ? panelRoot.transform : transform;
            var stack = root.Find("CheckoutStack") as RectTransform;
            if (stack != null)
            {
                stack.anchorMin = new Vector2(0.03f, 0.605f);
                stack.anchorMax = new Vector2(0.285f, 0.935f);
                stack.offsetMin = Vector2.zero; stack.offsetMax = Vector2.zero;
                if (stack.TryGetComponent<VerticalLayoutGroup>(out var vlg))
                {
                    vlg.spacing = 4f;
                    vlg.padding = new RectOffset(0, 0, 0, 0);
                }
            }
            var card = root.Find("GuestThoughtCard") as RectTransform;
            if (card != null)
            {
                card.anchorMin = new Vector2(0.380f, 0.02f);
                card.anchorMax = new Vector2(0.655f, 0.220f);
                card.offsetMin = Vector2.zero; card.offsetMax = Vector2.zero;
            }
            if (guestInfoText != null)
            {
                var grt = guestInfoText.rectTransform;
                grt.anchorMin = new Vector2(0.255f, 0.05f);
                grt.anchorMax = new Vector2(0.97f, 0.95f);
                grt.offsetMin = Vector2.zero; grt.offsetMax = Vector2.zero;
                guestInfoText.fontSize = 21f;
                guestInfoText.enableAutoSizing = true;
                guestInfoText.fontSizeMin = 15f;
                guestInfoText.fontSizeMax = 22f;
                guestInfoText.margin = new Vector4(4f, 2f, 4f, 2f);
                guestInfoText.lineSpacing = 2f;
            }
            var toast = root.Find("ToastBanner") as RectTransform;
            if (toast != null)
            {
                toast.anchorMin = new Vector2(0.31f, 0.285f);
                toast.anchorMax = new Vector2(0.69f, 0.368f);
                toast.offsetMin = Vector2.zero; toast.offsetMax = Vector2.zero;
            }
            if (toastText != null)
            {
                var trt = toastText.rectTransform;
                trt.anchorMin = new Vector2(0.03f, 0.05f);
                trt.anchorMax = new Vector2(0.97f, 0.95f);
                trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
                toastText.fontSize = 27f;
                toastText.enableAutoSizing = true;
                toastText.fontSizeMin = 18f;
                toastText.fontSizeMax = 28f;
                toastText.margin = new Vector4(4f, 2f, 4f, 2f);
                toastText.lineSpacing = 2f;
            }
        }

        private void SetStackVisible(bool visible)
        {
            Transform root = panelRoot != null ? panelRoot.transform : transform;
            var stack = root.Find("CheckoutStack");
            if (stack == null) return;
            if (stackCanvasGroup == null)
            {
                stackCanvasGroup = stack.GetComponent<CanvasGroup>();
                if (stackCanvasGroup == null) stackCanvasGroup = stack.gameObject.AddComponent<CanvasGroup>();
            }
            if (stackCanvasGroup != null)
            {
                stackCanvasGroup.alpha = visible ? 1f : 0f;
                stackCanvasGroup.blocksRaycasts = visible;
                stackCanvasGroup.interactable = visible;
            }
        }

        private void ShowOutcomeAndClose(string headline, string detail, Color headlineColor, string logLine)
        {
            GetGm()?.LogClubEvent(logLine);
            SetStackVisible(false);
            if (toastText != null)
            {
                toastText.color = headlineColor;
                SetToast($"<b>{headline}</b>\n<size=20><color=#F8F4EC>{detail}</color></size>");
            }
            checkoutHoldTimer = 0.95f;
        }

        private void Update()
        {
            if (checkoutHoldTimer > 0f)
            {
                checkoutHoldTimer -= Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                if (checkoutHoldTimer <= 0.72f && Input.GetMouseButtonDown(0))
                    checkoutHoldTimer = 0f;
                if (checkoutHoldTimer <= 0f)
                {
                    checkoutHoldTimer = -1f;
                    SetToast("");
                    Close();
                }
            }
        }

        private void EnterTier2SendOff(string tier1Toast)
        {
            isTier2SendOff = true;
            SetBtnLabel(extendBtn,    "Give expensive gift");
            SetBtnLabel(giftBtn,      "Gracious send off");
            SetBtnLabel(thankYouBtn,  "Give girl a reward");
            SetBtnLabel(apologizeBtn, "Praise girl");
            SetToast(tier1Toast);
        }

        private void SetToast(string msg)
        {
            if (toastText == null) return;
            toastText.text = msg;
            if (toastText.transform.parent != null && toastText.transform.parent.name == "ToastBanner")
                toastText.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(msg));
        }

        private void TriggerHostessHearts()
        {
            if (currentTable == null) return;
            var vis = currentTable.GetComponent<Booth3DVisuals>();
            var vfx = GetVfx();
            if (vis != null && vis.hostessMover != null)
            {
                vis.hostessMover.TriggerReaction("ReactPos");
                if (vfx != null) vfx.PlayPinkHeartsBurst(vis.hostessMover.transform.position);
            }
        }

        private bool CanAffordInHand(int cost)
        {
            if (cost <= 0) return true;
            return gameManager != null && gameManager.CanAffordShiftExpense(cost);
        }

        private static void SetButtonAvailability(Button btn, bool available)
        {
            if (btn == null) return;
            btn.interactable = available;
            var cb = btn.colors;
            cb.disabledColor = new Color(0.28f, 0.28f, 0.32f, 0.55f);
            btn.colors = cb;
            var lbl = btn.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null)
                lbl.color = available ? Color.white : new Color(0.50f, 0.50f, 0.54f, 0.65f);
        }

        private void ApplyCheckoutOptionLabelsAndAffordability()
        {
            if (currentTable == null) return;
            if (!isTier2SendOff)
            {
                int giftCost = currentTable.GetCheckoutGiftCost(expensive: false);
                SetBtnLabel(extendBtn,    "Extend session?");
                SetBtnLabel(giftBtn,      $"Give gift. (¥{giftCost:N0})");
                SetBtnLabel(thankYouBtn,  "Thank you.");
                SetBtnLabel(apologizeBtn, "Our apologies.");
                SetButtonAvailability(extendBtn,    true);
                SetButtonAvailability(giftBtn,      CanAffordInHand(giftCost));
                SetButtonAvailability(thankYouBtn,  true);
                SetButtonAvailability(apologizeBtn, true);
            }
            else
            {
                int expCost = currentTable.GetCheckoutGiftCost(expensive: true);
                int rewardCost = currentTable.GetGirlRewardCost();
                SetBtnLabel(extendBtn,    $"Give expensive gift (¥{expCost:N0})");
                SetBtnLabel(giftBtn,      "Gracious send off");
                SetBtnLabel(thankYouBtn,  $"Give girl a reward (¥{rewardCost:N0})");
                SetBtnLabel(apologizeBtn, "Praise girl");
                SetButtonAvailability(extendBtn,    CanAffordInHand(expCost));
                SetButtonAvailability(giftBtn,      true);
                SetButtonAvailability(thankYouBtn,  CanAffordInHand(rewardCost));
                SetButtonAvailability(apologizeBtn, true);
            }
        }

        private void OnSlot1()
        {
            if (currentTable == null) return;
            int tNum = currentTable.tableNumber;
            if (!isTier2SendOff)
            {
                // Tier 1: Extend session? — Authentic Classic Cabaret 1-SHOT GAMBLE!
                // If guest declines, the session ends IMMEDIATELY at 1.0x bill (NO second pick!).
                if (currentTable.TryExtendSession())
                {
                    TriggerHostessHearts();
                    ShowOutcomeAndClose(
                        "Session extended!",
                        "<color=#FFE066>+30% Bill Bonus</color>  ·  <color=#FF99CC>New 45s Session</color>",
                        new Color(1f, 0.90f, 0.45f),
                        $"<color=#88FFAA>Table No. {tNum}: Guest extended session! (+30% bill bonus)</color>");
                }
                else
                {
                    int paid = Mathf.Max(0, currentTable.EstimateCurrentBill());
                    currentTable.FinalizeCheckout(1.0f);
                    ShowOutcomeAndClose(
                        "Guest declined to extend.",
                        $"<color=#FFE066>+¥{paid:N0} Paid</color>  ·  <color=#CCCCCC>1.0x Bill · Table Cleared</color>",
                        new Color(1f, 0.72f, 0.45f),
                        $"Table No. {tNum}: Guest declined extension (+¥{paid:N0}).");
                }
            }
            else
            {
                // Tier 2 (Post-Extension): Give expensive gift (deducts full Classic Cabaret cost, awards tier-scaled Fans, 1.20x bill)
                int expCost = currentTable.GetCheckoutGiftCost(expensive: true);
                int fans = currentTable.GetCheckoutGiftFanGain(expensive: true);
                int net = Mathf.RoundToInt(currentTable.EstimateCurrentBill() * 1.20f) - expCost;
                gameManager?.AddCheckoutFans(fans);
                currentTable.FinalizeCheckout(1.20f, expCost, ClubGameManager.ShiftExpenseCategory.GuestGift);
                string netTxt = net >= 0 ? $"+¥{net:N0} Net" : $"-¥{Mathf.Abs(net):N0} Net";
                ShowOutcomeAndClose(
                    "VIP overjoyed by expensive gift!",
                    $"<color=#FFE066>{netTxt}</color> <size=17>(1.20x - ¥{expCost:N0})</size>  ·  <color=#88DDFF>+{fans} Fans</color>",
                    new Color(1f, 0.90f, 0.45f),
                    $"<color=#FFE066>Table No. {tNum}: Expensive gift! ({netTxt}, +{fans} Fans)</color>");
            }
        }

        private void OnSlot2()
        {
            if (currentTable == null) return;
            int tNum = currentTable.tableNumber;
            if (!isTier2SendOff)
            {
                // Tier 1: Give gift. (Ends session immediately: +25 Mood, tier-scaled Fans, 1.15x bill minus full gift cost)
                int giftFee = currentTable.GetCheckoutGiftCost(expensive: false);
                int fans = currentTable.GetCheckoutGiftFanGain(expensive: false);
                int net = Mathf.RoundToInt(currentTable.EstimateCurrentBill() * 1.15f) - giftFee;
                currentTable.customerMood = Mathf.Clamp(currentTable.customerMood + 25f, 0f, 100f);
                gameManager?.AddCheckoutFans(fans);
                currentTable.FinalizeCheckout(1.15f, giftFee, ClubGameManager.ShiftExpenseCategory.GuestGift);
                string netTxt = net >= 0 ? $"+¥{net:N0} Net" : $"-¥{Mathf.Abs(net):N0} Net";
                ShowOutcomeAndClose(
                    "Guest delighted by gift!",
                    $"<color=#FFE066>{netTxt}</color> <size=17>(1.15x - ¥{giftFee:N0})</size>  ·  <color=#88FFAA>Mood +25</color>  ·  <color=#88DDFF>+{fans} Fans</color>",
                    new Color(1f, 0.90f, 0.45f),
                    $"<color=#88FFAA>Table No. {tNum}: Gift sent guest home happy! ({netTxt}, +{fans} Fans)</color>");
            }
            else
            {
                // Tier 2 (Post-Extension): Gracious send off (free polite bow, +12 Fans, 1.05x bill)
                int paid = Mathf.Max(0, Mathf.RoundToInt(currentTable.EstimateCurrentBill() * 1.05f));
                if (currentTable.assignedHostess != null)
                    currentTable.assignedHostess.currentStamina = Mathf.Min(
                        currentTable.assignedHostess.maxStamina,
                        currentTable.assignedHostess.currentStamina + 5f);
                gameManager?.AddCheckoutFans(12);
                currentTable.FinalizeCheckout(1.05f);
                ShowOutcomeAndClose(
                    "Gracious send-off!",
                    $"<color=#FFE066>+¥{paid:N0}</color> <size=17>(1.05x)</size>  ·  <color=#FF99CC>Girl HP +5</color>  ·  <color=#88DDFF>+12 Fans</color>",
                    new Color(1f, 0.94f, 0.78f),
                    $"Table No. {tNum}: Gracious send-off (+¥{paid:N0}, +12 Fans).");
            }
        }

        private void OnSlot3()
        {
            if (currentTable == null) return;
            int tNum = currentTable.tableNumber;
            if (!isTier2SendOff)
            {
                // Tier 1: Thank you. (Ends session immediately, +5 Fans if happy, 1.0x bill, no free HP heal)
                int paid = Mathf.Max(0, currentTable.EstimateCurrentBill());
                bool gotFans = currentTable.customerMood >= 60f;
                if (gotFans) gameManager?.AddCheckoutFans(5);
                currentTable.FinalizeCheckout(1.0f);
                ShowOutcomeAndClose(
                    "Guest left satisfied.",
                    $"<color=#FFE066>+¥{paid:N0}</color>{(gotFans ? "  ·  <color=#88DDFF>+5 Fans</color>" : "")}",
                    new Color(1f, 0.94f, 0.78f),
                    $"Table No. {tNum}: Checkout complete (+¥{paid:N0}).");
            }
            else
            {
                // Tier 2 (Post-Extension): Give girl a reward (deducts reward tip, restores +35 HP + Pink Hearts!)
                int rewardCost = currentTable.GetGirlRewardCost();
                int net = currentTable.EstimateCurrentBill() - rewardCost;
                if (currentTable.assignedHostess != null)
                    currentTable.assignedHostess.currentStamina = Mathf.Min(
                        currentTable.assignedHostess.maxStamina,
                        currentTable.assignedHostess.currentStamina + 35f);
                TriggerHostessHearts();
                currentTable.FinalizeCheckout(1.0f, rewardCost, ClubGameManager.ShiftExpenseCategory.GirlGift);
                string netTxt = net >= 0 ? $"+¥{net:N0} Net" : $"-¥{Mathf.Abs(net):N0} Net";
                ShowOutcomeAndClose(
                    "Girl rewarded!",
                    $"<color=#FFE066>{netTxt}</color> <size=17>(-¥{rewardCost:N0})</size>  ·  <color=#88FFAA>Girl HP +35 ♥</color>",
                    new Color(1f, 0.72f, 0.88f),
                    $"<color=#FF99CC>Table No. {tNum}: Girl rewarded! ({netTxt}, Girl HP +35)</color>");
            }
        }

        private void OnSlot4()
        {
            if (currentTable == null) return;
            int tNum = currentTable.tableNumber;
            if (!isTier2SendOff)
            {
                // Tier 1: Our apologies. (Ends session immediately: +18 Hostess HP, 0.90x bill, prevents fan loss)
                int paid = Mathf.Max(0, Mathf.RoundToInt(currentTable.EstimateCurrentBill() * 0.90f));
                if (currentTable.assignedHostess != null)
                    currentTable.assignedHostess.currentStamina = Mathf.Min(
                        currentTable.assignedHostess.maxStamina,
                        currentTable.assignedHostess.currentStamina + 18f);
                currentTable.FinalizeCheckout(0.90f);
                ShowOutcomeAndClose(
                    "Polite apology accepted.",
                    $"<color=#FFE066>+¥{paid:N0}</color> <size=17>(0.90x)</size>  ·  <color=#88FFAA>Girl HP +18</color>  ·  <color=#88DDFF>Fans Protected</color>",
                    new Color(0.78f, 0.92f, 1f),
                    $"Table No. {tNum}: Apologized to guest (+¥{paid:N0}, Girl HP +18).");
            }
            else
            {
                // Tier 2 (Post-Extension): Praise girl (free +18 HP + Pink Hearts!)
                int paid = Mathf.Max(0, currentTable.EstimateCurrentBill());
                if (currentTable.assignedHostess != null)
                    currentTable.assignedHostess.currentStamina = Mathf.Min(
                        currentTable.assignedHostess.maxStamina,
                        currentTable.assignedHostess.currentStamina + 18f);
                TriggerHostessHearts();
                currentTable.FinalizeCheckout(1.0f);
                ShowOutcomeAndClose(
                    "Girl praised!",
                    $"<color=#FFE066>+¥{paid:N0}</color>  ·  <color=#88FFAA>Girl HP +18 ♥</color>",
                    new Color(1f, 0.72f, 0.88f),
                    $"<color=#FF99CC>Table No. {tNum}: Praised hostess! (+¥{paid:N0}, Girl HP +18)</color>");
            }
        }

        public void Close()
        {
            checkoutHoldTimer = -1f;
            SetStackVisible(true);
            SetToast("");
            var camCtrl = GetCamCtrl();
            if (camCtrl != null) camCtrl.ClearBoothZoom();
            var bench = GetBench();
            if (bench != null)
            {
                if (!bench.gameObject.activeSelf) bench.gameObject.SetActive(true);
                bench.SetZoomedPopupContext(null, false);
            }
            currentTable = null;
            isTier2SendOff = false;
            if (panelRoot != null)
                panelRoot.SetActive(false);
        }
    }
}
