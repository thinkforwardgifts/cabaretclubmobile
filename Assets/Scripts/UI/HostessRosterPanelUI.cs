using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;

namespace CabaretClub.UI
{
    /// <summary>
    /// Scrollable vertical Hostess Roster & Stats UI (Yakuza 0 Cabaret Club Czar style).
    /// Displays framed portraits, Platinum/Gold/Silver/Bronze rank badges,
    /// 5 color-coded stat bars (HP, Talk, Party, Love, Skill), and 4 Looks ratings.
    /// </summary>
    public class HostessRosterPanelUI : MonoBehaviour
    {
        public GameObject panelRoot;
        public Transform contentContainer;
        public ClubGameManager gameManager;
        public CabaretFullUIManager fullUI;

        public void OpenRoster()
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            RebuildCards();
        }

        public void CloseRoster()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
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

                // Name + Rank Badge
                string rank = i < 5 ? "PLATINUM" : i < 10 ? "GOLD" : i < 16 ? "SILVER" : "BRONZE";
                Color rankCol = i < 5 ? new Color(0.85f, 0.96f, 1f) : i < 10 ? new Color(1f, 0.84f, 0f) : i < 16 ? new Color(0.82f, 0.84f, 0.90f) : new Color(0.85f, 0.58f, 0.35f);
                MakeText(card.transform, $"{h.displayName}  <size=14><color=#FFF5E4>Lv.{h.level}</color></size>", 22, new Color(1f, 0.92f, 0.65f), new Vector2(0.18f, 0.72f), new Vector2(0.56f, 0.96f), TextAlignmentOptions.Left, crispMat);
                MakeText(card.transform, rank, 15, rankCol, new Vector2(0.57f, 0.74f), new Vector2(0.76f, 0.94f), TextAlignmentOptions.Center, crispMat);

                // 5 Horizontal Color-Coded Razor-Thin Stat Bars (Using Effective Service Stats!)
                MakeStatBar(card.transform, "HP",    h.maxStamina > 0 ? h.currentStamina / h.maxStamina : 1f, new Color(1.00f, 0.52f, 0.14f), new Vector2(0.18f, 0.52f), new Vector2(0.46f, 0.68f), trackSprite, fillSprite, crispMat);
                MakeStatBar(card.transform, "TALK",  h.GetEffectiveServiceStat(ServiceStat.Talk)  / 100f, new Color(0.22f, 0.78f, 1.00f), new Vector2(0.48f, 0.52f), new Vector2(0.76f, 0.68f), trackSprite, fillSprite, crispMat);
                MakeStatBar(card.transform, "PARTY", h.GetEffectiveServiceStat(ServiceStat.Party) / 100f, new Color(1.00f, 0.86f, 0.22f), new Vector2(0.18f, 0.32f), new Vector2(0.46f, 0.48f), trackSprite, fillSprite, crispMat);
                MakeStatBar(card.transform, "LOVE",  h.GetEffectiveServiceStat(ServiceStat.Love)  / 100f, new Color(1.00f, 0.24f, 0.62f), new Vector2(0.48f, 0.32f), new Vector2(0.76f, 0.48f), trackSprite, fillSprite, crispMat);
                MakeStatBar(card.transform, "SKILL", h.GetEffectiveServiceStat(ServiceStat.Skill) / 100f, new Color(0.24f, 0.90f, 0.42f), new Vector2(0.18f, 0.12f), new Vector2(0.46f, 0.28f), trackSprite, fillSprite, crispMat);

                // 4 Looks Ratings (Authentic Yakuza 0 ◎ / ○ / △ / ✕ symbols!)
                string sSym = HostessData.GetLookRankSymbol(h.GetEffectiveLookAppeal(AppealTrait.Sexy));
                string bSym = HostessData.GetLookRankSymbol(h.GetEffectiveLookAppeal(AppealTrait.Beauty));
                string cSym = HostessData.GetLookRankSymbol(h.GetEffectiveLookAppeal(AppealTrait.Cute));
                string fSym = HostessData.GetLookRankSymbol(h.GetEffectiveLookAppeal(AppealTrait.Funny));
                string looks = $"Sexy {sSym}   Beauty {bSym}   Cute {cSym}   Funny {fSym}";
                MakeText(card.transform, looks, 14, new Color(0.96f, 0.94f, 0.90f), new Vector2(0.48f, 0.08f), new Vector2(0.78f, 0.28f), TextAlignmentOptions.Left, crispMat);

                // Quick Dress-Up / Rest Action Button
                var btnObj = new GameObject("ActionBtn", typeof(RectTransform));
                btnObj.transform.SetParent(card.transform, false);
                SetAnchors(btnObj, new Vector2(0.80f, 0.24f), new Vector2(0.97f, 0.76f));
                var bImg = btnObj.AddComponent<Image>();
                if (btnSelected != null) { bImg.sprite = btnSelected; bImg.type = Image.Type.Sliced; bImg.color = Color.white; }
                else bImg.color = new Color(0.9f, 0.68f, 0.12f);
                var btn = btnObj.AddComponent<Button>();
                btnObj.AddComponent<StudioButtonPolish>();
                bool needsRest = h.currentStamina < h.maxStamina * 0.9f;
                MakeText(btnObj.transform, needsRest ? "REST" : "DRESS", 18, Color.white, Vector2.zero, Vector2.one, TextAlignmentOptions.Center, crispMat);
                var captured = h;
                btn.onClick.AddListener(() =>
                {
                    if (needsRest)
                    {
                        captured.currentStamina = captured.maxStamina;
                        RebuildCards();
                    }
                    else if (fullUI != null)
                    {
                        CloseRoster();
                        fullUI.OpenDressUp();
                    }
                });
            }
            YakuzaUITheme.ApplyToHierarchy(contentContainer);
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
