using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using CabaretClub.Core;

namespace CabaretClub.UI
{
    /// <summary>
    /// Full-Screen 1920x1080 Interactive Special Training Cinema Player (~2-minute story-driven episodes).
    /// - Clean title-only top bar (no Skip / To-Choice / stat spoilers during the scene)
    /// - Multi-beat backstory dialogue with Japanese VOICEVOX dubbing & English subtitles (auto-advances after voice + tap-to-advance)
    /// - Pure dialogue on-screen choices (no stat spoilers on buttons)
    /// - Animated End-of-Shift style Stat & Level-Up Growth Card at the end (strictly Talk/Party/Love/Skill + XP — NEVER Looks!)
    /// </summary>
    public class SpecialTrainingCinemaPlayer : MonoBehaviour
    {
        [Serializable]
        public class RecutLine
        {
            public string speaker;
            public string text;
            public string jaText;
            public string voiceFile;
            public string videoClip;
        }

        [Serializable]
        public class RecutOption
        {
            public string option;      // "A", "B", "C"
            public string promptText;  // Renji's on-screen choice
            public string replyText;   // Headliner's reaction line
            public string jaText;
            public string voiceFile;
            public string videoClip;
            public string skillStat;   // "talk", "party", "love", "skill"
            public int skillDelta;
            public int xpReward;
        }

        [Serializable]
        public class RecutAct
        {
            public List<RecutLine> lines = new List<RecutLine>();
            public List<RecutOption> choiceOptions = new List<RecutOption>(); // empty on finale act
        }

        [Serializable]
        public class RecutEpisode
        {
            public string episodeId;
            public string hostessId;
            public string headliner;
            public int slotIndex;
            public string title;
            public string fallbackClip;
            public List<RecutAct> acts = new List<RecutAct>();
        }

        [Serializable]
        private class RecutWrapper
        {
            public List<RecutEpisode> episodes = new List<RecutEpisode>();
        }

        private static SpecialTrainingCinemaPlayer _instance;
        private static List<RecutEpisode> _cachedEpisodes;

        public static bool IsPlaying => _instance != null && _instance.isPlaying;

        private Canvas overlayCanvas;
        private RawImage videoRaw;
        private RenderTexture videoRT;
        private VideoPlayer videoPlayer;
        private AudioSource voiceSource;
        private Image portraitFallbackImg;

        private TMP_Text titleTxt;
        private TMP_Text speakerTxt;
        private TMP_Text subtitleTxt;
        private TMP_Text tapHintTxt;
        private GameObject subBoxRoot;
        private GameObject choiceContainer;
        private GameObject summaryOverlay;

        private HostessData activeHostess;
        private ClubProgressionManager activeProg;
        private RecutEpisode activeEp;
        private bool activeIsReplay;
        private int activeDoneCount;
        private Action onComplete;

        private int actIdx;
        private int lineIdx;
        private bool showingChoices;
        private bool showingReaction;
        private bool showingSummary;
        private bool isPlaying;
        private string currentClipName;
        private float autoAdvanceAt = -1f;
        private Coroutine growthAnimCo;

        // Before/After snapshots for End-of-Shift style growth card
        private int prevLevel, prevXp, prevXpReq;
        private int talkBefore, partyBefore, loveBefore, skillBefore;
        private readonly List<(int actIdx, string skillStat, int delta)> pickedChoices = new List<(int, string, int)>();
        private int pendingXp;

        public static RecutEpisode FindEpisode(HostessData h, int slotIndex)
        {
            if (h == null) return null;
            var eps = LoadEpisodes();
            var match = eps.Find(e =>
                (string.Equals(e.hostessId, h.id, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(e.headliner, h.displayName, StringComparison.OrdinalIgnoreCase)) &&
                e.slotIndex == slotIndex);
            if (match != null) return match;
            return eps.Find(e =>
                string.Equals(e.hostessId, h.id, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(e.headliner, h.displayName, StringComparison.OrdinalIgnoreCase));
        }

        private static List<RecutEpisode> LoadEpisodes()
        {
            if (_cachedEpisodes != null) return _cachedEpisodes;
            var ta = Resources.Load<TextAsset>("Data/special_training_recut");
            if (ta == null || string.IsNullOrEmpty(ta.text))
            {
                _cachedEpisodes = new List<RecutEpisode>();
                return _cachedEpisodes;
            }
            var wrapped = JsonUtility.FromJson<RecutWrapper>("{\"episodes\":" + ta.text + "}");
            _cachedEpisodes = wrapped != null && wrapped.episodes != null ? wrapped.episodes : new List<RecutEpisode>();
            return _cachedEpisodes;
        }

        public static bool PlayEpisode(HostessData hostess, int slotIndex, bool isReplay, int doneCount, ClubProgressionManager prog, Action onFinished)
        {
            var ep = FindEpisode(hostess, slotIndex);
            if (ep == null || ep.acts == null || ep.acts.Count == 0)
                return false;

            if (_instance == null)
            {
                var go = new GameObject("SpecialTrainingCinemaPlayer");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<SpecialTrainingCinemaPlayer>();
                _instance.BuildUI();
            }
            _instance.StartEpisode(hostess, ep, isReplay, doneCount, prog, onFinished);
            return true;
        }

        private void BuildUI()
        {
            overlayCanvas = gameObject.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 560;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            voiceSource = gameObject.AddComponent<AudioSource>();
            voiceSource.playOnAwake = false;
            voiceSource.spatialBlend = 0f;

            // Full-screen backdrop + tap-to-advance catcher
            var bgGo = new GameObject("CinemaBackdrop", typeof(RectTransform), typeof(Image), typeof(Button));
            bgGo.transform.SetParent(overlayCanvas.transform, false);
            var bgrt = bgGo.GetComponent<RectTransform>();
            bgrt.anchorMin = Vector2.zero; bgrt.anchorMax = Vector2.one;
            bgrt.offsetMin = Vector2.zero; bgrt.offsetMax = Vector2.zero;
            bgGo.GetComponent<Image>().color = new Color(0.03f, 0.01f, 0.03f, 1f);
            bgGo.GetComponent<Button>().onClick.AddListener(OnTapAdvance);

            // Portrait fallback (only if video missing)
            var pfGo = new GameObject("PortraitFallback", typeof(RectTransform), typeof(Image));
            pfGo.transform.SetParent(bgGo.transform, false);
            var pfrt = pfGo.GetComponent<RectTransform>();
            pfrt.anchorMin = new Vector2(0.28f, 0.22f); pfrt.anchorMax = new Vector2(0.72f, 0.92f);
            pfrt.offsetMin = Vector2.zero; pfrt.offsetMax = Vector2.zero;
            portraitFallbackImg = pfGo.GetComponent<Image>();
            portraitFallbackImg.preserveAspect = true;
            portraitFallbackImg.raycastTarget = false;

            // Full-screen 16:9 Video RawImage
            var rawGo = new GameObject("FullScreenVideo", typeof(RectTransform), typeof(RawImage));
            rawGo.transform.SetParent(bgGo.transform, false);
            var rrt = rawGo.GetComponent<RectTransform>();
            rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
            rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
            videoRaw = rawGo.GetComponent<RawImage>();
            videoRaw.raycastTarget = false;

            videoRT = new RenderTexture(1280, 720, 0);
            videoRaw.texture = videoRT;

            videoPlayer = rawGo.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = true;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.targetTexture = videoRT;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None;

            // Minimal Title-Only Top Strip (no Skip, no To Choice, no stats)
            var topBar = new GameObject("TopTitleStrip", typeof(RectTransform), typeof(Image));
            topBar.transform.SetParent(overlayCanvas.transform, false);
            var tbrt = topBar.GetComponent<RectTransform>();
            tbrt.anchorMin = new Vector2(0f, 0.915f); tbrt.anchorMax = Vector2.one;
            tbrt.offsetMin = Vector2.zero; tbrt.offsetMax = Vector2.zero;
            var tbImg = topBar.GetComponent<Image>();
            tbImg.color = new Color(0.05f, 0.015f, 0.04f, 0.80f);
            tbImg.raycastTarget = false;

            titleTxt = CabaretMenuChrome.MakeTMP(topBar.transform, "", 20, new Color(1f, 0.88f, 0.46f),
                new Vector2(0.03f, 0.10f), new Vector2(0.97f, 0.90f), TextAlignmentOptions.MidlineLeft);
            titleTxt.raycastTarget = false;

            // Bottom Ginza Art-Deco Cinema Subtitle Box (normal dialogue: full width; during choices: left half)
            subBoxRoot = new GameObject("CinemaSubtitleBox", typeof(RectTransform), typeof(Image));
            subBoxRoot.transform.SetParent(overlayCanvas.transform, false);
            var sbrt = subBoxRoot.GetComponent<RectTransform>();
            sbrt.anchorMin = new Vector2(0.12f, 0.03f); sbrt.anchorMax = new Vector2(0.88f, 0.20f);
            sbrt.offsetMin = Vector2.zero; sbrt.offsetMax = Vector2.zero;
            var sbImg = subBoxRoot.GetComponent<Image>();
            sbImg.color = new Color(0.06f, 0.015f, 0.045f, 0.90f);
            sbImg.raycastTarget = false;
            var sbOut = subBoxRoot.AddComponent<Outline>();
            sbOut.effectColor = new Color(0.94f, 0.78f, 0.36f, 0.92f);
            sbOut.effectDistance = new Vector2(2f, -2f);

            speakerTxt = CabaretMenuChrome.MakeTMP(subBoxRoot.transform, "", 19, new Color(1f, 0.86f, 0.42f),
                new Vector2(0.03f, 0.68f), new Vector2(0.72f, 0.95f), TextAlignmentOptions.MidlineLeft);
            speakerTxt.raycastTarget = false;

            tapHintTxt = CabaretMenuChrome.MakeTMP(subBoxRoot.transform, "TAP TO CONTINUE", 13, new Color(0.82f, 0.78f, 0.72f, 0.85f),
                new Vector2(0.72f, 0.68f), new Vector2(0.97f, 0.95f), TextAlignmentOptions.MidlineRight);
            tapHintTxt.raycastTarget = false;

            subtitleTxt = CabaretMenuChrome.MakeTMP(subBoxRoot.transform, "", 22, Color.white,
                new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.68f), TextAlignmentOptions.MidlineLeft);
            subtitleTxt.enableAutoSizing = true;
            subtitleTxt.fontSizeMin = 15f;
            subtitleTxt.fontSizeMax = 22f;
            subtitleTxt.raycastTarget = false;

            // Right-side Bottom Choice Dock (fits inside the exact same bottom band so the video is never blocked!)
            choiceContainer = new GameObject("OnScreenChoices", typeof(RectTransform));
            choiceContainer.transform.SetParent(overlayCanvas.transform, false);
            var ccrt = choiceContainer.GetComponent<RectTransform>();
            ccrt.anchorMin = new Vector2(0.43f, 0.025f); ccrt.anchorMax = new Vector2(0.96f, 0.235f);
            ccrt.offsetMin = Vector2.zero; ccrt.offsetMax = Vector2.zero;
            var vlg = choiceContainer.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;
            choiceContainer.SetActive(false);

            overlayCanvas.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!isPlaying || showingChoices || showingSummary) return;
            if (autoAdvanceAt > 0f && Time.unscaledTime >= autoAdvanceAt)
            {
                autoAdvanceAt = -1f;
                OnTapAdvance();
            }
        }

        private void StartEpisode(HostessData h, RecutEpisode ep, bool isReplay, int doneCount, ClubProgressionManager prog, Action finished)
        {
            activeHostess = h;
            activeEp = ep;
            activeIsReplay = isReplay;
            activeDoneCount = doneCount;
            activeProg = prog;
            onComplete = finished;

            // Snapshot stats BEFORE the training so we can animate before -> after at the end like an End-of-Shift card
            prevLevel   = h.level;
            prevXp      = h.xp;
            prevXpReq   = Mathf.Max(1, h.GetXpRequiredForNextLevel());
            talkBefore  = h.stats.talk;
            partyBefore = h.stats.party;
            loveBefore  = h.stats.love;
            skillBefore = h.stats.skill;
            pickedChoices.Clear();
            pendingXp = 0;

            actIdx = 0;
            lineIdx = 0;
            showingChoices = false;
            showingReaction = false;
            showingSummary = false;
            currentClipName = null;
            autoAdvanceAt = -1f;

            if (growthAnimCo != null) { StopCoroutine(growthAnimCo); growthAnimCo = null; }
            if (summaryOverlay != null) { Destroy(summaryOverlay); summaryOverlay = null; }
            choiceContainer.SetActive(false);
            subBoxRoot.SetActive(true);
            overlayCanvas.gameObject.SetActive(true);
            isPlaying = true;

            if (portraitFallbackImg != null)
            {
                portraitFallbackImg.sprite = PortraitCache.Get(h.id);
                portraitFallbackImg.enabled = false; // Only enabled if MP4 file is missing!
            }
            if (titleTxt != null)
                titleTxt.text = $"<b>SPECIAL TRAINING  -  {h.displayName.ToUpperInvariant()}  :  {ep.title}</b>";

            ShowCurrentLine();
        }

        private void ShowCurrentLine()
        {
            if (activeEp == null || actIdx >= activeEp.acts.Count)
            {
                ApplyRewardsAndShowGrowthCard();
                return;
            }

            var act = activeEp.acts[actIdx];
            if (act.lines == null || lineIdx >= act.lines.Count)
            {
                if (act.choiceOptions != null && act.choiceOptions.Count > 0)
                {
                    ShowChoiceOverlay(act.choiceOptions);
                }
                else
                {
                    actIdx++;
                    lineIdx = 0;
                    ShowCurrentLine();
                }
                return;
            }

            showingChoices = false;
            showingReaction = false;
            choiceContainer.SetActive(false);
            var sbrt = subBoxRoot.GetComponent<RectTransform>();
            sbrt.anchorMin = new Vector2(0.12f, 0.03f); sbrt.anchorMax = new Vector2(0.88f, 0.20f);
            tapHintTxt.text = "TAP TO CONTINUE";

            var line = act.lines[lineIdx];
            speakerTxt.text = $"<b>{line.speaker.ToUpperInvariant()}</b>";
            subtitleTxt.text = line.text;

            PlayVideoClip(string.IsNullOrEmpty(line.videoClip) ? activeEp.fallbackClip : line.videoClip);
            float clipLen = PlayVoiceClip(line.voiceFile);
            autoAdvanceAt = Time.unscaledTime + (clipLen > 0.2f ? clipLen + 0.9f : 5.5f);
        }

        private void ShowChoiceOverlay(List<RecutOption> options)
        {
            showingChoices = true;
            autoAdvanceAt = -1f;
            var sbrt = subBoxRoot.GetComponent<RectTransform>();
            sbrt.anchorMin = new Vector2(0.04f, 0.025f); sbrt.anchorMax = new Vector2(0.415f, 0.235f);
            tapHintTxt.text = "CHOOSE";
            for (int i = choiceContainer.transform.childCount - 1; i >= 0; i--)
                Destroy(choiceContainer.transform.GetChild(i).gameObject);

            foreach (var opt in options)
            {
                var captured = opt;
                var btnGo = new GameObject($"Choice_{captured.option}", typeof(RectTransform), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(choiceContainer.transform, false);
                var bg = btnGo.GetComponent<Image>();
                bg.color = new Color(0.11f, 0.025f, 0.08f, 0.94f);
                var outl = btnGo.AddComponent<Outline>();
                outl.effectColor = new Color(0.95f, 0.78f, 0.36f, 0.95f);
                outl.effectDistance = new Vector2(1.8f, -1.8f);

                // Pure dialogue only — zero stat or XP spoilers during the scene!
                string labelText = $"<b><color=#FFD766>{captured.option}.</color>  {captured.promptText}</b>";
                var tmp = CabaretMenuChrome.MakeTMP(btnGo.transform, labelText, 16, Color.white,
                    new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f), TextAlignmentOptions.MidlineLeft);
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 12f;
                tmp.fontSizeMax = 16f;
                tmp.raycastTarget = false;

                btnGo.GetComponent<Button>().onClick.AddListener(() => OnChoiceSelected(captured));
            }
            choiceContainer.SetActive(true);
        }

        private void OnChoiceSelected(RecutOption opt)
        {
            if (activeHostess == null || opt == null) return;
            choiceContainer.SetActive(false);
            var sbrt = subBoxRoot.GetComponent<RectTransform>();
            sbrt.anchorMin = new Vector2(0.12f, 0.03f); sbrt.anchorMax = new Vector2(0.88f, 0.20f);
            showingChoices = false;
            showingReaction = true;
            tapHintTxt.text = "TAP TO CONTINUE";

            // Record chosen stat & delta for end-of-episode apply/replace (replay replaces previous pick!)
            int delta = Mathf.Max(1, opt.skillDelta);
            string key = (opt.skillStat ?? "talk").ToLowerInvariant();
            pickedChoices.Add((actIdx, key, delta));
            pendingXp += Mathf.Max(0, opt.xpReward);

            // Pure narrative reaction — no stat or level popups mid-scene
            speakerTxt.text = $"<b>{activeHostess.displayName.ToUpperInvariant()}</b>";
            subtitleTxt.text = opt.replyText;

            if (!string.IsNullOrEmpty(opt.videoClip))
                PlayVideoClip(opt.videoClip);
            float clipLen = PlayVoiceClip(opt.voiceFile);
            autoAdvanceAt = Time.unscaledTime + (clipLen > 0.2f ? clipLen + 0.9f : 4.5f);
        }

        private void OnTapAdvance()
        {
            if (!isPlaying || showingChoices || showingSummary) return;
            autoAdvanceAt = -1f;
            if (voiceSource != null) voiceSource.Stop();

            if (showingReaction)
            {
                showingReaction = false;
                actIdx++;
                lineIdx = 0;
                ShowCurrentLine();
                return;
            }
            lineIdx++;
            ShowCurrentLine();
        }

        private void ApplyRewardsAndShowGrowthCard()
        {
            showingSummary = true;
            autoAdvanceAt = -1f;
            subBoxRoot.SetActive(false);

            int cap = activeHostess.IsHeadliner ? 100 : Mathf.Clamp(activeHostess.maxStatCap, 1, 100);
            foreach (var pick in pickedChoices)
            {
                string prefKey = $"KOC_ST_Bonus_{activeHostess.id}_{activeEp.episodeId}_A{pick.actIdx}";
                string prevSaved = PlayerPrefs.GetString(prefKey, "");
                if (!string.IsNullOrEmpty(prevSaved))
                {
                    string[] parts = prevSaved.Split(':');
                    if (parts.Length == 2 && int.TryParse(parts[1], out int oldDelta) && oldDelta > 0)
                        AdjustServiceStat(activeHostess, parts[0], -oldDelta, cap);
                }
                AdjustServiceStat(activeHostess, pick.skillStat, pick.delta, cap);
                PlayerPrefs.SetString(prefKey, $"{pick.skillStat}:{pick.delta}");
            }
            PlayerPrefs.Save();

            activeHostess.xp += pendingXp;
            int lvUps = activeHostess.ApplyXpAndCheckLevelUps();
            activeHostess.SaveProgressToPrefs();
            activeProg?.SaveHostessState(activeHostess);

            if (!activeIsReplay)
            {
                PlayerPrefs.SetInt($"KOC_DatesDone_{activeHostess.id}", Mathf.Min(3, activeDoneCount + 1));
                PlayerPrefs.Save();
            }
            activeProg?.SaveGame();

            int talkAfter  = activeHostess.stats.talk;
            int partyAfter = activeHostess.stats.party;
            int loveAfter  = activeHostess.stats.love;
            int skillAfter = activeHostess.stats.skill;
            int afterLevel = activeHostess.level;
            int afterXp    = activeHostess.xp;
            int afterXpReq = Mathf.Max(1, activeHostess.GetXpRequiredForNextLevel());

            // Build End-of-Shift style Hostess Growth Card
            summaryOverlay = new GameObject("TrainingGrowthCard", typeof(RectTransform), typeof(Image));
            summaryOverlay.transform.SetParent(overlayCanvas.transform, false);
            var dimRt = summaryOverlay.GetComponent<RectTransform>();
            dimRt.anchorMin = Vector2.zero; dimRt.anchorMax = Vector2.one;
            dimRt.offsetMin = Vector2.zero; dimRt.offsetMax = Vector2.zero;
            summaryOverlay.GetComponent<Image>().color = new Color(0.02f, 0.005f, 0.025f, 0.78f);

            var card = new GameObject("Card", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(summaryOverlay.transform, false);
            var crt = card.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.18f, 0.14f); crt.anchorMax = new Vector2(0.82f, 0.86f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var cImg = card.GetComponent<Image>();
            var argyle = CabaretMenuChrome.LoadMakeoverSprite("Makeover_VelvetArgyle");
            if (argyle != null) { cImg.sprite = argyle; cImg.color = Color.white; }
            else cImg.color = new Color(0.10f, 0.02f, 0.07f, 0.98f);

            CabaretMenuChrome.MakeTMP(card.transform, "<b>SPECIAL TRAINING RESULTS</b>", 24, new Color(1f, 0.88f, 0.45f),
                new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.95f), TextAlignmentOptions.Center);

            // Left: Headliner Portrait
            var portGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            portGo.transform.SetParent(card.transform, false);
            var prt = portGo.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.04f, 0.22f); prt.anchorMax = new Vector2(0.34f, 0.83f);
            prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
            var pImg = portGo.GetComponent<Image>();
            pImg.sprite = PortraitCache.Get(activeHostess.id);
            pImg.preserveAspect = true;
            pImg.raycastTarget = false;
            CabaretMenuChrome.ApplyFrameAndCrest(pImg, activeHostess);

            // Right: Name, Level & XP Bar + 5 Canonical Ability Bars (HP / BANTER / ENERGY / ROMANCE / SERVICE)
            CabaretMenuChrome.MakeTMP(card.transform, $"<b>{activeHostess.displayName}</b>", 26, Color.white,
                new Vector2(0.37f, 0.77f), new Vector2(0.66f, 0.85f), TextAlignmentOptions.MidlineLeft);

            var lvTxt = CabaretMenuChrome.MakeTMP(card.transform, $"<b>Lv. {prevLevel}</b>", 22, new Color(1f, 0.88f, 0.45f),
                new Vector2(0.66f, 0.77f), new Vector2(0.95f, 0.85f), TextAlignmentOptions.MidlineRight);

            // XP Bar (matches End-of-Shift Ledger Panel #3)
            var xpFill = CreateProgressRow(card.transform, "EXP", new Color(1.00f, 0.84f, 0.28f), 0.685f, 0.755f, out var xpValTxt);
            xpFill.anchorMax = new Vector2(Mathf.Clamp01(prevXp / (float)prevXpReq), 1f);
            xpValTxt.text = $"{prevXp} / {prevXpReq}";

            // 5 Canonical Ability Bars matching Makeover & End-of-Shift 1:1 (strictly Service Skills — NEVER Looks)
            int hpMax = Mathf.RoundToInt(activeHostess.maxStamina);
            var hpFill    = CreateProgressRow(card.transform, "HP",      new Color(1.00f, 0.62f, 0.22f), 0.585f, 0.655f, out var hpTxt);
            var talkFill  = CreateProgressRow(card.transform, "BANTER",  new Color(0.22f, 0.83f, 1.00f), 0.495f, 0.565f, out var talkTxt);
            var partyFill = CreateProgressRow(card.transform, "ENERGY",  new Color(1.00f, 0.88f, 0.28f), 0.405f, 0.475f, out var partyTxt);
            var loveFill  = CreateProgressRow(card.transform, "ROMANCE", new Color(0.80f, 0.40f, 1.00f), 0.315f, 0.385f, out var loveTxt);
            var skillFill = CreateProgressRow(card.transform, "SERVICE", new Color(0.27f, 0.93f, 0.47f), 0.225f, 0.295f, out var skillTxt);

            SetStatRow(hpFill,    hpTxt,    hpMax,       0, 220f);
            SetStatRow(talkFill,  talkTxt,  talkBefore,  0);
            SetStatRow(partyFill, partyTxt, partyBefore, 0);
            SetStatRow(loveFill,  loveTxt,  loveBefore,  0);
            SetStatRow(skillFill, skillTxt, skillBefore, 0);

            var adDiaGo = new GameObject("WatchAdDiamondsBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            adDiaGo.transform.SetParent(card.transform, false);
            var adRt = adDiaGo.GetComponent<RectTransform>();
            adRt.anchorMin = new Vector2(0.04f, 0.05f); adRt.anchorMax = new Vector2(0.32f, 0.16f);
            adRt.offsetMin = Vector2.zero; adRt.offsetMax = Vector2.zero;
            adDiaGo.GetComponent<Image>().color = new Color(0.10f, 0.36f, 0.56f, 0.96f);
            adDiaGo.AddComponent<Outline>().effectColor = new Color(0.45f, 0.90f, 1.00f, 0.88f);
            var adBtn = adDiaGo.GetComponent<Button>();
            var adLbl = CabaretMenuChrome.MakeTMP(adDiaGo.transform, "▶ <b>WATCH AD: +5 ◆</b>", 15, new Color(0.88f, 0.98f, 1f),
                Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
            bool dateAdClaimed = false;
            adBtn.onClick.AddListener(() =>
            {
                if (dateAdClaimed || activeProg == null) return;
                var adMgr = ClubSceneServices.Get<CabaretClub.Monetization.AdAndIapManager>();
                Action grant = () =>
                {
                    if (dateAdClaimed || activeProg == null) return;
                    dateAdClaimed = true;
                    activeProg.diamonds += 5;
                    activeProg.SaveGame();
                    adBtn.interactable = false;
                    adLbl.text = "<b>✓ +5 ◆ CLAIMED!</b>";
                    ClubSceneServices.Get<CabaretMenuController>(true)?.RefreshIfOpen();
                };
                if (adMgr != null)
                    adMgr.ShowRewardedAd(CabaretClub.Monetization.RewardedAdType.WatchForDiamonds, grant);
                else
                    grant();
            });

            var doneGo = new GameObject("FinishBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            doneGo.transform.SetParent(card.transform, false);
            var drt = doneGo.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(0.34f, 0.05f); drt.anchorMax = new Vector2(0.66f, 0.16f);
            drt.offsetMin = Vector2.zero; drt.offsetMax = Vector2.zero;
            doneGo.GetComponent<Image>().color = new Color(0.50f, 0.10f, 0.24f, 0.96f);
            doneGo.AddComponent<Outline>().effectColor = new Color(0.95f, 0.78f, 0.36f, 0.95f);
            doneGo.GetComponent<Button>().onClick.AddListener(FinishAndClose);
            CabaretMenuChrome.MakeTMP(doneGo.transform, "<b>RETURN TO OFFICE</b>", 19, Color.white, Vector2.zero, Vector2.one, TextAlignmentOptions.Center);

            CabaretMenuChrome.AddMakeoverGoldFrameOverlay(crt);

            growthAnimCo = StartCoroutine(AnimateGrowthRoutine(
                lvTxt, xpFill, xpValTxt,
                talkFill, talkTxt, talkBefore, talkAfter,
                partyFill, partyTxt, partyBefore, partyAfter,
                loveFill, loveTxt, loveBefore, loveAfter,
                skillFill, skillTxt, skillBefore, skillAfter,
                lvUps > 0, prevLevel, afterLevel, prevXp, prevXpReq, afterXp, afterXpReq));
        }

        private IEnumerator AnimateGrowthRoutine(
            TMP_Text lvTxt, RectTransform xpFill, TMP_Text xpValTxt,
            RectTransform talkFill, TMP_Text talkTxt, int t0, int t1,
            RectTransform partyFill, TMP_Text partyTxt, int p0, int p1,
            RectTransform loveFill, TMP_Text loveTxt, int l0, int l1,
            RectTransform skillFill, TMP_Text skillTxt, int s0, int s1,
            bool leveledUp, int lv0, int lv1, int xp0, int xpReq0, int xp1, int xpReq1)
        {
            yield return new WaitForSecondsRealtime(0.25f);

            // 1. Animate XP fill (and LEVEL UP! flash if crossed)
            float startRatio = Mathf.Clamp01(xp0 / (float)xpReq0);
            float endRatio = Mathf.Clamp01(xp1 / (float)xpReq1);
            float dur = 0.75f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
                if (leveledUp)
                {
                    float r = u < 0.55f ? Mathf.Lerp(startRatio, 1f, u / 0.55f) : Mathf.Lerp(0f, endRatio, (u - 0.55f) / 0.45f);
                    xpFill.anchorMax = new Vector2(Mathf.Clamp01(r), 1f);
                }
                else
                {
                    xpFill.anchorMax = new Vector2(Mathf.Lerp(startRatio, endRatio, u), 1f);
                }
                yield return null;
            }
            xpFill.anchorMax = new Vector2(endRatio, 1f);
            if (leveledUp)
                lvTxt.text = $"<color=#FFE066><b>LEVEL UP!</b></color>  Lv.{lv0} -> <color=#66FF99><b>Lv.{lv1}</b></color>";
            else
                lvTxt.text = $"<b>Lv. {lv1}</b>";
            xpValTxt.text = $"{xp1}/{xpReq1} (+{pendingXp} XP)";

            // 2. Animate all 4 Service Skill bars smoothly from before -> after
            elapsed = 0f;
            dur = 0.85f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
                SetStatRow(talkFill,  talkTxt,  Mathf.RoundToInt(Mathf.Lerp(t0, t1, u)), t1 - t0);
                SetStatRow(partyFill, partyTxt, Mathf.RoundToInt(Mathf.Lerp(p0, p1, u)), p1 - p0);
                SetStatRow(loveFill,  loveTxt,  Mathf.RoundToInt(Mathf.Lerp(l0, l1, u)), l1 - l0);
                SetStatRow(skillFill, skillTxt, Mathf.RoundToInt(Mathf.Lerp(s0, s1, u)), s1 - s0);
                yield return null;
            }
            SetStatRow(talkFill,  talkTxt,  t1, t1 - t0);
            SetStatRow(partyFill, partyTxt, p1, p1 - p0);
            SetStatRow(loveFill,  loveTxt,  l1, l1 - l0);
            SetStatRow(skillFill, skillTxt, s1, s1 - s0);
        }

        private static RectTransform CreateProgressRow(Transform parent, string label, Color barCol, float yMin, float yMax, out TMP_Text valTxt)
        {
            // Uniform Ginza Art-Deco Makeover style: bold colored label above borderless glowing neon bar + gold ledger underline & right-end L-tick (NO dark track!)
            float yMid = (yMin + yMax) * 0.5f;
            CabaretMenuChrome.MakeTMP(parent, $"<b>{label}</b>", 15, barCol,
                new Vector2(0.37f, yMid), new Vector2(0.76f, yMax), TextAlignmentOptions.BottomLeft);

            valTxt = CabaretMenuChrome.MakeTMP(parent, "", 16, Color.white,
                new Vector2(0.76f, yMid - 0.008f), new Vector2(0.95f, yMax), TextAlignmentOptions.BottomRight);

            // Borderless neon bar container (no dark background track!)
            var barBox = new GameObject($"BarBox_{label}", typeof(RectTransform));
            barBox.transform.SetParent(parent, false);
            var brt = barBox.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.37f, yMin + 0.012f);
            brt.anchorMax = new Vector2(0.95f, yMid - 0.004f);
            brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;

            var fill = new GameObject($"Fill_{label}", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(barBox.transform, false);
            var frt = fill.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(0f, 1f);
            frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            var fImg = fill.GetComponent<Image>();
            var glowSp = CabaretMenuChrome.LoadMakeoverSprite("Makeover_NeonBarGlow");
            if (glowSp != null) fImg.sprite = glowSp;
            fImg.color = barCol;

            // Subtle mauve-silver ledger underline + right-end L-tick matching Makeover & End-of-Shift (──────────┘)
            Color tickCol = new Color(0.78f, 0.72f, 0.82f, 0.48f);
            var uLine = new GameObject($"Underline_{label}", typeof(RectTransform), typeof(Image));
            uLine.transform.SetParent(parent, false);
            var urt = uLine.GetComponent<RectTransform>();
            urt.anchorMin = new Vector2(0.37f, yMin + 0.005f);
            urt.anchorMax = new Vector2(0.95f, yMin + 0.008f);
            urt.offsetMin = Vector2.zero; urt.offsetMax = Vector2.zero;
            uLine.GetComponent<Image>().color = tickCol;

            var rTick = new GameObject($"RightTick_{label}", typeof(RectTransform), typeof(Image));
            rTick.transform.SetParent(parent, false);
            var rrt = rTick.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.948f, yMin + 0.005f);
            rrt.anchorMax = new Vector2(0.950f, yMin + 0.022f);
            rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
            rTick.GetComponent<Image>().color = tickCol;

            return frt;
        }

        private static void AdjustServiceStat(HostessData h, string statKey, int delta, int cap)
        {
            if (h == null || h.stats == null || delta == 0) return;
            switch ((statKey ?? "talk").ToLowerInvariant())
            {
                case "talk":  case "elegant": h.stats.talk  = Mathf.Clamp(h.stats.talk  + delta, 0, cap); break;
                case "party": case "bold":    h.stats.party = Mathf.Clamp(h.stats.party + delta, 0, cap); break;
                case "love":  case "sweet":   h.stats.love  = Mathf.Clamp(h.stats.love  + delta, 0, cap); break;
                default:                      h.stats.skill = Mathf.Clamp(h.stats.skill + delta, 0, cap); break;
            }
        }

        private static void SetStatRow(RectTransform fillRt, TMP_Text valTxt, int curVal, int delta, float maxVal = 100f)
        {
            if (fillRt != null) fillRt.anchorMax = new Vector2(Mathf.Clamp01(curVal / Mathf.Max(1f, maxVal)), 1f);
            if (valTxt != null)
            {
                valTxt.text = delta > 0
                    ? $"<b>{curVal}</b> <color=#66FF99>(+{delta})</color>"
                    : delta < 0
                        ? $"<b>{curVal}</b> <color=#FF9988>({delta})</color>"
                        : $"<b>{curVal}</b>";
            }
        }

        private void FinishAndClose()
        {
            isPlaying = false;
            autoAdvanceAt = -1f;
            if (growthAnimCo != null) { StopCoroutine(growthAnimCo); growthAnimCo = null; }
            if (videoPlayer != null) videoPlayer.Stop();
            if (voiceSource != null) voiceSource.Stop();
            if (summaryOverlay != null) { Destroy(summaryOverlay); summaryOverlay = null; }
            if (overlayCanvas != null) overlayCanvas.gameObject.SetActive(false);
            var cb = onComplete;
            onComplete = null;
            cb?.Invoke();
        }

        private void PlayVideoClip(string clipFile)
        {
            if (string.IsNullOrEmpty(clipFile)) return;
            string url = CutsceneStreamCache.ResolveLocalOrCachedUrl("Dates", clipFile);
            if (string.IsNullOrEmpty(url) && activeEp != null && !string.IsNullOrEmpty(activeEp.fallbackClip))
                url = CutsceneStreamCache.ResolveLocalOrCachedUrl("Dates", activeEp.fallbackClip);

            if (string.IsNullOrEmpty(url))
            {
                if (videoRaw != null) videoRaw.enabled = false;
                if (portraitFallbackImg != null) portraitFallbackImg.enabled = portraitFallbackImg.sprite != null;
                StartCoroutine(CutsceneStreamCache.EnsureCachedAsync("Dates", clipFile, cachedUrl =>
                {
                    if (!string.IsNullOrEmpty(cachedUrl) && gameObject.activeInHierarchy)
                        PlayVideoClip(clipFile);
                }));
                return;
            }
            if (portraitFallbackImg != null) portraitFallbackImg.enabled = false;
            if (videoRaw != null) videoRaw.enabled = true;
            if (currentClipName == url) return;
            currentClipName = url;
            if (videoRT != null)
            {
                var prev = RenderTexture.active;
                RenderTexture.active = videoRT;
                GL.Clear(true, true, Color.black);
                RenderTexture.active = prev;
            }
            videoPlayer.url = url;
            videoPlayer.Play();
        }

        private float PlayVoiceClip(string voiceFile)
        {
            if (string.IsNullOrEmpty(voiceFile) || voiceSource == null) return 0f;
            string noExt = Path.GetFileNameWithoutExtension(voiceFile);
            AudioClip clip = Resources.Load<AudioClip>($"Audio/Voices/SpecialTraining/{noExt}")
                          ?? Resources.Load<AudioClip>($"Audio/Voices/Dates/{noExt}");
#if UNITY_EDITOR
            if (clip == null)
                clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/Voices/Dates/{voiceFile}");
#endif
            if (clip != null)
            {
                voiceSource.Stop();
                voiceSource.PlayOneShot(clip, 1.0f);
                return clip.length;
            }
            return 0f;
        }

        private void OnDestroy()
        {
            if (videoPlayer != null) videoPlayer.targetTexture = null;
            if (videoRT != null)
            {
                videoRT.Release();
                Destroy(videoRT);
                videoRT = null;
            }
        }
    }
}
