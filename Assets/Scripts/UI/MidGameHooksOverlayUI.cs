using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Audio;

namespace CabaretClub.UI
{
    /// <summary>
    /// Self-contained Ginza Art-Deco overlay controller for Mid-Game Hooks:
    /// 1. Non-blocking In-Shift Headliner 1-Liner Toast (Great Match / Fever)
    /// 2. Between-Shift Office Rumor Events (Shift 10+, every 3 shifts)
    /// 3. Voiced Headliner Bond Milestone Scenes (Lv 10 / Lv 20 / Lv 30)
    /// </summary>
    public class MidGameHooksOverlayUI : MonoBehaviour
    {
        public static MidGameHooksOverlayUI Instance { get; private set; }

        private Canvas overlayCanvas;
        private GameObject toastRoot;
        private Image toastPortrait;
        private TMP_Text toastNameTxt;
        private TMP_Text toastQuoteTxt;
        private float toastHideAt = -10f;

        private GameObject criticBannerRoot;
        private TMP_Text criticTitleTxt;
        private TMP_Text criticSubTxt;
        private float criticHideAt = -10f;

        private GameObject modalRoot;
        private ClubGameManager boundGm;
        private bool wasShiftRunning = false;
        private int lastOfficeEventShift = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("MidGameHooksOverlayUI");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<MidGameHooksOverlayUI>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildCanvas();
        }

        private void BuildCanvas()
        {
            overlayCanvas = gameObject.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 480;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            // Non-blocking In-Shift 1-Liner Toast (top-left below HUD)
            toastRoot = new GameObject("HeadlinerOneLinerToast", typeof(RectTransform), typeof(Image));
            toastRoot.transform.SetParent(overlayCanvas.transform, false);
            var trt = toastRoot.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.02f, 0.77f);
            trt.anchorMax = new Vector2(0.36f, 0.875f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var tImg = toastRoot.GetComponent<Image>();
            tImg.color = new Color(0.09f, 0.02f, 0.06f, 0.92f);
            tImg.raycastTarget = false;
            var tOut = toastRoot.AddComponent<Outline>();
            tOut.effectColor = new Color(0.92f, 0.76f, 0.36f, 0.95f);
            tOut.effectDistance = new Vector2(2f, -2f);

            var portGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            portGo.transform.SetParent(toastRoot.transform, false);
            var prt = portGo.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.02f, 0.08f);
            prt.anchorMax = new Vector2(0.18f, 0.92f);
            prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
            toastPortrait = portGo.GetComponent<Image>();
            toastPortrait.preserveAspect = true;
            toastPortrait.raycastTarget = false;

            toastNameTxt = CabaretMenuChrome.MakeTMP(toastRoot.transform, "", 16, new Color(1f, 0.88f, 0.45f),
                new Vector2(0.20f, 0.56f), new Vector2(0.97f, 0.94f), TextAlignmentOptions.MidlineLeft);
            toastNameTxt.raycastTarget = false;

            toastQuoteTxt = CabaretMenuChrome.MakeTMP(toastRoot.transform, "", 14, new Color(0.98f, 0.95f, 0.92f),
                new Vector2(0.20f, 0.06f), new Vector2(0.97f, 0.58f), TextAlignmentOptions.MidlineLeft);
            toastQuoteTxt.raycastTarget = false;

            toastRoot.SetActive(false);

            // Non-blocking Golden Critic Cinema Subtitle Strip (bottom-center)
            criticBannerRoot = new GameObject("GoldenCriticSubtitleBanner", typeof(RectTransform), typeof(Image));
            criticBannerRoot.transform.SetParent(overlayCanvas.transform, false);
            var cbrt = criticBannerRoot.GetComponent<RectTransform>();
            cbrt.anchorMin = new Vector2(0.18f, 0.05f);
            cbrt.anchorMax = new Vector2(0.82f, 0.175f);
            cbrt.offsetMin = Vector2.zero; cbrt.offsetMax = Vector2.zero;
            var cbImg = criticBannerRoot.GetComponent<Image>();
            cbImg.color = new Color(0.06f, 0.015f, 0.045f, 0.94f);
            cbImg.raycastTarget = false;
            var cbOut = criticBannerRoot.AddComponent<Outline>();
            cbOut.effectColor = new Color(1.0f, 0.84f, 0.34f, 0.98f);
            cbOut.effectDistance = new Vector2(2.5f, -2.5f);

            criticTitleTxt = CabaretMenuChrome.MakeTMP(criticBannerRoot.transform, "", 17, new Color(1f, 0.88f, 0.42f),
                new Vector2(0.04f, 0.54f), new Vector2(0.96f, 0.94f), TextAlignmentOptions.Center);
            criticTitleTxt.raycastTarget = false;

            criticSubTxt = CabaretMenuChrome.MakeTMP(criticBannerRoot.transform, "", 19, Color.white,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.56f), TextAlignmentOptions.Center);
            criticSubTxt.raycastTarget = false;

            criticBannerRoot.SetActive(false);
        }

        private void Update()
        {
            if (boundGm == null)
            {
                boundGm = ClubSceneServices.Get<ClubGameManager>();
                if (boundGm != null)
                {
                    boundGm.OnHostessOneLiner -= ShowOneLinerToast;
                    boundGm.OnHostessOneLiner += ShowOneLinerToast;
                }
            }

            if (toastRoot != null && toastRoot.activeSelf && Time.unscaledTime >= toastHideAt)
                toastRoot.SetActive(false);

            if (criticBannerRoot != null && criticBannerRoot.activeSelf && Time.unscaledTime >= criticHideAt)
                criticBannerRoot.SetActive(false);

            // Detect return to Club Office after a shift completes (when no cutscene or modal is active)
            if (boundGm != null)
            {
                if (wasShiftRunning && !boundGm.isShiftRunning)
                {
                    wasShiftRunning = false;
                }
                else if (boundGm.isShiftRunning)
                {
                    wasShiftRunning = true;
                }

                if (!boundGm.isShiftRunning && modalRoot == null && !StorylineCutscenePlayer.IsPlaying)
                {
                    var menu = ClubSceneServices.Get<CabaretMenuController>();
                    if (menu != null && menu.IsOpen)
                    {
                        if (!TryTriggerPendingBondMilestone(boundGm))
                            TryTriggerScheduledOfficeEvent(boundGm);
                    }
                }
            }
        }

        public void ShowOneLinerToast(HostessData h, string quote)
        {
            if (toastRoot == null || h == null || string.IsNullOrEmpty(quote)) return;
            var sp = PortraitCache.Get(h.id);
            if (toastPortrait != null)
            {
                toastPortrait.sprite = sp;
                toastPortrait.enabled = sp != null;
            }
            if (toastNameTxt != null) toastNameTxt.text = $"<b>✦ {h.displayName.ToUpperInvariant()}</b>";
            if (toastQuoteTxt != null) toastQuoteTxt.text = $"<i>\"{quote}\"</i>";
            toastRoot.SetActive(true);
            toastHideAt = Time.unscaledTime + 2.4f;
        }

        private bool TryTriggerPendingBondMilestone(ClubGameManager gm)
        {
            if (gm == null || gm.roster == null) return false;
            int[] tiers = { 10, 20, 30 };
            for (int i = 0; i < gm.roster.Count; i++)
            {
                var h = gm.roster[i];
                if (h == null || h.maxStatCap < 100) continue;
                for (int ti = 0; ti < tiers.Length; ti++)
                {
                    int tier = tiers[ti];
                    if (h.level >= tier)
                    {
                        string key = $"KOC_BondSeen_{h.id}_{tier}";
                        if (PlayerPrefs.GetInt(key, 0) == 0)
                        {
                            PlayerPrefs.SetInt(key, 1);
                            PlayerPrefs.Save();
                            ShowBondScene(h, tier);
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        private void TryTriggerScheduledOfficeEvent(ClubGameManager gm)
        {
            if (gm == null || gm.progression == null) return;
            int done = gm.progression.shiftsCompleted;
            if (done < 10 || done % 3 != 0 || done == lastOfficeEventShift) return;
            string prefKey = $"KOC_OfficeEventShift_{done}";
            if (PlayerPrefs.GetInt(prefKey, 0) == 1) return;
            PlayerPrefs.SetInt(prefKey, 1);
            PlayerPrefs.Save();
            lastOfficeEventShift = done;
            var ev = MidGameHooksCatalog.OfficeEvents[UnityEngine.Random.Range(0, MidGameHooksCatalog.OfficeEvents.Length)];
            ShowOfficeRumorEvent(ev, gm);
        }

        public void ShowOfficeRumorEvent(OfficeRumorEventDef ev, ClubGameManager gm)
        {
            if (ev == null || gm == null) return;
            CloseModal();

            modalRoot = new GameObject("OfficeRumorEventModal", typeof(RectTransform), typeof(Image));
            modalRoot.transform.SetParent(overlayCanvas.transform, false);
            var bgRt = modalRoot.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            modalRoot.GetComponent<Image>().color = new Color(0.03f, 0.01f, 0.03f, 0.78f);

            var card = new GameObject("Card", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(modalRoot.transform, false);
            var crt = card.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.24f, 0.22f); crt.anchorMax = new Vector2(0.76f, 0.78f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var cImg = card.GetComponent<Image>();
            var argyle = CabaretMenuChrome.LoadMakeoverSprite("Makeover_VelvetArgyle");
            if (argyle != null) { cImg.sprite = argyle; cImg.color = Color.white; }
            else cImg.color = new Color(0.11f, 0.02f, 0.07f, 0.98f);

            CabaretMenuChrome.MakeTMP(card.transform, "<b>✦ GINZA OFFICE RUMOR ✦</b>", 18, new Color(0.95f, 0.78f, 0.38f),
                new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.95f), TextAlignmentOptions.Center);
            CabaretMenuChrome.MakeTMP(card.transform, $"<b>{ev.title}</b>", 26, Color.white,
                new Vector2(0.06f, 0.70f), new Vector2(0.94f, 0.84f), TextAlignmentOptions.Center);
            CabaretMenuChrome.MakeTMP(card.transform, ev.body, 18, new Color(0.94f, 0.90f, 0.88f),
                new Vector2(0.08f, 0.44f), new Vector2(0.92f, 0.68f), TextAlignmentOptions.Center);

            bool canAfford = gm.progression == null || gm.progression.clubCash >= ev.acceptYenCost;
            MakeChoiceButton(card.transform, $"<b>{ev.acceptLabel}</b>\n<size=14><color=#FFE599>{ev.acceptDetail}</color></size>",
                new Vector2(0.06f, 0.12f), new Vector2(0.48f, 0.38f),
                canAfford ? new Color(0.46f, 0.10f, 0.24f, 0.95f) : new Color(0.22f, 0.14f, 0.18f, 0.75f), () =>
                {
                    if (!canAfford) return;
                    ApplyOfficeChoice(ev, true, gm);
                    CloseModal();
                });

            MakeChoiceButton(card.transform, $"<b>{ev.declineLabel}</b>\n<size=14><color=#D8F0FF>{ev.declineDetail}</color></size>",
                new Vector2(0.52f, 0.12f), new Vector2(0.94f, 0.38f),
                new Color(0.14f, 0.10f, 0.22f, 0.95f), () =>
                {
                    ApplyOfficeChoice(ev, false, gm);
                    CloseModal();
                });

            CabaretMenuChrome.AddMakeoverGoldFrameOverlay(crt);
        }

        private void ApplyOfficeChoice(OfficeRumorEventDef ev, bool accepted, ClubGameManager gm)
        {
            var prog = gm.progression;
            HostessData top = null;
            if (gm.roster != null)
            {
                for (int i = 0; i < gm.roster.Count; i++)
                {
                    var h = gm.roster[i];
                    if (h != null && h.maxStatCap >= 100 && (top == null || h.level > top.level))
                        top = h;
                }
            }

            if (accepted)
            {
                if (prog != null && ev.acceptYenCost > 0) prog.clubCash = Mathf.Max(0, prog.clubCash - ev.acceptYenCost);
                if (prog != null && ev.acceptFansGain > 0) prog.totalFans += ev.acceptFansGain;
                if (top != null && ev.acceptStaminaDeltaTop != 0)
                {
                    top.currentStamina = Mathf.Clamp(top.currentStamina + ev.acceptStaminaDeltaTop, 10f, top.maxStamina);
                    prog?.SaveHostessState(top);
                }
                if (ev.acceptStaminaDeltaAll != 0 && gm.roster != null)
                {
                    foreach (var h in gm.roster)
                    {
                        if (h == null) continue;
                        h.currentStamina = Mathf.Clamp(h.currentStamina + ev.acceptStaminaDeltaAll, 10f, h.maxStamina);
                        prog?.SaveHostessState(h, 0);
                    }
                }
                if (ev.nextShiftSpendBonus > 0f) MidGameHooksCatalog.NextShiftSpendMult += ev.nextShiftSpendBonus;
                if (ev.nextShiftFeverBonus > 0f) MidGameHooksCatalog.NextShiftFeverMult += ev.nextShiftFeverBonus;
                if (ev.nextShiftVipBonus > 0f) MidGameHooksCatalog.NextShiftVipBonus += ev.nextShiftVipBonus;
                if (ev.nextShiftStaminaPenalty > 0f) MidGameHooksCatalog.NextShiftStaminaMult += ev.nextShiftStaminaPenalty;
                MidGameHooksCatalog.ActiveOfficeEventLabel = $"{ev.title} ({ev.acceptDetail})";
            }
            else
            {
                if (prog != null && ev.declineCashGain > 0) prog.clubCash += ev.declineCashGain;
                if (top != null && ev.declineStaminaDeltaTop != 0)
                {
                    top.currentStamina = Mathf.Clamp(top.currentStamina + ev.declineStaminaDeltaTop, 10f, top.maxStamina);
                    prog?.SaveHostessState(top);
                }
                if (ev.declineStaminaDeltaAll != 0 && gm.roster != null)
                {
                    foreach (var h in gm.roster)
                    {
                        if (h == null) continue;
                        h.currentStamina = Mathf.Clamp(h.currentStamina + ev.declineStaminaDeltaAll, 10f, h.maxStamina);
                        prog?.SaveHostessState(h);
                    }
                }
            }
            prog?.SaveGame();
        }

        public void ShowBondScene(HostessData h, int tierLevel)
        {
            if (h == null) return;
            CloseModal();
            var beat = MidGameHooksCatalog.GetBondBeat(h.id, h.displayName, tierLevel);
            int idx = 0;

            modalRoot = new GameObject("BondMilestoneModal", typeof(RectTransform), typeof(Image));
            modalRoot.transform.SetParent(overlayCanvas.transform, false);
            var bgRt = modalRoot.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            modalRoot.GetComponent<Image>().color = new Color(0.03f, 0.01f, 0.04f, 0.86f);

            var card = new GameObject("BondCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(modalRoot.transform, false);
            var crt = card.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.16f, 0.16f); crt.anchorMax = new Vector2(0.84f, 0.84f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var cImg = card.GetComponent<Image>();
            var argyle = CabaretMenuChrome.LoadMakeoverSprite("Makeover_VelvetArgyle");
            if (argyle != null) { cImg.sprite = argyle; cImg.color = Color.white; }
            else cImg.color = new Color(0.11f, 0.02f, 0.07f, 0.98f);

            var portGo = new GameObject("BondPortrait", typeof(RectTransform), typeof(Image));
            portGo.transform.SetParent(card.transform, false);
            var prt = portGo.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.04f, 0.18f); prt.anchorMax = new Vector2(0.34f, 0.88f);
            prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
            var pImg = portGo.GetComponent<Image>();
            pImg.sprite = PortraitCache.Get(h.id);
            pImg.preserveAspect = true;
            pImg.raycastTarget = false;

            CabaretMenuChrome.MakeTMP(card.transform, $"<b>✦ {beat.title} ✦</b>", 21, new Color(1f, 0.86f, 0.42f),
                new Vector2(0.36f, 0.78f), new Vector2(0.95f, 0.92f), TextAlignmentOptions.MidlineLeft);

            var lineTxt = CabaretMenuChrome.MakeTMP(card.transform, beat.lines[0], 22, Color.white,
                new Vector2(0.36f, 0.34f), new Vector2(0.94f, 0.74f), TextAlignmentOptions.MidlineLeft);

            CabaretMenuChrome.MakeTMP(card.transform, $"<color=#66FF99><b>{beat.rewardLabel}</b></color>", 16, Color.white,
                new Vector2(0.36f, 0.18f), new Vector2(0.94f, 0.30f), TextAlignmentOptions.MidlineLeft);

            // Play Japanese voice clip (custom Bond_{id}_{tier} if present, otherwise HostessVoiceManager greeting)
            PlayBondVoice(h.id, tierLevel);

            MakeChoiceButton(card.transform, "<b>NEXT ▸</b>", new Vector2(0.72f, 0.04f), new Vector2(0.95f, 0.15f),
                new Color(0.50f, 0.12f, 0.26f, 0.96f), () =>
                {
                    idx++;
                    if (idx < beat.lines.Length)
                    {
                        lineTxt.text = beat.lines[idx];
                        PlayBondVoice(h.id, tierLevel);
                    }
                    else
                    {
                        CloseModal();
                    }
                });

            CabaretMenuChrome.AddMakeoverGoldFrameOverlay(crt);
        }

        private void PlayBondVoice(string hostessId, int tierLevel)
        {
            var clip = Resources.Load<AudioClip>($"Audio/Voices/Bond_{hostessId}_{tierLevel}");
            if (clip != null && boundGm != null)
            {
                boundGm.PlayHookVoiceClip($"Audio/Voices/Bond_{hostessId}_{tierLevel}");
                return;
            }
            var vm = ClubSceneServices.Get<HostessVoiceManager>(true);
            vm?.PlayGreeting(hostessId);
        }

        private static void MakeChoiceButton(Transform parent, string label, Vector2 aMin, Vector2 aMax, Color bg, Action onClick)
        {
            var go = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = bg;
            var outl = go.AddComponent<Outline>();
            outl.effectColor = new Color(0.92f, 0.76f, 0.36f, 0.9f);
            outl.effectDistance = new Vector2(2f, -2f);
            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
            CabaretMenuChrome.MakeTMP(go.transform, label, 17, Color.white, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), TextAlignmentOptions.Center);
        }

        public void ShowGoldenCriticBanner(string header, string englishSubtitle, float duration = 4.2f)
        {
            if (criticBannerRoot == null) return;
            if (criticTitleTxt != null) criticTitleTxt.text = $"<b>{header}</b>";
            if (criticSubTxt != null) criticSubTxt.text = $"<i>\"{englishSubtitle}\"</i>";
            criticBannerRoot.SetActive(true);
            criticHideAt = Time.unscaledTime + duration;
        }

        public void ShowRivalShowdownSplash(RivalLeagueData rival, RivalBossGimmickDef gimmick)
        {
            if (rival == null || gimmick == null) return;
            CloseModal();

            Time.timeScale = 0f;
            modalRoot = new GameObject("RivalShowdownMiniCutscene", typeof(RectTransform), typeof(Image));
            modalRoot.transform.SetParent(overlayCanvas.transform, false);
            var bgRt = modalRoot.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            modalRoot.GetComponent<Image>().color = new Color(0.02f, 0.005f, 0.025f, 0.82f);

            var band = new GameObject("LetterboxBand", typeof(RectTransform), typeof(Image));
            band.transform.SetParent(modalRoot.transform, false);
            var brt = band.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.08f, 0.22f); brt.anchorMax = new Vector2(0.92f, 0.78f);
            brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
            var bImg = band.GetComponent<Image>();
            var argyle = CabaretMenuChrome.LoadMakeoverSprite("Makeover_VelvetArgyle");
            if (argyle != null) { bImg.sprite = argyle; bImg.color = Color.white; }
            else bImg.color = new Color(0.11f, 0.02f, 0.06f, 0.98f);

            CabaretMenuChrome.MakeTMP(band.transform, $"<b>✦ RIVAL BOSS SHOWDOWN · {rival.leagueTitle.ToUpperInvariant()} ✦</b>", 18, new Color(1f, 0.84f, 0.36f),
                new Vector2(0.05f, 0.84f), new Vector2(0.95f, 0.95f), TextAlignmentOptions.Center);

            CabaretMenuChrome.MakeTMP(band.transform, $"<b>{rival.bossName.ToUpperInvariant()}</b>  <color=#FF8899>— {rival.clubName}</color>", 30, Color.white,
                new Vector2(0.05f, 0.68f), new Vector2(0.95f, 0.83f), TextAlignmentOptions.Center);

            // Cinema Subtitle Bar for Japanese Voiceover
            var subBg = new GameObject("SubtitleBar", typeof(RectTransform), typeof(Image));
            subBg.transform.SetParent(band.transform, false);
            var srt = subBg.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.06f, 0.42f); srt.anchorMax = new Vector2(0.94f, 0.64f);
            srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
            subBg.GetComponent<Image>().color = new Color(0.03f, 0.01f, 0.03f, 0.85f);
            CabaretMenuChrome.MakeTMP(subBg.transform, $"<i>\"{gimmick.tauntLine}\"</i>", 22, new Color(0.99f, 0.96f, 0.90f),
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), TextAlignmentOptions.Center);

            // Boss Gimmick Badge
            var gimBg = new GameObject("GimmickBadge", typeof(RectTransform), typeof(Image));
            gimBg.transform.SetParent(band.transform, false);
            var grt = gimBg.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(0.10f, 0.22f); grt.anchorMax = new Vector2(0.90f, 0.38f);
            grt.offsetMin = Vector2.zero; grt.offsetMax = Vector2.zero;
            gimBg.GetComponent<Image>().color = new Color(0.32f, 0.05f, 0.12f, 0.94f);
            var gOut = gimBg.AddComponent<Outline>();
            gOut.effectColor = new Color(1f, 0.78f, 0.32f, 0.92f);
            gOut.effectDistance = new Vector2(1.5f, -1.5f);
            CabaretMenuChrome.MakeTMP(gimBg.transform, $"<b>★ BOSS GIMMICK: {gimmick.gimmickName}</b>   <color=#FFE6AA>({gimmick.shortDesc})</color>", 17, Color.white,
                new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.92f), TextAlignmentOptions.Center);

            MakeChoiceButton(band.transform, "<b>START BOSS SHIFT ▸</b>", new Vector2(0.34f, 0.05f), new Vector2(0.66f, 0.17f),
                new Color(0.55f, 0.12f, 0.24f, 0.98f), () =>
                {
                    Time.timeScale = 1f;
                    CloseModal();
                });

            CabaretMenuChrome.AddMakeoverGoldFrameOverlay(brt);
        }

        private void CloseModal()
        {
            if (modalRoot != null)
            {
                Destroy(modalRoot);
                modalRoot = null;
            }
        }
    }
}
