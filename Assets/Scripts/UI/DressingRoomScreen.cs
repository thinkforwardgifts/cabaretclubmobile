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
        private DressUpStageController dressUpStage;

        private void DrawDressingPicker()
        {
            var left  = CabaretMenuChrome.CreatePanelFrame(rootCanvasPanel.transform, "Panel_HeadlinerPack", 0.035f, 0.715f, "MAKEOVER — CHOOSE HEADLINER");
            var right = CabaretMenuChrome.CreateMakeoverPanelFrame(rootCanvasPanel.transform, "Panel_HeadlinerProfile", 0.723f, 0.965f, useVelvetBackdrop: true);

            var headliners = gameManager != null && gameManager.roster != null
                ? gameManager.roster.FindAll(h => h != null && h.IsHeadliner)
                : new List<HostessData>();

            var slots8 = new List<HostessData>(8);
            for (int i = 0; i < 8; i++)
                slots8.Add(i < headliners.Count ? headliners[i] : null);

            if (headliners.Count == 0)
            {
                CabaretMenuChrome.MakeTMP(left, "No Headliners unlocked yet. Recruit Headliners in Tokyo Regions or Scout & Hire!", 18, Color.white,
                    new Vector2(0.06f, 0.40f), new Vector2(0.94f, 0.60f), TextAlignmentOptions.Center);
                DrawPromptBar(right, new (string, Action)[] { ("Back", () => { state = ScreenState.Hub; Redraw(); }) });
                CabaretMenuChrome.AddMakeoverGoldFrameOverlay(right);
                return;
            }

            dressingHostessIdx = Mathf.Clamp(dressingHostessIdx, 0, headliners.Count - 1);
            var sel = headliners[dressingHostessIdx];

            CabaretMenuChrome.MakeTMP(left, "<color=#FFD766>Tap a Headliner to preview, or tap again to enter her Dressing Room</color>", 14, Color.white,
                new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.90f), TextAlignmentOptions.Center);

            Draw2x4CastGrid(left, slots8, dressingHostessIdx, slotIdx =>
            {
                if (slotIdx < 0 || slotIdx >= headliners.Count) return;
                if (slotIdx == dressingHostessIdx)
                {
                    comingSoonNotice = null;
                    state = ScreenState.DressingRoom;
                    Redraw();
                    return;
                }
                dressingHostessIdx = slotIdx;
                Redraw();
            }, yMin: 0.08f, gridWidth: 1120f, showStylingBadges: true);

            CabaretMenuChrome.BuildMakeoverProfileCard(right, sel);
            DrawPromptBar(right, new (string, Action)[]
            {
                ("Enter Dressing Room", () => { comingSoonNotice = null; state = ScreenState.DressingRoom; Redraw(); }),
                ("Back", () => { state = ScreenState.Hub; Redraw(); })
            });
            CabaretMenuChrome.AddMakeoverGoldFrameOverlay(right);
        }

        private void DrawDressingRoom()
        {
            // Ginza Art-Deco 3-Column Makeover Layout: 27% MAKEOVER | 40% Arch 3D Stage | 24% Headliner Profile Card
            var left   = CabaretMenuChrome.CreateMakeoverPanelFrame(rootCanvasPanel.transform, "Panel_DressList",  0.035f, 0.305f, useVelvetBackdrop: true);
            var center = CabaretMenuChrome.CreateMakeoverPanelFrame(rootCanvasPanel.transform, "Panel_DressStage", 0.313f, 0.715f, useVelvetBackdrop: false);
            var right  = CabaretMenuChrome.CreateMakeoverPanelFrame(rootCanvasPanel.transform, "Panel_DressStats", 0.723f, 0.965f, useVelvetBackdrop: true);

            var headliners = gameManager != null && gameManager.roster != null
                ? gameManager.roster.FindAll(h => h != null && h.IsHeadliner)
                : new List<HostessData>();

            if (headliners.Count == 0)
            {
                CabaretMenuChrome.MakeTMP(left, "No Headliners unlocked yet.", 18, Color.white,
                    new Vector2(0.06f, 0.4f), new Vector2(0.94f, 0.6f), TextAlignmentOptions.Center);
                DrawPromptBar(right, new (string, Action)[] { ("Back", () => { state = ScreenState.Hub; Redraw(); }) });
                CabaretMenuChrome.AddMakeoverGoldFrameOverlay(left);
                CabaretMenuChrome.AddMakeoverGoldFrameOverlay(right);
                return;
            }

            dressingHostessIdx = Mathf.Clamp(dressingHostessIdx, 0, headliners.Count - 1);
            var sel = headliners[dressingHostessIdx];
            int cash = progression != null ? progression.clubCash : 0;

            // 1. Left Top: Art-Deco Header Ribbon (✦ MAKEOVER) + Headliner Switcher (< Name >) + 5 Category Tabs
            var hdrGo = new GameObject("MakeoverHeaderRibbon", typeof(RectTransform), typeof(Image));
            hdrGo.transform.SetParent(left, false);
            var hrt = hdrGo.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.05f, 0.895f); hrt.anchorMax = new Vector2(0.95f, 0.965f);
            hrt.offsetMin = Vector2.zero; hrt.offsetMax = Vector2.zero;
            var hdrImg = hdrGo.GetComponent<Image>();
            var ribSp = CabaretMenuChrome.LoadMakeoverSprite("Makeover_HeaderRibbon");
            if (ribSp != null) hdrImg.sprite = ribSp;
            else hdrImg.color = new Color(0.55f, 0.08f, 0.28f, 0.96f);
            hdrImg.raycastTarget = false;
            CabaretMenuChrome.MakeTMP(hdrGo.transform, "<b>MAKEOVER</b>", 19, Color.white,
                new Vector2(0.20f, 0.08f), new Vector2(0.90f, 0.92f), TextAlignmentOptions.MidlineLeft);

            CreateMakeoverListRow(left, "<", null, false, 0.06f, 0.20f, 0.835f, 0.885f, () =>
            {
                comingSoonNotice = null;
                dressingHostessIdx = (dressingHostessIdx - 1 + headliners.Count) % headliners.Count;
                Redraw();
            }, centerLabel: true);

            CabaretMenuChrome.MakeTMP(left, $"<b>{sel.displayName}</b>", 20, Color.white,
                new Vector2(0.20f, 0.835f), new Vector2(0.80f, 0.885f), TextAlignmentOptions.Center);

            CreateMakeoverListRow(left, ">", null, false, 0.80f, 0.94f, 0.835f, 0.885f, () =>
            {
                comingSoonNotice = null;
                dressingHostessIdx = (dressingHostessIdx + 1) % headliners.Count;
                Redraw();
            }, centerLabel: true);

            string[] slotLabels = { "Glasses", "Neck", "Crown", "Hairpin", "Ear", "Dress", "Makeup", "Hair" };
            for (int si = 0; si < 8; si++)
            {
                var slotEnum = (AccessorySlot)si;
                int row = si < 5 ? 0 : 1;
                int col = si < 5 ? si : si - 5;
                int colsInRow = row == 0 ? 5 : 3;
                float slotW = 0.90f / colsInRow;
                float x0 = 0.05f + col * slotW;
                float x1 = x0 + slotW - 0.008f;
                float y0 = row == 0 ? 0.785f : 0.730f;
                float y1 = row == 0 ? 0.832f : 0.777f;
                CreateMakeoverListRow(left, slotLabels[si], null, dressingSlot == slotEnum, x0, x1, y0, y1, () =>
                {
                    comingSoonNotice = null;
                    dressingSlot = slotEnum;
                    Redraw();
                }, centerLabel: true);
            }

            // 2. Left List: Borderless floating rows (ONLY equipped row gets glowing rose-velvet ✦ highlight)
            string equippedId = sel.GetEquippedAccessoryId(dressingSlot);
            AccessoryDef equippedDef = AccessoryCatalog.GetById(equippedId);

            var slotItems = AccessoryCatalog.GetBySlot(dressingSlot);
            float rowStep = Mathf.Min(0.082f, 0.52f / Mathf.Max(1, slotItems.Count));
            for (int i = 0; i < slotItems.Count; i++)
            {
                var item = slotItems[i];
                bool isEq = equippedId == item.id;
                int owned = progression != null ? progression.GetAccessoryOwnedCount(item.id) : 0;
                string holderName = "";
                int inUse = progression != null ? progression.GetAccessoryInUseCount(item.id, dressingSlot, gameManager?.roster, out holderName) : 0;
                bool hasSpare = owned > inUse;
                bool canAfford = cash >= item.yenCost;

                float y1 = 0.715f - i * rowStep;
                float y0 = y1 - (rowStep - 0.008f);

                string qtyTag = owned > 1 ? $" <color=#66DDFF>x{owned}</color>" : "";
                string rightTag = isEq
                    ? $"<color=#66FF99>ON</color>{qtyTag}"
                    : owned == 0
                        ? $"<color={(canAfford ? "#FFD766" : "#FF7788")}>¥{item.yenCost:N0}</color>"
                        : hasSpare
                            ? (owned > 1 ? $"<color=#66FF99>FREE {owned - inUse}/{owned}</color>" : "<color=#66FF99>FREE</color>")
                            : $"<color=#FF8899>IN USE {inUse}/{owned}</color>";

                float rowMaxX = owned > 0 ? 0.75f : 0.94f;
                CreateMakeoverListRow(left, item.name, rightTag, isEq, 0.06f, rowMaxX, y0, y1, () =>
                {
                    comingSoonNotice = null;
                    if (isEq)
                    {
                        sel.SetEquippedAccessoryId(dressingSlot, "");
                        progression?.SaveHostessState(sel);
                        progression?.SaveGame();
                        Redraw();
                        return;
                    }
                    if (owned == 0)
                    {
                        if (progression != null && progression.BuyAccessory(item.id, item.yenCost))
                        {
                            sel.SetEquippedAccessoryId(dressingSlot, item.id);
                            CabaretClub.Audio.ClubAudioEvents.Instance?.PlayDressingRoomFabricSwap();
                            progression.SaveHostessState(sel);
                            progression.SaveGame();
                            TriggerStyleSynergyCheck(sel);
                        }
                        else
                        {
                            comingSoonNotice = $"Need ¥{item.yenCost:N0} for {item.name}.";
                        }
                    }
                    else if (hasSpare)
                    {
                        sel.SetEquippedAccessoryId(dressingSlot, item.id);
                        CabaretClub.Audio.ClubAudioEvents.Instance?.PlayDressingRoomFabricSwap();
                        progression?.SaveHostessState(sel);
                        progression?.SaveGame();
                        TriggerStyleSynergyCheck(sel);
                    }
                    else
                    {
                        comingSoonNotice = $"All {owned}x {item.name} in use by {holderName}. Unequip first or buy +1.";
                    }
                    Redraw();
                });

                if (owned > 0)
                {
                    string buyCol = canAfford ? "#FFD766" : "#FF7788";
                    CreateMenuRow(left, $"<color={buyCol}>+1\n¥{item.yenCost / 1000}k</color>", false, y0, y1, () =>
                    {
                        comingSoonNotice = null;
                        if (progression != null && progression.BuyAccessory(item.id, item.yenCost))
                        {
                            if (!isEq && !hasSpare)
                            {
                                sel.SetEquippedAccessoryId(dressingSlot, item.id);
                                CabaretClub.Audio.ClubAudioEvents.Instance?.PlayDressingRoomFabricSwap();
                                progression.SaveHostessState(sel);
                                progression.SaveGame();
                                TriggerStyleSynergyCheck(sel);
                            }
                        }
                        else
                        {
                            comingSoonNotice = $"Need ¥{item.yenCost:N0} for +1 {item.name}.";
                        }
                        Redraw();
                    }, centerLabel: true);
                    var buyRt = left.GetChild(left.childCount - 1).GetComponent<RectTransform>();
                    buyRt.anchorMin = new Vector2(0.76f, y0); buyRt.anchorMax = new Vector2(0.94f, y1);
                }
            }

            // 3. Left Footer: OWNED Pill + Yen Badge + ACTIVE item
            var ownedBg = new GameObject("OwnedFooter", typeof(RectTransform), typeof(Image));
            ownedBg.transform.SetParent(left, false);
            var ort = ownedBg.GetComponent<RectTransform>();
            ort.anchorMin = new Vector2(0.06f, 0.045f); ort.anchorMax = new Vector2(0.94f, 0.165f);
            ort.offsetMin = Vector2.zero; ort.offsetMax = Vector2.zero;
            ownedBg.GetComponent<Image>().color = new Color(0.08f, 0.01f, 0.04f, 0.78f);

            var ownedPill = new GameObject("OwnedPill", typeof(RectTransform), typeof(Image));
            ownedPill.transform.SetParent(ownedBg.transform, false);
            var oprt = ownedPill.GetComponent<RectTransform>();
            oprt.anchorMin = new Vector2(0.04f, 0.56f); oprt.anchorMax = new Vector2(0.32f, 0.88f);
            oprt.offsetMin = Vector2.zero; oprt.offsetMax = Vector2.zero;
            ownedPill.GetComponent<Image>().color = new Color(0.92f, 0.88f, 0.92f, 0.92f);
            CabaretMenuChrome.MakeTMP(ownedPill.transform, "<b>OWNED</b>", 13, new Color(0.16f, 0.04f, 0.10f), Vector2.zero, Vector2.one, TextAlignmentOptions.Center);

            CabaretMenuChrome.MakeTMP(ownedBg.transform, $"<b>¥{cash:N0}</b>", 20, new Color(1f, 0.88f, 0.45f),
                new Vector2(0.34f, 0.52f), new Vector2(0.95f, 0.92f), TextAlignmentOptions.MidlineRight);

            var yenFootSp = CabaretMenuChrome.LoadMakeoverSprite("Makeover_YenBadge");
            if (yenFootSp != null)
            {
                var yfGo = new GameObject("FooterYenBadge", typeof(RectTransform), typeof(Image));
                yfGo.transform.SetParent(ownedBg.transform, false);
                var yfrt = yfGo.GetComponent<RectTransform>();
                yfrt.anchorMin = new Vector2(0.05f, 0.12f); yfrt.anchorMax = new Vector2(0.16f, 0.46f);
                yfrt.offsetMin = Vector2.zero; yfrt.offsetMax = Vector2.zero;
                var yfImg = yfGo.GetComponent<Image>();
                yfImg.sprite = yenFootSp; yfImg.preserveAspect = true; yfImg.raycastTarget = false;
            }
            CabaretMenuChrome.MakeTMP(ownedBg.transform, $"<b>{(equippedDef != null ? equippedDef.name : "None equipped")}</b>", 15, Color.white,
                new Vector2(0.20f, 0.10f), new Vector2(0.95f, 0.48f), TextAlignmentOptions.MidlineRight);

            CabaretMenuChrome.AddMakeoverGoldFrameOverlay(left);

            // 4. Center Panel: Crimson Velvet Curtain + Bokeh Backdrop -> Live 3D Stage -> Ornate Gold Arch Overlay
            var curtainGo = new GameObject("StageCurtainBackdrop", typeof(RectTransform), typeof(Image));
            curtainGo.transform.SetParent(center, false);
            var curtRt = curtainGo.GetComponent<RectTransform>();
            curtRt.anchorMin = new Vector2(0.02f, 0.02f); curtRt.anchorMax = new Vector2(0.98f, 0.98f);
            curtRt.offsetMin = Vector2.zero; curtRt.offsetMax = Vector2.zero;
            var curtImg = curtainGo.GetComponent<Image>();
            var curtSp = CabaretMenuChrome.LoadMakeoverSprite("Makeover_StageCurtain");
            if (curtSp != null) curtImg.sprite = curtSp;
            else curtImg.color = new Color(0.45f, 0.04f, 0.16f, 1f);
            curtImg.raycastTarget = false;

            if (dressUpStage == null)
                dressUpStage = gameObject.AddComponent<DressUpStageController>();
            dressUpStage.ShowStage();
            dressUpStage.ShowHeadliner(sel, dressingCloseup);

            var viewGo = new GameObject("DressUpStageView", typeof(RectTransform), typeof(RawImage), typeof(DressUpDragRotator));
            viewGo.transform.SetParent(center, false);
            var vrt = viewGo.GetComponent<RectTransform>();
            vrt.anchorMin = new Vector2(0.02f, 0.02f); vrt.anchorMax = new Vector2(0.98f, 0.98f);
            vrt.offsetMin = Vector2.zero; vrt.offsetMax = Vector2.zero;
            viewGo.GetComponent<RawImage>().texture = dressUpStage.Texture;
            viewGo.GetComponent<DressUpDragRotator>().stage = dressUpStage;

            CabaretMenuChrome.AddMakeoverCenterArchOverlay(center);

            if (!string.IsNullOrEmpty(styleSynergyTitle) && styleSynergyHostessId == sel.id && Time.unscaledTime < styleSynergyExpiresAt)
            {
                var synBg = new GameObject("StyleSynergyBanner", typeof(RectTransform), typeof(Image));
                synBg.transform.SetParent(center, false);
                var srt = synBg.GetComponent<RectTransform>();
                srt.anchorMin = new Vector2(0.06f, 0.04f); srt.anchorMax = new Vector2(0.94f, 0.165f);
                srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
                var sImg = synBg.GetComponent<Image>();
                sImg.color = new Color(0.11f, 0.02f, 0.07f, 0.94f);
                sImg.raycastTarget = false;
                var sOut = synBg.AddComponent<Outline>();
                sOut.effectColor = new Color(0.94f, 0.78f, 0.36f, 0.95f);
                sOut.effectDistance = new Vector2(2f, -2f);

                CabaretMenuChrome.MakeTMP(synBg.transform, $"<b>{styleSynergyTitle}</b>", 16, new Color(1f, 0.88f, 0.45f),
                    new Vector2(0.04f, 0.52f), new Vector2(0.96f, 0.95f), TextAlignmentOptions.Center);
                CabaretMenuChrome.MakeTMP(synBg.transform, $"<i>\"{styleSynergyQuote}\"</i>", 13, new Color(0.98f, 0.94f, 0.90f),
                    new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.52f), TextAlignmentOptions.Center);
            }
            else if (!string.IsNullOrEmpty(comingSoonNotice))
            {
                BuildNoticeBanner(center, "NoticeBanner", new Vector2(0.08f, 0.05f), new Vector2(0.92f, 0.13f),
                    Resources.Load<Sprite>("UI/Studio_HairlineBox"), comingSoonNotice, 14, singleLine: true);
            }

            // 5. Right Panel: Headliner Profile Card + Gold Frame + Save & Back
            CabaretMenuChrome.BuildMakeoverProfileCard(right, sel);

            DrawPromptBar(right, new (string, Action)[] {
                ("Save & Back", () => { comingSoonNotice = null; progression?.SaveHostessState(sel); progression?.SaveGame(); state = ScreenState.DressingPicker; Redraw(); })
            });
            CabaretMenuChrome.AddMakeoverGoldFrameOverlay(right);

            if (!PlayerPrefs.HasKey("CabaretClub_DressingTutorialDone") && !StorylineCutscenePlayer.IsPlaying)
            {
                (string title, string body, Vector2 cardMin, Vector2 cardMax)[] dSteps =
                {
                    ("DRESSING ROOM · LOOKS & TRAITS",
                     "Equipping outfits, hair & accessories boosts <b>Looks</b> (Cute, Funny, Sexy, Classy) to match guests in your district!",
                     new Vector2(0.28f, 0.56f), new Vector2(0.72f, 0.80f)),
                    ("STYLE SYNERGY BONUSES",
                     "Matching complementary outfit, hair & accessory themes triggers a <b>Style Synergy</b> bonus for extra charm!",
                     new Vector2(0.28f, 0.56f), new Vector2(0.72f, 0.80f)),
                    ("BUY, EQUIP & SAVE",
                     "Items cost <b>Yen (¥)</b>—tap any shortage banner to visit the Store. Tap <b>Save & Back</b> when ready!",
                     new Vector2(0.28f, 0.22f), new Vector2(0.72f, 0.46f)),
                };
                dressingTourStep = Mathf.Clamp(dressingTourStep, 0, dSteps.Length - 1);
                var ds = dSteps[dressingTourStep];
                DrawMenuTourOverlay(ds.title, ds.body, dressingTourStep, dSteps.Length, ds.cardMin, ds.cardMax,
                    () =>
                    {
                        if (dressingTourStep + 1 >= dSteps.Length)
                        {
                            PlayerPrefs.SetInt("CabaretClub_DressingTutorialDone", 1);
                            PlayerPrefs.Save();
                            dressingTourStep = 0;
                        }
                        else dressingTourStep++;
                        Redraw();
                    },
                    () =>
                    {
                        PlayerPrefs.SetInt("CabaretClub_DressingTutorialDone", 1);
                        PlayerPrefs.Save();
                        dressingTourStep = 0;
                        Redraw();
                    });
            }
        }

        private void TriggerStyleSynergyCheck(HostessData h)
        {
            if (h == null) return;
            float bold = h.GetEffectiveLookAppeal(AppealTrait.Sexy);
            float eleg = h.GetEffectiveLookAppeal(AppealTrait.Beauty);
            float sweet = h.GetEffectiveLookAppeal(AppealTrait.Cute);
            float play = h.GetEffectiveLookAppeal(AppealTrait.Funny);

            float bestVal = bold;
            AppealTrait bestTrait = AppealTrait.Sexy;
            if (eleg > bestVal) { bestVal = eleg; bestTrait = AppealTrait.Beauty; }
            if (sweet > bestVal) { bestVal = sweet; bestTrait = AppealTrait.Cute; }
            if (play > bestVal) { bestVal = play; bestTrait = AppealTrait.Funny; }

            if (bestVal < 80f)
            {
                styleSynergyTitle = null;
                return;
            }

            styleSynergyHostessId = h.id;
            styleSynergyExpiresAt = Time.unscaledTime + 4.5f;
            styleSynergyTitle = bestTrait switch
            {
                AppealTrait.Sexy   => $"✦ BOLD SHOWSTOPPER ({Mathf.RoundToInt(bestVal)}) ✦",
                AppealTrait.Beauty => $"✦ ELEGANT ICON ({Mathf.RoundToInt(bestVal)}) ✦",
                AppealTrait.Cute   => $"✦ SWEET CHARMER ({Mathf.RoundToInt(bestVal)}) ✦",
                _                  => $"✦ PLAYFUL SPARK ({Mathf.RoundToInt(bestVal)}) ✦"
            };
            styleSynergyQuote = h.id switch
            {
                "hos_01" or "h1" => "Ooh, this look feels electric—every booth is gonna stare!",
                "hos_02" or "h2" => "Refined, timeless, and unforgettable. Tonight belongs to us.",
                "hos_03" or "h3" => "Hehe, nailed it! Bet I break my tip record in this!",
                "hos_04" or "h4" => "Now *this* commands the room. Pour the vintage champagne.",
                "hos_05" or "h5" => "Eek, I love it! The regulars are going to melt!",
                "hos_06" or "h6" => "Sharp and poised—executive guests won't stand a chance.",
                "hos_07" or "h7" => "Now we're talking! Watch me turn heads all night.",
                "hos_08" or "h8" => "Like moonlight over Ginza... perfection.",
                _                => "This style is a showstopper—let's open the doors!"
            };

            var voice = ClubSceneServices.Get<CabaretClub.Audio.HostessVoiceManager>(true);
            voice?.PlayGreeting(h.id);
        }

        private static RectTransform CreateMakeoverListRow(RectTransform parent, string label, string rightTag, bool selected, float xMin, float xMax, float yMin, float yMax, Action onClick, bool centerLabel = false)
        {
            var row = new GameObject($"MakeoverRow_{label}", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var rrt = row.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(xMin, yMin); rrt.anchorMax = new Vector2(xMax, yMax);
            rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;

            var img = row.AddComponent<Image>();
            var hiSp = CabaretMenuChrome.LoadMakeoverSprite("Makeover_RowHighlight");
            if (selected)
            {
                if (hiSp != null) { img.sprite = hiSp; img.color = Color.white; }
                else img.color = CabaretMenuChrome.MagentaSel;
            }
            else
            {
                // Borderless floating row over velvet argyle (no box around unselected items!)
                img.color = new Color(1f, 1f, 1f, 0.01f);
            }

            var btn = row.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor      = img.color;
            cb.highlightedColor = selected ? Color.white : new Color(0.92f, 0.22f, 0.56f, 0.42f);
            cb.pressedColor     = new Color(0.78f, 0.14f, 0.44f, 0.85f);
            cb.selectedColor    = img.color;
            btn.colors = cb;
            btn.onClick.AddListener(() => onClick?.Invoke());

            float leftInset = (!centerLabel && selected) ? 0.10f : 0.03f;
            float rightLimit = string.IsNullOrEmpty(rightTag) ? 0.97f : 0.68f;
            var align = centerLabel ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            var txt = CabaretMenuChrome.MakeTMP(row.transform, label, 18, new Color(0.99f, 0.96f, 0.98f),
                new Vector2(centerLabel ? 0.02f : leftInset, 0.04f), new Vector2(centerLabel ? 0.98f : rightLimit, 0.96f), align);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 12f;
            txt.fontSizeMax = 19f;

            if (!string.IsNullOrEmpty(rightTag))
            {
                var rtxt = CabaretMenuChrome.MakeTMP(row.transform, rightTag, 15, Color.white,
                    new Vector2(0.66f, 0.04f), new Vector2(0.97f, 0.96f), TextAlignmentOptions.MidlineRight);
                rtxt.enableAutoSizing = true;
                rtxt.fontSizeMin = 11f;
                rtxt.fontSizeMax = 16f;
            }
            return rrt;
        }

        // =====================================================================
    }
}
