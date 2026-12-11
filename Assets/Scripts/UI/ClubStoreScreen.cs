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
                var barSp = Resources.Load<Sprite>($"UI/Bar/{it.id}") ?? CabaretIconCatalog.GetBarIcon(it.id);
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
            var selSp = Resources.Load<Sprite>($"UI/Bar/{selIt.id}") ?? CabaretIconCatalog.GetBarIcon(selIt.id);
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

            int margin = Mathf.Max(0, selIt.sellPrice - selIt.unitCost);
            string tacticalBonus = selIt.id switch
            {
                "champagne" => "+24% Mood & +6% Fever Boost on serve",
                "tequila"   => "+24% Mood & +6% Fever Boost on serve",
                "cuban"     => "+28% Mood & +6s Patience on serve",
                "clove"     => "+26% Mood & +5s Patience on serve",
                "wine"      => "+26% Mood & +¥3,000 Sommelier Tip",
                "sake"      => "+25% Mood & +¥2,000 Loyalty Tip",
                _           => "+24% Mood Boost on serve"
            };

            CabaretMenuChrome.BuildWalletHeader(right, cash, Diamonds);
            string detailSummary =
                $"<b>{selIt.itemName}</b> ({selIt.category})  ·  Stock: <b>{selIt.stock}/99</b>\n" +
                $"Wholesale: <color=#FFB866>¥{selIt.unitCost:N0}</color>  →  Sell: <color=#66FF99>¥{selIt.sellPrice:N0}</color>  <b>(+¥{margin:N0} Profit)</b>\n" +
                $"<color=#FFD766>Floor Effect: {tacticalBonus}</color>\n" +
                $"<color=#66DDFF>Attracts: {vipReq}</color>\n\n{stockWarn}";

            var sumTmp = CabaretMenuChrome.MakeTMP(right, detailSummary, 16, Color.white,
                new Vector2(0.06f, 0.35f), new Vector2(0.94f, 0.785f), TextAlignmentOptions.TopLeft);
            sumTmp.enableAutoSizing = true; sumTmp.fontSizeMin = 13f; sumTmp.fontSizeMax = 17f;

            if (!string.IsNullOrEmpty(comingSoonNotice))
            {
                BuildNoticeBanner(right, "BarNoticePopup", new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.34f), boxSp, comingSoonNotice, 14);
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
                CabaretClub.Audio.ClubAudioEvents.Instance?.PlayBarStockBottleClink();
                comingSoonNotice = null;
                Redraw();
            }, centerLabel: true);

            CreateMenuRow(right, "Back", false, 0.03f, 0.12f, () => { comingSoonNotice = null; state = ScreenState.Hub; Redraw(); }, centerLabel: true);
        }

        // =====================================================================
        // SCREEN 2C: CENTERPIECES & THEMES
        // =====================================================================
        private void DrawClubDecor()
        {
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            int Diamonds = progression != null ? progression.diamonds : 0;
            int cash = progression != null ? progression.clubCash : 0;

            shopTabIdx = Mathf.Clamp(shopTabIdx, 0, 1);
            string hdr = shopTabIdx == 0 ? "FLOOR CENTERPIECES" : "CLUB THEMES";
            var left  = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_ShopList",   0.035f, 0.435f, hdr);
            var right = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_ShopDetail", 0.691f, 0.965f, "WALLET & DETAILS");

            string[] tabs = { "CENTERPIECES", "THEMES" };
            for (int t = 0; t < tabs.Length; t++)
            {
                int tid = t;
                float x0 = 0.03f + t * 0.48f;
                float x1 = x0 + 0.46f;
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
            bool actionUsesDiamond = false;
            CabaretMenuChrome.BuildWalletHeader(right, cash, Diamonds);
            string detailSummary = "";

            if (shopTabIdx == 0) // FLOOR CENTERPIECES
            {
                var cps = ClubDecorCatalog.Centerpieces;
                decorCursor = Mathf.Clamp(decorCursor, 0, cps.Length - 1);
                for (int i = 0; i < cps.Length; i++)
                {
                    int idx = i;
                    var cp = cps[i];
                    bool owned = progression != null && progression.ownedCenterpieceIds.Contains(cp.id);
                    bool active = progression != null && progression.activeCenterpieceIds.Contains(cp.id);
                    bool usesDia = cp.diamondCost > 0;
                    string tag = active ? "<color=#66FF99>[ACTIVE]</color>"
                               : owned  ? "<color=#FFD766>[OFF]</color>"
                               : usesDia ? $"<color=#66DDFF>[{cp.diamondCost}]</color>"
                               : $"<color=#FFD766>[¥{cp.yenCost:N0}]</color>";
                    float y1 = 0.775f - i * 0.123f;
                    var cardRt = MakeDecorCard(left, boxSp, idx == decorCursor, active, y1 - 0.110f, y1,
                        $"<b>{cp.name}</b>  {tag}  ·  <color=#D8C8D4>{cp.perkLabel}</color>",
                        () => { decorCursor = idx; comingSoonNotice = null; Redraw(); });
                    if (usesDia && !owned && cardRt != null)
                        CabaretMenuChrome.AttachDiamondIcon(cardRt, new Vector2(0.88f, 0.25f), new Vector2(0.96f, 0.75f));
                }
                var selCp = cps[decorCursor];
                ClubDecorManager.ApplyPreview(progression, null, selCp.id);
                ClubSceneServices.Get<Club3DCameraController>()?.SetMenuPreviewFocus(ClubDecorManager.GetPreviewFocusWorldPos(selCp.id, null));
                bool cpOwned = progression != null && progression.ownedCenterpieceIds.Contains(selCp.id);
                bool cpActive = progression != null && progression.activeCenterpieceIds.Contains(selCp.id);
                bool selUsesDia = selCp.diamondCost > 0;
                string costStr = selUsesDia ? $"<color=#66DDFF>{selCp.diamondCost}</color>" : $"<color=#FFD766>¥{selCp.yenCost:N0}</color>";
                detailSummary += $"<b>{selCp.name}</b>\nBonus: <color=#66FF99>{selCp.perkLabel}</color>\nCost: {costStr}\n<color=#00E5FF>Previewing live on club floor!</color>";
                actionLabel = cpActive ? "Turn Off" : cpOwned ? "Place on Floor" : (selUsesDia ? $"Unlock ({selCp.diamondCost})" : $"Buy (¥{selCp.yenCost / 1000}k)");
                actionUsesDiamond = !cpOwned && selUsesDia;
                onAction = () =>
                {
                    if (progression == null) return;
                    if (!cpOwned && selUsesDia)
                    {
                        if (Diamonds < selCp.diamondCost)
                        {
                            comingSoonNotice = $"Not enough! Need {selCp.diamondCost - Diamonds} more";
                            Redraw();
                            return;
                        }
                        progression.BuyOrToggleCenterpieceWithDiamonds(selCp.id, selCp.diamondCost);
                    }
                    else
                    {
                        if (!cpOwned && cash < selCp.yenCost) { comingSoonNotice = $"Not enough ¥! Need ¥{(selCp.yenCost - cash):N0} more"; Redraw(); return; }
                        progression.BuyOrToggleCenterpiece(selCp.id, selCp.yenCost);
                    }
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
                    string tag = equipped ? "<color=#66FF99>[EQUIPPED]</color>" : owned ? "<color=#FFD766>[OWNED]</color>" : $"<color=#66DDFF>[{th.diamondCost}]</color>";
                    float y1 = 0.77f - i * 0.18f;
                    var cardRt = MakeDecorCard(left, boxSp, idx == decorCursor, equipped, y1 - 0.155f, y1,
                        $"<b>{th.name}</b>  {tag}\n<color=#D8C8D4>{th.perkLabel}</color>",
                        () => { decorCursor = idx; comingSoonNotice = null; Redraw(); });
                    if (!equipped && !owned && cardRt != null)
                        CabaretMenuChrome.AttachDiamondIcon(cardRt, new Vector2(0.86f, 0.56f), new Vector2(0.95f, 0.88f));
                }
                var selTh = themes[decorCursor];
                ClubDecorManager.ApplyPreview(progression, selTh.id, null);
                ClubSceneServices.Get<Club3DCameraController>()?.SetMenuPreviewFocus(null);
                bool thOwned = progression != null && progression.ownedThemeIds.Contains(selTh.id);
                bool thEq = progression != null && progression.activeThemeId == selTh.id;
                detailSummary += $"<b>{selTh.name}</b>\nBonus: <color=#66FF99>{selTh.perkLabel}</color>\nCost: <color=#66DDFF>{selTh.diamondCost}</color>\n<color=#00E5FF>Previewing live on club floor!</color>";
                actionLabel = thEq ? "Equipped" : thOwned ? "Equip Theme" : $"Unlock ({selTh.diamondCost})";
                actionUsesDiamond = !thEq && !thOwned;
                onAction = () =>
                {
                    if (progression == null) return;
                    if (!thOwned && Diamonds < selTh.diamondCost) { comingSoonNotice = $"Not enough! Need {selTh.diamondCost - Diamonds} more"; Redraw(); return; }
                    progression.BuyOrEquipTheme(selTh.id, selTh.diamondCost);
                    ClubDecorManager.ApplyDecor(progression);
                    comingSoonNotice = null;
                    Redraw();
                };
            }

            var sumTmp = CabaretMenuChrome.MakeTMP(right, detailSummary, 16, Color.white,
                new Vector2(0.06f, 0.35f), new Vector2(0.94f, 0.785f), TextAlignmentOptions.TopLeft);
            sumTmp.enableAutoSizing = true; sumTmp.fontSizeMin = 13f; sumTmp.fontSizeMax = 17f;

            if (!string.IsNullOrEmpty(comingSoonNotice))
            {
                BuildNoticeBanner(right, "DecorNoticePopup", new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.34f), boxSp, comingSoonNotice, 14);
            }

            if (onAction != null)
            {
                var actRt = CreateMenuRow(right, actionLabel, true, 0.135f, 0.225f, onAction, centerLabel: true);
                if (actionUsesDiamond && actRt != null)
                    CabaretMenuChrome.AttachDiamondIcon(actRt, new Vector2(0.76f, 0.20f), new Vector2(0.88f, 0.80f));
            }
            if (shopTabIdx == 1 || actionUsesDiamond)
            {
                CreateMenuRow(right, "Buy Diamonds (Store)", false, 0.235f, 0.315f, () => OpenStore(ScreenState.ClubDecor), centerLabel: true);
            }

            CreateMenuRow(right, "Back", false, 0.03f, 0.12f, () => { comingSoonNotice = null; state = ScreenState.Hub; Redraw(); }, centerLabel: true);
        }

        private static RectTransform MakeDecorCard(RectTransform parent, Sprite boxSp, bool selected, bool active, float yMin, float yMax, string label, Action onClick)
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
            return rt;
        }


        public void OpenStore(ScreenState returnTo)
        {
            storeReturnState = returnTo == ScreenState.Store || returnTo == ScreenState.Hidden ? ScreenState.Hub : returnTo;
            comingSoonNotice = null;
            storePurchaseToast = null;
            state = ScreenState.Store;
            Redraw();
        }


        private void DrawStoreOverlay()
        {
            var adMgr = ClubSceneServices.Get<CabaretClub.Monetization.AdAndIapManager>();
            int cash = progression != null ? progression.clubCash : 0;
            int dia = progression != null ? progression.diamonds : 0;

            var left  = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_StoreYen", 0.035f, 0.495f, "GINZA STORE · YEN PACKS (¥)");
            var right = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_StoreDia", 0.505f, 0.965f, "GINZA STORE · DIAMONDS (◆)");

            CabaretMenuChrome.MakeTMP(left, $"Current Club Cash: <color=#FFD766><b>¥{cash:N0}</b></color>", 17, Color.white,
                new Vector2(0.05f, 0.835f), new Vector2(0.95f, 0.905f), TextAlignmentOptions.Center);
            CabaretMenuChrome.MakeTMP(right, $"Current Diamonds: <color=#66DDFF><b>◆ {dia:N0}</b></color>", 17, Color.white,
                new Vector2(0.05f, 0.835f), new Vector2(0.95f, 0.905f), TextAlignmentOptions.Center);

            if (!string.IsNullOrEmpty(storePurchaseToast))
            {
                CabaretMenuChrome.MakeTMP(left, $"<color=#66FFAA><b>{storePurchaseToast}</b></color>", 14, Color.white,
                    new Vector2(0.05f, 0.165f), new Vector2(0.95f, 0.22f), TextAlignmentOptions.Center);
            }

            (string label, int amount, string pid, string price)[] cashPacks =
            {
                ("¥50,000 Starter Cash",     50000,   "cash_50k",   "$0.99"),
                ("¥200,000 Club Cash",       200000,  "cash_200k",  "$2.99"),
                ("¥500,000 VIP Cash",        500000,  "cash_500k",  "$4.99"),
                ("¥1,200,000 Ginza Vault",   1200000, "cash_1200k", "$9.99"),
            };

            for (int i = 0; i < cashPacks.Length; i++)
            {
                var p = cashPacks[i];
                float y1 = 0.81f - i * 0.15f;
                CreateMenuRow(left, $"{p.label}   —   {p.price}", i == 1, y1 - 0.125f, y1, () =>
                {
                    if (adMgr != null) adMgr.PurchaseCashPack(p.amount, p.pid);
                    else if (progression != null) { progression.clubCash += p.amount; progression.SaveGame(); }
                    storePurchaseToast = $"✓ Credited +¥{p.amount:N0}!";
                    Redraw();
                }, centerLabel: true);
            }

            bool adFree = adMgr != null && adMgr.IsAdFree;
            string noAdsLabel = adFree ? "✓ NO SHIFT ADS ACTIVE" : "REMOVE SHIFT ADS — $3.99";
            CreateMenuRow(left, noAdsLabel, !adFree, 0.04f, 0.145f, () =>
            {
                if (adFree) return;
                adMgr?.PurchaseNoAdsAnd12Tables();
                storePurchaseToast = "✓ Interstitial shift ads removed!";
                Redraw();
            }, centerLabel: true);

            (string label, int amount, string pid, string price)[] diaPacks =
            {
                ("+100 ◆ Pouch",         100,  "dia_100",  "$0.99"),
                ("+300 ◆ Handful",       300,  "dia_300",  "$2.99"),
                ("+650 ◆ Chest",         650,  "dia_650",  "$4.99"),
                ("+1,500 ◆ Vault",       1500, "dia_1500", "$9.99"),
            };

            for (int i = 0; i < diaPacks.Length; i++)
            {
                var p = diaPacks[i];
                float y1 = 0.81f - i * 0.15f;
                CreateMenuRow(right, $"{p.label}   —   {p.price}", i == 1, y1 - 0.125f, y1, () =>
                {
                    if (adMgr != null) adMgr.PurchaseDiamondPack(p.amount, p.pid);
                    else if (progression != null) { progression.diamonds += p.amount; progression.SaveGame(); }
                    storePurchaseToast = $"✓ Credited +{p.amount:N0} ◆!";
                    Redraw();
                }, centerLabel: true);
            }

            DrawPromptBar(right, new (string, Action)[] {
                ("▶ Watch Ad (+5 ◆)", () =>
                {
                    Action grant = () =>
                    {
                        if (progression != null) { progression.diamonds += 5; progression.SaveGame(); }
                        storePurchaseToast = "✓ +5 ◆ Claimed!";
                        Redraw();
                    };
                    if (adMgr != null) adMgr.ShowRewardedAd(CabaretClub.Monetization.RewardedAdType.WatchForDiamonds, grant);
                    else grant();
                }),
                ("Back", () => { storePurchaseToast = null; comingSoonNotice = null; state = storeReturnState; Redraw(); })
            });
        }

    }
}
