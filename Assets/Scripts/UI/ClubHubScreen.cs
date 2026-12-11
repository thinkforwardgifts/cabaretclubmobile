using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    public partial class CabaretMenuController : MonoBehaviour
    {
        // =====================================================================
        // SCREEN 1: PREPARE TO OPEN HUB (24% | 45% | 31%)
        // =====================================================================
        private int trainingCursor = 0;

        private void CheckSpecialTrainingNews()
        {
            if (progression == null || gameManager == null || gameManager.roster == null) return;
            foreach (var h in gameManager.roster)
            {
                if (h == null || !h.IsHeadliner) continue;
                int done = CabaretFullUIManager.GetDatesCompleted(h.id);
                if (done < 1)
                    progression.AddNews($"st_{h.id}_lv1", "SPECIAL TRAINING",
                        $"{h.displayName} Date 1 Ready!",
                        $"{h.displayName} joined your club! Open SPECIAL TRAINING in the Hub Menu.");
                if (h.level >= 10 && done < 2)
                    progression.AddNews($"st_{h.id}_lv10", "SPECIAL TRAINING",
                        $"{h.displayName} Date 2 Unlocked!",
                        $"{h.displayName} reached Lv.10! Open SPECIAL TRAINING in the Hub Menu.");
                if (h.level >= 15 && done < 3)
                    progression.AddNews($"st_{h.id}_lv15", "SPECIAL TRAINING",
                        $"{h.displayName} Date 3 Unlocked!",
                        $"{h.displayName} reached Lv.15! Open SPECIAL TRAINING in the Hub Menu.");
            }
        }

        private void DrawHub()
        {
            progression?.CheckLowStockNews();
            CheckSpecialTrainingNews();
            var activeReg = progression != null ? progression.GetSelectedDistrictLeague() : null;
            if (!StorylineCutscenePlayer.IsPlaying && progression != null && progression.shiftsCompleted >= 1)
            {
                if (!StorylineCutscenePlayer.HasSeenChapter(101))
                    StorylineCutscenePlayer.PlayChapterIfUnseen(101, () => { if (state == ScreenState.Hub) Redraw(); });
                if (!StorylineCutscenePlayer.IsPlaying && activeReg != null && progression.leagues != null)
                {
                    int regIdx = progression.leagues.IndexOf(activeReg);
                    if (regIdx >= 1 && regIdx <= 9 && !StorylineCutscenePlayer.HasSeenChapter(101 + regIdx))
                        StorylineCutscenePlayer.PlayChapterIfUnseen(101 + regIdx, () => { if (state == ScreenState.Hub) Redraw(); });
                }
            }
            var left   = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Prepare", 0.035f, 0.270f, "PRE-SHIFT");
            var center = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Cast",    0.278f, 0.720f, "FLOOR LINEUP");
            var right  = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Status",  0.728f, 0.965f, "CLUB LINEUP STATUS");
            string[] items = { "TOKYO REGIONS", "SCOUT & HIRE", "BAR & CIGARS", "CLUB UPGRADES", "SPECIAL TRAINING", "DRESSING ROOM", "LEAGUE CHAMPIONSHIP BATTLE", "MAIN MENU", "SETTINGS" };
            for (int i = 0; i < items.Length; i++)
            {
                int idx = i;
                float yTop = 0.895f - i * 0.056f;
                CreateMenuRow(left, items[i], idx == hubCursor, yTop - 0.050f, yTop, () =>
                {
                    hubCursor = idx;
                    comingSoonNotice = null;
                    if (idx == 0)
                    {
                        if (progression != null && activeReg != null)
                            regionCursor = Mathf.Max(0, progression.leagues.IndexOf(activeReg));
                        state = ScreenState.TokyoRegions;
                        Redraw();
                    }
                    else if (idx == 1)
                    {
                        recruitCursor = 0;
                        state = ScreenState.HostessRecruit;
                        Redraw();
                    }
                    else if (idx == 2)
                    {
                        barCursor = 0;
                        state = ScreenState.BarStock;
                        Redraw();
                    }
                    else if (idx == 3)
                    {
                        shopTabIdx = 0;
                        decorCursor = 0;
                        state = ScreenState.ClubDecor;
                        Redraw();
                    }
                    else if (idx == 4)
                    {
                        trainingCursor = 0;
                        state = ScreenState.SpecialTraining;
                        Redraw();
                    }
                    else if (idx == 5)
                    {
                        dressingHostessIdx = 0;
                        state = ScreenState.DressingPicker;
                        Redraw();
                    }
                    else if (idx == 6)
                    {
                        if (activeReg == null)
                        {
                            comingSoonNotice = "No active Tokyo region found.";
                            Redraw();
                        }
                        else if (activeReg.defeated)
                        {
                            comingSoonNotice = $"{activeReg.clubName} already defeated! Pick a new region in TOKYO REGIONS.";
                            Redraw();
                        }
                        else if (!ClubProgressionManager.CanChallengeBoss(activeReg))
                        {
                            int rk = ClubProgressionManager.GetDistrictRank(activeReg);
                            comingSoonNotice = $"Rank #{rk} in {activeReg.leagueTitle}.\nReach Rank #2 ({activeReg.regionFans}/{activeReg.bossUnlockFans} fans) to challenge {activeReg.clubName}!";
                            Redraw();
                        }
                        else
                        {
                            LaunchShift(activeReg);
                        }
                    }
                    else if (idx == 7)
                    {
                        progression?.SaveGame();
                        HideAll();
                        if (officeScreen != null && officeScreen.officeRoot != null)
                            officeScreen.officeRoot.SetActive(false);
                        var titleUI = ClubSceneServices.Get<TitleScreenUI>(true);
                        if (titleUI != null)
                            titleUI.ReturnToTitle();
                        else
                            UnityEngine.SceneManagement.SceneManager.LoadScene("TitleScreen");
                    }
                    else if (idx == 8)
                    {
                        SettingsMenuUI.Open(rootCanvasPanel != null ? rootCanvasPanel.transform.root : transform.root);
                    }
                });
            }

            if (!string.IsNullOrEmpty(comingSoonNotice))
            {
                var nTmp = CabaretMenuChrome.MakeTMP(left, $"<color=#FFD766>{comingSoonNotice}</color>", 16, Color.white, new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.38f), TextAlignmentOptions.Center);
                nTmp.enableAutoSizing = true; nTmp.fontSizeMin = 13f; nTmp.fontSizeMax = 17f;
            }
            else if (activeReg != null)
            {
                int rk = ClubProgressionManager.GetDistrictRank(activeReg);
                string rkStr = activeReg.defeated ? "<color=#00FF99>RANK #1 CHAMPION</color>" : $"<color=#FFD766>RANK #{rk}</color> · {activeReg.regionFans}/{activeReg.bossUnlockFans} Fans";
                ClubProgressionManager.GetLeagueVibePriorities(activeReg, out var pT1, out var pT2, out var pS1, out var pS2);
                string comboStr = $"<color=#66DDFF>Guests Prefer: {pT1.GetDisplayName()} & {pT2.GetDisplayName()}</color>\n<color=#E8DCE4>Service Focus: {pS1.GetDisplayName()} & {pS2.GetDisplayName()}</color>";
                var rTmp = CabaretMenuChrome.MakeTMP(left, $"<color=#66FF99>ACTIVE:</color> <b>{activeReg.leagueTitle}</b>\n{rkStr}\n{comboStr}", 15, Color.white, new Vector2(0.05f, 0.19f), new Vector2(0.95f, 0.38f), TextAlignmentOptions.Center);
                rTmp.enableAutoSizing = true; rTmp.fontSizeMin = 13f; rTmp.fontSizeMax = 17f;
            }

            // Current Yen & Diamonds count box at bottom of PRE-SHIFT panel (clickable -> Store)
            var curBox = new GameObject("CurrencyBox", typeof(RectTransform));
            curBox.transform.SetParent(left, false);
            var crt = curBox.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.06f, 0.03f);
            crt.anchorMax = new Vector2(0.94f, 0.17f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var curImg = curBox.AddComponent<Image>();
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            if (boxSp != null) { curImg.sprite = boxSp; curImg.type = Image.Type.Sliced; curImg.pixelsPerUnitMultiplier = 1f; curImg.color = new Color(0.11f, 0.04f, 0.14f, 0.94f); }
            else curImg.color = new Color(0.05f, 0.04f, 0.06f, 0.85f);
            var curBtn = curBox.AddComponent<Button>();
            curBtn.onClick.AddListener(() => OpenStore(ScreenState.Hub));

            int yenVal = progression != null ? progression.clubCash : 0;
            int diaVal = progression != null ? progression.diamonds : 0;
            CabaretMenuChrome.MakeTMP(curBox.transform, "<color=#CFC6D4>YEN</color>", 14, Color.white, new Vector2(0.08f, 0.52f), new Vector2(0.45f, 0.92f), TextAlignmentOptions.MidlineLeft);
            CabaretMenuChrome.MakeTMP(curBox.transform, $"<color=#FFD766><b>¥{yenVal:N0}</b></color>", 16, Color.white, new Vector2(0.42f, 0.52f), new Vector2(0.92f, 0.92f), TextAlignmentOptions.MidlineRight);
            CabaretMenuChrome.AttachDiamondIcon(curBox.transform, new Vector2(0.08f, 0.10f), new Vector2(0.22f, 0.46f));
            CabaretMenuChrome.MakeTMP(curBox.transform, "<color=#FFE070><b>+ STORE</b></color>", 11, Color.white, new Vector2(0.24f, 0.08f), new Vector2(0.55f, 0.48f), TextAlignmentOptions.MidlineLeft);
            CabaretMenuChrome.MakeTMP(curBox.transform, $"<color=#66DDFF><b>{diaVal:N0}</b></color>", 16, Color.white, new Vector2(0.52f, 0.08f), new Vector2(0.92f, 0.48f), TextAlignmentOptions.MidlineRight);

            var lineupSlots = GetSlotHostessList();
            DrawClubNewsBox(center);
            var clubNewsTf = center.Find("ClubNewsBox");

            var hoverBoxGo = new GameObject("HoverStatsBox", typeof(RectTransform));
            hoverBoxGo.transform.SetParent(center, false);
            var hbrt = hoverBoxGo.GetComponent<RectTransform>();
            hbrt.anchorMin = new Vector2(0.03f, 0.03f);
            hbrt.anchorMax = new Vector2(0.97f, 0.255f);
            hbrt.offsetMin = Vector2.zero; hbrt.offsetMax = Vector2.zero;
            var hbImg = hoverBoxGo.AddComponent<Image>();
            var hbSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            if (hbSp != null) { hbImg.sprite = hbSp; hbImg.type = Image.Type.Sliced; hbImg.pixelsPerUnitMultiplier = 1f; hbImg.color = Color.white; }
            else hbImg.color = new Color(0.05f, 0.04f, 0.06f, 0.94f);
            hoverBoxGo.SetActive(false);

            Draw2x4CastGrid(center, lineupSlots, -1, slotIdx =>
            {
                selectedSlotIdx = slotIdx;
                bool isEmpty = slotIdx >= 0 && slotIdx < lineupSlots.Count && lineupSlots[slotIdx] == null;
                state = isEmpty ? ScreenState.LineupSwap : ScreenState.LineupInspect;
                Redraw();
            }, 0.27f, 780f, false,
            onSlotHover: slotIdx =>
            {
                var h = (slotIdx >= 0 && slotIdx < lineupSlots.Count) ? lineupSlots[slotIdx] : null;
                if (h != null)
                {
                    if (clubNewsTf != null) clubNewsTf.gameObject.SetActive(false);
                    hoverBoxGo.SetActive(true);
                    CabaretMenuChrome.BuildHoverStatsContent(hbrt, h);
                    CabaretUITheme.ApplyToHierarchy(hbrt);
                }
                else
                {
                    hoverBoxGo.SetActive(false);
                    if (clubNewsTf != null) clubNewsTf.gameObject.SetActive(true);
                }
            },
            onSlotHoverExit: () =>
            {
                hoverBoxGo.SetActive(false);
                if (clubNewsTf != null) clubNewsTf.gameObject.SetActive(true);
            });

            CabaretMenuChrome.BuildOverallStatusContent(right, GetSlotHostessList(), progression != null ? progression.diamonds : 0);

            DrawPromptBar(right, new (string, Action)[] {
                ("OPEN CLUB", () => LaunchShift(null))
            });

            if (progression != null && progression.shiftsCompleted >= 1 && !PlayerPrefs.HasKey("CabaretClub_HubTutorialDone") && !StorylineCutscenePlayer.IsPlaying)
            {
                (string title, string body, Vector2 cardMin, Vector2 cardMax)[] hSteps =
                {
                    ("PRE-SHIFT HUB · FLOOR LINEUP",
                     "Your active team (3–8 hostesses). Drag cards to reorder, or tap any hostess to <b>Swap</b>, <b>Spa</b>, or <b>Lv+1</b>!",
                     new Vector2(0.28f, 0.28f), new Vector2(0.72f, 0.54f)),
                    ("HOW FANS & DISTRICT RANK WORK",
                     "Happy guests & <b>TOKYO REGIONS</b> partnerships earn <b>Region Fans</b>—reach <b>Rank #2</b> to challenge the <b>Boss Battle</b>! Total Fans attract wealthier guests.",
                     new Vector2(0.29f, 0.45f), new Vector2(0.75f, 0.72f)),
                    ("HOW YEN (¥) & PREP WORK",
                     "Spend earned <b>Yen (¥)</b> to restock <b>BAR & CIGARS</b>, hire cast in <b>SCOUT & HIRE</b>, train in <b>SPECIAL TRAINING</b>, and style looks in <b>DRESSING ROOM</b>!",
                     new Vector2(0.29f, 0.45f), new Vector2(0.75f, 0.72f)),
                    ("STORE & NEXT SHIFT",
                     "Tap your <b>Yen & Diamonds Wallet</b> (bottom-left) anytime to open the <b>Store</b>. Ready for Shift 2? Hit <b>OPEN CLUB</b>!",
                     new Vector2(0.28f, 0.14f), new Vector2(0.72f, 0.40f)),
                };
                hubTourStep = Mathf.Clamp(hubTourStep, 0, hSteps.Length - 1);
                var hs = hSteps[hubTourStep];
                DrawMenuTourOverlay(hs.title, hs.body, hubTourStep, hSteps.Length, hs.cardMin, hs.cardMax,
                    () =>
                    {
                        if (hubTourStep + 1 >= hSteps.Length)
                        {
                            PlayerPrefs.SetInt("CabaretClub_HubTutorialDone", 1);
                            PlayerPrefs.Save();
                            hubTourStep = 0;
                        }
                        else hubTourStep++;
                        Redraw();
                    },
                    () =>
                    {
                        PlayerPrefs.SetInt("CabaretClub_HubTutorialDone", 1);
                        PlayerPrefs.Save();
                        hubTourStep = 0;
                        Redraw();
                    });
            }
        }

        private void LaunchShift(RivalLeagueData rival)
        {
            if (CountAssignedHostesses() < 3)
            {
                state = ScreenState.Hub;
                comingSoonNotice = "Assign at least 3 hostesses in FLOOR LINEUP before opening!";
                Redraw();
                return;
            }
            if (gameManager != null) gameManager.activeRival = rival;
            PushSlotsToGameManager();
            HideAll();
            if (rival != null && progression != null)
            {
                int regIdx = Mathf.Max(0, progression.leagues.IndexOf(rival));
                int preChapter = Mathf.Clamp(regIdx * 2 + 2, 2, 21);
                StorylineCutscenePlayer.PlayChapterIfUnseen(preChapter, () => officeScreen?.EnterShift());
            }
            else
            {
                officeScreen?.EnterShift();
            }
        }

        private void DrawClubNewsBox(RectTransform parent)
        {
            var boxSp  = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            var ruleSp = Resources.Load<Sprite>("UI/Studio_GoldRule");

            var box = new GameObject("ClubNewsBox", typeof(RectTransform));
            box.transform.SetParent(parent, false);
            var brt = box.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.03f, 0.03f);
            brt.anchorMax = new Vector2(0.97f, 0.255f);
            brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
            var boxImg = box.AddComponent<Image>();
            if (boxSp != null) { boxImg.sprite = boxSp; boxImg.type = Image.Type.Sliced; boxImg.pixelsPerUnitMultiplier = 1f; boxImg.color = new Color(0.10f, 0.04f, 0.13f, 0.94f); }
            else boxImg.color = new Color(0.05f, 0.04f, 0.06f, 0.90f);

            int unread = progression != null ? progression.GetUnreadNewsCount() : 0;
            string hdrText = unread > 0
                ? $"<b>CLUB NEWS</b>  <color=#F2D888>({unread} NEW)</color>"
                : "<b>CLUB NEWS</b>";
            var hdrTmp = CabaretMenuChrome.MakeTMP(box.transform, hdrText, 16, new Color(0.99f, 0.95f, 0.84f),
                new Vector2(0.03f, 0.78f), new Vector2(0.72f, 0.98f), TextAlignmentOptions.MidlineLeft);
            hdrTmp.characterSpacing = 1.2f;

            var ruleObj = new GameObject("NewsRule", typeof(RectTransform));
            ruleObj.transform.SetParent(box.transform, false);
            var nrrt = ruleObj.GetComponent<RectTransform>();
            nrrt.anchorMin = new Vector2(0.02f, 0.765f); nrrt.anchorMax = new Vector2(0.98f, 0.778f);
            nrrt.offsetMin = Vector2.zero; nrrt.offsetMax = Vector2.zero;
            var nrImg = ruleObj.AddComponent<Image>();
            if (ruleSp != null) nrImg.sprite = ruleSp;
            else nrImg.color = new Color(0.92f, 0.84f, 0.64f, 0.45f);
            nrImg.raycastTarget = false;

            if (unread > 0 && progression != null)
            {
                var readGo = new GameObject("Btn_MarkNewsRead", typeof(RectTransform));
                readGo.transform.SetParent(box.transform, false);
                var rrt = readGo.GetComponent<RectTransform>();
                rrt.anchorMin = new Vector2(0.76f, 0.80f); rrt.anchorMax = new Vector2(0.98f, 0.97f);
                rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
                var rImg = readGo.AddComponent<Image>();
                if (boxSp != null) { rImg.sprite = boxSp; rImg.type = Image.Type.Sliced; rImg.pixelsPerUnitMultiplier = 1f; rImg.color = new Color(0.18f, 0.07f, 0.22f, 0.96f); }
                else rImg.color = new Color(0.08f, 0.06f, 0.10f, 0.92f);
                var rBtn = readGo.AddComponent<Button>();
                rBtn.targetGraphic = rImg;
                rBtn.onClick.AddListener(() =>
                {
                    progression.MarkAllNewsRead();
                    Redraw();
                });
                readGo.AddComponent<StudioButtonPolish>();
                var rTxt = CabaretMenuChrome.MakeTMP(readGo.transform, "Mark Read", 14, new Color(0.99f, 0.95f, 0.84f),
                    Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
                rTxt.raycastTarget = false;
            }

            var svObj = new GameObject("NewsScroll", typeof(RectTransform));
            svObj.transform.SetParent(box.transform, false);
            var svRt = svObj.GetComponent<RectTransform>();
            svRt.anchorMin = new Vector2(0.02f, 0.04f); svRt.anchorMax = new Vector2(0.98f, 0.76f);
            svRt.offsetMin = Vector2.zero; svRt.offsetMax = Vector2.zero;
            svObj.AddComponent<RectMask2D>();
            var svHit = svObj.AddComponent<Image>();
            svHit.color = new Color(0f, 0f, 0f, 0f);
            svHit.raycastTarget = true;
            var sr = svObj.AddComponent<ScrollRect>();
            sr.viewport = svRt;
            sr.horizontal = false; sr.vertical = true;
            sr.inertia = true; sr.decelerationRate = 0.135f;
            sr.scrollSensitivity = 28f;

            var contentObj = new GameObject("Content", typeof(RectTransform));
            contentObj.transform.SetParent(svObj.transform, false);
            var cRt = contentObj.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f); cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.anchoredPosition = Vector2.zero;
            sr.content = cRt;

            var items = progression != null && progression.clubNews != null
                ? progression.clubNews
                : new List<ClubProgressionManager.ClubNewsItem>();

            if (items.Count == 0)
            {
                cRt.sizeDelta = new Vector2(0f, 50f);
                CabaretMenuChrome.MakeTMP(contentObj.transform, "No club news yet. Complete shifts to unlock districts and new hostesses!",
                    15, new Color(0.75f, 0.68f, 0.74f), Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
                return;
            }

            float rowH = 48f, gap = 5f;
            cRt.sizeDelta = new Vector2(0f, items.Count * (rowH + gap) + 4f);
            for (int i = 0; i < items.Count; i++)
            {
                var n = items[i];
                if (n == null) continue;
                var row = new GameObject($"NewsRow_{i}", typeof(RectTransform));
                row.transform.SetParent(contentObj.transform, false);
                var rRt = row.GetComponent<RectTransform>();
                rRt.anchorMin = new Vector2(0.01f, 1f); rRt.anchorMax = new Vector2(0.99f, 1f);
                rRt.pivot = new Vector2(0.5f, 1f);
                rRt.anchoredPosition = new Vector2(0f, -i * (rowH + gap) - 2f);
                rRt.sizeDelta = new Vector2(0f, rowH);
                row.AddComponent<Image>().color = !n.read
                    ? new Color(0.24f, 0.10f, 0.18f, 0.96f)
                    : new Color(0.13f, 0.05f, 0.10f, 0.85f);

                string tagHex = n.tag switch
                {
                    "LEVEL"     => "66FF99",
                    "HEADLINER" => "FF88DD",
                    "RECRUIT"   => "66DDFF",
                    "BOSS"      => "FFD766",
                    "STOCK"     => "FF9955",
                    "MARKETING" => "55EECC",
                    _           => "E8C8D8"
                };
                string dot = !n.read ? "<color=#FFD766>● </color>" : "";
                string msg = $"{dot}<color=#{tagHex}><b>[{n.tag}]</b></color> <b>{n.title}</b>  <color=#D6C4D2>{n.detail}</color>";
                var newsTmp = CabaretMenuChrome.MakeTMP(row.transform, msg, 15, Color.white,
                    new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.96f), TextAlignmentOptions.MidlineLeft);
                newsTmp.enableAutoSizing = true; newsTmp.fontSizeMin = 13.5f; newsTmp.fontSizeMax = 16f;
            }
        }

        // =====================================================================
    }
}
