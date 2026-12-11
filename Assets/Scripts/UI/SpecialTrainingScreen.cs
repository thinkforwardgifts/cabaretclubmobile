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
        private void DrawSpecialTraining()
        {
            var left  = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_TrainingList", 0.035f, 0.715f, "SPECIAL TRAINING — HEADLINER DATES");
            var right = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_TrainingInfo", 0.723f, 0.965f, "DATE DETAILS");
            var boxSp = Resources.Load<Sprite>("UI/Studio_SelectedRow");

            var headliners = gameManager != null && gameManager.roster != null
                ? gameManager.roster.FindAll(h => h != null && h.IsHeadliner)
                : new List<HostessData>();

            if (headliners.Count == 0)
            {
                CabaretMenuChrome.MakeTMP(left, "No Headliners unlocked yet. Recruit Headliners in Tokyo Regions or Scout & Hire!", 18, Color.white,
                    new Vector2(0.06f, 0.4f), new Vector2(0.94f, 0.6f), TextAlignmentOptions.Center);
                CreateMenuRow(right, "Back", false, 0.03f, 0.12f, () => { state = ScreenState.Hub; Redraw(); }, centerLabel: true);
                return;
            }

            var slots8 = new List<HostessData>(8);
            for (int i = 0; i < 8; i++)
                slots8.Add(i < headliners.Count ? headliners[i] : null);

            trainingCursor = Mathf.Clamp(trainingCursor, 0, headliners.Count - 1);
            CabaretMenuChrome.MakeTMP(left, "<color=#FFD766>Select a Headliner (8-Pack) to view her 3 Special Training Dates</color>", 14, Color.white,
                new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.90f), TextAlignmentOptions.Center);

            Draw2x4CastGrid(left, slots8, trainingCursor, slotIdx =>
            {
                if (slotIdx < 0 || slotIdx >= headliners.Count) return;
                trainingCursor = slotIdx;
                comingSoonNotice = null;
                Redraw();
            }, yMin: 0.13f, gridWidth: 1120f, showStylingBadges: false);

            var sel = headliners[trainingCursor];
            int selDone = CabaretFullUIManager.GetDatesCompleted(sel.id);
            int selReqLv = CabaretFullUIManager.GetRequiredLevelForDateSlot(selDone);
            bool selReady = selDone < 3 && sel.level >= selReqLv;

            string selDatePill = selDone >= 3
                ? $"<b>{sel.displayName}</b>  •  <color=#88CCFF>Dates: 3/3 (All Complete)</color>"
                : selReady
                    ? $"<b>{sel.displayName}</b>  •  <color=#66FF99>Date {selDone + 1} of 3 Ready!</color>  (Completed: {selDone}/3)"
                    : $"<b>{sel.displayName}</b>  •  <color=#FFD766>Date {selDone + 1} of 3 (Unlocks Lv.{selReqLv})</color>  (Completed: {selDone}/3)";
            CabaretMenuChrome.MakeTMP(left, selDatePill, 15, Color.white,
                new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.11f), TextAlignmentOptions.Center);

            var activeReg = progression != null ? progression.GetSelectedDistrictLeague() : null;
            int regLevel = (progression != null && progression.leagues != null && activeReg != null)
                ? Mathf.Max(1, progression.leagues.IndexOf(activeReg) + 1)
                : 1;
            int selCost = selDone < 3 ? CabaretFullUIManager.GetDateCost(sel, selDone, regLevel) : 0;
            int cash = progression != null ? progression.clubCash : 0;
            bool canAfford = cash >= selCost;
            string statusLine = selDone >= 3
                ? "<color=#88CCFF>All 3 Special Training dates completed!</color>"
                : selReady
                    ? (canAfford
                        ? $"<color=#66FF99>Date {selDone + 1} of 3 Ready!</color> Costs <color=#FFD766>¥{selCost:N0}</color> up front (3 choices)."
                        : $"<color=#FFD766>Need ¥{selCost:N0} for Date {selDone + 1} of 3</color> <color=#FF7788>(Need ¥{(selCost - cash):N0} more)</color>.")
                    : $"<color=#FFD766>Reach Lv.{selReqLv} with {sel.displayName} to unlock Date {selDone + 1} of 3</color> (Cost: ¥{selCost:N0}).";

            string d1 = selDone >= 1 ? "<color=#66FF99>Date 1 ✓</color>" : "<color=#FFD766>Date 1 (Lv.1)</color>";
            string d2 = selDone >= 2 ? "<color=#66FF99>Date 2 ✓</color>" : "Date 2 (Lv.10)";
            string d3 = selDone >= 3 ? "<color=#66FF99>Date 3 ✓</color>" : "Date 3 (Lv.15)";

            string detail =
                $"<b>{sel.displayName}</b> (Lv.{sel.level})\n" +
                $"<b>Club Cash:</b> <color=#FFD766>¥{cash:N0}</color>\n" +
                $"<b>Date Progress:</b> <color=#FFD766>{selDone}/3</color>\n" +
                $"{d1} · {d2} · {d3}\n\n" +
                $"<b>Ability Skills:</b>\n" +
                $"• Banter: {sel.stats.talk}   • Energy: {sel.stats.party}\n" +
                $"• Romance: {sel.stats.love}   • Service: {sel.stats.skill}\n\n" +
                statusLine;

            var sumTmp = CabaretMenuChrome.MakeTMP(right, detail, 15, Color.white,
                new Vector2(0.06f, 0.25f), new Vector2(0.94f, 0.88f), TextAlignmentOptions.TopLeft);
            sumTmp.enableAutoSizing = true; sumTmp.fontSizeMin = 13f; sumTmp.fontSizeMax = 16f;

            if (!string.IsNullOrEmpty(comingSoonNotice))
            {
                BuildNoticeBanner(right, "TrainingNoticePopup", new Vector2(0.06f, 0.23f), new Vector2(0.94f, 0.32f), boxSp, comingSoonNotice, 14);
            }

            if (selReady)
            {
                CreateMenuRow(right, $"Start Date {selDone + 1} (¥{selCost:N0})", true, 0.135f, 0.225f, () =>
                {
                    if (progression != null && progression.clubCash < selCost)
                    {
                        comingSoonNotice = $"You need ¥{selCost:N0} to start Date {selDone + 1}! (Need ¥{(selCost - progression.clubCash):N0} more)";
                        Redraw();
                        return;
                    }
                    if (progression != null && selCost > 0)
                    {
                        progression.clubCash -= selCost;
                        progression.SaveGame();
                    }
                    comingSoonNotice = null;
                    var ui = fullUI != null ? fullUI : ClubSceneServices.Get<CabaretFullUIManager>(true);
                    HideAll();
                    ui?.OpenTrainingDateFor(sel);
                }, centerLabel: true);
            }
            else if (selDone >= 1)
            {
                const int replayDiaCost = 15;
                CreateMenuRow(right, $"Replay Date {selDone} ({replayDiaCost} ◆)", false, 0.135f, 0.225f, () =>
                {
                    if (progression == null || progression.diamonds < replayDiaCost)
                    {
                        OpenStore(ScreenState.SpecialTraining);
                        return;
                    }
                    progression.diamonds -= replayDiaCost;
                    progression.SaveGame();
                    comingSoonNotice = null;
                    var ui = fullUI != null ? fullUI : ClubSceneServices.Get<CabaretFullUIManager>(true);
                    HideAll();
                    ui?.OpenTrainingDateFor(sel, selDone - 1);
                }, centerLabel: true);
            }
            CreateMenuRow(right, "Back", false, 0.03f, 0.12f, () => { state = ScreenState.Hub; Redraw(); }, centerLabel: true);
        }

    }
}
