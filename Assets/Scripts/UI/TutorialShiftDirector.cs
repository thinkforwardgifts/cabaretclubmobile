using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// Locked, pausing step-by-step tutorial director for Shift 1 (full 3-minute shift).
    /// Walks the player through 5 scripted beats (Seat + Trait Match -> Hand Signal -> Trouble ->
    /// Champagne Time -> Checkout), pausing the shift clock & table timers during prompts,
    /// then unlocks seamlessly into free play for the remainder of the 3-minute shift.
    /// </summary>
    public class TutorialShiftDirector : MonoBehaviour
    {
        public static TutorialShiftDirector Instance { get; private set; }

        private enum Step
        {
            Inactive,
            WaitWalkIn,
            SeatHostess,
            ServePause,
            HandSignal,
            TroublePause,
            ResolveTrouble,
            WaitSecondGuestWalkIn,
            ActivateFever,
            FeverShowcase,
            Checkout,
            DoneToast
        }

        private ClubGameManager gm;
        private TableController targetTable;
        private Step step = Step.Inactive;
        private float stepTimer = 0f;

        private GameObject overlayRoot;
        private TMP_Text titleText;
        private TMP_Text bodyText;
        private Button skipBtn;
        private RectTransform spotlightRt;
        private TMP_Text pointerArrowText;
        private Canvas parentCanvas;

        public bool IsLockingTableTaps =>
            step != Step.Inactive && step != Step.DoneToast;

        public static bool AllowsTableTap(TableController table)
        {
            if (Instance == null || !Instance.IsLockingTableTaps) return true;
            if (Instance.targetTable == null || table != Instance.targetTable) return false;
            return Instance.step == Step.SeatHostess
                || Instance.step == Step.HandSignal
                || Instance.step == Step.ResolveTrouble
                || Instance.step == Step.Checkout;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (gm == null) gm = ClubSceneServices.Get<ClubGameManager>();
            if (gm == null || !gm.isShiftRunning)
            {
                if (step != Step.Inactive) ResetOverlay();
                return;
            }

            if (gm.isTutorialShift && gm.tutorialSuppressAutoEvents && step == Step.Inactive)
            {
                BeginTutorialSequence();
            }

            if (step == Step.Inactive) return;

            UpdateSpotlightTarget();

            switch (step)
            {
                case Step.WaitWalkIn:
                    if (targetTable != null && !targetTable.isGuestWalkingIn && targetTable.currentState == TableState.WaitingForHostess)
                    {
                        step = Step.SeatHostess;
                        gm.isTutorialPaused = true;
                        ShowBanner("STEP 1 OF 5 · SEAT A HOSTESS",
                            "A guest just sat at <b>Table 1</b>! Tap a hostess on the <b>left bench</b> (look for <b>◎</b> or <b>○</b> match), then tap <b>Table 1</b>.");
                    }
                    break;

                case Step.SeatHostess:
                    if (targetTable != null && targetTable.currentState == TableState.ActiveService && targetTable.assignedHostess != null)
                    {
                        CabaretClub.Audio.ClubAudioEvents.Instance?.PlayUiConfirm();
                        gm.isTutorialPaused = false;
                        step = Step.ServePause;
                        stepTimer = 2.6f;
                        ShowBanner("GREAT MATCH!", "Watch your hostess entertain the guest and build Mood & Revenue...");
                    }
                    break;

                case Step.ServePause:
                    stepTimer -= Time.deltaTime;
                    if (stepTimer <= 0f && targetTable != null)
                    {
                        targetTable.TriggerPresetHandSignal(HandSignalType.GuestGlass);
                        step = Step.HandSignal;
                        gm.isTutorialPaused = true;
                        ShowBanner("STEP 2 OF 5 - HAND SIGNAL",
                            "Your guest needs service! Tap pulsing <b>Table 1</b> and match the <b>Guest's Glass</b> icon to boost Mood & charge <b>Showtime</b>.");
                    }
                    break;

                case Step.HandSignal:
                    if (targetTable != null && targetTable.currentState == TableState.ActiveService && !targetTable.activeSignal.HasValue)
                    {
                        CabaretClub.Audio.ClubAudioEvents.Instance?.PlayUiConfirm();
                        gm.isTutorialPaused = false;
                        step = Step.TroublePause;
                        stepTimer = 2.2f;
                        ShowBanner("NICE SERVICE!", "Mood boosted and Champagne Time charged!");
                    }
                    break;

                case Step.TroublePause:
                    stepTimer -= Time.deltaTime;
                    if (stepTimer <= 0f && targetTable != null)
                    {
                        targetTable.TriggerSabotage();
                        step = Step.ResolveTrouble;
                        gm.isTutorialPaused = true;
                        ShowBanner("STEP 3 OF 5 - HANDLE TROUBLE",
                            "A guest is getting <b>Rowdy</b>! Tap flashing <b>Table 1</b> and calm him down before he hurts club mood.");
                    }
                    break;

                case Step.ResolveTrouble:
                    if (targetTable != null && !targetTable.isRowdyEvent &&
                        (targetTable.currentState == TableState.ActiveService || targetTable.currentState == TableState.Empty))
                    {
                        if (targetTable.currentState == TableState.Empty)
                        {
                            // Guest left (e.g. Protect Girl / Security) -> let a fresh guest walk in & sit properly
                            var nextGuest = CreatePresetGuest("Taro Tanaka");
                            var t = gm.SpawnPresetTutorialCustomer(nextGuest, 0);
                            if (t != null)
                            {
                                targetTable = t;
                                gm.isTutorialPaused = false;
                                step = Step.WaitSecondGuestWalkIn;
                                ShowBanner("NEXT GUEST ARRIVING", "A new guest is walking to <b>Table 1</b>...");
                                break;
                            }
                        }
                        gm.feverGauge = Mathf.Max(gm.feverGauge, 105f);
                        step = Step.ActivateFever;
                        gm.isTutorialPaused = true;
                        ShowBanner("STEP 4 OF 5 · SHOWTIME",
                            "Your <b>Showtime</b> gauge is full! Tap the glowing <b>SHOWTIME</b> button (top-right) to multiply spending!");
                    }
                    break;

                case Step.WaitSecondGuestWalkIn:
                    if (targetTable != null && !targetTable.isGuestWalkingIn && targetTable.currentState == TableState.WaitingForHostess)
                    {
                        if (gm.roster != null && gm.roster.Count > 0 && gm.roster[0] != null)
                            targetTable.AssignHostess(gm.roster[0], 0);
                        gm.feverGauge = Mathf.Max(gm.feverGauge, 105f);
                        step = Step.ActivateFever;
                        gm.isTutorialPaused = true;
                        ShowBanner("STEP 4 OF 5 · SHOWTIME",
                            "Your <b>Showtime</b> gauge is full! Tap the glowing <b>SHOWTIME</b> button (top-right) to multiply spending!");
                    }
                    break;

                case Step.ActivateFever:
                    if (!gm.isFeverActive && Input.GetMouseButtonDown(0))
                    {
                        var hud = ClubSceneServices.Get<ShiftHudUI>();
                        if (hud != null && hud.feverButton != null)
                        {
                            var frt = hud.feverButton.GetComponent<RectTransform>();
                            var c = hud.GetComponentInParent<Canvas>();
                            Camera uiCam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? c.worldCamera : null;
                            if (frt != null && RectTransformUtility.RectangleContainsScreenPoint(frt, Input.mousePosition, uiCam))
                                gm.ActivateFever();
                        }
                    }
                    if (gm.isFeverActive)
                    {
                        CabaretClub.Audio.ClubAudioEvents.Instance?.PlayUiConfirm();
                        gm.isTutorialPaused = false;
                        step = Step.FeverShowcase;
                        stepTimer = 3.0f;
                        ShowBanner("SHOWTIME ACTIVE!", "Guest spend is boosted and mood is maxed!");
                    }
                    break;

                case Step.FeverShowcase:
                    stepTimer -= Time.deltaTime;
                    if (stepTimer <= 0f && targetTable != null)
                    {
                        targetTable.ForceReadyForCheckout();
                        step = Step.Checkout;
                        gm.isTutorialPaused = true;
                        ShowBanner("STEP 5 OF 5 - CHECK OUT",
                            "Time's up for <b>Table 1</b>! Tap <b>Table 1</b> to <b>Check Out</b> and collect your <b>Yen</b> and <b>Fans</b>!");
                    }
                    break;

                case Step.Checkout:
                    if (targetTable != null && (targetTable.currentState == TableState.Empty || targetTable.currentState == TableState.ActiveService))
                    {
                        gm.CompleteOrSkipTutorial();
                        step = Step.DoneToast;
                        stepTimer = 4.0f;
                        if (skipBtn != null) skipBtn.gameObject.SetActive(false);
                        ShowBanner("★ TUTORIAL COMPLETE! ★",
                            "Now run the rest of your <b>3-minute shift</b> on your own!");
                    }
                    break;

                case Step.DoneToast:
                    stepTimer -= Time.unscaledDeltaTime;
                    if (stepTimer <= 0f)
                        ResetOverlay();
                    break;
            }
        }

        private CustomerData CreatePresetGuest(string guestName)
        {
            AppealTrait starterTrait = AppealTrait.Cute;
            if (gm != null && gm.roster != null && gm.roster.Count > 0 && gm.roster[0] != null)
            {
                var h0 = gm.roster[0];
                int bestAppeal = -1;
                foreach (AppealTrait tr in Enum.GetValues(typeof(AppealTrait)))
                {
                    int ap = h0.GetEffectiveLookAppeal(tr);
                    if (ap > bestAppeal) { bestAppeal = ap; starterTrait = tr; }
                }
            }

            if (gm != null)
                return gm.CreateTutorialCustomer(starterTrait);

            return new CustomerData
            {
                customerName = guestName,
                archetype = CustomerArchetype.Businessman,
                portraitKey = "cust_businessman",
                tier = CustomerTier.Average,
                preferredTrait = starterTrait,
                preferredService = ServiceStat.Talk,
                isLongSession = false,
                patienceSeconds = 26f,
                baseSpendPerMinute = 55000,
                troubleMultiplier = 1.0f
            };
        }

        private void BeginTutorialSequence()
        {
            var preset = CreatePresetGuest("Kenji Sato");

            targetTable = gm.SpawnPresetTutorialCustomer(preset, 0);
            if (targetTable == null)
            {
                gm.CompleteOrSkipTutorial();
                return;
            }

            step = Step.WaitWalkIn;
            gm.isTutorialPaused = false;
            EnsureOverlay();
            if (skipBtn != null) skipBtn.gameObject.SetActive(true);
            ShowBanner("FIRST SHIFT TUTORIAL", "Your first guest is walking into <b>Table 1</b>...");
        }

        private void OnSkipClicked()
        {
            gm?.CompleteOrSkipTutorial();
            ResetOverlay();
        }

        private void ResetOverlay()
        {
            step = Step.Inactive;
            targetTable = null;
            if (spotlightRt != null) spotlightRt.gameObject.SetActive(false);
            if (overlayRoot != null) overlayRoot.SetActive(false);
        }

        private void UpdateSpotlightTarget()
        {
            if (spotlightRt == null) return;

            bool show = false;
            Vector2 screenPos = Vector2.zero;
            Vector2 boxSize = new Vector2(150f, 150f);
            string arrowLabel = "▼ TAP HERE ▼";

            if (step == Step.SeatHostess)
            {
                show = true;
                var bench = ClubSceneServices.Get<HostessBenchUI>();
                bool hasSelected = bench != null && bench.selectedHostess != null;
                if (!hasSelected)
                {
                    screenPos = new Vector2(Screen.width * 0.08f, Screen.height * 0.56f);
                    boxSize = new Vector2(160f, 180f);
                    arrowLabel = "▼ 1. TAP HOSTESS ▼";
                }
                else if (targetTable != null && Camera.main != null)
                {
                    Vector3 wp = Camera.main.WorldToScreenPoint(targetTable.transform.position + Vector3.up * 0.7f);
                    screenPos = new Vector2(wp.x, wp.y);
                    arrowLabel = "▼ 2. TAP TABLE 1 ▼";
                }
            }
            else if ((step == Step.HandSignal || step == Step.ResolveTrouble || step == Step.Checkout) && targetTable != null && Camera.main != null)
            {
                show = true;
                Vector3 wp = Camera.main.WorldToScreenPoint(targetTable.transform.position + Vector3.up * 0.8f);
                screenPos = new Vector2(wp.x, wp.y);
                arrowLabel = step == Step.HandSignal ? "▼ SERVE SIGNAL ▼" : step == Step.ResolveTrouble ? "▼ CALM GUEST ▼" : "▼ CHECK OUT ▼";
            }
            else if (step == Step.ActivateFever)
            {
                var hud = ClubSceneServices.Get<ShiftHudUI>();
                if (hud != null && hud.feverButton != null)
                {
                    show = true;
                    var frt = hud.feverButton.GetComponent<RectTransform>();
                    Vector3 wp = frt.position;
                    screenPos = RectTransformUtility.WorldToScreenPoint(null, wp);
                    boxSize = new Vector2(200f, 100f);
                    arrowLabel = "▼ SHOWTIME! ▼";
                }
            }

            if (spotlightRt.gameObject.activeSelf != show)
                spotlightRt.gameObject.SetActive(show);
            if (!show) return;

            Camera uiCam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay) ? parentCanvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayRoot.GetComponent<RectTransform>(), screenPos, uiCam, out Vector2 localPt))
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 5.2f) * 0.10f;
                spotlightRt.anchoredPosition = localPt;
                spotlightRt.sizeDelta = boxSize * pulse;
                if (pointerArrowText != null)
                {
                    pointerArrowText.text = arrowLabel;
                    pointerArrowText.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Sin(Time.unscaledTime * 6.5f) * 8f);
                }
            }
        }

        private void ShowBanner(string title, string body)
        {
            EnsureOverlay();
            if (overlayRoot != null) overlayRoot.SetActive(true);
            if (titleText != null) titleText.text = title;
            if (bodyText != null) bodyText.text = body;
        }

        private void EnsureOverlay()
        {
            if (overlayRoot != null) return;

            var canvas = ClubSceneServices.Get<Canvas>();
            if (canvas == null) return;
            parentCanvas = canvas;

            overlayRoot = new GameObject("TutorialShiftOverlay", typeof(RectTransform));
            overlayRoot.transform.SetParent(canvas.transform, false);
            var rootRt = overlayRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Top-center advisor card (raycastTarget=false so floor & popups remain clickable)
            var card = new GameObject("AdvisorCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(overlayRoot.transform, false);
            var crt = card.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.18f, 0.72f);
            crt.anchorMax = new Vector2(0.70f, 0.89f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;
            var cImg = card.GetComponent<Image>();
            cImg.color = new Color(0.06f, 0.02f, 0.08f, 0.94f);
            cImg.raycastTarget = false;
            var outline = card.AddComponent<Outline>();
            outline.effectColor = new Color(0.95f, 0.78f, 0.36f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);

            titleText = CabaretMenuChrome.MakeTMP(card.transform, "", 25, new Color(1f, 0.85f, 0.38f),
                new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.94f), TextAlignmentOptions.Center);
            titleText.enableAutoSizing = true; titleText.fontSizeMin = 18f; titleText.fontSizeMax = 26f;
            titleText.raycastTarget = false;

            bodyText = CabaretMenuChrome.MakeTMP(card.transform, "", 22, Color.white,
                new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.62f), TextAlignmentOptions.Center);
            bodyText.enableAutoSizing = true; bodyText.fontSizeMin = 17f; bodyText.fontSizeMax = 23f;
            bodyText.raycastTarget = false;

            // Skip Tutorial button (bottom-right, never covers Timer/Showtime HUD)
            var skipGo = new GameObject("SkipTutorialBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            skipGo.transform.SetParent(overlayRoot.transform, false);
            var srt = skipGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.80f, 0.03f);
            srt.anchorMax = new Vector2(0.985f, 0.10f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;
            skipGo.GetComponent<Image>().color = new Color(0.42f, 0.08f, 0.18f, 0.95f);
            var sOut = skipGo.AddComponent<Outline>();
            sOut.effectColor = new Color(0.95f, 0.78f, 0.36f, 0.9f);
            skipBtn = skipGo.GetComponent<Button>();
            skipBtn.onClick.AddListener(OnSkipClicked);
            var skipLbl = CabaretMenuChrome.MakeTMP(skipGo.transform, "<b>SKIP TUTORIAL >></b>", 18, new Color(1f, 0.92f, 0.75f),
                Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
            skipLbl.enableAutoSizing = true; skipLbl.fontSizeMin = 14f; skipLbl.fontSizeMax = 19f;
            skipLbl.raycastTarget = false;
            // Pulsing Gold Spotlight Reticle + Bouncing Pointer Arrow (never blocks raycasts)
            var spotGo = new GameObject("TutorialSpotlightRing", typeof(RectTransform), typeof(Image));
            spotGo.transform.SetParent(overlayRoot.transform, false);
            spotlightRt = spotGo.GetComponent<RectTransform>();
            spotlightRt.anchorMin = new Vector2(0.5f, 0.5f);
            spotlightRt.anchorMax = new Vector2(0.5f, 0.5f);
            spotlightRt.sizeDelta = new Vector2(150f, 150f);
            var spImg = spotGo.GetComponent<Image>();
            spImg.color = new Color(1f, 0.85f, 0.30f, 0.16f);
            spImg.raycastTarget = false;
            var spOut = spotGo.AddComponent<Outline>();
            spOut.effectColor = new Color(1f, 0.85f, 0.30f, 0.95f);
            spOut.effectDistance = new Vector2(3f, -3f);

            var arrowGo = new GameObject("PointerArrow", typeof(RectTransform));
            arrowGo.transform.SetParent(spotGo.transform, false);
            var art = arrowGo.GetComponent<RectTransform>();
            art.anchorMin = new Vector2(0.5f, 1f);
            art.anchorMax = new Vector2(0.5f, 1f);
            art.pivot = new Vector2(0.5f, 0f);
            art.sizeDelta = new Vector2(260f, 44f);
            pointerArrowText = arrowGo.AddComponent<TextMeshProUGUI>();
            pointerArrowText.fontSize = 20;
            pointerArrowText.fontStyle = FontStyles.Bold;
            pointerArrowText.color = new Color(1f, 0.88f, 0.36f);
            pointerArrowText.alignment = TextAlignmentOptions.Center;
            pointerArrowText.raycastTarget = false;
            spotGo.SetActive(false);

            CabaretUITheme.ApplyToHierarchy(overlayRoot.transform);
        }
    }
}
