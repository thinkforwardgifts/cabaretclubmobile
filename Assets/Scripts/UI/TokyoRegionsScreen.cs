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
                var gimmick = MidGameHooksCatalog.GetRivalGimmick(cur.id);
                if (gimmick != null)
                    lb.AppendLine($"\n<b><color=#FF7799>RIVAL INTEL ({cur.bossName}): {gimmick.gimmickName}</color></b>\n{gimmick.shortDesc}  ·  <color=#66FF99>Counter: {cur.specialty.GetDisplayName()}</color>");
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
                BuildNoticeBanner(detailPanel, "PartnerNoticePopup", new Vector2(0.06f, 0.11f), new Vector2(0.94f, 0.24f),
                    Resources.Load<Sprite>("UI/Studio_HairlineBox"), comingSoonNotice, 15);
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

    }
}
