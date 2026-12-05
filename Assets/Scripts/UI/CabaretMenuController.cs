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
    /// <summary>
    /// Unified 3-panel Classic Cabaret Club Front-End:
    /// 1. PREPARE TO OPEN Hub (Menu | 2x4 Cast on Duty | Overall Status Radar)
    /// 2. CAST ON DUTY Inspector & 3-Col Swap (out vs in Profile Cards)
    /// 3. MAKEOVER 2x4 Platinum Picker
    /// 4. MAKEOVER 3D Dressing Room (Menu | 3D Stage + Data | Live Profile Card + Look Delta Arrows)
    /// </summary>
    public class CabaretMenuController : MonoBehaviour
    {
        public enum ScreenState { Hidden, Hub, TokyoRegions, RegionMap, HostessRecruit, BarStock, ClubDecor, LineupInspect, LineupSwap }

        public ClubOfficeScreen officeScreen;
        public ClubGameManager gameManager;
        public ClubProgressionManager progression;
        public CabaretFullUIManager fullUI;
        public bool IsOpen => state != ScreenState.Hidden;

        private GameObject rootCanvasPanel;
        private ScreenState state = ScreenState.Hidden;
        private int hubCursor = 1; // Default highlight: HOSTESS LIST
        private int selectedSlotIdx = 0; // 0..7
        private int swapRosterCursor = 0;
        private int recruitCursor = 0;
        private int regionCursor = 0;
        private int mapBizCursor = 0;
        private int decorCursor = 0; // 0..3 Themes or 0..5 Centerpieces
        private int upgradeCursor = 0; // 0..3 Yen Club Upgrades
        private int barCursor = 0;     // 0..7 Bar & Cigar Stock
        private int shopTabIdx = 0;    // 0=Upgrades(Diamonds), 1=Centerpieces(¥), 2=Themes(Diamonds)
        private string comingSoonNotice = null;
        private readonly string[] slotIds = new string[ClubGameManager.MaxStandbyLineup];

        private void Start()
        {
            ResolveRefs();
            SyncSlotsFromGameManager();
            if (officeScreen != null && officeScreen.officeRoot != null && officeScreen.officeRoot.activeSelf)
                OpenHub();
        }

        private void ResolveRefs()
        {
            if (officeScreen == null) officeScreen = FindAnyObjectByType<ClubOfficeScreen>(FindObjectsInactive.Include);
            if (gameManager == null) gameManager = officeScreen != null && officeScreen.gameManager != null ? officeScreen.gameManager : FindAnyObjectByType<ClubGameManager>(FindObjectsInactive.Include);
            if (progression == null) progression = officeScreen != null && officeScreen.progression != null ? officeScreen.progression : FindAnyObjectByType<ClubProgressionManager>(FindObjectsInactive.Include);
            if (fullUI == null) fullUI = officeScreen != null && officeScreen.fullUI != null ? officeScreen.fullUI : FindAnyObjectByType<CabaretFullUIManager>(FindObjectsInactive.Include);
        }

        private void SyncSlotsFromGameManager()
        {
            if (gameManager == null) return;
            if (gameManager.activeLineupIds.Count == 0)
                gameManager.LoadActiveLineupFromPrefs();
            for (int i = 0; i < slotIds.Length; i++)
                slotIds[i] = i < gameManager.activeLineupIds.Count ? gameManager.activeLineupIds[i] : "";
        }

        private void PushSlotsToGameManager()
        {
            if (gameManager == null) return;
            gameManager.activeLineupIds.Clear();
            for (int i = 0; i < slotIds.Length; i++)
            {
                if (!string.IsNullOrEmpty(slotIds[i]) && !gameManager.activeLineupIds.Contains(slotIds[i]))
                    gameManager.activeLineupIds.Add(slotIds[i]);
            }
            gameManager.SaveActiveLineupToPrefs();
            var bench = FindAnyObjectByType<HostessBenchUI>(FindObjectsInactive.Include);
            bench?.RefreshBenchBindings();
        }

        private int CountAssignedHostesses()
        {
            int count = 0;
            for (int i = 0; i < slotIds.Length; i++)
                if (!string.IsNullOrEmpty(slotIds[i])) count++;
            return count;
        }

        private void CompactSlotsLeft()
        {
            var packed = new List<string>(slotIds.Length);
            for (int i = 0; i < slotIds.Length; i++)
                if (!string.IsNullOrEmpty(slotIds[i]) && !packed.Contains(slotIds[i]))
                    packed.Add(slotIds[i]);
            for (int i = 0; i < slotIds.Length; i++)
                slotIds[i] = i < packed.Count ? packed[i] : "";
        }

        private List<HostessData> GetSlotHostessList()
        {
            var list = new List<HostessData>(8);
            for (int i = 0; i < 8; i++)
                list.Add(string.IsNullOrEmpty(slotIds[i]) ? null : gameManager?.roster.Find(x => x != null && x.id == slotIds[i]));
            return list;
        }

        private List<HostessData> GetSortedAllHostesses()
        {
            var list = new List<HostessData>();
            if (gameManager == null || gameManager.roster == null) return list;
            list.AddRange(gameManager.roster);
            list.Sort((a, b) => GetTierOrder(a).CompareTo(GetTierOrder(b)));
            return list;
        }

        private static int GetTierOrder(HostessData h) => CabaretMenuChrome.GetRarityCode(h) switch
        {
            "H" => 0, "G" => 1, "S" => 2, _ => 3
        };

        private void EnsureRoot()
        {
            if (rootCanvasPanel != null) return;
            Transform canvasTr = officeScreen != null && officeScreen.officeRoot != null ? officeScreen.officeRoot.transform.parent : transform.root;
            rootCanvasPanel = new GameObject("Classic Cabaret_FrontEndRoot", typeof(RectTransform));
            rootCanvasPanel.transform.SetParent(canvasTr, false);
            var rt = rootCanvasPanel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var scrim = rootCanvasPanel.AddComponent<Image>();
            scrim.color = new Color(0.02f, 0.01f, 0.03f, 0.88f);
        }

        public void OpenHub()
        {
            ResolveRefs();
            gameManager?.SyncRecruitedHostessesFromProgression();
            SyncSlotsFromGameManager();
            if (officeScreen != null && officeScreen.officeRoot != null)
                officeScreen.officeRoot.SetActive(false);
            state = ScreenState.Hub;
            comingSoonNotice = null;
            Redraw();
        }

        public void HideAll()
        {
            state = ScreenState.Hidden;
            if (rootCanvasPanel != null) rootCanvasPanel.SetActive(false);
        }

        private void Redraw()
        {
            EnsureRoot();
            rootCanvasPanel.SetActive(state != ScreenState.Hidden);
            if (state == ScreenState.Hidden) return;

            for (int i = rootCanvasPanel.transform.childCount - 1; i >= 0; i--)
                Destroy(rootCanvasPanel.transform.GetChild(i).gameObject);

            // Subtle dark backdrop over club interior
            var bg = rootCanvasPanel.GetComponent<Image>() ?? rootCanvasPanel.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.01f, 0.03f, 0.52f);
            bg.raycastTarget = false;

            if (state != ScreenState.ClubDecor && progression != null)
            {
                ClubDecorManager.ApplyDecor(progression);
                FindAnyObjectByType<Club3DCameraController>()?.SetMenuPreviewFocus(null);
            }

            switch (state)
            {
                case ScreenState.Hub:            DrawHub(); break;
                case ScreenState.TokyoRegions:   DrawTokyoRegions(); break;
                case ScreenState.RegionMap:      DrawRegionMap(); break;
                case ScreenState.HostessRecruit: DrawHostessRecruit(); break;
                case ScreenState.BarStock:       DrawBarStock(); break;
                case ScreenState.ClubDecor:      DrawClubDecor(); break;
                case ScreenState.LineupInspect:  DrawLineupInspect(); break;
                case ScreenState.LineupSwap:     DrawLineupSwap(); break;
            }
            CabaretUITheme.ApplyToHierarchy(rootCanvasPanel.transform);
        }

        // =====================================================================
        // SCREEN 1: PREPARE TO OPEN HUB (24% | 45% | 31%)
        // =====================================================================
        private void DrawHub()
        {
            progression?.CheckLowStockNews();
            var left   = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Prepare", 0.035f, 0.270f, "PRE-SHIFT");
            var center = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Cast",    0.278f, 0.720f, "FLOOR LINEUP");
            var right  = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Status",  0.728f, 0.965f, "CLUB LINEUP STATUS");

            var activeReg = progression != null ? progression.GetSelectedDistrictLeague() : null;
            string[] items = { "TOKYO REGIONS", "SCOUT & HIRE", "BAR & CIGARS", "CLUB UPGRADES", "LEAGUE CHAMPIONSHIP BATTLE", "MAIN MENU", "SETTINGS" };
            for (int i = 0; i < items.Length; i++)
            {
                int idx = i;
                float yTop = 0.885f - i * 0.072f;
                CreateMenuRow(left, items[i], idx == hubCursor, yTop - 0.063f, yTop, () =>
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
                    else if (idx == 5)
                    {
                        progression?.SaveGame();
                        HideAll();
                        if (officeScreen != null && officeScreen.officeRoot != null)
                            officeScreen.officeRoot.SetActive(false);
                        var titleUI = FindAnyObjectByType<TitleScreenUI>(FindObjectsInactive.Include);
                        if (titleUI != null)
                            titleUI.ReturnToTitle();
                        else
                            UnityEngine.SceneManagement.SceneManager.LoadScene("TitleScreen");
                    }
                    else if (idx == 6)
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

            // Current Yen & Diamonds count box at bottom of PRE-SHIFT panel
            var curBox = new GameObject("CurrencyBox", typeof(RectTransform));
            curBox.transform.SetParent(left, false);
            var crt = curBox.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.06f, 0.03f);
            crt.anchorMax = new Vector2(0.94f, 0.17f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var curImg = curBox.AddComponent<Image>();
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            if (boxSp != null) { curImg.sprite = boxSp; curImg.type = Image.Type.Sliced; curImg.pixelsPerUnitMultiplier = 1f; curImg.color = Color.white; }
            else curImg.color = new Color(0.05f, 0.04f, 0.06f, 0.85f);

            int yenVal = progression != null ? progression.clubCash : 0;
            int diaVal = progression != null ? progression.diamonds : 0;
            CabaretMenuChrome.MakeTMP(curBox.transform, "<color=#CFC6D4>YEN</color>", 14, Color.white, new Vector2(0.08f, 0.52f), new Vector2(0.45f, 0.92f), TextAlignmentOptions.MidlineLeft);
            CabaretMenuChrome.MakeTMP(curBox.transform, $"<color=#FFD766><b>¥{yenVal:N0}</b></color>", 16, Color.white, new Vector2(0.42f, 0.52f), new Vector2(0.92f, 0.92f), TextAlignmentOptions.MidlineRight);
            CabaretMenuChrome.MakeTMP(curBox.transform, "<color=#CFC6D4>DIAMONDS</color>", 14, Color.white, new Vector2(0.08f, 0.08f), new Vector2(0.48f, 0.48f), TextAlignmentOptions.MidlineLeft);
            CabaretMenuChrome.MakeTMP(curBox.transform, $"<color=#66DDFF><b>◆ {diaVal:N0}</b></color>", 16, Color.white, new Vector2(0.48f, 0.08f), new Vector2(0.92f, 0.48f), TextAlignmentOptions.MidlineRight);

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
            officeScreen?.EnterShift();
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
            if (boxSp != null) { boxImg.sprite = boxSp; boxImg.type = Image.Type.Sliced; boxImg.pixelsPerUnitMultiplier = 1f; boxImg.color = Color.white; }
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
                if (boxSp != null) { rImg.sprite = boxSp; rImg.type = Image.Type.Sliced; rImg.pixelsPerUnitMultiplier = 1f; rImg.color = Color.white; }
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
        // SCREEN 1A: 10 TOKYO REGIONS, STORYLINE & 5-CLUB LADDER
        // =====================================================================
        private void DrawTokyoRegions()
        {
            var left   = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Regions", 0.035f, 0.375f, "TOKYO REGIONS");
            var middle = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Story",   0.383f, 0.720f, "STORYLINE & RANKINGS");
            var right  = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_RegAct",  0.728f, 0.965f, "REGION DEPLOYMENT");

            var leagues = progression != null ? progression.leagues : null;
            if (leagues == null || leagues.Count == 0)
            {
                DrawPromptBar(right, new (string, Action)[] { ("Back", () => { state = ScreenState.Hub; Redraw(); }) });
                return;
            }

            regionCursor = Mathf.Clamp(regionCursor, 0, leagues.Count - 1);

            var svObj = new GameObject("RegionScroll", typeof(RectTransform));
            svObj.transform.SetParent(left, false);
            var svRt = svObj.GetComponent<RectTransform>();
            svRt.anchorMin = new Vector2(0.04f, 0.05f); svRt.anchorMax = new Vector2(0.96f, 0.88f);
            svRt.offsetMin = Vector2.zero; svRt.offsetMax = Vector2.zero;
            svObj.AddComponent<RectMask2D>();
            var sr = svObj.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.vertical = true; sr.scrollSensitivity = 35f;

            var contentObj = new GameObject("Content", typeof(RectTransform));
            contentObj.transform.SetParent(svObj.transform, false);
            var cRt = contentObj.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0, 1); cRt.anchorMax = new Vector2(1, 1);
            cRt.pivot = new Vector2(0.5f, 1f);
            float rowH = 66f, gap = 8f;
            cRt.sizeDelta = new Vector2(0, leagues.Count * (rowH + gap) + 12f);
            sr.content = cRt;

            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            for (int i = 0; i < leagues.Count; i++)
            {
                int idx = i;
                var reg = leagues[i];
                bool unlocked = progression.IsDistrictUnlocked(i);
                bool sel = i == regionCursor;
                bool isActive = progression != null && progression.GetSelectedDistrictLeague() == reg;
                int rk = ClubProgressionManager.GetDistrictRank(reg);
                string activeBadge = isActive ? " <color=#66DDFF>[ACTIVE]</color>" : "";
                string tag = !unlocked ? "<color=#B2A8B8>[LOCKED]</color>"
                           : reg.defeated ? $"<color=#66FF99>[#1 CHAMP]</color>{activeBadge}"
                           : $"<color=#FFD766>[RANK #{rk}]</color>{activeBadge}";

                var rowObj = new GameObject($"Region_{i}", typeof(RectTransform));
                rowObj.transform.SetParent(contentObj.transform, false);
                var rRt = rowObj.GetComponent<RectTransform>();
                rRt.anchorMin = new Vector2(0.02f, 1f); rRt.anchorMax = new Vector2(0.98f, 1f);
                rRt.pivot = new Vector2(0.5f, 1f);
                rRt.anchoredPosition = new Vector2(0, -i * (rowH + gap) - 4f);
                rRt.sizeDelta = new Vector2(0, rowH);

                var bg = rowObj.AddComponent<Image>();
                if (boxSp != null)
                {
                    bg.sprite = boxSp;
                    bg.type = Image.Type.Sliced;
                    bg.pixelsPerUnitMultiplier = 1f;
                    bg.color = sel ? new Color(0.92f, 0.22f, 0.56f, 0.95f) : unlocked ? Color.white : new Color(0.65f, 0.65f, 0.72f, 0.65f);
                }
                else
                {
                    bg.color = sel ? new Color(0.88f, 0.14f, 0.50f, 1f) : unlocked ? new Color(0.10f, 0.06f, 0.12f, 0.92f) : new Color(0.06f, 0.04f, 0.08f, 0.75f);
                }
                var btn = rowObj.AddComponent<Button>();
                btn.targetGraphic = bg;
                btn.onClick.AddListener(() =>
                {
                    regionCursor = idx;
                    if (unlocked) progression.SelectDistrict(reg.id);
                    Redraw();
                });
                rowObj.AddComponent<StudioButtonPolish>();

                var rTmp = CabaretMenuChrome.MakeTMP(rowObj.transform, $"{reg.leagueTitle}  {tag}", 18,
                    unlocked ? new Color(0.98f, 0.96f, 0.93f) : new Color(0.66f, 0.62f, 0.68f),
                    new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), TextAlignmentOptions.MidlineLeft, new Vector4(8f, 0f, 6f, 0f));
                rTmp.enableAutoSizing = true;
                rTmp.fontSizeMin = 14f;
                rTmp.fontSizeMax = 19f;
                rTmp.raycastTarget = false;
            }

            // Middle panel: Storyline + 5 Rival Clubs + Your Club Rank (Attribute combo kept hidden!)
            var cur = leagues[regionCursor];
            bool curUnlocked = progression.IsDistrictUnlocked(regionCursor);
            int curRank = ClubProgressionManager.GetDistrictRank(cur);
            int[] thr = ClubProgressionManager.GetDistrictLadderThresholds(cur);
            string[] ladders = cur.ladderClubs != null && cur.ladderClubs.Length >= 4
                ? cur.ladderClubs
                : new[] { "Club Ash", "Club Spark", "Club Alleycat", "Club Lantern" };

            string storyTxt = cur.defeated && !string.IsNullOrEmpty(cur.storyVictory) ? cur.storyVictory : cur.storyIntro;
            var lb = new System.Text.StringBuilder();
            lb.AppendLine($"<b><color=#FFD766>{cur.leagueTitle}</color></b>");
            lb.AppendLine($"<i>{storyTxt}</i>\n");
            lb.AppendLine("<b>REGIONAL CLUB STANDINGS</b>");
            lb.AppendLine(cur.defeated
                ? $"<color=#66FF99>#1  ★ {ClubProgressionManager.PlayerClubName} ★ (CHAMPION)</color>"
                : $"<color=#FF77AA>#1  {cur.clubName} (Boss: {cur.bossName}) — ¥{cur.targetRevenue:N0}</color>");

            bool insertedPlayer = cur.defeated;
            int rankSlot = 2;
            for (int r = 3; r >= 0; r--)
            {
                if (!insertedPlayer && curRank == rankSlot)
                {
                    string bossReady = curRank == 2 ? " — BOSS READY!" : "";
                    lb.AppendLine($"<color=#FFD766>#{rankSlot}  ★ {ClubProgressionManager.PlayerClubName} ★ ({cur.regionFans}/{cur.bossUnlockFans} Fans){bossReady}</color>");
                    rankSlot++;
                    insertedPlayer = true;
                }
                lb.AppendLine($"#{rankSlot}  {ladders[r]} ({thr[r]} Fans)");
                rankSlot++;
            }
            if (!insertedPlayer)
                lb.AppendLine($"<color=#FFD766>#{rankSlot}  ★ {ClubProgressionManager.PlayerClubName} ★ ({cur.regionFans}/{cur.bossUnlockFans} Fans)</color>");

            if (curUnlocked)
            {
                ClubProgressionManager.GetLeagueVibePriorities(cur, out var pT1, out var pT2, out var pS1, out var pS2);
                lb.AppendLine($"\n<b>Customers in this region prefer:</b>\n<color=#66DDFF>Looks: {pT1.GetDisplayName()} & {pT2.GetDisplayName()}</color>  ·  <color=#FFD766>Service: {pS1.GetDisplayName()} & {pS2.GetDisplayName()}</color>");
            }
            else
            {
                lb.AppendLine("\n<color=#B8AEB6><i>District Priority Combo: Unlock region to reveal</i></color>");
            }
            var midTmp = CabaretMenuChrome.MakeTMP(middle, lb.ToString(), 17, Color.white,
                new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.865f), TextAlignmentOptions.TopLeft);
            midTmp.enableAutoSizing = true;
            midTmp.fontSizeMin = 14f;
            midTmp.fontSizeMax = 18f;

            // Right panel: Actions
            if (!curUnlocked)
            {
                var prev = regionCursor > 0 ? leagues[regionCursor - 1] : null;
                string lockMsg = prev != null
                    ? $"<b>REGION LOCKED</b>\n\nDefeat <b>{prev.clubName}</b> (Boss: {prev.bossName}) in <b>{prev.leagueTitle}</b> to unlock this Tokyo region."
                    : "Region Locked.";
                CabaretMenuChrome.MakeTMP(right, lockMsg, 17, new Color(1f, 0.74f, 0.74f), new Vector2(0.07f, 0.30f), new Vector2(0.93f, 0.84f), TextAlignmentOptions.Center);
                CreateMenuRow(right, "Back", false, 0.04f, 0.135f, () => { state = ScreenState.Hub; Redraw(); }, centerLabel: true);
                return;
            }

            string statusSummary = cur.defeated
                ? $"<b>{cur.leagueTitle}</b>\n<color=#66FF99>Boss Conquered!</color>\n\nPlay Normal Shifts here anytime to farm Cash, XP & Fans."
                : ClubProgressionManager.CanChallengeBoss(cur)
                    ? $"<b>RANK #2 ACHIEVED!</b>\n\nChallenge <b>#1 {cur.clubName}</b>!\nBoss Target: <b>¥{cur.targetRevenue:N0}</b>\nWin Bonus: <b>+¥{cur.winBonus:N0}</b>"
                    : $"<b>CURRENT RANK: #{curRank}</b>\n\nEarn <b>{cur.bossUnlockFans - cur.regionFans}</b> more fans in Normal Shifts to reach Rank #2 and unlock the Boss Battle!";
            var rightTmp = CabaretMenuChrome.MakeTMP(right, statusSummary, 17, Color.white,
                new Vector2(0.07f, 0.48f), new Vector2(0.93f, 0.865f), TextAlignmentOptions.TopLeft);
            rightTmp.enableAutoSizing = true;
            rightTmp.fontSizeMin = 14f;
            rightTmp.fontSizeMax = 18f;

            var actions = new List<(string, Action)>();
            actions.Add(("SELECT REGION", () =>
            {
                progression.SelectDistrict(cur.id);
                comingSoonNotice = $"Active Region: {cur.leagueTitle} — Prep Bar & Lineup, then hit OPEN CLUB!";
                state = ScreenState.Hub;
                Redraw();
            }));
            actions.Add(("REGION MAP", () => { mapBizCursor = 0; state = ScreenState.RegionMap; Redraw(); }));
            if (!cur.defeated && ClubProgressionManager.CanChallengeBoss(cur))
            {
                actions.Add(($"CHALLENGE {cur.clubName}", () =>
                {
                    progression.SelectDistrict(cur.id);
                    LaunchShift(cur);
                }));
            }
            actions.Add(("Back", () => { state = ScreenState.Hub; Redraw(); }));
            for (int a = 0; a < actions.Count; a++)
            {
                float yTop = 0.43f - a * 0.105f;
                CreateMenuRow(right, actions[a].Item1, a == 0, yTop - 0.09f, yTop, actions[a].Item2, centerLabel: true);
            }
        }

        // =====================================================================
        // SCREEN 1A-2: GTA 6-STYLE TOKYO REGION BUSINESS PARTNER MAP
        // =====================================================================
        private void DrawRegionMap()
        {
            var leagues = progression != null ? progression.leagues : null;
            if (leagues == null || leagues.Count == 0)
            {
                state = ScreenState.Hub;
                Redraw();
                return;
            }
            regionCursor = Mathf.Clamp(regionCursor, 0, leagues.Count - 1);
            var cur = leagues[regionCursor];
            var businesses = progression.GetBusinessesForRegion(cur.id);
            int aware = progression.GetRegionAwarenessPct(cur.id);
            int passiveFans = progression.GetRegionPassiveFans(cur.id);
            ClubProgressionManager.GetRegionCustomerPacing(cur, aware, out float minInt, out float maxInt, out _);

            var mapPanel   = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Map",     0.035f, 0.640f, $"{cur.leagueTitle} — STREET MAP");
            var detailPanel = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_BizInfo", 0.648f, 0.965f, "BUSINESS PARTNERSHIP");

            // Header stats strip above the map (clean gap below header underline)
            CabaretMenuChrome.MakeTMP(mapPanel,
                $"<b>Awareness:</b> <color=#00E5FF>{aware}%</color>   ·   <b>Passive Fans:</b> <color=#66FF99>+{passiveFans}/shift</color>   ·   <b>Cash:</b> <color=#FFD766>¥{progression.clubCash:N0}</color>",
                15, Color.white, new Vector2(0.04f, 0.835f), new Vector2(0.96f, 0.880f), TextAlignmentOptions.MidlineLeft);

            // GTA 6-style dark-neon vector street map container
            var mapObj = new GameObject("VectorStreetMap", typeof(RectTransform));
            mapObj.transform.SetParent(mapPanel, false);
            var mRt = mapObj.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0.04f, 0.05f); mRt.anchorMax = new Vector2(0.96f, 0.825f);
            mRt.offsetMin = Vector2.zero; mRt.offsetMax = Vector2.zero;
            var mapGraphic = mapObj.AddComponent<TokyoRegionMapGraphic>();
            mapGraphic.SetRegion(cur.id);

            // Real Tokyo street & landmark labels
            foreach (var (lbl, lx, ly) in GetRegionMapLabels(cur.id))
                CabaretMenuChrome.MakeTMP(mapObj.transform, lbl, 13, new Color(0.72f, 0.84f, 0.96f, 0.84f), new Vector2(lx - 0.14f, ly - 0.04f), new Vector2(lx + 0.14f, ly + 0.04f), TextAlignmentOptions.Center);

            if (businesses.Count == 0)
            {
                CabaretMenuChrome.MakeTMP(mapObj.transform, "No local businesses mapped.", 17, Color.white, new Vector2(0.1f, 0.4f), new Vector2(0.9f, 0.6f), TextAlignmentOptions.Center);
                DrawPromptBar(detailPanel, new (string, Action)[] { ("Back", () => { state = ScreenState.TokyoRegions; Redraw(); }) });
                return;
            }

            mapBizCursor = Mathf.Clamp(mapBizCursor, 0, businesses.Count - 1);

            for (int i = 0; i < businesses.Count; i++)
            {
                int idx = i;
                var b = businesses[i];
                bool isSel = (i == mapBizCursor);

                var pin = new GameObject($"Pin_{b.id}", typeof(RectTransform));
                pin.transform.SetParent(mapObj.transform, false);
                var pRt = pin.GetComponent<RectTransform>();
                pRt.anchorMin = new Vector2(b.mapX - 0.14f, b.mapY - 0.075f);
                pRt.anchorMax = new Vector2(b.mapX + 0.14f, b.mapY + 0.075f);
                pRt.offsetMin = Vector2.zero; pRt.offsetMax = Vector2.zero;

                var pBg = pin.AddComponent<Image>();
                pBg.color = b.partnered
                    ? (isSel ? new Color(0.18f, 0.78f, 0.48f, 1f) : new Color(0.10f, 0.48f, 0.28f, 0.96f))
                    : (isSel ? new Color(0.94f, 0.18f, 0.54f, 0.96f) : new Color(0.12f, 0.14f, 0.22f, 0.95f));

                var btn = pin.AddComponent<Button>();
                btn.onClick.AddListener(() => { mapBizCursor = idx; comingSoonNotice = null; Redraw(); });

                string badge = b.partnered ? "<color=#D8FFE8>[PARTNERED]</color>" : $"<color=#FFD766>¥{b.partnerCost / 1000}k</color>";
                var pinTmp = CabaretMenuChrome.MakeTMP(pin.transform, $"<b>{b.businessName}</b>\n<size=12>{b.category} · {badge}</size>", 14, Color.white, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), TextAlignmentOptions.Center);
                pinTmp.enableAutoSizing = true; pinTmp.fontSizeMin = 13f; pinTmp.fontSizeMax = 15f; pinTmp.raycastTarget = false;
            }

            // Right panel: Selected business partnership details
            var sel = businesses[mapBizCursor];
            bool canAfford = progression.clubCash >= sel.partnerCost;
            string partnerState = sel.partnered
                ? "<color=#66FF99>PARTNERED — Active Every Shift</color>"
                : "<color=#FFCC66>NOT PARTNERED</color>";

            var bizDetailTmp = CabaretMenuChrome.MakeTMP(detailPanel,
                $"<b><color=#FFD766>{sel.businessName}</color></b>\n<color=#00E5FF>{sel.category}</color>\n\n" +
                $"{sel.description}\n\n" +
                $"<b>Status:</b> {partnerState}\n" +
                $"<b>Partner Cost:</b> <color=#FFD766>¥{sel.partnerCost:N0}</color>\n" +
                $"<b>Immediate Fans:</b> <color=#66FF99>+{sel.fansGain} Region Fans</color>\n" +
                $"<b>Awareness Boost:</b> <color=#00E5FF>+{sel.awarenessGainPct}%</color>\n" +
                $"<b>Passive Boost:</b> <color=#66FF99>+{sel.passiveFansPerShift} Fans / Shift</color>",
                16, Color.white, new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.855f), TextAlignmentOptions.TopLeft);
            bizDetailTmp.enableAutoSizing = true;
            bizDetailTmp.fontSizeMin = 13f;
            bizDetailTmp.fontSizeMax = 17f;

            if (!string.IsNullOrEmpty(comingSoonNotice))
            {
                var popGo = new GameObject("PartnerNoticePopup", typeof(RectTransform));
                popGo.transform.SetParent(detailPanel, false);
                var prt = popGo.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.06f, 0.11f); prt.anchorMax = new Vector2(0.94f, 0.24f);
                prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
                var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
                var pImg = popGo.AddComponent<Image>();
                if (boxSp != null) { pImg.sprite = boxSp; pImg.type = Image.Type.Sliced; pImg.pixelsPerUnitMultiplier = 1f; pImg.color = new Color(0.92f, 0.22f, 0.36f, 0.96f); }
                else pImg.color = new Color(0.45f, 0.08f, 0.16f, 0.95f);
                CabaretMenuChrome.MakeTMP(popGo.transform, $"<b>{comingSoonNotice}</b>", 15, new Color(1f, 0.90f, 0.86f),
                    new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), TextAlignmentOptions.Center);
            }

            var mapActions = new List<(string, Action)>();
            if (!sel.partnered)
            {
                mapActions.Add(("PARTNER", () =>
                {
                    if (!canAfford)
                    {
                        int more = Mathf.Max(0, sel.partnerCost - progression.clubCash);
                        comingSoonNotice = $"Not enough ¥!\nNeed ¥{more:N0} more";
                        Redraw();
                        return;
                    }
                    comingSoonNotice = null;
                    progression.PartnerWithBusiness(sel.id);
                    Redraw();
                }));
            }
            mapActions.Add(("Back", () => { state = ScreenState.TokyoRegions; Redraw(); }));
            DrawPromptBar(detailPanel, mapActions.ToArray());
        }

        private static (string label, float x, float y)[] GetRegionMapLabels(string regionId) => regionId switch
        {
            "r1" => new[] { ("JR SHINJUKU", 0.14f, 0.90f), ("YASUKUNI-DORI", 0.56f, 0.16f), ("CENTRAL RD", 0.46f, 0.92f), ("GOLDEN GAI", 0.75f, 0.24f), ("MEIJI-DORI", 0.86f, 0.90f) },
            "r2" => new[] { ("JR IKEBUKURO", 0.15f, 0.90f), ("EAST-GATE BLVD", 0.56f, 0.86f), ("GREEN BLVD", 0.60f, 0.32f), ("OTOME RD", 0.78f, 0.54f) },
            "r3" => new[] { ("CENTER-GAI", 0.22f, 0.90f), ("SCRAMBLE", 0.55f, 0.58f), ("MIYASHITA PARK", 0.65f, 0.90f), ("DOGENZAKA", 0.18f, 0.22f), ("CAT ST", 0.84f, 0.92f) },
            "r4" => new[] { ("JR SHINBASHI", 0.50f, 0.92f), ("SOTOBORI-DORI", 0.20f, 0.82f), ("SL SQUARE", 0.24f, 0.34f), ("SHIODOME", 0.82f, 0.86f) },
            "r5" => new[] { ("UENO PARK", 0.22f, 0.90f), ("SHINOBAZU POND", 0.18f, 0.54f), ("AMEYOKO ALLEY", 0.58f, 0.88f), ("KASUGA-DORI", 0.24f, 0.20f) },
            "r6" => new[] { ("HINOKICHO PARK", 0.24f, 0.91f), ("ROPPONGI CROSSING", 0.52f, 0.59f), ("KEYAKIZAKA", 0.26f, 0.14f), ("GAIEN-HIGASHI", 0.62f, 0.92f) },
            "r7" => new[] { ("BENKEIBASHI MOAT", 0.28f, 0.93f), ("AOYAMA-DORI", 0.72f, 0.86f), ("HITOTSUGI-DORI", 0.38f, 0.62f), ("AKASAKA-DORI", 0.68f, 0.14f) },
            "r8" => new[] { ("OMOTESANDO BLVD", 0.30f, 0.88f), ("AOYAMA-DORI", 0.82f, 0.82f), ("KOTTO-DORI", 0.72f, 0.42f), ("AOYAMA GARDEN", 0.82f, 0.12f) },
            "r9" => new[] { ("CHUO-DORI", 0.50f, 0.92f), ("HARUMI-DORI", 0.18f, 0.54f), ("THEATER DIST", 0.84f, 0.60f), ("MIYUKI-DORI", 0.50f, 0.18f) },
            _    => new[] { ("IMPERIAL MOAT", 0.20f, 0.93f), ("HIBIYA PARK", 0.15f, 0.56f), ("JR YURAKUCHO", 0.32f, 0.14f), ("GINZA CHUO-DORI", 0.64f, 0.92f) }
        };

        // =====================================================================
        // SCREEN 1B: HOSTESS LIST — RECRUIT UNRECRUITED GIRLS (48% | 26% | 26%)
        // =====================================================================
        private void DrawHostessRecruit()
        {
            var left   = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Unrecruited", 0.035f, 0.495f, "SCOUT & HIRE (RECRUIT)");
            var middle = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_RecruitBio",  0.503f, 0.720f, "PROFILE & BIO");
            var right  = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_RecruitCard", 0.728f, 0.965f, null);

            var unrecruited = RecruitRosterCatalog.AllRecruits.FindAll(r =>
                r != null &&
                (progression == null || !progression.recruitedHostessIds.Contains(r.id)) &&
                (progression == null || progression.IsDistrictUnlocked(Mathf.Clamp(r.requiredRegionLevel - 1, 0, 9))));

            if (unrecruited.Count == 0)
            {
                bool allDone = progression != null && progression.recruitedHostessIds.Count >= RecruitRosterCatalog.AllRecruits.Count;
                string emptyMsg = allDone
                    ? "All 40 Hostesses Recruited!\nCheck FLOOR LINEUP to assign them."
                    : "All currently unlocked hostesses hired!\nConquer the next Tokyo Region to unlock more recruits.";
                CabaretMenuChrome.MakeTMP(left, emptyMsg, 17, new Color(1f, 0.88f, 0.45f), new Vector2(0.08f, 0.35f), new Vector2(0.92f, 0.65f), TextAlignmentOptions.Center);
                DrawPromptBar(right, new (string, Action)[] { ("Back", () => { state = ScreenState.Hub; Redraw(); }) });
                return;
            }

            recruitCursor = Mathf.Clamp(recruitCursor, 0, unrecruited.Count - 1);

            var svObj = new GameObject("RecruitScroll", typeof(RectTransform));
            svObj.transform.SetParent(left, false);
            var svRt = svObj.GetComponent<RectTransform>();
            svRt.anchorMin = new Vector2(0.04f, 0.05f); svRt.anchorMax = new Vector2(0.96f, 0.88f);
            svRt.offsetMin = Vector2.zero; svRt.offsetMax = Vector2.zero;
            svObj.AddComponent<RectMask2D>();
            var sr = svObj.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.vertical = true; sr.scrollSensitivity = 35f;

            var contentObj = new GameObject("Content", typeof(RectTransform));
            contentObj.transform.SetParent(svObj.transform, false);
            var crt = contentObj.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var glg = contentObj.AddComponent<GridLayoutGroup>();
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            glg.spacing = new Vector2(8f, 8f);
            glg.cellSize = new Vector2(168f, 165f);
            contentObj.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = crt;

            for (int i = 0; i < unrecruited.Count; i++)
            {
                int idx = i;
                var rp = unrecruited[i];
                bool isCursor = (i == recruitCursor);
                int reqIdx = Mathf.Clamp(rp.requiredRegionLevel - 1, 0, 9);
                bool regUnlocked = progression == null || progression.IsDistrictUnlocked(reqIdx);
                string code = rp.tier switch { RecruitTier.Gold => "G", RecruitTier.Silver => "S", _ => "B" };
                Color rCol = regUnlocked ? CabaretMenuChrome.GetRarityColor(code) : new Color(0.42f, 0.38f, 0.44f);

                var tile = new GameObject($"RecruitTile_{rp.id}", typeof(RectTransform));
                tile.transform.SetParent(contentObj.transform, false);
                tile.AddComponent<Image>().color = isCursor ? CabaretMenuChrome.MagentaSel : rCol;

                var inner = new GameObject("Inner", typeof(RectTransform));
                inner.transform.SetParent(tile.transform, false);
                var irt = inner.GetComponent<RectTransform>();
                irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
                float ins = isCursor ? 5f : 3f;
                irt.offsetMin = new Vector2(ins, ins); irt.offsetMax = new Vector2(-ins, -ins);
                inner.AddComponent<Image>().color = new Color(0.14f, 0.03f, 0.08f, 0.96f);

                var port = new GameObject("Portrait", typeof(RectTransform));
                port.transform.SetParent(inner.transform, false);
                var prt = port.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.05f, 0.22f); prt.anchorMax = new Vector2(0.95f, 0.94f);
                prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
                var pImg = port.AddComponent<Image>();
                pImg.preserveAspect = true;
                pImg.sprite = PortraitCache.Get(rp.id, i);
                if (!regUnlocked) pImg.color = new Color(0.40f, 0.38f, 0.44f, 0.85f);

                if (regUnlocked)
                    CabaretMenuChrome.ApplyFrameAndCrest(pImg, code, rCol);
                else
                {
                    CabaretMenuChrome.AddPortraitFrame(inner.transform, Color.Lerp(Color.white, rCol, 0.35f), new Vector2(0.04f, 0.21f), new Vector2(0.96f, 0.95f));
                    CabaretMenuChrome.MakeTMP(inner.transform, $"<b>Lv.{rp.requiredRegionLevel}</b>", 15, rCol, new Vector2(0.04f, 0.78f), new Vector2(0.45f, 0.98f), TextAlignmentOptions.TopLeft);
                }
                string subCost = regUnlocked ? $"<color=#FFD766>¥{rp.hireCost:N0}</color>" : $"<color=#FF7788>LOCKED (Lv.{rp.requiredRegionLevel})</color>";
                var recNameTmp = CabaretMenuChrome.MakeTMP(inner.transform, $"<b>{rp.displayName}</b>\n{subCost}", 14, Color.white, new Vector2(0.04f, 0.01f), new Vector2(0.96f, 0.24f), TextAlignmentOptions.Center);
                recNameTmp.enableAutoSizing = true; recNameTmp.fontSizeMin = 13f; recNameTmp.fontSizeMax = 16f;

                tile.AddComponent<Button>().onClick.AddListener(() => { recruitCursor = idx; Redraw(); });
            }

            var sel = unrecruited[recruitCursor];
            long cash = progression != null ? progression.clubCash : 0;
            int selReqIdx = Mathf.Clamp(sel.requiredRegionLevel - 1, 0, 9);
            bool selRegionUnlocked = progression == null || progression.IsDistrictUnlocked(selReqIdx);
            string reqRegionName = (progression != null && selReqIdx < progression.leagues.Count)
                ? progression.leagues[selReqIdx].leagueTitle
                : $"Tokyo Region Lv.{sel.requiredRegionLevel}";
            bool canAfford = cash >= sel.hireCost;
            bool canRecruit = selRegionUnlocked && canAfford;

            var recBioTmp = CabaretMenuChrome.MakeTMP(middle,
                $"<b>{sel.displayName}</b>\n<color=#FFD766>{sel.tier} Tier · Max Cap {sel.maxStatCap}/100</color>\n\n" +
                $"<b>Backstory:</b>\n{sel.bio}\n\n" +
                $"<b>Outfit:</b>\n{sel.outfitSummary}\n\n" +
                $"<b>Region Unlock:</b> <color={(selRegionUnlocked ? "#66FF99" : "#FF6677")}>{reqRegionName} {(selRegionUnlocked ? "[UNLOCKED]" : "[LOCKED]")}</color>\n" +
                $"<b>Hiring Fee:</b> <color=#FFD766>¥{sel.hireCost:N0}</color>\n" +
                $"<b>Club Cash:</b> <color={(canAfford ? "#66FF99" : "#FF6677")}>¥{cash:N0}</color>",
                16, Color.white, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.87f), TextAlignmentOptions.TopLeft);
            recBioTmp.enableAutoSizing = true; recBioTmp.fontSizeMin = 13f; recBioTmp.fontSizeMax = 17f;

            var previewData = RecruitRosterCatalog.CreateHostessData(sel);
            previewData.hourlyWage = sel.hireCost;
            CabaretMenuChrome.BuildProfileCardContent(right, previewData);

            if (!string.IsNullOrEmpty(comingSoonNotice))
            {
                var popGo = new GameObject("RecruitNoticePopup", typeof(RectTransform));
                popGo.transform.SetParent(middle, false);
                var prt = popGo.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.06f, 0.06f); prt.anchorMax = new Vector2(0.94f, 0.20f);
                prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
                var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
                var pImg = popGo.AddComponent<Image>();
                if (boxSp != null) { pImg.sprite = boxSp; pImg.type = Image.Type.Sliced; pImg.pixelsPerUnitMultiplier = 1f; pImg.color = new Color(0.92f, 0.22f, 0.36f, 0.96f); }
                else pImg.color = new Color(0.45f, 0.08f, 0.16f, 0.95f);
                CabaretMenuChrome.MakeTMP(popGo.transform, $"<b>{comingSoonNotice}</b>", 15, new Color(1f, 0.90f, 0.86f),
                    new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), TextAlignmentOptions.Center);
            }

            DrawPromptBar(right, new (string, Action)[] {
                ($"Recruit (¥{sel.hireCost / 1000}k)", () =>
                {
                    if (!selRegionUnlocked)
                    {
                        comingSoonNotice = $"Locked! Unlock {reqRegionName} first.";
                        Redraw();
                        return;
                    }
                    if (!canAfford)
                    {
                        int more = Mathf.Max(0, Mathf.CeilToInt(sel.hireCost - cash));
                        comingSoonNotice = $"Not enough ¥! Need ¥{more:N0} more";
                        Redraw();
                        return;
                    }
                    if (progression == null || gameManager == null) return;
                    comingSoonNotice = null;
                    progression.clubCash -= sel.hireCost;
                    if (!progression.recruitedHostessIds.Contains(sel.id))
                        progression.recruitedHostessIds.Add(sel.id);
                    if (!gameManager.roster.Exists(h => h != null && h.id == sel.id))
                        gameManager.roster.Add(RecruitRosterCatalog.CreateHostessData(sel));
                    progression.AddNews($"hired_{sel.id}", "CLUB",
                        $"{sel.displayName} Joined the Cast!",
                        $"Assign {sel.displayName} ({sel.tier}) to your Floor Lineup.");
                    progression.SaveGame();
                    Redraw();
                }),
                ("Back", () => { comingSoonNotice = null; state = ScreenState.Hub; Redraw(); })
            });
        }

        // =====================================================================
        // SCREEN 2B-1: DEDICATED BAR & CIGAR RESTOCK MENU (¥)
        // =====================================================================
        private void DrawBarStock()
        {
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            int Diamonds = progression != null ? progression.diamonds : 0;
            int cash = progression != null ? progression.clubCash : 0;

            var left  = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_BarList",   0.035f, 0.683f, "BAR & CIGAR STOCK (¥)");
            var right = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_BarDetail", 0.691f, 0.965f, "STOCK GUIDE & RESTOCK");

            var inv = progression != null ? progression.inventory : null;
            if (inv == null || inv.Count == 0)
            {
                CreateMenuRow(right, "Back", false, 0.03f, 0.12f, () => { state = ScreenState.Hub; Redraw(); }, centerLabel: true);
                return;
            }

            barCursor = Mathf.Clamp(barCursor, 0, inv.Count - 1);
            for (int i = 0; i < inv.Count; i++)
            {
                int idx = i;
                var it = inv[i];
                int col = i % 2;
                int row = i / 2;
                float x0 = 0.025f + col * 0.485f;
                float x1 = x0 + 0.465f;
                float y1 = 0.875f - row * 0.205f;
                float y0 = y1 - 0.185f;

                string tierReq = (it.id == "tequila" || it.id == "champagne" || it.id == "cuban") ? "MegaRich/VIP"
                               : "Wealthy";
                string tag = !it.unlocked ? $"<color=#FF7788>LOCKED · ¥{it.unlockCost:N0}</color>"
                           : it.stock > 0 ? $"<color=#66FF99>STOCK: {it.stock}/99</color> · <color=#FFD766>¥{it.unitCost * 5:N0}/+5</color>"
                           : $"<color=#FF7788>OUT (0/99)</color> · <color=#FFD766>¥{it.unitCost * 5:N0}/+5</color>";

                var cardGo = new GameObject($"BarCard_{it.id}", typeof(RectTransform));
                cardGo.transform.SetParent(left, false);
                var crt = cardGo.GetComponent<RectTransform>();
                crt.anchorMin = new Vector2(x0, y0); crt.anchorMax = new Vector2(x1, y1);
                crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;

                bool isSel = idx == barCursor;
                bool isReady = it.unlocked && it.stock > 0;
                var cImg = cardGo.AddComponent<Image>();
                if (boxSp != null)
                {
                    cImg.sprite = boxSp; cImg.type = Image.Type.Sliced; cImg.pixelsPerUnitMultiplier = 1f;
                    cImg.color = isSel ? new Color(0.92f, 0.22f, 0.56f, 0.95f) : isReady ? new Color(0.18f, 0.72f, 0.44f, 0.92f) : Color.white;
                }
                else cImg.color = isSel ? CabaretMenuChrome.MagentaSel : new Color(0.08f, 0.06f, 0.10f, 0.90f);

                var cBtn = cardGo.AddComponent<Button>();
                cBtn.targetGraphic = cImg;
                cBtn.onClick.AddListener(() => { barCursor = idx; comingSoonNotice = null; Redraw(); });
                cardGo.AddComponent<StudioButtonPolish>();

                var iconGo = new GameObject("Icon", typeof(RectTransform));
                iconGo.transform.SetParent(cardGo.transform, false);
                var irt = iconGo.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0.03f, 0.12f); irt.anchorMax = new Vector2(0.24f, 0.88f);
                irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;
                var iconImg = iconGo.AddComponent<Image>();
                iconImg.preserveAspect = true;
                var barSp = Resources.Load<Sprite>($"UI/Bar/{it.id}");
                if (barSp != null) iconImg.sprite = barSp;
                iconImg.raycastTarget = false;

                var txt = CabaretMenuChrome.MakeTMP(cardGo.transform,
                    $"<b>{it.itemName}</b> <color=#66DDFF>({tierReq})</color>\n{tag}",
                    14, Color.white, new Vector2(0.26f, 0.06f), new Vector2(0.97f, 0.94f), TextAlignmentOptions.MidlineLeft);
                txt.enableAutoSizing = true; txt.fontSizeMin = 13f; txt.fontSizeMax = 16f;
                txt.raycastTarget = false;
            }

            var selIt = inv[barCursor];
            var prevIconGo = new GameObject("SelectedBarIcon", typeof(RectTransform));
            prevIconGo.transform.SetParent(right, false);
            var pirt = prevIconGo.GetComponent<RectTransform>();
            pirt.anchorMin = new Vector2(0.72f, 0.74f); pirt.anchorMax = new Vector2(0.95f, 0.88f);
            pirt.offsetMin = Vector2.zero; pirt.offsetMax = Vector2.zero;
            var pIcon = prevIconGo.AddComponent<Image>();
            pIcon.preserveAspect = true;
            var selSp = Resources.Load<Sprite>($"UI/Bar/{selIt.id}");
            if (selSp != null) pIcon.sprite = selSp;
            pIcon.raycastTarget = false;

            int addQty = Mathf.Min(5, 99 - selIt.stock);
            int restockCost = selIt.unitCost * Mathf.Max(1, addQty);
            string vipReq = selIt.id switch
            {
                "champagne" => "Corporate CEO, Jewelry Magnate & MegaRich",
                "tequila"   => "Mob Underboss, Jewelry Magnate & MegaRich",
                "cuban"     => "Corporate CEO, Cabinet Minister, Mob Underboss & MegaRich",
                "wine"      => "Wealthy & Cabinet Minister",
                "sake"      => "Wealthy & Cabinet Minister",
                "clove"     => "Wealthy guests",
                _           => "Wealthy & VIP guests"
            };
            string stockWarn = (!progression.HasWealthyBarStock() && !progression.HasTopShelfBarStock())
                ? "<color=#FF7788>Warning: No Wealthy/VIP stock! Stock Junmai Sake, Vintage Wine, or Clove Cigars to attract high spenders.</color>"
                : !progression.HasTopShelfBarStock()
                    ? "<color=#FFD766>Guide: Stock Tequila, Champagne, or Cubans for MegaRich & VIPs!</color>"
                    : "<color=#66FF99>Stock Ready: Wealthy, MegaRich & VIPs can spawn!</color>";

            string detailSummary =
                $"<b>CLUB CASH:</b> <color=#FFD766>¥{cash:N0}</color>\n<b>DIAMONDS:</b> <color=#66DDFF>{Diamonds:N0} Diamonds</color>\n\n" +
                $"<b>{selIt.itemName}</b> ({selIt.category})\nStock: <b>{selIt.stock}/99</b>\n" +
                $"<color=#66DDFF>Attracts: {vipReq}</color>\nConsumes 1 per session while in stock (stops spawning those tiers at 0).\n\n{stockWarn}";

            var sumTmp = CabaretMenuChrome.MakeTMP(right, detailSummary, 16, Color.white,
                new Vector2(0.06f, 0.35f), new Vector2(0.94f, 0.88f), TextAlignmentOptions.TopLeft);
            sumTmp.enableAutoSizing = true; sumTmp.fontSizeMin = 13f; sumTmp.fontSizeMax = 17f;

            if (!string.IsNullOrEmpty(comingSoonNotice))
            {
                var popGo = new GameObject("BarNoticePopup", typeof(RectTransform));
                popGo.transform.SetParent(right, false);
                var prt = popGo.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.06f, 0.24f); prt.anchorMax = new Vector2(0.94f, 0.34f);
                prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
                var pImg = popGo.AddComponent<Image>();
                if (boxSp != null) { pImg.sprite = boxSp; pImg.type = Image.Type.Sliced; pImg.pixelsPerUnitMultiplier = 1f; pImg.color = new Color(0.92f, 0.22f, 0.36f, 0.96f); }
                else pImg.color = new Color(0.45f, 0.08f, 0.16f, 0.95f);
                CabaretMenuChrome.MakeTMP(popGo.transform, $"<b>{comingSoonNotice}</b>", 14, new Color(1f, 0.90f, 0.86f),
                    new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), TextAlignmentOptions.Center);
            }

            string actionLabel = !selIt.unlocked ? $"Unlock+5 (¥{selIt.unlockCost / 1000}k)"
                               : selIt.stock >= 99 ? "Max Stock (99)"
                               : $"Restock +{addQty} (¥{restockCost:N0})";
            CreateMenuRow(right, actionLabel, true, 0.135f, 0.225f, () =>
            {
                if (selIt.unlocked && selIt.stock >= 99) return;
                int need = !selIt.unlocked ? selIt.unlockCost : restockCost;
                if (cash < need) { comingSoonNotice = $"Not enough ¥! Need ¥{(need - cash):N0} more"; Redraw(); return; }
                if (!selIt.unlocked) progression.UnlockInventoryItem(selIt.id);
                else progression.RestockInventoryItem(selIt.id, 5);
                comingSoonNotice = null;
                Redraw();
            }, centerLabel: true);

            CreateMenuRow(right, "Back", false, 0.03f, 0.12f, () => { comingSoonNotice = null; state = ScreenState.Hub; Redraw(); }, centerLabel: true);
        }

        // =====================================================================
        // SCREEN 2C: CLUB UPGRADES (Diamonds), CENTERPIECES (¥) & THEMES (Diamonds)
        // =====================================================================
        private void DrawClubDecor()
        {
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            int Diamonds = progression != null ? progression.diamonds : 0;
            int cash = progression != null ? progression.clubCash : 0;

            string hdr = shopTabIdx switch
            {
                0 => "CLUB UPGRADES (DIAMONDS)",
                1 => "FLOOR CENTERPIECES (¥)",
                _ => "CLUB THEMES (DIAMONDS)"
            };
            var left  = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_ShopList",   0.035f, 0.435f, hdr);
            var right = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_ShopDetail", 0.691f, 0.965f, "WALLET & DETAILS");

            string[] tabs = { "UPGRADES (Diamonds)", "CENTERPIECES (¥)", "THEMES (Diamonds)" };
            for (int t = 0; t < tabs.Length; t++)
            {
                int tid = t;
                float x0 = 0.03f + t * 0.32f;
                float x1 = x0 + 0.30f;
                var trt = CreateMenuRow(left, tabs[t], shopTabIdx == tid, 0.81f, 0.885f, () =>
                {
                    shopTabIdx = tid;
                    comingSoonNotice = null;
                    Redraw();
                }, centerLabel: true);
                if (trt != null) { trt.anchorMin = new Vector2(x0, 0.81f); trt.anchorMax = new Vector2(x1, 0.885f); }
            }

            string actionLabel = "Back";
            Action onAction = null;
            string detailSummary = $"<b>CLUB CASH:</b> <color=#FFD766>¥{cash:N0}</color>\n<b>DIAMONDS:</b> <color=#66DDFF>{Diamonds:N0} Diamonds</color>\n\n";

            if (shopTabIdx == 0) // CLUB UPGRADES (¥)
            {
                var ups = progression != null ? progression.clubUpgrades : null;
                if (ups != null && ups.Count > 0)
                {
                    upgradeCursor = Mathf.Clamp(upgradeCursor, 0, ups.Count - 1);
                    for (int i = 0; i < ups.Count; i++)
                    {
                        int idx = i;
                        var u = ups[i];
                        bool isMax = u.level >= u.maxLevel;
                        int nextCost = progression.GetUpgradeCost(u);
                        string costTag = isMax ? "<color=#66FF99>[MAX]</color>" : $"<color=#66DDFF>[Lv.{u.level}/{u.maxLevel} · {nextCost} Diamonds]</color>";
                        float y1 = 0.77f - i * 0.18f;
                        MakeDecorCard(left, boxSp, idx == upgradeCursor, isMax, y1 - 0.155f, y1,
                            $"<b>{u.upgradeName}</b>  {costTag}\n<color=#D8C8D4>{u.description}</color>",
                            () => { upgradeCursor = idx; comingSoonNotice = null; Redraw(); });
                    }
                    var selU = ups[upgradeCursor];
                    ClubDecorManager.ApplyPreview(progression, null, null, selU.id);
                    FindAnyObjectByType<Club3DCameraController>()?.SetMenuPreviewFocus(ClubDecorManager.GetPreviewFocusWorldPos(null, selU.id));
                    bool selMax = selU.level >= selU.maxLevel;
                    int selCost = progression.GetUpgradeCost(selU);
                    string visualDesc = selU.id switch
                    {
                        "decor"    => "Deepens velvet booth upholstery & warms every table lamp",
                        "ambiance" => "Polishes marble floor reflection & adds VIP entrance medallion",
                        "sound"    => "Brightens chandeliers & adds twin Art Deco acoustic towers",
                        _          => "Illuminates Hero Bar & installs VIP Backstage Champagne Bar"
                    };
                    detailSummary += $"<b>{selU.upgradeName}</b>\nLevel: {selU.level} -> {(selMax ? selU.level : selU.level + 1)} / {selU.maxLevel}\nBonus: <color=#66FF99>{selU.description}</color>\n<color=#00E5FF>{visualDesc}</color>\n"
                        + (selMax ? "<color=#66FF99><b>MAXED!</b></color>" : $"Cost: <color=#66DDFF>{selCost} Diamonds</color>");
                    actionLabel = selMax ? "Maxed Out" : $"Upgrade ({selCost} Diamonds)";
                    onAction = () =>
                    {
                        if (selMax || progression == null) return;
                        if (Diamonds < selCost) { comingSoonNotice = $"Not enough Diamonds! Need {selCost - Diamonds} more Diamonds"; Redraw(); return; }
                        progression.UpgradeClubWithDiamonds(selU.id);
                        comingSoonNotice = null;
                        Redraw();
                    };
                }
            }
            else if (shopTabIdx == 1) // FLOOR CENTERPIECES (¥)
            {
                var cps = ClubDecorCatalog.Centerpieces;
                decorCursor = Mathf.Clamp(decorCursor, 0, cps.Length - 1);
                for (int i = 0; i < cps.Length; i++)
                {
                    int idx = i;
                    var cp = cps[i];
                    bool owned = progression != null && progression.ownedCenterpieceIds.Contains(cp.id);
                    bool active = progression != null && progression.activeCenterpieceIds.Contains(cp.id);
                    string tag = active ? "<color=#66FF99>[ACTIVE]</color>" : owned ? "<color=#FFD766>[OFF]</color>" : $"<color=#FFD766>[¥{cp.yenCost:N0}]</color>";
                    float y1 = 0.775f - i * 0.123f;
                    MakeDecorCard(left, boxSp, idx == decorCursor, active, y1 - 0.110f, y1,
                        $"<b>{cp.name}</b>  {tag}  ·  <color=#D8C8D4>{cp.perkLabel}</color>",
                        () => { decorCursor = idx; comingSoonNotice = null; Redraw(); });
                }
                var selCp = cps[decorCursor];
                ClubDecorManager.ApplyPreview(progression, null, selCp.id);
                FindAnyObjectByType<Club3DCameraController>()?.SetMenuPreviewFocus(ClubDecorManager.GetPreviewFocusWorldPos(selCp.id, null));
                bool cpOwned = progression != null && progression.ownedCenterpieceIds.Contains(selCp.id);
                bool cpActive = progression != null && progression.activeCenterpieceIds.Contains(selCp.id);
                detailSummary += $"<b>{selCp.name}</b>\nBonus: <color=#66FF99>{selCp.perkLabel}</color>\nCost: <color=#FFD766>¥{selCp.yenCost:N0}</color>\n<color=#00E5FF>Previewing live on club floor!</color>";
                actionLabel = cpActive ? "Turn Off" : cpOwned ? "Place on Floor" : $"Buy (¥{selCp.yenCost / 1000}k)";
                onAction = () =>
                {
                    if (progression == null) return;
                    if (!cpOwned && cash < selCp.yenCost) { comingSoonNotice = $"Not enough ¥! Need ¥{(selCp.yenCost - cash):N0} more"; Redraw(); return; }
                    progression.BuyOrToggleCenterpiece(selCp.id, selCp.yenCost);
                    ClubDecorManager.ApplyDecor(progression);
                    comingSoonNotice = null;
                    Redraw();
                };
            }
            else // CLUB THEMES (DIAMONDS)
            {
                var themes = ClubDecorCatalog.Themes;
                decorCursor = Mathf.Clamp(decorCursor, 0, themes.Length - 1);
                for (int i = 0; i < themes.Length; i++)
                {
                    int idx = i;
                    var th = themes[i];
                    bool owned = progression != null && progression.ownedThemeIds.Contains(th.id);
                    bool equipped = progression != null && progression.activeThemeId == th.id;
                    string tag = equipped ? "<color=#66FF99>[EQUIPPED]</color>" : owned ? "<color=#FFD766>[OWNED]</color>" : $"<color=#66DDFF>[{th.diamondCost} Diamonds]</color>";
                    float y1 = 0.77f - i * 0.18f;
                    MakeDecorCard(left, boxSp, idx == decorCursor, equipped, y1 - 0.155f, y1,
                        $"<b>{th.name}</b>  {tag}\n<color=#D8C8D4>{th.perkLabel}</color>",
                        () => { decorCursor = idx; comingSoonNotice = null; Redraw(); });
                }
                var selTh = themes[decorCursor];
                ClubDecorManager.ApplyPreview(progression, selTh.id, null);
                FindAnyObjectByType<Club3DCameraController>()?.SetMenuPreviewFocus(null);
                bool thOwned = progression != null && progression.ownedThemeIds.Contains(selTh.id);
                bool thEq = progression != null && progression.activeThemeId == selTh.id;
                detailSummary += $"<b>{selTh.name}</b>\nBonus: <color=#66FF99>{selTh.perkLabel}</color>\nCost: <color=#66DDFF>{selTh.diamondCost} Diamonds</color>\n<color=#00E5FF>Previewing live on club floor!</color>";
                actionLabel = thEq ? "Equipped" : thOwned ? "Equip Theme" : $"Unlock ({selTh.diamondCost} Diamonds)";
                onAction = () =>
                {
                    if (progression == null) return;
                    if (!thOwned && Diamonds < selTh.diamondCost) { comingSoonNotice = $"Not enough Diamonds! Need {selTh.diamondCost - Diamonds} more Diamonds"; Redraw(); return; }
                    progression.BuyOrEquipTheme(selTh.id, selTh.diamondCost);
                    ClubDecorManager.ApplyDecor(progression);
                    comingSoonNotice = null;
                    Redraw();
                };
            }

            var sumTmp = CabaretMenuChrome.MakeTMP(right, detailSummary, 16, Color.white,
                new Vector2(0.06f, 0.35f), new Vector2(0.94f, 0.88f), TextAlignmentOptions.TopLeft);
            sumTmp.enableAutoSizing = true; sumTmp.fontSizeMin = 13f; sumTmp.fontSizeMax = 17f;

            if (!string.IsNullOrEmpty(comingSoonNotice))
            {
                var popGo = new GameObject("DecorNoticePopup", typeof(RectTransform));
                popGo.transform.SetParent(right, false);
                var prt = popGo.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.06f, 0.24f); prt.anchorMax = new Vector2(0.94f, 0.34f);
                prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
                var pImg = popGo.AddComponent<Image>();
                if (boxSp != null) { pImg.sprite = boxSp; pImg.type = Image.Type.Sliced; pImg.pixelsPerUnitMultiplier = 1f; pImg.color = new Color(0.92f, 0.22f, 0.36f, 0.96f); }
                else pImg.color = new Color(0.45f, 0.08f, 0.16f, 0.95f);
                CabaretMenuChrome.MakeTMP(popGo.transform, $"<b>{comingSoonNotice}</b>", 14, new Color(1f, 0.90f, 0.86f),
                    new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), TextAlignmentOptions.Center);
            }

            if (onAction != null)
                CreateMenuRow(right, actionLabel, true, 0.135f, 0.225f, onAction, centerLabel: true);

            CreateMenuRow(right, "Back", false, 0.03f, 0.12f, () => { comingSoonNotice = null; state = ScreenState.Hub; Redraw(); }, centerLabel: true);
        }

        private static void MakeDecorCard(RectTransform parent, Sprite boxSp, bool selected, bool active, float yMin, float yMax, string label, Action onClick)
        {
            var go = new GameObject("DecorCard", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.04f, yMin); rt.anchorMax = new Vector2(0.96f, yMax);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            var img = go.AddComponent<Image>();
            if (boxSp != null)
            {
                img.sprite = boxSp;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
                img.color = selected ? new Color(0.92f, 0.22f, 0.56f, 0.95f)
                          : active   ? new Color(0.18f, 0.72f, 0.44f, 0.92f)
                          : Color.white;
            }
            else
            {
                img.color = selected ? CabaretMenuChrome.MagentaSel : new Color(0.08f, 0.06f, 0.10f, 0.90f);
            }

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            go.AddComponent<StudioButtonPolish>();

            var tmp = CabaretMenuChrome.MakeTMP(go.transform, label, 15, Color.white,
                new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), TextAlignmentOptions.MidlineLeft);
            tmp.enableAutoSizing = true; tmp.fontSizeMin = 13.5f; tmp.fontSizeMax = 16.5f;
            tmp.raycastTarget = false;
        }

        // =====================================================================
        // SCREEN 2A: CAST ON DUTY INSPECTOR (45% | 27% | 28%)
        // =====================================================================
        private void DrawLineupInspect()
        {
            selectedSlotIdx = Mathf.Clamp(selectedSlotIdx, 0, 7);
            var left   = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Cast",    0.035f, 0.480f, "FLOOR LINEUP");
            var middle = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Profile", 0.488f, 0.720f, null);
            var right  = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Status",  0.728f, 0.965f, "CLUB LINEUP STATUS");

            var lineup = GetSlotHostessList();
            Draw2x4CastGrid(left, lineup, selectedSlotIdx, slotIdx =>
            {
                selectedSlotIdx = slotIdx;
                Redraw();
            });

            HostessData sel = selectedSlotIdx >= 0 && selectedSlotIdx < lineup.Count ? lineup[selectedSlotIdx] : null;
            CabaretMenuChrome.BuildProfileCardContent(middle, sel);
            CabaretMenuChrome.BuildOverallStatusContent(right, lineup, progression != null ? progression.diamonds : 0);

            var prompts = new List<(string, Action)>
            {
                (sel != null ? "Swap" : "Assign", () => { state = ScreenState.LineupSwap; Redraw(); })
            };
            if (sel != null)
                prompts.Add(("Remove", () =>
                {
                    slotIds[selectedSlotIdx] = "";
                    CompactSlotsLeft();
                    PushSlotsToGameManager();
                    Redraw();
                }));
            prompts.Add(("Back", () => { state = ScreenState.Hub; Redraw(); }));
            DrawPromptBar(right, prompts.ToArray());
        }

        // =====================================================================
        // SCREEN 2B: 3-COLUMN ROSTER SWAP (48% | 26% | 26%)
        // =====================================================================
        private void DrawLineupSwap()
        {
            var left   = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Roster", 0.035f, 0.495f, "CAST ROSTER");
            var middle = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_Out",    0.503f, 0.730f, null);
            var right  = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_In",     0.738f, 0.965f, null);

            var all = GetSortedAllHostesses();
            if (all.Count > 0) swapRosterCursor = Mathf.Clamp(swapRosterCursor, 0, all.Count - 1);

            // Scrollable 3-column grid
            var svObj = new GameObject("RosterScroll", typeof(RectTransform));
            svObj.transform.SetParent(left, false);
            var svRt = svObj.GetComponent<RectTransform>();
            svRt.anchorMin = new Vector2(0.04f, 0.05f); svRt.anchorMax = new Vector2(0.96f, 0.88f);
            svRt.offsetMin = Vector2.zero; svRt.offsetMax = Vector2.zero;
            svObj.AddComponent<RectMask2D>();
            var sr = svObj.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.vertical = true; sr.scrollSensitivity = 35f;

            var contentObj = new GameObject("Content", typeof(RectTransform));
            contentObj.transform.SetParent(svObj.transform, false);
            var crt = contentObj.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var glg = contentObj.AddComponent<GridLayoutGroup>();
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            glg.spacing = new Vector2(8f, 8f);
            glg.cellSize = new Vector2(168f, 165f);
            var csf = contentObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = crt;

            for (int i = 0; i < all.Count; i++)
            {
                int idx = i;
                var h = all[i];
                int assignedSlot = Array.IndexOf(slotIds, h.id);
                bool isCursor = (i == swapRosterCursor);
                string code = CabaretMenuChrome.GetRarityCode(h);
                Color rCol = CabaretMenuChrome.GetRarityColor(code);

                var tile = new GameObject($"Tile_{h.id}", typeof(RectTransform));
                tile.transform.SetParent(contentObj.transform, false);
                tile.AddComponent<Image>().color = isCursor ? CabaretMenuChrome.MagentaSel : rCol;

                var inner = new GameObject("Inner", typeof(RectTransform));
                inner.transform.SetParent(tile.transform, false);
                var irt = inner.GetComponent<RectTransform>();
                irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
                float ins = isCursor ? 5f : 3f;
                irt.offsetMin = new Vector2(ins, ins); irt.offsetMax = new Vector2(-ins, -ins);
                inner.AddComponent<Image>().color = new Color(0.14f, 0.03f, 0.08f, 0.96f);

                var port = new GameObject("Portrait", typeof(RectTransform));
                port.transform.SetParent(inner.transform, false);
                var prt = port.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.05f, 0.16f); prt.anchorMax = new Vector2(0.95f, 0.94f);
                prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
                var pImg = port.AddComponent<Image>();
                pImg.preserveAspect = true;
                pImg.sprite = PortraitCache.Get(h.id, i);
                pImg.color = assignedSlot >= 0 ? new Color(0.55f, 0.55f, 0.55f, 1f) : Color.white;
                CabaretMenuChrome.ApplyFrameAndCrest(pImg, code, rCol);
                CabaretMenuChrome.MakeTMP(inner.transform, $"<b>{h.displayName}</b>", 15, Color.white, new Vector2(0.04f, 0.01f), new Vector2(0.96f, 0.18f), TextAlignmentOptions.Center);

                if (assignedSlot >= 0)
                {
                    var selBan = new GameObject("SelectedBadge", typeof(RectTransform));
                    selBan.transform.SetParent(inner.transform, false);
                    var sbrt = selBan.GetComponent<RectTransform>();
                    sbrt.anchorMin = new Vector2(0.04f, 0.76f); sbrt.anchorMax = new Vector2(0.96f, 0.96f);
                    sbrt.offsetMin = Vector2.zero; sbrt.offsetMax = Vector2.zero;
                    selBan.AddComponent<Image>().color = new Color(0.75f, 0.56f, 0.14f, 0.92f);
                    CabaretMenuChrome.MakeTMP(selBan.transform, $"<b>[{assignedSlot + 1}] SELECTED</b>", 15, Color.white, Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
                }

                var btn = tile.AddComponent<Button>();
                btn.onClick.AddListener(() => { swapRosterCursor = idx; Redraw(); });
            }

            var lineup = GetSlotHostessList();
            HostessData outH = selectedSlotIdx >= 0 && selectedSlotIdx < lineup.Count ? lineup[selectedSlotIdx] : null;
            HostessData inH  = all.Count > 0 ? all[swapRosterCursor] : null;

            CabaretMenuChrome.BuildProfileCardContent(middle, outH, "OUT · CURRENT", new Color(0.72f, 0.54f, 0.18f, 0.95f));
            CabaretMenuChrome.BuildProfileCardContent(right, inH, "IN · NEW", CabaretMenuChrome.MagentaSel);

            DrawPromptBar(right, new (string, Action)[] {
                ("Assign", () =>
                {
                    if (inH != null)
                    {
                        int oldSlot = Array.IndexOf(slotIds, inH.id);
                        if (oldSlot >= 0 && oldSlot != selectedSlotIdx)
                            slotIds[oldSlot] = slotIds[selectedSlotIdx];
                        slotIds[selectedSlotIdx] = inH.id;
                        PushSlotsToGameManager();
                    }
                    state = ScreenState.LineupInspect;
                    Redraw();
                }),
                ("Back", () => { state = ScreenState.LineupInspect; Redraw(); })
            });
        }

        private void RefreshInCardOnly(RectTransform rightPanel, HostessData inH)
        {
            for (int i = rightPanel.childCount - 1; i >= 0; i--)
                Destroy(rightPanel.GetChild(i).gameObject);
            CabaretMenuChrome.BuildProfileCardContent(rightPanel, inH, "IN · NEW", CabaretMenuChrome.MagentaSel);
            DrawPromptBar(rightPanel, new (string, Action)[] {
                ("Assign", () =>
                {
                    if (inH != null)
                    {
                        int oldSlot = Array.IndexOf(slotIds, inH.id);
                        if (oldSlot >= 0 && oldSlot != selectedSlotIdx)
                            slotIds[oldSlot] = slotIds[selectedSlotIdx];
                        slotIds[selectedSlotIdx] = inH.id;
                        PushSlotsToGameManager();
                    }
                    state = ScreenState.LineupInspect;
                    Redraw();
                }),
                ("Back", () => { state = ScreenState.LineupInspect; Redraw(); })
            });
            CabaretUITheme.ApplyToHierarchy(rightPanel);
        }

        // =====================================================================
        // SHARED WIDGETS (2x4 Grid, Menu Row, Prompt Bar)
        // =====================================================================
        private static void Draw2x4CastGrid(RectTransform parent, List<HostessData> slots8, int selectedIdx, Action<int> onSlotClick, float yMin = 0.05f, float gridWidth = 780f, bool showStylingBadges = false, Action<int> onSlotHover = null, Action onSlotHoverExit = null)
        {
            var grid = new GameObject("CastGrid2x4", typeof(RectTransform));
            grid.transform.SetParent(parent, false);
            var grt = grid.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(0.03f, yMin); grt.anchorMax = new Vector2(0.97f, 0.88f);
            grt.offsetMin = Vector2.zero; grt.offsetMax = Vector2.zero;

            var glg = grid.AddComponent<GridLayoutGroup>();
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 4;
            glg.spacing = new Vector2(8f, 8f);
            float w = gridWidth;
            float h = yMin > 0.1f ? 515f : 640f;
            glg.cellSize = new Vector2((w - 24f) / 4f, (h - 8f) / 2f);

            for (int i = 0; i < 8; i++)
            {
                int slotIdx = i;
                HostessData hd = i < slots8.Count ? slots8[i] : null;
                bool isSel = (i == selectedIdx);
                string code = CabaretMenuChrome.GetRarityCode(hd);
                Color rCol = hd != null ? CabaretMenuChrome.GetRarityColor(code) : new Color(0.45f, 0.28f, 0.36f, 0.65f);

                var card = new GameObject($"Slot_{i + 1}", typeof(RectTransform));
                card.transform.SetParent(grid.transform, false);
                card.AddComponent<Image>().color = isSel ? Color.white : rCol;

                var inner = new GameObject("Inner", typeof(RectTransform));
                inner.transform.SetParent(card.transform, false);
                var irt = inner.GetComponent<RectTransform>();
                irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
                float ins = isSel ? 5f : 3f;
                irt.offsetMin = new Vector2(ins, ins); irt.offsetMax = new Vector2(-ins, -ins);
                inner.AddComponent<Image>().color = new Color(0.14f, 0.03f, 0.08f, 0.96f);

                // Top header: [1] Name
                CabaretMenuChrome.MakeTMP(inner.transform, $"<b>{i + 1}  {(hd != null ? hd.displayName : "EMPTY")}</b>", 17, Color.white, new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.98f), TextAlignmentOptions.MidlineLeft);

                if (hd != null)
                {
                    var port = new GameObject("Portrait", typeof(RectTransform));
                    port.transform.SetParent(inner.transform, false);
                    var prt = port.GetComponent<RectTransform>();
                    prt.anchorMin = new Vector2(0.06f, 0.18f); prt.anchorMax = new Vector2(0.94f, 0.81f);
                    prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
                    var pImg = port.AddComponent<Image>();
                    pImg.preserveAspect = true;
                    pImg.sprite = PortraitCache.Get(hd.id, i);
                    CabaretMenuChrome.ApplyFrameAndCrest(pImg, code, rCol);
                    if (showStylingBadges)
                    {
                        int eqCount = (!string.IsNullOrEmpty(hd.equippedDressId) ? 1 : 0)
                                    + (!string.IsNullOrEmpty(hd.equippedJewelryId) ? 1 : 0)
                                    + (!string.IsNullOrEmpty(hd.equippedPerfumeId) ? 1 : 0);
                        string badgeCol = eqCount == 3 ? "#66FF99" : eqCount > 0 ? "#FFD766" : "#B2A8B8";
                        CabaretMenuChrome.MakeTMP(inner.transform, $"<color={badgeCol}><b>{eqCount}/3</b></color>", 14, Color.white,
                            new Vector2(0.55f, 0.65f), new Vector2(0.94f, 0.81f), TextAlignmentOptions.TopRight);
                    }
                    var (smCol, smSym) = CabaretMenuChrome.GetSmiley(hd);
                    CabaretMenuChrome.MakeTMP(inner.transform, $"<color=#{ColorUtility.ToHtmlStringRGB(smCol)}><b>{smSym}</b></color>", 15, Color.white, new Vector2(0.06f, 0.02f), new Vector2(0.45f, 0.18f), TextAlignmentOptions.MidlineLeft);
                    CabaretMenuChrome.MakeTMP(inner.transform, $"Lv. <size=20><b>{hd.level}</b></size>", 15, Color.white, new Vector2(0.45f, 0.02f), new Vector2(0.94f, 0.18f), TextAlignmentOptions.MidlineRight);
                }
                else
                {
                    CabaretMenuChrome.MakeTMP(inner.transform, "[ EMPTY ]", 16, new Color(0.68f, 0.55f, 0.64f), new Vector2(0.06f, 0.20f), new Vector2(0.94f, 0.78f), TextAlignmentOptions.Center);
                }

                var btn = card.AddComponent<Button>();
                btn.onClick.AddListener(() => onSlotClick?.Invoke(slotIdx));

                if (onSlotHover != null || onSlotHoverExit != null)
                {
                    var trig = card.AddComponent<EventTrigger>();
                    if (onSlotHover != null)
                    {
                        var ent = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                        ent.callback.AddListener(_ => onSlotHover.Invoke(slotIdx));
                        trig.triggers.Add(ent);
                    }
                    if (onSlotHoverExit != null)
                    {
                        var ex = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                        ex.callback.AddListener(_ => onSlotHoverExit.Invoke());
                        trig.triggers.Add(ex);
                    }
                }
            }
        }

        private static RectTransform CreateMenuRow(RectTransform parent, string label, bool selected, float yMin, float yMax, Action onClick, bool centerLabel = false)
        {
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            var row = new GameObject($"Row_{label}", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var rrt = row.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.04f, yMin); rrt.anchorMax = new Vector2(0.96f, yMax);
            rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
            var img = row.AddComponent<Image>();
            if (boxSp != null)
            {
                img.sprite = boxSp;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
                img.color = selected ? new Color(0.92f, 0.22f, 0.56f, 0.92f) : Color.white;
            }
            else
            {
                img.color = selected ? CabaretMenuChrome.MagentaSel : new Color(0.06f, 0.05f, 0.08f, 0.88f);
            }

            var btn = row.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor      = img.color;
            cb.highlightedColor = new Color(0.92f, 0.22f, 0.56f, 1f);
            cb.pressedColor     = new Color(0.72f, 0.12f, 0.42f, 1f);
            cb.selectedColor    = new Color(0.92f, 0.22f, 0.56f, 1f);
            btn.colors = cb;
            btn.onClick.AddListener(() => onClick?.Invoke());
            row.AddComponent<StudioButtonPolish>();

            string display = (!centerLabel && selected) ? $">  {label}" : label;
            var align = centerLabel ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            var pad = centerLabel ? Vector4.zero : new Vector4(10f, 1f, 6f, 1f);
            var txt = CabaretMenuChrome.MakeTMP(row.transform, display, 20, new Color(0.98f, 0.96f, 0.93f, 1f),
                centerLabel ? new Vector2(0.02f, 0.04f) : new Vector2(0.04f, 0.04f),
                centerLabel ? new Vector2(0.98f, 0.96f) : new Vector2(0.96f, 0.96f), align, pad);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 12f;
            txt.fontSizeMax = 21f;
            txt.raycastTarget = false;
            return rrt;
        }

        private static void DrawPromptBar(RectTransform parent, (string label, Action act)[] prompts)
        {
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            var bar = new GameObject("PromptBar", typeof(RectTransform));
            bar.transform.SetParent(parent, false);
            var brt = bar.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.03f, 0.015f); brt.anchorMax = new Vector2(0.97f, 0.080f);
            brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
            bar.AddComponent<Image>().color = new Color(0.05f, 0.04f, 0.06f, 0.65f);
            var hlg = bar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.padding = new RectOffset(4, 4, 3, 3);
            hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = true;

            foreach (var (lbl, cb) in prompts)
            {
                var btnObj = new GameObject($"Btn_{lbl}", typeof(RectTransform));
                btnObj.transform.SetParent(bar.transform, false);
                var bImg = btnObj.AddComponent<Image>();
                if (boxSp != null) { bImg.sprite = boxSp; bImg.type = Image.Type.Sliced; bImg.pixelsPerUnitMultiplier = 1f; bImg.color = Color.white; }
                else bImg.color = new Color(0.06f, 0.05f, 0.08f, 0.90f);
                var txt = CabaretMenuChrome.MakeTMP(btnObj.transform, lbl, 16, new Color(0.98f, 0.96f, 0.93f, 1f), Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
                txt.enableAutoSizing = true;
                txt.fontSizeMin = 13f;
                txt.fontSizeMax = 17f;
                txt.raycastTarget = false;
                var act = cb;
                var btn = btnObj.AddComponent<Button>();
                btn.targetGraphic = bImg;
                btn.onClick.AddListener(() => act?.Invoke());
                btnObj.AddComponent<StudioButtonPolish>();
            }
        }
    }
}
