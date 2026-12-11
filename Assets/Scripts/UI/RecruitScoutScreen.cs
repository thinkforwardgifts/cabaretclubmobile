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
                BuildNoticeBanner(middle, "RecruitNoticePopup", new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.20f),
                    Resources.Load<Sprite>("UI/Studio_HairlineBox"), comingSoonNotice, 15);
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

    }
}
