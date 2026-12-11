using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;

namespace CabaretClub.UI
{
    /// <summary>
    /// Builds and binds the 2-page Classic Cabaret End-of-Shift menu inside ShiftSummaryModal:
    /// Page 0: Sales Results Ledger (Guests, Cover Charge, Food/Drink Sales, Girl/Guest Gifts, Staff Costs, Rent, F&amp;B Cost, Net Profit + optional Rival comparison).
    /// Page 1: Stable Upgrades &amp; Cast Ranking (Left ranked hostess rows with LV UP tags, Right selected hostess XP/stat upgrade profile).
    /// Plain helper class (not a MonoBehaviour) attached dynamically to CabaretFullUIManager.summaryModalRoot.
    /// </summary>
    public sealed class EndShiftLedgerView
    {
        private readonly GameObject modalRoot;
        private readonly Button doubleCashBtn;
        private readonly Button primaryNavBtn;

        private GameObject rootContainer;
        private GameObject pageLedger;
        private GameObject pageStable;

        private Button doubleBtnLabelHost;
        private TMP_Text doubleBtnText;
        private TMP_Text primaryNavText;
        private Button secondaryBackBtn;
        private TMP_Text bonusToastText;

        private RectTransform clubCardRt;
        private GameObject rivalCardGo;
        private TMP_Text rivalClubHeaderText;
        private TMP_Text rivalTargetValText;
        private TMP_Text rivalBonusValText;
        private TMP_Text rivalStampText;
        private Image rivalStampBg;
        private Button rivalAdDiamondBtn;
        private TMP_Text rivalAdDiamondBtnText;
        private bool rivalAdDiamondsClaimed = false;

        private TMP_Text guestsValText;
        private TMP_Text coverValText;
        private TMP_Text salesValText;
        private TMP_Text girlGiftValText;
        private TMP_Text guestGiftValText;
        private TMP_Text staffValText;
        private TMP_Text rentValText;
        private TMP_Text foodBevCostValText;
        private TMP_Text profitValText;
        private TMP_Text footerSummaryText;

        private readonly List<GameObject> castRowObjects = new List<GameObject>();
        private RectTransform castListContent;
        private TMP_Text profTierBadge;
        private Image profPortraitImg;
        private TMP_Text profNameText;
        private TMP_Text profLvText;
        private TMP_Text profSalesText;
        private TMP_Text profXpText;
        private Image profXpFill;
        private Coroutine animRoutine;
        private readonly List<(Image fill, TMP_Text valText)> profStatBars = new List<(Image, TMP_Text)>();
        private readonly List<TMP_Text> profLookRanks = new List<TMP_Text>();

        private ClubGameManager cachedGm;
        private ClubProgressionManager cachedProg;
        private int currentPage = 0;
        private int selectedHostessIdx = 0;
        private Action onCloseRequested;

        public EndShiftLedgerView(GameObject summaryModalRoot, Button doubleAdBtn, Button closeBtn, Action closeCallback)
        {
            modalRoot = summaryModalRoot;
            doubleCashBtn = doubleAdBtn;
            primaryNavBtn = closeBtn;
            onCloseRequested = closeCallback;
            BuildLayout();
        }

        public void Show(ClubGameManager gm, ClubProgressionManager prog, int bonusDoubledAmount)
        {
            cachedGm = gm;
            cachedProg = prog;
            currentPage = 0;
            selectedHostessIdx = 0;
            rivalAdDiamondsClaimed = false;

            if (modalRoot != null)
            {
                var rt = modalRoot.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.09f, 0.06f);
                    rt.anchorMax = new Vector2(0.91f, 0.94f);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                }
            }

            BindLedger(bonusDoubledAmount);
            BindStableRanking();
            SwitchPage(0);
        }

        public void ShowDoubleBonusClaimed(int bonusCash)
        {
            if (bonusToastText != null)
            {
                bonusToastText.gameObject.SetActive(true);
                bonusToastText.text = $"<color=#66FFAA>+¥{bonusCash:N0} 2x Cash Bonus Claimed!</color>";
            }
            if (footerSummaryText != null && cachedGm != null && cachedProg != null)
            {
                int fanGain = cachedGm.lastShiftFansAfter - cachedGm.lastShiftFansBefore;
                footerSummaryText.text =
                    $"Fans: <b>{cachedProg.totalFans:N0}</b> (+{Mathf.Max(0, fanGain):N0})   ·   " +
                    $"Total Cash: <b><color=#FFE278>¥{cachedProg.clubCash:N0}</color></b>   ·   " +
                    $"Record: <b>¥{cachedProg.bestShiftRecord:N0}</b>";
            }
        }

        private void BuildLayout()
        {
            if (modalRoot == null) return;
            if (modalRoot.GetComponent<PanelSpringReveal>() == null)
                modalRoot.AddComponent<PanelSpringReveal>();

            // Hide legacy default placeholder children (keep DoubleAdBtn & CloseSummary active and restyled)
            for (int i = 0; i < modalRoot.transform.childCount; i++)
            {
                var child = modalRoot.transform.GetChild(i).gameObject;
                if (doubleCashBtn != null && child == doubleCashBtn.gameObject) continue;
                if (primaryNavBtn != null && child == primaryNavBtn.gameObject) continue;
                child.SetActive(false);
            }

            var bgImg = modalRoot.GetComponent<Image>();
            if (bgImg != null)
            {
                var frameSp = Resources.Load<Sprite>("UI/Card_Velvet");
                if (frameSp != null) bgImg.sprite = frameSp;
                bgImg.color = new Color(0.11f, 0.03f, 0.09f, 0.96f);
            }

            rootContainer = MakeRect("EndShiftLedgerRoot", modalRoot.transform, Vector2.zero, Vector2.one);

            // Top Banner Header
            var topBar = MakeImage("TopBanner", rootContainer.transform, new Vector2(0.03f, 0.90f), new Vector2(0.97f, 0.97f),
                new Color(0.46f, 0.07f, 0.25f, 0.95f), "UI/Studio_HairlineBox");
            var topTitle = MakeText(topBar.transform, "HeaderLabel", "BUSINESS RESULTS", 24,
                new Color(1f, 0.90f, 0.45f), new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), TextAlignmentOptions.Center, FontStyles.Bold);

            // =========================================================================
            // PAGE 0: SALES RESULTS LEDGER (+ OPTIONAL RIVAL CARD FOR BOSS BATTLES)
            // =========================================================================
            pageLedger = MakeRect("Page_Ledger", rootContainer.transform, new Vector2(0.03f, 0.14f), new Vector2(0.97f, 0.885f));

            var clubCard = MakeImage("ClubLedgerCard", pageLedger.transform, new Vector2(0.20f, 0.11f), new Vector2(0.80f, 0.98f),
                new Color(0.24f, 0.04f, 0.17f, 0.97f), "UI/Studio_HairlineBox");
            clubCardRt = clubCard.GetComponent<RectTransform>();

            var clubPill = MakeImage("ClubPill", clubCard.transform, new Vector2(0.05f, 0.875f), new Vector2(0.95f, 0.965f),
                new Color(0.56f, 0.08f, 0.30f, 0.98f), "UI/Studio_SelectedRow");
            MakeText(clubPill.transform, "ClubName", "King of Cabaret", 22, Color.white,
                Vector2.zero, Vector2.one, TextAlignmentOptions.Center, FontStyles.Bold);

            // 8 Clean Tabular Financial Rows matching Classic Cabaret + itemized deduction clarity
            guestsValText       = BuildLedgerRow(clubCard.transform, 0, "Guests",               false, out _);
            coverValText        = BuildLedgerRow(clubCard.transform, 1, "Cover Charge",         false, out _);
            salesValText        = BuildLedgerRow(clubCard.transform, 2, "Food / Drink Sales",   false, out _);
            girlGiftValText     = BuildLedgerRow(clubCard.transform, 3, "Girls' Gifts",         true,  out _);
            guestGiftValText    = BuildLedgerRow(clubCard.transform, 4, "Guest Gifts",          true,  out _);
            staffValText        = BuildLedgerRow(clubCard.transform, 5, "Staff Costs",          true,  out _);
            rentValText         = BuildLedgerRow(clubCard.transform, 6, "Club Rent",            true,  out _);
            foodBevCostValText  = BuildLedgerRow(clubCard.transform, 7, "Food & Beverage Cost", true,  out _);

            var ruleGo = MakeImage("ProfitGoldRule", clubCard.transform, new Vector2(0.05f, 0.178f), new Vector2(0.95f, 0.192f),
                new Color(0.96f, 0.80f, 0.28f, 1f), "UI/Studio_GoldRule");
            ruleGo.GetComponent<Image>().type = Image.Type.Simple;

            MakeText(clubCard.transform, "ProfitLabel", "Profit", 26, new Color(1f, 0.92f, 0.54f),
                new Vector2(0.06f, 0.04f), new Vector2(0.45f, 0.165f), TextAlignmentOptions.Left, FontStyles.Bold);
            profitValText = MakeText(clubCard.transform, "ProfitVal", "¥0", 29, new Color(1f, 0.90f, 0.38f),
                new Vector2(0.42f, 0.04f), new Vector2(0.94f, 0.165f), TextAlignmentOptions.Right, FontStyles.Bold);

            // Rival Comparison Card (hidden during normal shifts; active ONLY during League/Boss Battles)
            var rivalCard = MakeImage("RivalLedgerCard", pageLedger.transform, new Vector2(0.515f, 0.11f), new Vector2(0.97f, 0.98f),
                new Color(0.08f, 0.10f, 0.26f, 0.97f), "UI/Studio_HairlineBox");
            rivalCardGo = rivalCard;
            var rivalPill = MakeImage("RivalPill", rivalCard.transform, new Vector2(0.05f, 0.875f), new Vector2(0.95f, 0.965f),
                new Color(0.16f, 0.22f, 0.48f, 0.98f), "UI/Studio_HairlineBox");
            rivalClubHeaderText = MakeText(rivalPill.transform, "RivalName", "Rival Club", 22, Color.white,
                Vector2.zero, Vector2.one, TextAlignmentOptions.Center, FontStyles.Bold);
            MakeText(rivalCard.transform, "TargetLbl", "Rival Shift Target", 19, new Color(0.76f, 0.82f, 0.95f),
                new Vector2(0.08f, 0.62f), new Vector2(0.92f, 0.72f), TextAlignmentOptions.Center, FontStyles.Normal);
            rivalTargetValText = MakeText(rivalCard.transform, "TargetVal", "¥0", 30, new Color(0.86f, 0.92f, 1f),
                new Vector2(0.08f, 0.48f), new Vector2(0.92f, 0.62f), TextAlignmentOptions.Center, FontStyles.Bold);
            rivalBonusValText = MakeText(rivalCard.transform, "BonusVal", "", 18, new Color(1f, 0.86f, 0.40f),
                new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.46f), TextAlignmentOptions.Center, FontStyles.Normal);

            rivalStampBg = MakeImage("RivalStamp", rivalCard.transform, new Vector2(0.14f, 0.04f), new Vector2(0.86f, 0.17f),
                new Color(0.18f, 0.56f, 0.30f, 0.92f), "UI/Studio_SelectedRow").GetComponent<Image>();
            rivalStampText = MakeText(rivalStampBg.transform, "StampTxt", "VICTORY", 24, new Color(1f, 0.94f, 0.55f),
                Vector2.zero, Vector2.one, TextAlignmentOptions.Center, FontStyles.Bold);

            var adDiaObj = MakeImage("RivalAdDiamondBtn", rivalCard.transform, new Vector2(0.14f, 0.19f), new Vector2(0.86f, 0.31f),
                new Color(0.10f, 0.38f, 0.56f, 0.96f), "UI/Studio_SelectedRow");
            rivalAdDiamondBtn = adDiaObj.AddComponent<Button>();
            var adDiaOutline = adDiaObj.AddComponent<Outline>();
            adDiaOutline.effectColor = new Color(0.45f, 0.90f, 1.00f, 0.85f);
            rivalAdDiamondBtnText = MakeText(adDiaObj.transform, "Lbl", "▶ WATCH AD: CLAIM +25 ◆", 18, new Color(0.85f, 0.97f, 1f),
                Vector2.zero, Vector2.one, TextAlignmentOptions.Center, FontStyles.Bold);
            rivalAdDiamondBtn.onClick.AddListener(OnRivalWatchAdDiamondsClicked);
            adDiaObj.SetActive(false);

            rivalCardGo.SetActive(false);

            footerSummaryText = MakeText(pageLedger.transform, "FooterSummary", "", 18, new Color(0.96f, 0.92f, 0.86f),
                new Vector2(0.02f, 0.00f), new Vector2(0.98f, 0.095f), TextAlignmentOptions.Center, FontStyles.Normal);

            bonusToastText = MakeText(pageLedger.transform, "BonusToast", "", 19, new Color(0.45f, 1f, 0.68f),
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.14f), TextAlignmentOptions.Center, FontStyles.Bold);
            bonusToastText.gameObject.SetActive(false);

            // =========================================================================
            // PAGE 1: STABLE UPGRADES & HOSTESS LEVEL-UP RANKING
            // =========================================================================
            pageStable = MakeRect("Page_Stable", rootContainer.transform, new Vector2(0.03f, 0.14f), new Vector2(0.97f, 0.885f));

            // Left: Cast Sales & Level-Up Ranking List (Ginza Art-Deco velvet + champagne-gold frame)
            var velvetSp = CabaretMenuChrome.LoadMakeoverSprite("Makeover_VelvetArgyle");
            var castPanel = MakeImage("CastRankingCard", pageStable.transform, new Vector2(0.00f, 0.02f), new Vector2(0.485f, 0.98f),
                Color.white, null);
            var castPanelImg = castPanel.GetComponent<Image>();
            if (velvetSp != null) { castPanelImg.sprite = velvetSp; castPanelImg.color = new Color(1f, 1f, 1f, 0.97f); }
            else castPanelImg.color = new Color(0.24f, 0.04f, 0.17f, 0.97f);
            CabaretMenuChrome.AddMakeoverGoldFrameOverlay(castPanel.GetComponent<RectTransform>());
            var castPill = MakeImage("CastPill", castPanel.transform, new Vector2(0.05f, 0.885f), new Vector2(0.95f, 0.965f),
                new Color(0.56f, 0.08f, 0.30f, 0.98f), "UI/Studio_SelectedRow");
            MakeText(castPill.transform, "CastTitle", "Cast Results & Level-Up", 20, Color.white,
                Vector2.zero, Vector2.one, TextAlignmentOptions.Center, FontStyles.Bold);
            castListContent = MakeRect("CastListArea", castPanel.transform, new Vector2(0.035f, 0.03f), new Vector2(0.965f, 0.865f)).GetComponent<RectTransform>();

            // Right: Selected Hostess Profile & Stat Growth Bars (Ginza Art-Deco velvet + champagne-gold frame)
            var profPanel = MakeImage("HostessProfileCard", pageStable.transform, new Vector2(0.505f, 0.02f), new Vector2(1.00f, 0.98f),
                Color.white, null);
            var profPanelImg = profPanel.GetComponent<Image>();
            if (velvetSp != null) { profPanelImg.sprite = velvetSp; profPanelImg.color = new Color(1f, 1f, 1f, 0.97f); }
            else profPanelImg.color = new Color(0.20f, 0.04f, 0.15f, 0.97f);
            CabaretMenuChrome.AddMakeoverGoldFrameOverlay(profPanel.GetComponent<RectTransform>());
            profTierBadge = MakeText(profPanel.transform, "TierBadge", "CABARET CAST PROFILE", 16, new Color(1f, 0.86f, 0.42f),
                new Vector2(0.05f, 0.89f), new Vector2(0.95f, 0.965f), TextAlignmentOptions.Center, FontStyles.Bold);

            var portraitFrame = MakeImage("PortraitFrame", profPanel.transform, new Vector2(0.06f, 0.56f), new Vector2(0.38f, 0.88f),
                new Color(0.90f, 0.72f, 0.28f, 1f), "UI/Studio_HairlineBox");
            var portInner = MakeImage("PortraitImg", portraitFrame.transform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f),
                Color.white, null);
            profPortraitImg = portInner.GetComponent<Image>();
            profPortraitImg.preserveAspect = true;

            profNameText = MakeText(profPanel.transform, "ProfName", "Hostess", 24, Color.white,
                new Vector2(0.41f, 0.78f), new Vector2(0.95f, 0.88f), TextAlignmentOptions.Left, FontStyles.Bold);
            profLvText = MakeText(profPanel.transform, "ProfLv", "Lv. 1", 21, new Color(1f, 0.86f, 0.35f),
                new Vector2(0.41f, 0.70f), new Vector2(0.95f, 0.78f), TextAlignmentOptions.Left, FontStyles.Bold);
            profSalesText = MakeText(profPanel.transform, "ProfSales", "Sales: ¥0", 19, new Color(0.94f, 0.94f, 0.98f),
                new Vector2(0.41f, 0.62f), new Vector2(0.95f, 0.70f), TextAlignmentOptions.Left, FontStyles.Normal);
            profXpText = MakeText(profPanel.transform, "ProfXp", "XP: 0 / 100", 15, new Color(0.78f, 0.88f, 1f),
                new Vector2(0.41f, 0.56f), new Vector2(0.95f, 0.62f), TextAlignmentOptions.Left, FontStyles.Normal);
            var xpTrack = MakeImage("Track_XP", profPanel.transform, new Vector2(0.41f, 0.535f), new Vector2(0.95f, 0.558f),
                new Color(0.09f, 0.05f, 0.11f, 0.95f), "UI/Studio_GaugeTrack");
            var xpFillGo = MakeImage("Fill_XP", xpTrack.transform, Vector2.zero, new Vector2(0f, 1f),
                new Color(0.98f, 0.82f, 0.24f), "UI/Studio_GaugeFill");
            profXpFill = xpFillGo.GetComponent<Image>();
            profXpFill.type = Image.Type.Simple;

            // 5 Unified Neon Ability Bars (borderless neon strip starting under label + ledger underline)
            string[] statLabels = { "HP", "BANTER", "ENERGY", "ROMANCE", "SERVICE" };
            Color[] statColors = {
                new Color(1.00f, 0.58f, 0.14f),
                new Color(0.18f, 0.86f, 1.00f),
                new Color(1.00f, 0.92f, 0.20f),
                new Color(0.84f, 0.34f, 1.00f),
                new Color(0.26f, 0.94f, 0.42f)
            };
            var glowSp = CabaretMenuChrome.LoadMakeoverSprite("Makeover_NeonBarGlow");
            var ruleCol = new Color(1f, 0.78f, 0.88f, 0.65f);
            profStatBars.Clear();
            for (int si = 0; si < statLabels.Length; si++)
            {
                float yTop = 0.515f - si * 0.068f;
                float yBot = yTop - 0.056f;

                // Borderless neon track starting all the way on the left directly under the label
                var track = MakeRect($"Track_{statLabels[si]}", profPanel.transform, new Vector2(0.06f, yBot + 0.004f), new Vector2(0.80f, yBot + 0.020f));
                var fillGo = MakeImage($"Fill_{statLabels[si]}", track.transform, Vector2.zero, new Vector2(0.5f, 1f), statColors[si], null);
                var fillImg = fillGo.GetComponent<Image>();
                if (glowSp != null) fillImg.sprite = glowSp;
                fillImg.type = Image.Type.Simple;
                MakeImage($"Core_{statLabels[si]}", fillGo.transform, new Vector2(0f, 0.36f), new Vector2(1f, 0.66f), new Color(1f, 1f, 1f, 0.42f), null);

                // Bold glowing label on top of the left end of the bar (+ 128x128 Stat icon for Talk..Skill)
                float lblX0 = 0.06f;
                if (si >= 1 && si <= 4)
                {
                    var statSp = CabaretIconCatalog.GetStatIcon((ServiceStat)(si - 1));
                    if (statSp != null)
                    {
                        var icGo = MakeImage($"Icon_{statLabels[si]}", profPanel.transform,
                            new Vector2(0.055f, yBot + 0.016f), new Vector2(0.115f, yTop), Color.white, null);
                        var icImg = icGo.GetComponent<Image>();
                        icImg.sprite = statSp;
                        icImg.preserveAspect = true;
                        lblX0 = 0.125f;
                    }
                }
                var lblTxt = MakeText(profPanel.transform, $"Lbl_{statLabels[si]}", statLabels[si], 15, Color.Lerp(statColors[si], Color.white, 0.28f),
                    new Vector2(lblX0, yBot + 0.010f), new Vector2(0.44f, yTop), TextAlignmentOptions.Left, FontStyles.Bold);
                lblTxt.font = CabaretUITheme.FlareStatFont;

                var valTxt = MakeText(profPanel.transform, $"Val_{statLabels[si]}", "0", 16, Color.white,
                    new Vector2(0.75f, yBot + 0.008f), new Vector2(0.94f, yTop), TextAlignmentOptions.Right, FontStyles.Bold);
                profStatBars.Add((fillImg, valTxt));

                // Signature ledger underline + right-end upward L-tick
                MakeImage($"Rule_{statLabels[si]}", profPanel.transform, new Vector2(0.06f, yBot + 0.001f), new Vector2(0.95f, yBot + 0.003f), ruleCol, null);
                MakeImage($"Tick_{statLabels[si]}", profPanel.transform, new Vector2(0.947f, yBot + 0.002f), new Vector2(0.95f, yBot + 0.015f), ruleCol, null);
            }

            // Borderless 4-Column Looks Table at Bottom of Profile Card
            MakeText(profPanel.transform, "LookHeader", "Looks", 15, new Color(1f, 0.94f, 0.97f),
                new Vector2(0.06f, 0.130f), new Vector2(0.94f, 0.172f), TextAlignmentOptions.Left, FontStyles.Bold);
            MakeImage("LooksTopRule", profPanel.transform, new Vector2(0.06f, 0.125f), new Vector2(0.95f, 0.128f), new Color(1f, 0.92f, 0.96f, 0.85f), null);
            MakeImage("LooksMidRule", profPanel.transform, new Vector2(0.06f, 0.072f), new Vector2(0.95f, 0.074f), new Color(1f, 0.78f, 0.88f, 0.55f), null);
            MakeImage("LooksBotRule", profPanel.transform, new Vector2(0.06f, 0.015f), new Vector2(0.95f, 0.018f), new Color(1f, 0.92f, 0.96f, 0.85f), null);
            string[] lookNames = { "Bold", "Elegant", "Sweet", "Playful" };
            profLookRanks.Clear();
            for (int li = 0; li < 4; li++)
            {
                float x0 = 0.06f + li * 0.2225f;
                float x1 = x0 + 0.2225f;
                if (li > 0)
                    MakeImage($"LooksDiv_{li}", profPanel.transform, new Vector2(x0 - 0.0015f, 0.018f), new Vector2(x0 + 0.0015f, 0.125f), new Color(1f, 0.78f, 0.88f, 0.45f), null);
                MakeText(profPanel.transform, $"LookLbl_{li}", lookNames[li], 14, Color.white,
                    new Vector2(x0, 0.074f), new Vector2(x1, 0.124f), TextAlignmentOptions.Center, FontStyles.Normal);
                var rankTxt = MakeText(profPanel.transform, $"LookVal_{li}", "○", 20, new Color(1f, 0.76f, 0.28f),
                    new Vector2(x0, 0.018f), new Vector2(x1, 0.072f), TextAlignmentOptions.Center, FontStyles.Bold);
                profLookRanks.Add(rankTxt);
            }

            // =========================================================================
            // BOTTOM BUTTON BAR (REUSES EXISTING DOUBLE & CONTINUE BUTTONS + BACK BTN)
            // =========================================================================
            if (doubleCashBtn != null)
                doubleCashBtn.gameObject.SetActive(false);

            var backGo = MakeImage("BackToLedgerBtn", rootContainer.transform, new Vector2(0.04f, 0.03f), new Vector2(0.36f, 0.115f),
                Color.white, "UI/Studio_HairlineBox");
            secondaryBackBtn = backGo.AddComponent<Button>();
            MakeText(backGo.transform, "BackLbl", "◀  Sales Ledger", 20, new Color(0.95f, 0.90f, 0.82f),
                Vector2.zero, Vector2.one, TextAlignmentOptions.Center, FontStyles.Bold);
            secondaryBackBtn.onClick.AddListener(() => SwitchPage(0));
            backGo.SetActive(false);

            if (primaryNavBtn != null)
            {
                var rt = primaryNavBtn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.56f, 0.03f);
                rt.anchorMax = new Vector2(0.96f, 0.115f);
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                primaryNavBtn.onClick.RemoveAllListeners();
                primaryNavBtn.onClick.AddListener(HandlePrimaryButton);
                primaryNavText = primaryNavBtn.GetComponentInChildren<TMP_Text>();
            }

            CabaretUITheme.ApplyToHierarchy(modalRoot.transform);
        }

        private void HandlePrimaryButton()
        {
            if (currentPage == 0)
            {
                SwitchPage(1);
            }
            else
            {
                if (modalRoot != null) modalRoot.SetActive(false);
                onCloseRequested?.Invoke();
            }
        }

        private void SwitchPage(int page)
        {
            currentPage = page;
            if (pageLedger != null) pageLedger.SetActive(page == 0);
            if (pageStable != null) pageStable.SetActive(page == 1);

            if (doubleCashBtn != null) doubleCashBtn.gameObject.SetActive(false);
            if (secondaryBackBtn != null) secondaryBackBtn.gameObject.SetActive(page == 1);

            if (primaryNavBtn != null && primaryNavBtn.TryGetComponent<RectTransform>(out var pnRt))
            {
                pnRt.anchorMin = page == 0 ? new Vector2(0.30f, 0.03f) : new Vector2(0.56f, 0.03f);
                pnRt.anchorMax = page == 0 ? new Vector2(0.70f, 0.115f) : new Vector2(0.96f, 0.115f);
                pnRt.offsetMin = Vector2.zero; pnRt.offsetMax = Vector2.zero;
            }
            if (primaryNavText != null)
                primaryNavText.text = page == 0 ? "Cast Results  ▶" : "Continue  ✓";
            if (page == 1 && cachedGm != null && cachedGm.lastShiftHostessResults.Count > 0)
                SelectHostess(selectedHostessIdx);
        }

        private void BindLedger(int bonusDoubled)
        {
            if (cachedGm == null) return;

            bool showRival = cachedGm.lastShiftHadRival;
            if (clubCardRt != null)
            {
                clubCardRt.anchorMin = showRival ? new Vector2(0.03f, 0.11f) : new Vector2(0.20f, 0.11f);
                clubCardRt.anchorMax = showRival ? new Vector2(0.495f, 0.98f) : new Vector2(0.80f, 0.98f);
                clubCardRt.offsetMin = Vector2.zero; clubCardRt.offsetMax = Vector2.zero;
            }
            if (rivalCardGo != null)
            {
                rivalCardGo.SetActive(showRival);
                if (showRival)
                {
                    var rivalData = cachedGm.progression?.leagues?.Find(l => l != null && l.clubName == cachedGm.lastShiftRivalClubName);
                    if (rivalClubHeaderText != null) rivalClubHeaderText.text = cachedGm.lastShiftRivalClubName;
                    if (rivalTargetValText != null) rivalTargetValText.text = $"¥{cachedGm.lastShiftRivalTargetRevenue:N0}";
                    if (rivalBonusValText != null)
                    {
                        if (cachedGm.lastShiftRivalWon)
                        {
                            string victoryLine = rivalData != null && !string.IsNullOrEmpty(rivalData.storyVictory)
                                ? $"\n\"{rivalData.storyVictory}\""
                                : "";
                            rivalBonusValText.text = $"+¥{cachedGm.lastShiftRivalWinBonus:N0} · +80 Fans{victoryLine}";
                        }
                        else
                        {
                            int shortfall = Mathf.Max(0, cachedGm.lastShiftRivalTargetRevenue - cachedGm.totalShiftRevenue);
                            rivalBonusValText.text = $"Your Sales: ¥{cachedGm.totalShiftRevenue:N0} (Short by ¥{shortfall:N0})\nUpgrade club & bar stock, then retry!";
                        }
                    }
                    if (rivalStampText != null)
                        rivalStampText.text = cachedGm.lastShiftRivalWon ? "★ BOSS VICTORY ★" : "✖ BOSS DEFEAT ✖";
                    if (rivalStampBg != null)
                        rivalStampBg.color = cachedGm.lastShiftRivalWon
                            ? new Color(0.76f, 0.50f, 0.08f, 0.96f)
                            : new Color(0.46f, 0.10f, 0.16f, 0.96f);
                    if (rivalAdDiamondBtn != null)
                    {
                        rivalAdDiamondBtn.gameObject.SetActive(cachedGm.lastShiftRivalWon);
                        rivalAdDiamondBtn.interactable = !rivalAdDiamondsClaimed;
                        if (rivalAdDiamondBtnText != null)
                            rivalAdDiamondBtnText.text = rivalAdDiamondsClaimed
                                ? "✓ +25 ◆ CLAIMED!"
                                : "▶ WATCH AD: CLAIM +25 ◆";
                    }
                }
            }

            if (guestsValText != null) guestsValText.text = cachedGm.lastShiftGuestsServed.ToString("N0");
            if (coverValText != null) coverValText.text = $"¥{cachedGm.lastShiftCoverCharges:N0}";
            if (salesValText != null) salesValText.text = $"¥{cachedGm.lastShiftFoodDrinkSales:N0}";

            SetDeductionValue(girlGiftValText, cachedGm.lastShiftGirlGifts);
            SetDeductionValue(guestGiftValText, cachedGm.lastShiftGuestGifts);
            SetDeductionValue(staffValText, cachedGm.lastShiftCastWages);
            SetDeductionValue(rentValText, cachedGm.lastShiftRentCost);
            SetDeductionValue(foodBevCostValText, cachedGm.lastShiftFoodBevCost);

            int net = cachedGm.lastShiftNetProfit;
            if (profitValText != null)
            {
                profitValText.color = net >= 0 ? new Color(1f, 0.90f, 0.38f) : new Color(1f, 0.45f, 0.45f);
                var runner = modalRoot != null ? modalRoot.GetComponentInParent<MonoBehaviour>() : null;
                if (runner != null && runner.gameObject.activeInHierarchy)
                    runner.StartCoroutine(AnimateProfitCountUp(profitValText, net));
                else
                    profitValText.text = net >= 0 ? $"¥{net:N0}" : $"-¥{Mathf.Abs(net):N0}";
            }

            if (bonusToastText != null)
            {
                bonusToastText.gameObject.SetActive(bonusDoubled > 0);
                if (bonusDoubled > 0)
                    bonusToastText.text = $"<color=#66FFAA>+¥{bonusDoubled:N0} 2x Cash Bonus Claimed!</color>";
            }

            if (footerSummaryText != null && cachedProg != null)
            {
                int fanGain = Mathf.Max(0, cachedGm.lastShiftFansAfter - cachedGm.lastShiftFansBefore);
                footerSummaryText.text =
                    $"Fans: <b>{cachedProg.totalFans:N0}</b> (+{fanGain:N0})   ·   " +
                    $"Total Cash: <b><color=#FFE278>¥{cachedProg.clubCash:N0}</color></b>   ·   " +
                    $"Record: <b>¥{cachedProg.bestShiftRecord:N0}</b>";
            }
        }

        private void OnRivalWatchAdDiamondsClicked()
        {
            if (rivalAdDiamondsClaimed || cachedProg == null) return;
            var adMgr = ClubSceneServices.Get<CabaretClub.Monetization.AdAndIapManager>();
            Action grant = () =>
            {
                if (rivalAdDiamondsClaimed || cachedProg == null) return;
                rivalAdDiamondsClaimed = true;
                cachedProg.diamonds += 25;
                cachedProg.SaveGame();
                if (rivalAdDiamondBtn != null) rivalAdDiamondBtn.interactable = false;
                if (rivalAdDiamondBtnText != null) rivalAdDiamondBtnText.text = "✓ +25 ◆ CLAIMED!";
                ClubSceneServices.Get<CabaretMenuController>(true)?.RefreshIfOpen();
            };
            if (adMgr != null)
                adMgr.ShowRewardedAd(CabaretClub.Monetization.RewardedAdType.WatchForDiamonds, grant);
            else
                grant();
        }

        private static void SetDeductionValue(TMP_Text label, int cost)
        {
            if (label == null) return;
            label.text = cost > 0 ? $"-¥{cost:N0}" : "¥0";
            label.color = cost > 0 ? new Color(1f, 0.62f, 0.68f) : new Color(0.68f, 0.66f, 0.72f);
        }

        private void BindStableRanking()
        {
            for (int i = 0; i < castRowObjects.Count; i++)
                if (castRowObjects[i] != null) UnityEngine.Object.Destroy(castRowObjects[i]);
            castRowObjects.Clear();

            if (cachedGm == null || castListContent == null) return;
            var list = cachedGm.lastShiftHostessResults;
            if (list == null || list.Count == 0) return;

            int visibleCount = Mathf.Min(list.Count, 8);
            float rowHeight = 1f / Mathf.Max(4, visibleCount);
            for (int i = 0; i < visibleCount; i++)
            {
                int idx = i;
                var r = list[i];
                float yTop = 1f - i * rowHeight;
                float yBot = yTop - rowHeight * 0.92f;

                var rowGo = MakeImage($"CastRow_{i}", castListContent, new Vector2(0f, yBot), new Vector2(1f, yTop),
                    i == selectedHostessIdx ? new Color(0.62f, 0.10f, 0.34f, 0.96f) : new Color(0.14f, 0.04f, 0.12f, 0.90f),
                    i == selectedHostessIdx ? "UI/Studio_SelectedRow" : "UI/Studio_HairlineBox");
                castRowObjects.Add(rowGo);

                MakeText(rowGo.transform, "Rank", $"{i + 1}", 19,
                    i == 0 ? new Color(1f, 0.88f, 0.32f) : new Color(0.92f, 0.88f, 0.94f),
                    new Vector2(0.02f, 0.06f), new Vector2(0.11f, 0.94f), TextAlignmentOptions.Center, FontStyles.Bold);

                var thumbGo = MakeImage("Thumb", rowGo.transform, new Vector2(0.12f, 0.12f), new Vector2(0.24f, 0.88f), Color.white, null);
                var thumbImg = thumbGo.GetComponent<Image>();
                thumbImg.sprite = PortraitCache.Get(r.hostessId);
                thumbImg.preserveAspect = true;
                var resH = cachedGm.roster.Find(x => x != null && x.id == r.hostessId);
                CabaretMenuChrome.ApplyFrameAndCrest(thumbImg, resH);

                bool lvUp = r.newLevel > r.prevLevel;
                string badge = lvUp ? "  <color=#FF77DD><b>Lv.up!</b></color>" : "";
                MakeText(rowGo.transform, "Name", $"{r.displayName}{badge}", 17, Color.white,
                    new Vector2(0.26f, 0.42f), new Vector2(0.68f, 0.94f), TextAlignmentOptions.Left, FontStyles.Bold);

                string salesTxt = r.sales > 0 ? $"¥{r.sales:N0}" : (r.worked ? "¥0 (Active)" : "Standby");
                MakeText(rowGo.transform, "Sales", salesTxt, 15, new Color(1f, 0.88f, 0.56f),
                    new Vector2(0.26f, 0.06f), new Vector2(0.68f, 0.46f), TextAlignmentOptions.Left, FontStyles.Normal);

                MakeText(rowGo.transform, "Lv", $"Lv. {r.newLevel}", 19,
                    lvUp ? new Color(0.56f, 1f, 0.68f) : new Color(0.95f, 0.92f, 0.98f),
                    new Vector2(0.70f, 0.06f), new Vector2(0.96f, 0.94f), TextAlignmentOptions.Right, FontStyles.Bold);

                var btn = rowGo.AddComponent<Button>();
                btn.onClick.AddListener(() => SelectHostess(idx));
            }

            CabaretUITheme.ApplyToHierarchy(castListContent);
            SelectHostess(Mathf.Clamp(selectedHostessIdx, 0, list.Count - 1));
        }

        private void SelectHostess(int idx)
        {
            selectedHostessIdx = idx;
            if (cachedGm == null || idx < 0 || idx >= cachedGm.lastShiftHostessResults.Count) return;

            for (int i = 0; i < castRowObjects.Count; i++)
            {
                var img = castRowObjects[i].GetComponent<Image>();
                if (img != null)
                    img.color = i == idx ? new Color(0.62f, 0.10f, 0.34f, 0.96f) : new Color(0.14f, 0.04f, 0.12f, 0.90f);
            }

            var r = cachedGm.lastShiftHostessResults[idx];
            var h = cachedGm.roster.Find(x => x != null && x.id == r.hostessId);

            if (profPortraitImg != null)
            {
                profPortraitImg.sprite = PortraitCache.Get(r.hostessId);
                CabaretMenuChrome.ApplyFrameAndCrest(profPortraitImg, h);
            }
            if (profNameText != null) profNameText.text = r.displayName;
            if (profTierBadge != null)
            {
                bool isTopStar = r.newLevel >= 10 || (h != null && h.hourlyWage >= 2500);
                profTierBadge.text = isTopStar ? "HEADLINER HOSTESS PROFILE" : "CABARET CAST PROFILE";
            }

            bool leveled = r.newLevel > r.prevLevel;
            if (profLvText != null)
                profLvText.text = leveled
                    ? $"Lv. {r.prevLevel} → <color=#66FFAA>Lv. {r.newLevel}  (+{r.newLevel - r.prevLevel}!)</color>"
                    : $"Lv. {r.newLevel}";

            if (profSalesText != null) profSalesText.text = $"Shift Sales: ¥{r.sales:N0}";
            int maxLv = h != null ? h.MaxLevel : 30;
            if (profXpText != null)
                profXpText.text = r.newLevel >= maxLv ? "MAX LEVEL" : $"Next Lv XP: {r.xpAfter} / {r.xpNeeded}";

            var runner = modalRoot != null ? modalRoot.GetComponentInParent<MonoBehaviour>() : null;
            if (runner != null && modalRoot.activeInHierarchy && currentPage == 1)
            {
                if (animRoutine != null) runner.StopCoroutine(animRoutine);
                animRoutine = runner.StartCoroutine(AnimateProfileRoutine(r, maxLv));
            }
            else
            {
                ApplyFinalProfileState(r, maxLv);
            }

            // Look ranks: Bold / Elegant / Sweet / Playful (universal ◎ / ○ / △ / × symbols)
            AppealTrait[] traits = { AppealTrait.Sexy, AppealTrait.Beauty, AppealTrait.Cute, AppealTrait.Funny };
            for (int li = 0; li < profLookRanks.Count && li < traits.Length; li++)
            {
                int val = h != null ? h.GetEffectiveLookAppeal(traits[li]) : 50;
                profLookRanks[li].text = CabaretMenuChrome.GetLookSym(val, false);
                profLookRanks[li].color = Color.white;
            }
        }

        private static IEnumerator AnimateProfitCountUp(TMP_Text target, int net)
        {
            if (target == null) yield break;
            float dur = 0.48f, elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
                int cur = Mathf.RoundToInt(Mathf.Lerp(0f, net, u));
                target.text = cur >= 0 ? $"¥{cur:N0}" : $"-¥{Mathf.Abs(cur):N0}";
                yield return null;
            }
            target.text = net >= 0 ? $"¥{net:N0}" : $"-¥{Mathf.Abs(net):N0}";
        }

        private void ApplyFinalProfileState(ClubGameManager.ShiftHostessResult r, int maxLv)
        {
            if (profXpFill != null)
            {
                float xpRatio = r.newLevel >= maxLv ? 1f : (r.xpNeeded > 0 ? Mathf.Clamp01(r.xpAfter / (float)r.xpNeeded) : 0f);
                profXpFill.rectTransform.anchorMax = new Vector2(xpRatio, 1f);
            }
            SetBarRow(0, r.maxHpAfter / 180f, Mathf.RoundToInt(r.maxHpAfter), Mathf.RoundToInt(r.maxHpAfter - r.maxHpBefore));
            SetBarRow(1, r.talkAfter / 100f,  r.talkAfter,  r.talkAfter  - r.talkBefore);
            SetBarRow(2, r.partyAfter / 100f, r.partyAfter, r.partyAfter - r.partyBefore);
            SetBarRow(3, r.loveAfter / 100f,  r.loveAfter,  r.loveAfter  - r.loveBefore);
            SetBarRow(4, r.skillAfter / 100f, r.skillAfter, r.skillAfter - r.skillBefore);
        }

        private IEnumerator AnimateProfileRoutine(ClubGameManager.ShiftHostessResult r, int maxLv)
        {
            bool leveled = r.newLevel > r.prevLevel;
            float startXp = r.xpNeededBefore > 0 ? Mathf.Clamp01(r.xpBefore / (float)r.xpNeededBefore) : 0f;
            float endXp = r.newLevel >= maxLv ? 1f : (r.xpNeeded > 0 ? Mathf.Clamp01(r.xpAfter / (float)r.xpNeeded) : 0f);

            // Start stat bars at BEFORE values; they only move if a level-up happens!
            SetBarRow(0, r.maxHpBefore / 180f, Mathf.RoundToInt(r.maxHpBefore), 0);
            SetBarRow(1, r.talkBefore / 100f,  r.talkBefore,  0);
            SetBarRow(2, r.partyBefore / 100f, r.partyBefore, 0);
            SetBarRow(3, r.loveBefore / 100f,  r.loveBefore,  0);
            SetBarRow(4, r.skillBefore / 100f, r.skillBefore, 0);
            if (profLvText != null) profLvText.text = $"Lv. {r.prevLevel}";

            // 1. Animate XP bar
            float xpDur = 0.55f;
            float elapsed = 0f;
            float targetSpan = leveled ? ((r.newLevel - r.prevLevel) + endXp - startXp) : Mathf.Max(0f, endXp - startXp);
            while (elapsed < xpDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / xpDur));
                float cur = startXp + targetSpan * u;
                float frac = cur >= 1f && leveled ? (cur % 1f) : Mathf.Clamp01(cur);
                if (r.newLevel >= maxLv && u >= 0.99f) frac = 1f;
                if (profXpFill != null) profXpFill.rectTransform.anchorMax = new Vector2(frac, 1f);
                yield return null;
            }
            if (profXpFill != null) profXpFill.rectTransform.anchorMax = new Vector2(endXp, 1f);

            // 2. LEVEL UP flash, then animate all 5 stat bars together!
            if (leveled)
            {
                CabaretClub.Audio.ClubAudioEvents.Instance?.PlayUiConfirm();
                CabaretClub.Core.CabaretHaptics.MediumImpact();
                if (profLvText != null)
                    profLvText.text = $"<color=#FFE066>★ LEVEL UP! ★</color>  Lv. {r.prevLevel} → <color=#66FFAA>Lv. {r.newLevel}</color>";

                float barDur = 0.55f;
                float bElapsed = 0f;
                while (bElapsed < barDur)
                {
                    bElapsed += Time.unscaledDeltaTime;
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(bElapsed / barDur));
                    float hpCur = Mathf.Lerp(r.maxHpBefore, r.maxHpAfter, u);
                    int tCur = Mathf.RoundToInt(Mathf.Lerp(r.talkBefore,  r.talkAfter,  u));
                    int pCur = Mathf.RoundToInt(Mathf.Lerp(r.partyBefore, r.partyAfter, u));
                    int lCur = Mathf.RoundToInt(Mathf.Lerp(r.loveBefore,  r.loveAfter,  u));
                    int sCur = Mathf.RoundToInt(Mathf.Lerp(r.skillBefore, r.skillAfter, u));
                    SetBarRow(0, hpCur / 180f, Mathf.RoundToInt(hpCur), Mathf.RoundToInt(r.maxHpAfter - r.maxHpBefore));
                    SetBarRow(1, tCur / 100f,  tCur,  r.talkAfter  - r.talkBefore);
                    SetBarRow(2, pCur / 100f,  pCur,  r.partyAfter - r.partyBefore);
                    SetBarRow(3, lCur / 100f,  lCur,  r.loveAfter  - r.loveBefore);
                    SetBarRow(4, sCur / 100f,  sCur,  r.skillAfter - r.skillBefore);
                    yield return null;
                }
            }
            ApplyFinalProfileState(r, maxLv);
            if (leveled)
            {
                CabaretHaptics.FeverBurst();
                var target = profLvText != null ? profLvText.rectTransform : null;
                if (target != null)
                {
                    float slamDur = 0.22f, se = 0f;
                    while (se < slamDur)
                    {
                        se += Time.unscaledDeltaTime;
                        float k = Mathf.Clamp01(se / slamDur);
                        float sc = Mathf.Lerp(1.90f, 1.00f, k * k);
                        target.localScale = Vector3.one * sc;
                        yield return null;
                    }
                    target.localScale = Vector3.one;
                }
            }
        }

        private void SetBarRow(int index, float fillRatio, int currentVal, int gain)
        {
            if (index < 0 || index >= profStatBars.Count) return;
            var (fill, valText) = profStatBars[index];
            if (fill != null)
            {
                var rt = fill.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = new Vector2(Mathf.Clamp01(fillRatio), 1f);
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            }
            if (valText != null)
                valText.text = gain > 0 ? $"{currentVal} <color=#66FFAA>+{gain}</color>" : currentVal.ToString();
        }

        private static TMP_Text BuildLedgerRow(Transform parent, int rowIndex, string label, bool isDeduction, out Image separator)
        {
            float yTop = 0.85f - rowIndex * 0.083f;
            float yBot = yTop - 0.072f;

            MakeText(parent, $"RowLbl_{rowIndex}", label, 18,
                isDeduction ? new Color(0.95f, 0.82f, 0.86f) : new Color(0.98f, 0.96f, 0.92f),
                new Vector2(0.06f, yBot), new Vector2(0.58f, yTop), TextAlignmentOptions.Left, FontStyles.Normal);

            var val = MakeText(parent, $"RowVal_{rowIndex}", "¥0", 20, Color.white,
                new Vector2(0.52f, yBot), new Vector2(0.94f, yTop), TextAlignmentOptions.Right, FontStyles.Bold);

            var line = MakeImage($"Sep_{rowIndex}", parent, new Vector2(0.05f, yBot - 0.005f), new Vector2(0.95f, yBot - 0.001f),
                new Color(1f, 0.86f, 0.92f, 0.16f), null);
            separator = line.GetComponent<Image>();
            return val;
        }

        private static GameObject MakeRect(string name, Transform parent, Vector2 aMin, Vector2 aMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return go;
        }

        private static GameObject MakeImage(string name, Transform parent, Vector2 aMin, Vector2 aMax, Color col, string spritePath)
        {
            var go = MakeRect(name, parent, aMin, aMax);
            var img = go.AddComponent<Image>();
            if (!string.IsNullOrEmpty(spritePath))
            {
                var sp = Resources.Load<Sprite>(spritePath);
                if (sp != null)
                {
                    img.sprite = sp;
                    img.type = Image.Type.Sliced;
                }
            }
            img.color = col;
            return go;
        }

        private static TMP_Text MakeText(Transform parent, string name, string text, int size, Color col,
            Vector2 aMin, Vector2 aMax, TextAlignmentOptions align, FontStyles style)
        {
            var go = MakeRect(name, parent, aMin, aMax);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = col;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            return tmp;
        }
    }
}
