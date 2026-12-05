using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;

namespace CabaretClub.UI
{
    /// <summary>
    /// Full-screen Hostess Lineup & Stats UI (Classic Cabaret Club style).
    /// Left column: 8 Active Standby Slots (with empty spaces you can fill or clear).
    /// Right column: Scrollable roster of Platinum 6 + all 40 varietals.
    /// Bottom bar: BACK and OK buttons.
    /// </summary>
    public class HostessRosterPanelUI : MonoBehaviour
    {
        public GameObject panelRoot;
        public Transform contentContainer;
        public ClubGameManager gameManager;
        public CabaretFullUIManager fullUI;

        private GameObject lineupSlotsRoot;
        private GameObject bottomBarRoot;
        private List<string> initialLineupBackup;

        public void OpenRoster()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
                if (panelRoot.TryGetComponent<RectTransform>(out var prt))
                {
                    prt.anchorMin = new Vector2(0.03f, 0.04f);
                    prt.anchorMax = new Vector2(0.97f, 0.96f);
                    prt.offsetMin = Vector2.zero;
                    prt.offsetMax = Vector2.zero;
                }
            }
            if (fullUI == null)
                fullUI = FindAnyObjectByType<CabaretFullUIManager>(FindObjectsInactive.Include);
            fullUI?.SetOfficeVisible(false);

            if (gameManager != null)
            {
                if (gameManager.activeLineupIds.Count == 0)
                    gameManager.LoadActiveLineupFromPrefs();
                initialLineupBackup = new List<string>(gameManager.activeLineupIds);
            }

            LayoutLineupColumns();
            RebuildCards();
        }

        public void CloseRoster()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (fullUI == null)
                fullUI = FindAnyObjectByType<CabaretFullUIManager>(FindObjectsInactive.Include);
            fullUI?.SetOfficeVisible(true);
        }

        private void CancelAndBack()
        {
            if (gameManager != null && initialLineupBackup != null)
            {
                gameManager.activeLineupIds = new List<string>(initialLineupBackup);
                gameManager.SaveActiveLineupToPrefs();
                var bench = FindAnyObjectByType<HostessBenchUI>(FindObjectsInactive.Include);
                bench?.RefreshBenchBindings();
            }
            CloseRoster();
        }

        private void ConfirmAndOk()
        {
            if (gameManager != null)
            {
                if (gameManager.activeLineupIds.Count == 0 && gameManager.roster.Count > 0)
                {
                    for (int i = 0; i < gameManager.roster.Count && gameManager.activeLineupIds.Count < ClubGameManager.MaxStandbyLineup; i++)
                        if (gameManager.roster[i] != null)
                            gameManager.activeLineupIds.Add(gameManager.roster[i].id);
                }
                gameManager.SaveActiveLineupToPrefs();
                var bench = FindAnyObjectByType<HostessBenchUI>(FindObjectsInactive.Include);
                bench?.RefreshBenchBindings();
            }
            CloseRoster();
        }

        private void LayoutLineupColumns()
        {
            if (panelRoot == null) return;

            // Move the ScrollView (parent of Viewport -> contentContainer) to the right 61%
            if (contentContainer != null)
            {
                Transform scrollTr = contentContainer.parent != null && contentContainer.parent.parent != null
                    ? contentContainer.parent.parent
                    : contentContainer.parent;
                if (scrollTr != null && scrollTr != panelRoot.transform && scrollTr.TryGetComponent<RectTransform>(out var srt))
                {
                    srt.anchorMin = new Vector2(0.37f, 0.13f);
                    srt.anchorMax = new Vector2(0.98f, 0.89f);
                    srt.offsetMin = Vector2.zero;
                    srt.offsetMax = Vector2.zero;
                }
            }

            // Left Column: 8 Standby Lineup Slots
            if (lineupSlotsRoot == null)
            {
                lineupSlotsRoot = new GameObject("ActiveLineup8Slots", typeof(RectTransform));
                lineupSlotsRoot.transform.SetParent(panelRoot.transform, false);
                var lrt = lineupSlotsRoot.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0.02f, 0.13f);
                lrt.anchorMax = new Vector2(0.35f, 0.89f);
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;
                var bg = lineupSlotsRoot.AddComponent<Image>();
                bg.color = new Color(0.06f, 0.03f, 0.08f, 0.90f);
                var vlg = lineupSlotsRoot.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 4f;
                vlg.padding = new RectOffset(6, 6, 6, 6);
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = true;
            }

            // Bottom Bar: BACK + OK buttons
            if (bottomBarRoot == null)
            {
                bottomBarRoot = new GameObject("LineupBottomBar", typeof(RectTransform));
                bottomBarRoot.transform.SetParent(panelRoot.transform, false);
                var brt = bottomBarRoot.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.02f, 0.02f);
                brt.anchorMax = new Vector2(0.98f, 0.11f);
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;
                var hlg = bottomBarRoot.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 16f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;
            }
        }

        private void RebuildLineupColumnAndFooter(Material crispMat)
        {
            if (gameManager == null) return;

            if (lineupSlotsRoot != null)
            {
                for (int i = lineupSlotsRoot.transform.childCount - 1; i >= 0; i--)
                    Destroy(lineupSlotsRoot.transform.GetChild(i).gameObject);

                var hdr = new GameObject("Header", typeof(RectTransform));
                hdr.transform.SetParent(lineupSlotsRoot.transform, false);
                var hdrTmp = hdr.AddComponent<TextMeshProUGUI>();
                hdrTmp.text = $"STANDBY LINEUP ({gameManager.activeLineupIds.Count} / {ClubGameManager.MaxStandbyLineup})";
                hdrTmp.fontSize = 16;
                hdrTmp.fontStyle = FontStyles.Bold;
                hdrTmp.alignment = TextAlignmentOptions.Center;
                hdrTmp.color = new Color(1f, 0.88f, 0.45f);
                if (crispMat != null) hdrTmp.fontSharedMaterial = crispMat;

                for (int s = 0; s < ClubGameManager.MaxStandbyLineup; s++)
                {
                    int slotIdx = s;
                    bool hasGirl = s < gameManager.activeLineupIds.Count;
                    HostessData h = hasGirl ? gameManager.roster.Find(x => x != null && x.id == gameManager.activeLineupIds[s]) : null;

                    var slotObj = new GameObject($"StandbySlot_{s + 1}", typeof(RectTransform));
                    slotObj.transform.SetParent(lineupSlotsRoot.transform, false);
                    var sBg = slotObj.AddComponent<Image>();
                    sBg.color = h != null ? new Color(0.16f, 0.09f, 0.18f, 0.96f) : new Color(0.08f, 0.06f, 0.10f, 0.72f);

                    if (h != null)
                    {
                        var port = new GameObject("Portrait", typeof(RectTransform));
                        port.transform.SetParent(slotObj.transform, false);
                        SetAnchors(port, new Vector2(0.02f, 0.08f), new Vector2(0.18f, 0.92f));
                        var pImg = port.AddComponent<Image>();
                        pImg.preserveAspect = true;
                        pImg.sprite = PortraitCache.Get(h.id, s);

                        MakeText(slotObj.transform, $"{s + 1}. {h.displayName} (Lv.{h.level})", 14, Color.white, new Vector2(0.20f, 0.08f), new Vector2(0.74f, 0.92f), TextAlignmentOptions.Left, crispMat);

                        var rmObj = new GameObject("RemoveBtn", typeof(RectTransform));
                        rmObj.transform.SetParent(slotObj.transform, false);
                        SetAnchors(rmObj, new Vector2(0.76f, 0.16f), new Vector2(0.98f, 0.84f));
                        var rmImg = rmObj.AddComponent<Image>();
                        rmImg.color = new Color(0.72f, 0.16f, 0.24f);
                        var rmBtn = rmObj.AddComponent<Button>();
                        rmBtn.onClick.AddListener(() =>
                        {
                            gameManager.RemoveFromActiveLineup(slotIdx);
                            RebuildCards();
                        });
                        MakeText(rmObj.transform, "REMOVE", 12, Color.white, Vector2.zero, Vector2.one, TextAlignmentOptions.Center, crispMat);
                    }
                    else
                    {
                        MakeText(slotObj.transform, $"{s + 1}. [ EMPTY SLOT — ADD FROM RIGHT ]", 13, new Color(0.60f, 0.56f, 0.65f), new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), TextAlignmentOptions.Center, crispMat);
                    }
                }
            }

            if (bottomBarRoot != null)
            {
                for (int i = bottomBarRoot.transform.childCount - 1; i >= 0; i--)
                    Destroy(bottomBarRoot.transform.GetChild(i).gameObject);

                CreateFooterBtn(bottomBarRoot.transform, "BACK (CANCEL)", new Color(0.26f, 0.16f, 0.24f), true, CancelAndBack, crispMat);
                bool canOk = gameManager.activeLineupIds.Count > 0;
                CreateFooterBtn(bottomBarRoot.transform, canOk ? $"OK — CONFIRM LINEUP ({gameManager.activeLineupIds.Count}/8)" : "SELECT AT LEAST 1 HOSTESS", new Color(0.18f, 0.64f, 0.34f), canOk, ConfirmAndOk, crispMat);
            }
        }

        private static void CreateFooterBtn(Transform parent, string label, Color col, bool interactable, UnityEngine.Events.UnityAction onClick, Material crispMat)
        {
            var btnObj = new GameObject("FooterBtn", typeof(RectTransform));
            btnObj.transform.SetParent(parent, false);
            var img = btnObj.AddComponent<Image>();
            img.color = interactable ? col : new Color(0.25f, 0.25f, 0.28f);
            var btn = btnObj.AddComponent<Button>();
            btn.interactable = interactable;
            btn.onClick.AddListener(onClick);
            MakeText(btnObj.transform, label, 18, Color.white, Vector2.zero, Vector2.one, TextAlignmentOptions.Center, crispMat);
        }

        public void RebuildCards()
        {
            if (contentContainer == null || gameManager == null) return;
            for (int i = contentContainer.childCount - 1; i >= 0; i--)
                Destroy(contentContainer.GetChild(i).gameObject);

            var cardSprite = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            var trackSprite = Resources.Load<Sprite>("UI/Studio_GaugeTrack");
            var fillSprite = Resources.Load<Sprite>("UI/Studio_GaugeFill");
            var btnSelected = Resources.Load<Sprite>("UI/Studio_SelectedRow");
            var crispMat = Resources.Load<Material>("UI/Studio_TMP_Crisp");
            RebuildLineupColumnAndFooter(crispMat);

            for (int i = 0; i < gameManager.roster.Count; i++)
            {
                var h = gameManager.roster[i];
                var card = new GameObject($"RosterCard_{h.id}", typeof(RectTransform));
                card.transform.SetParent(contentContainer, false);
                var le = card.AddComponent<LayoutElement>();
                le.minHeight = 148f;
                le.preferredHeight = 148f;

                var bg = card.AddComponent<Image>();
                if (cardSprite != null) { bg.sprite = cardSprite; bg.type = Image.Type.Sliced; bg.color = Color.white; }
                else bg.color = new Color(0.08f, 0.03f, 0.05f, 0.90f);

                // Portrait (zero-GC via PortraitCache)
                var portObj = new GameObject("Portrait", typeof(RectTransform));
                portObj.transform.SetParent(card.transform, false);
                SetAnchors(portObj, new Vector2(0.02f, 0.10f), new Vector2(0.16f, 0.90f));
                var pImg = portObj.AddComponent<Image>();
                pImg.preserveAspect = true;
                var sp = PortraitCache.Get(h.id, i);
                if (sp != null) pImg.sprite = sp;

                // Name + Rank Badge (Platinum 6 vs Gold/Silver/Bronze recruits)
                bool isPlat = CabaretMenuChrome.IsHeadliner(h.id);
                var recProf = RecruitRosterCatalog.FindById(h.id);
                string rank = isPlat ? "HEADLINER" : recProf != null ? recProf.tier.ToString().ToUpperInvariant() : "HOSTESS";
                Color rankCol = isPlat ? new Color(0.85f, 0.96f, 1f)
                    : recProf != null && recProf.tier == RecruitTier.Gold ? new Color(1f, 0.84f, 0f)
                    : recProf != null && recProf.tier == RecruitTier.Silver ? new Color(0.82f, 0.84f, 0.90f)
                    : new Color(0.85f, 0.58f, 0.35f);
                MakeText(card.transform, $"{h.displayName}  <size=14><color=#FFF5E4>Lv.{h.level} · Max {h.maxStatCap}</color></size>", 20, new Color(1f, 0.92f, 0.65f), new Vector2(0.18f, 0.72f), new Vector2(0.56f, 0.96f), TextAlignmentOptions.Left, crispMat);
                MakeText(card.transform, rank, 15, rankCol, new Vector2(0.57f, 0.74f), new Vector2(0.76f, 0.94f), TextAlignmentOptions.Center, crispMat);

                // 5 Horizontal Color-Coded Razor-Thin Stat Bars (Using Effective Service Stats!)
                MakeStatBar(card.transform, "HP",    h.maxStamina > 0 ? h.currentStamina / h.maxStamina : 1f, new Color(1.00f, 0.52f, 0.14f), new Vector2(0.18f, 0.52f), new Vector2(0.46f, 0.68f), trackSprite, fillSprite, crispMat);
                MakeStatBar(card.transform, "BANTER",  h.GetEffectiveServiceStat(ServiceStat.Talk)  / 100f, new Color(0.22f, 0.78f, 1.00f), new Vector2(0.48f, 0.52f), new Vector2(0.76f, 0.68f), trackSprite, fillSprite, crispMat);
                MakeStatBar(card.transform, "ENERGY",  h.GetEffectiveServiceStat(ServiceStat.Party) / 100f, new Color(1.00f, 0.86f, 0.22f), new Vector2(0.18f, 0.32f), new Vector2(0.46f, 0.48f), trackSprite, fillSprite, crispMat);
                MakeStatBar(card.transform, "ROMANCE", h.GetEffectiveServiceStat(ServiceStat.Love)  / 100f, new Color(1.00f, 0.24f, 0.62f), new Vector2(0.48f, 0.32f), new Vector2(0.76f, 0.48f), trackSprite, fillSprite, crispMat);
                MakeStatBar(card.transform, "SERVICE", h.GetEffectiveServiceStat(ServiceStat.Skill) / 100f, new Color(0.24f, 0.90f, 0.42f), new Vector2(0.18f, 0.12f), new Vector2(0.46f, 0.28f), trackSprite, fillSprite, crispMat);

                // 4 Looks Ratings (Authentic Classic Cabaret ◎ / ○ / △ / ✕ symbols!)
                string sSym = HostessData.GetLookRankSymbol(h.GetEffectiveLookAppeal(AppealTrait.Sexy));
                string bSym = HostessData.GetLookRankSymbol(h.GetEffectiveLookAppeal(AppealTrait.Beauty));
                string cSym = HostessData.GetLookRankSymbol(h.GetEffectiveLookAppeal(AppealTrait.Cute));
                string fSym = HostessData.GetLookRankSymbol(h.GetEffectiveLookAppeal(AppealTrait.Funny));
                string looks = $"Bold {sSym}   Elegant {bSym}   Sweet {cSym}   Playful {fSym}";
                MakeText(card.transform, looks, 14, new Color(0.96f, 0.94f, 0.90f), new Vector2(0.48f, 0.08f), new Vector2(0.78f, 0.28f), TextAlignmentOptions.Left, crispMat);

                // Lineup Standby Toggle (Pick up to 8 for the Standby Bench)
                bool inLineup = gameManager.IsInActiveLineup(h.id);
                int lineupCount = gameManager.activeLineupIds.Count;
                var lineupBtnObj = new GameObject("LineupToggleBtn", typeof(RectTransform));
                lineupBtnObj.transform.SetParent(card.transform, false);
                SetAnchors(lineupBtnObj, new Vector2(0.80f, 0.54f), new Vector2(0.97f, 0.90f));
                var lbImg = lineupBtnObj.AddComponent<Image>();
                if (btnSelected != null) { lbImg.sprite = btnSelected; lbImg.type = Image.Type.Sliced; }
                lbImg.color = inLineup ? new Color(0.24f, 0.85f, 0.45f) : (lineupCount < ClubGameManager.MaxStandbyLineup ? new Color(0.32f, 0.58f, 0.95f) : new Color(0.35f, 0.35f, 0.40f));
                var lbBtn = lineupBtnObj.AddComponent<Button>();
                lbBtn.interactable = inLineup ? (lineupCount > 1) : (lineupCount < ClubGameManager.MaxStandbyLineup);
                lineupBtnObj.AddComponent<StudioButtonPolish>();
                string lbTxt = inLineup ? $"BENCH ({lineupCount}/8)" : (lineupCount < ClubGameManager.MaxStandbyLineup ? $"+ ADD ({lineupCount}/8)" : "BENCH FULL");
                MakeText(lineupBtnObj.transform, lbTxt, 14, Color.white, Vector2.zero, Vector2.one, TextAlignmentOptions.Center, crispMat);
                var capturedLineup = h;
                lbBtn.onClick.AddListener(() =>
                {
                    if (gameManager.ToggleActiveLineup(capturedLineup.id))
                    {
                        var bench = FindAnyObjectByType<HostessBenchUI>(FindObjectsInactive.Include);
                        bench?.RefreshBenchBindings();
                        RebuildCards();
                    }
                });

                // Quick Dress-Up / Rest Action Button
                var btnObj = new GameObject("ActionBtn", typeof(RectTransform));
                btnObj.transform.SetParent(card.transform, false);
                SetAnchors(btnObj, new Vector2(0.80f, 0.12f), new Vector2(0.97f, 0.48f));
                var bImg = btnObj.AddComponent<Image>();
                if (btnSelected != null) { bImg.sprite = btnSelected; bImg.type = Image.Type.Sliced; bImg.color = Color.white; }
                else bImg.color = new Color(0.9f, 0.68f, 0.12f);
                var btn = btnObj.AddComponent<Button>();
                btnObj.AddComponent<StudioButtonPolish>();
                bool needsRest = h.currentStamina < h.maxStamina * 0.9f;
                MakeText(btnObj.transform, needsRest ? "REST" : "DRESS", 16, Color.white, Vector2.zero, Vector2.one, TextAlignmentOptions.Center, crispMat);
                var captured = h;
                btn.onClick.AddListener(() =>
                {
                    if (needsRest)
                    {
                        captured.currentStamina = captured.maxStamina;
                        if (fullUI != null && fullUI.progression != null)
                            fullUI.progression.SaveHostessState(captured, 0);
                        else
                        {
                            PlayerPrefs.SetInt($"KOC_Fatigue_{captured.id}", 0);
                            captured.SaveProgressToPrefs();
                        }
                        fullUI?.progression?.SaveGame();
                        RebuildCards();
                    }
                });
            }
            CabaretUITheme.ApplyToHierarchy(contentContainer);
        }

        private static string Rating(int val) => val >= 85 ? "S" : val >= 68 ? "A" : val >= 50 ? "B" : "C";

        private static void MakeStatBar(Transform parent, string label, float norm, Color col, Vector2 min, Vector2 max, Sprite track, Sprite fill, Material crispMat)
        {
            var row = new GameObject($"Stat_{label}", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            SetAnchors(row, min, max);
            MakeText(row.transform, label, 12, col, new Vector2(0f, 0f), new Vector2(0.28f, 1f), TextAlignmentOptions.Left, crispMat);

            var bgObj = new GameObject("Track", typeof(RectTransform));
            bgObj.transform.SetParent(row.transform, false);
            SetAnchors(bgObj, new Vector2(0.30f, 0.24f), new Vector2(1f, 0.76f));
            var bgImg = bgObj.AddComponent<Image>();
            if (track != null) { bgImg.sprite = track; bgImg.type = Image.Type.Sliced; }
            else bgImg.color = new Color(0.08f, 0.03f, 0.06f, 0.95f);

            var fillObj = new GameObject("Fill", typeof(RectTransform));
            fillObj.transform.SetParent(bgObj.transform, false);
            SetAnchors(fillObj, Vector2.zero, new Vector2(Mathf.Clamp01(norm), 1f));
            var fImg = fillObj.AddComponent<Image>();
            if (fill != null) { fImg.sprite = fill; fImg.type = Image.Type.Sliced; }
            fImg.color = col;
        }

        private static void MakeText(Transform parent, string text, float size, Color col, Vector2 min, Vector2 max, TextAlignmentOptions align, Material crispMat)
        {
            var obj = new GameObject("Txt", typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            SetAnchors(obj, min, max);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = col;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = align;
            tmp.extraPadding = true;
            if (crispMat != null) tmp.fontSharedMaterial = crispMat;
        }

        private static void SetAnchors(GameObject obj, Vector2 min, Vector2 max)
        {
            var rt = obj.GetComponent<RectTransform>();
            if (rt == null) rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }
    }
}
