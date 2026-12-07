using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// Contextual 3-part interactive tutorial with pulsing highlight frames & explanations:
    /// 1. Hub UI walkthrough (first Hub visit)
    /// 2. Live Shift walkthrough (first shift: Seat Hostess -> Hand Signal -> Showtime)
    /// 3. Boss Battle walkthrough (first Boss Battle: Rival VS Bar -> Showtime Shield)
    /// Toggleable anytime in Settings (KOC_TutorialsEnabled).
    /// </summary>
    public class InteractiveTutorialDirector : MonoBehaviour
    {
        public const string PrefEnabled = "KOC_TutorialsEnabled";
        public const string PrefHubSeen = "KOC_Tut_Hub_v1";
        public const string PrefShiftSeen = "KOC_Tut_Shift_v1";
        public const string PrefBossSeen = "KOC_Tut_Boss_v1";

        private static InteractiveTutorialDirector _instance;

        private Canvas canvas;
        private GameObject cardRoot;
        private RectTransform highlightRt;
        private Image highlightImg;
        private TMP_Text titleTxt;
        private TMP_Text bodyTxt;
        private Button nextBtn;
        private TMP_Text nextLbl;

        private enum Mode { None, Hub, Shift, Boss }
        private Mode mode = Mode.None;
        private int step = 0;

        private ClubGameManager gm;
        private Transform hubRoot;
        private int shiftSubPhase = 0; // 0=wait seat, 1=wait signal, 2=wait showtime, 3=done

        private readonly (string title, string body, Vector2 minA, Vector2 maxA)[] hubSteps =
        {
            ("FLOOR LINEUP",
             "Manage your 8-girl rotation here. Drag slots to reorder, tap to inspect 2-shift fatigue, or use Diamonds for <b>Spa (5 ◆)</b> & Headliner <b>Lv+1</b>.",
             new Vector2(0.278f, 0.08f), new Vector2(0.720f, 0.92f)),
            ("TOKYO REGIONS",
             "Invest in <b>Partner Businesses</b> to grow Region Fans and unlock each Region's Boss Battle at Rank #2.",
             new Vector2(0.035f, 0.83f), new Vector2(0.270f, 0.90f)),
            ("BAR, UPGRADES & DATES",
             "Stock <b>Bar & Cigars</b> for 3x returns, buy permanent <b>Centerpieces (¥)</b> or <b>Themes (◆)</b>, and take Headliners on <b>Special Training</b> dates (Lv.1 / 10 / 15) to raise Look Stats!",
             new Vector2(0.035f, 0.56f), new Vector2(0.270f, 0.77f)),
            ("OPEN FOR BUSINESS",
             "When your lineup is ready, tap <b>OPEN CLUB</b> to start a 3-minute shift!",
             new Vector2(0.728f, 0.03f), new Vector2(0.965f, 0.16f)),
        };

        private readonly (string title, string body, Vector2 minA, Vector2 maxA)[] bossSteps =
        {
            ("BOSS BATTLE: RIVAL VS BAR",
             "Out-earn the Rival Club before the 0:00 timer to win bonus Yen, <b>+25 ◆</b>, Storyline Cutscenes, and expand your club!",
             new Vector2(0.28f, 0.84f), new Vector2(0.72f, 0.98f)),
            ("CHAMPAGNE ATTACKS & SHIELD",
             "Rivals launch <b>CHAMPAGNE ATTACKS</b> to kick out guests! Activate <b>SHOWTIME!</b> to shield your tables from attacks and boost sales.",
             new Vector2(0.71f, 0.77f), new Vector2(0.99f, 0.96f)),
        };

        public static bool AreTutorialsEnabled() => PlayerPrefs.GetInt(PrefEnabled, 1) == 1;

        public static void SetTutorialsEnabled(bool enabled)
        {
            PlayerPrefs.SetInt(PrefEnabled, enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (!enabled && _instance != null)
                _instance.CloseAll();
        }

        public static void ResetAllTutorials()
        {
            PlayerPrefs.SetInt(PrefEnabled, 1);
            PlayerPrefs.DeleteKey(PrefHubSeen);
            PlayerPrefs.DeleteKey(PrefShiftSeen);
            PlayerPrefs.DeleteKey(PrefBossSeen);
            PlayerPrefs.DeleteKey("Cabaret_GameplayTutSeen_v1");
            PlayerPrefs.Save();
        }

        private static InteractiveTutorialDirector EnsureInstance()
        {
            if (_instance == null)
            {
                var go = new GameObject("InteractiveTutorialDirector");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<InteractiveTutorialDirector>();
                _instance.BuildUI();
            }
            return _instance;
        }

        public static void TryStartHubWalkthrough(Transform hubCanvas)
        {
            if (!AreTutorialsEnabled() || PlayerPrefs.GetInt(PrefHubSeen, 0) == 1) return;
            var inst = EnsureInstance();
            if (inst.mode != Mode.None) return;
            inst.hubRoot = hubCanvas;
            inst.mode = Mode.Hub;
            inst.step = 0;
            inst.ShowStepUI();
        }

        public static void TryStartShiftWalkthrough(ClubGameManager gameManager)
        {
            if (!AreTutorialsEnabled() || gameManager == null) return;
            var inst = EnsureInstance();
            inst.gm = gameManager;

            if (gameManager.activeRival != null)
            {
                if (PlayerPrefs.GetInt(PrefBossSeen, 0) == 1) return;
                inst.mode = Mode.Boss;
                inst.step = 0;
                inst.ShowStepUI();
            }
            else
            {
                if (PlayerPrefs.GetInt(PrefShiftSeen, 0) == 1) return;
                inst.mode = Mode.Shift;
                inst.step = 0;
                inst.shiftSubPhase = 0;
                if (inst.cardRoot != null) inst.cardRoot.SetActive(false);
                if (inst.highlightRt != null) inst.highlightRt.gameObject.SetActive(false);
            }
        }

        private void BuildUI()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 520;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            // Pulsing Highlight Frame (non-blocking so user can click through!)
            var hlGo = new GameObject("HighlightFrame", typeof(RectTransform));
            hlGo.transform.SetParent(transform, false);
            highlightRt = hlGo.GetComponent<RectTransform>();
            highlightImg = hlGo.AddComponent<Image>();
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            if (boxSp != null) { highlightImg.sprite = boxSp; highlightImg.type = Image.Type.Sliced; }
            highlightImg.color = new Color(1f, 0.85f, 0.24f, 0.90f);
            highlightImg.raycastTarget = false;
            var outl = hlGo.AddComponent<Outline>();
            outl.effectColor = new Color(1f, 0.72f, 0.12f, 0.95f);
            outl.effectDistance = new Vector2(3f, -3f);
            hlGo.SetActive(false);

            // Compact Floating Callout Card (bottom-center / upper-center depending on target)
            cardRoot = new GameObject("TutorialCard", typeof(RectTransform));
            cardRoot.transform.SetParent(transform, false);
            var crt = cardRoot.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.24f, 0.04f);
            crt.anchorMax = new Vector2(0.76f, 0.25f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var cBg = cardRoot.AddComponent<Image>();
            if (boxSp != null) { cBg.sprite = boxSp; cBg.type = Image.Type.Sliced; }
            cBg.color = new Color(0.10f, 0.05f, 0.16f, 0.96f);

            var tGo = new GameObject("Title", typeof(RectTransform));
            tGo.transform.SetParent(cardRoot.transform, false);
            var trt = tGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.04f, 0.68f); trt.anchorMax = new Vector2(0.74f, 0.95f);
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            titleTxt = tGo.AddComponent<TextMeshProUGUI>();
            titleTxt.fontSize = 18;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.color = new Color(1f, 0.86f, 0.32f);
            titleTxt.alignment = TextAlignmentOptions.MidlineLeft;
            titleTxt.raycastTarget = false;

            var bGo = new GameObject("Body", typeof(RectTransform));
            bGo.transform.SetParent(cardRoot.transform, false);
            var brt = bGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.04f, 0.12f); brt.anchorMax = new Vector2(0.74f, 0.68f);
            brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
            bodyTxt = bGo.AddComponent<TextMeshProUGUI>();
            bodyTxt.fontSize = 14;
            bodyTxt.color = Color.white;
            bodyTxt.alignment = TextAlignmentOptions.TopLeft;
            bodyTxt.raycastTarget = false;

            // Next / Got It Button
            var nGo = new GameObject("NextBtn", typeof(RectTransform));
            nGo.transform.SetParent(cardRoot.transform, false);
            var nrt = nGo.GetComponent<RectTransform>();
            nrt.anchorMin = new Vector2(0.76f, 0.50f); nrt.anchorMax = new Vector2(0.97f, 0.88f);
            nrt.offsetMin = Vector2.zero; nrt.offsetMax = Vector2.zero;
            var nBg = nGo.AddComponent<Image>();
            nBg.color = new Color(0.72f, 0.50f, 0.10f, 0.98f);
            nextBtn = nGo.AddComponent<Button>();
            nextBtn.targetGraphic = nBg;
            nextBtn.onClick.AddListener(OnNextClicked);
            var nlGo = new GameObject("Lbl", typeof(RectTransform));
            nlGo.transform.SetParent(nGo.transform, false);
            var nlrt = nlGo.GetComponent<RectTransform>();
            nlrt.anchorMin = Vector2.zero; nlrt.anchorMax = Vector2.one;
            nlrt.offsetMin = Vector2.zero; nlrt.offsetMax = Vector2.zero;
            nextLbl = nlGo.AddComponent<TextMeshProUGUI>();
            nextLbl.fontSize = 15;
            nextLbl.fontStyle = FontStyles.Bold;
            nextLbl.color = Color.white;
            nextLbl.alignment = TextAlignmentOptions.Center;
            nextLbl.raycastTarget = false;

            // Skip / Hide Button
            var sGo = new GameObject("SkipBtn", typeof(RectTransform));
            sGo.transform.SetParent(cardRoot.transform, false);
            var srt = sGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.76f, 0.12f); srt.anchorMax = new Vector2(0.97f, 0.44f);
            srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
            var sBg = sGo.AddComponent<Image>();
            sBg.color = new Color(0.24f, 0.14f, 0.28f, 0.95f);
            var sBtn = sGo.AddComponent<Button>();
            sBtn.targetGraphic = sBg;
            sBtn.onClick.AddListener(OnSkipClicked);
            var slGo = new GameObject("Lbl", typeof(RectTransform));
            slGo.transform.SetParent(sGo.transform, false);
            var slrt = slGo.GetComponent<RectTransform>();
            slrt.anchorMin = Vector2.zero; slrt.anchorMax = Vector2.one;
            slrt.offsetMin = Vector2.zero; slrt.offsetMax = Vector2.zero;
            var sTmp = slGo.AddComponent<TextMeshProUGUI>();
            sTmp.text = "Skip";
            sTmp.fontSize = 13;
            sTmp.color = new Color(0.86f, 0.80f, 0.92f);
            sTmp.alignment = TextAlignmentOptions.Center;
            sTmp.raycastTarget = false;

            cardRoot.SetActive(false);
        }

        private void Update()
        {
            if (mode == Mode.None) return;

            if (highlightImg != null && highlightRt != null && highlightRt.gameObject.activeSelf)
            {
                float a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3.5f));
                highlightImg.color = new Color(1f, 0.85f, 0.24f, a);
            }

            if (mode == Mode.Hub && (hubRoot == null || !hubRoot.gameObject.activeInHierarchy))
            {
                CloseAll();
                return;
            }

            if (mode == Mode.Shift)
                UpdateShiftWalkthrough();
        }

        private void UpdateShiftWalkthrough()
        {
            if (gm == null || !gm.isShiftRunning)
            {
                CloseAll();
                return;
            }

            bool hasSeatedCustomer = false;
            bool hasSeatedHostess = false;
            bool hasSignal = false;
            foreach (var t in gm.tables)
            {
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                if (t.currentCustomer != null) hasSeatedCustomer = true;
                if (t.assignedHostess != null) hasSeatedHostess = true;
                if (t.currentState == TableState.NeedsAttention) hasSignal = true;
            }

            if (shiftSubPhase == 0)
            {
                if (hasSeatedCustomer && !hasSeatedHostess)
                {
                    ShowCallout("STEP 1: SEAT A HOSTESS",
                        "Drag a hostess from the left <b>Standby</b> list onto the occupied booth (or tap her, then tap the booth). Watch the match ring!",
                        new Vector2(0.01f, 0.14f), new Vector2(0.14f, 0.90f), showNext: false);
                }
                else if (hasSeatedHostess)
                {
                    shiftSubPhase = 1;
                    HideOverlayOnly();
                }
            }
            else if (shiftSubPhase == 1)
            {
                if (hasSignal)
                {
                    ShowCallout("STEP 2: HAND SIGNAL!",
                        "A booth needs help! Tap the flashing <b>Help please!</b> booth and pick the item she requests to boost mood & Showtime.",
                        new Vector2(0.18f, 0.28f), new Vector2(0.82f, 0.72f), showNext: false);
                }
                else if (gm.feverGauge >= 30f && cardRoot != null && cardRoot.activeSelf)
                {
                    shiftSubPhase = 2;
                    HideOverlayOnly();
                }
            }
            else if (shiftSubPhase == 2)
            {
                if (gm.feverGauge >= 100f && !gm.isFeverActive)
                {
                    ShowCallout("STEP 3: ACTIVATE SHOWTIME!",
                        "Showtime is ready! Tap <b>SHOWTIME!</b> (top-right) to boost table spending and pause stamina drain.",
                        new Vector2(0.71f, 0.77f), new Vector2(0.99f, 0.96f), showNext: false);
                }
                else if (gm.isFeverActive)
                {
                    PlayerPrefs.SetInt(PrefShiftSeen, 1);
                    PlayerPrefs.Save();
                    CloseAll();
                }
            }
        }

        private void ShowStepUI()
        {
            if (mode == Mode.Hub)
            {
                if (step >= hubSteps.Length)
                {
                    PlayerPrefs.SetInt(PrefHubSeen, 1);
                    PlayerPrefs.Save();
                    CloseAll();
                    return;
                }
                var s = hubSteps[step];
                ShowCallout($"{s.title} ({step + 1}/{hubSteps.Length})", s.body, s.minA, s.maxA, showNext: true,
                    nextLabel: step >= hubSteps.Length - 1 ? "Got It!" : "Next >");
            }
            else if (mode == Mode.Boss)
            {
                if (step >= bossSteps.Length)
                {
                    PlayerPrefs.SetInt(PrefBossSeen, 1);
                    PlayerPrefs.Save();
                    CloseAll();
                    return;
                }
                var s = bossSteps[step];
                ShowCallout($"{s.title} ({step + 1}/{bossSteps.Length})", s.body, s.minA, s.maxA, showNext: true,
                    nextLabel: step >= bossSteps.Length - 1 ? "Fight!" : "Next >");
            }
        }

        private void ShowCallout(string title, string body, Vector2 hlMin, Vector2 hlMax, bool showNext, string nextLabel = "Next >")
        {
            if (highlightRt != null)
            {
                highlightRt.anchorMin = hlMin;
                highlightRt.anchorMax = hlMax;
                highlightRt.offsetMin = Vector2.zero;
                highlightRt.offsetMax = Vector2.zero;
                highlightRt.gameObject.SetActive(true);
            }
            if (cardRoot != null)
            {
                var crt = cardRoot.GetComponent<RectTransform>();
                bool placeTop = hlMax.y < 0.35f;
                crt.anchorMin = placeTop ? new Vector2(0.24f, 0.74f) : new Vector2(0.24f, 0.04f);
                crt.anchorMax = placeTop ? new Vector2(0.76f, 0.95f) : new Vector2(0.76f, 0.25f);
                cardRoot.SetActive(true);
            }
            if (titleTxt != null) titleTxt.text = title;
            if (bodyTxt != null) bodyTxt.text = body;
            if (nextBtn != null) nextBtn.gameObject.SetActive(showNext);
            if (nextLbl != null) nextLbl.text = nextLabel;
        }

        private void HideOverlayOnly()
        {
            if (cardRoot != null) cardRoot.SetActive(false);
            if (highlightRt != null) highlightRt.gameObject.SetActive(false);
        }

        private void OnNextClicked()
        {
            step++;
            ShowStepUI();
        }

        private void OnSkipClicked()
        {
            if (mode == Mode.Hub) PlayerPrefs.SetInt(PrefHubSeen, 1);
            else if (mode == Mode.Shift) PlayerPrefs.SetInt(PrefShiftSeen, 1);
            else if (mode == Mode.Boss) PlayerPrefs.SetInt(PrefBossSeen, 1);
            PlayerPrefs.Save();
            CloseAll();
        }

        public void CloseAll()
        {
            mode = Mode.None;
            HideOverlayOnly();
        }
    }
}
