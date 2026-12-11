using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;

namespace CabaretClub.UI
{
    /// <summary>
    /// 4-Axis Diamond Radar Chart (PARTY top, LOVE right, SKILL bottom, TALK left)
    /// drawn procedurally with concentric rings, crosshairs, and a filled polygon.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class DiamondRadarGraphic : MaskableGraphic
    {
        public float normTop = 0.5f;    // PARTY
        public float normRight = 0.5f;  // LOVE
        public float normBottom = 0.5f; // SKILL
        public float normLeft = 0.5f;   // TALK

        private static readonly Color RingColor = new Color(1f, 1f, 1f, 0.24f);
        private static readonly Color AxisColor = new Color(1f, 1f, 1f, 0.40f);
        private static readonly Color PolyFillColor = new Color(0.94f, 0.48f, 0.50f, 0.78f);
        private static readonly Color PolyEdgeColor = new Color(1f, 0.78f, 0.82f, 0.95f);

        public void SetValues(float talk, float party, float love, float skill, float maxScale)
        {
            float m = Mathf.Max(1f, maxScale);
            normLeft   = Mathf.Clamp(talk / m, 0.08f, 1f);
            normTop    = Mathf.Clamp(party / m, 0.08f, 1f);
            normRight  = Mathf.Clamp(love / m, 0.08f, 1f);
            normBottom = Mathf.Clamp(skill / m, 0.08f, 1f);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float radius = Mathf.Min(r.width, r.height) * 0.46f;
            if (radius <= 2f) return;
            Vector2 c = r.center;

            // 3 concentric circles
            for (int ring = 1; ring <= 3; ring++)
                AddCircleOutline(vh, c, radius * (ring / 3f), 1.4f, 36, RingColor);

            // Crosshairs (vertical + horizontal)
            AddLine(vh, c + new Vector2(0, -radius), c + new Vector2(0, radius), 1.6f, AxisColor);
            AddLine(vh, c + new Vector2(-radius, 0), c + new Vector2(radius, 0), 1.6f, AxisColor);

            // 4-point Diamond Polygon
            Vector2 pTop    = c + new Vector2(0f, radius * normTop);
            Vector2 pRight  = c + new Vector2(radius * normRight, 0f);
            Vector2 pBottom = c + new Vector2(0f, -radius * normBottom);
            Vector2 pLeft   = c + new Vector2(-radius * normLeft, 0f);

            int baseIdx = vh.currentVertCount;
            vh.AddVert(c, PolyFillColor, Vector2.zero);
            vh.AddVert(pTop, PolyFillColor, Vector2.zero);
            vh.AddVert(pRight, PolyFillColor, Vector2.zero);
            vh.AddVert(pBottom, PolyFillColor, Vector2.zero);
            vh.AddVert(pLeft, PolyFillColor, Vector2.zero);
            vh.AddTriangle(baseIdx, baseIdx + 1, baseIdx + 2);
            vh.AddTriangle(baseIdx, baseIdx + 2, baseIdx + 3);
            vh.AddTriangle(baseIdx, baseIdx + 3, baseIdx + 4);
            vh.AddTriangle(baseIdx, baseIdx + 4, baseIdx + 1);

            AddLine(vh, pTop, pRight, 2f, PolyEdgeColor);
            AddLine(vh, pRight, pBottom, 2f, PolyEdgeColor);
            AddLine(vh, pBottom, pLeft, 2f, PolyEdgeColor);
            AddLine(vh, pLeft, pTop, 2f, PolyEdgeColor);
        }

        private static void AddCircleOutline(VertexHelper vh, Vector2 center, float radius, float thickness, int segs, Color col)
        {
            for (int i = 0; i < segs; i++)
            {
                float a0 = (i / (float)segs) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segs) * Mathf.PI * 2f;
                AddLine(vh, center + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius,
                            center + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius, thickness, col);
            }
        }

        private static void AddLine(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color col)
        {
            Vector2 dir = (b - a).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x) * (thickness * 0.5f);
            int idx = vh.currentVertCount;
            vh.AddVert(a - perp, col, Vector2.zero);
            vh.AddVert(a + perp, col, Vector2.zero);
            vh.AddVert(b + perp, col, Vector2.zero);
            vh.AddVert(b - perp, col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }

    /// <summary>
    /// Shared Classic Cabaret Club UI builders:
    /// Ornate 3-panel frames, diamond-icon headers, Hostess Profile Cards, and Overall Status Radar.
    /// </summary>
    public static class CabaretMenuChrome
    {
        public static readonly Color GoldFrame     = new Color(0.78f, 0.62f, 0.28f, 1f);
        public static readonly Color VelvetDark    = new Color(0.22f, 0.04f, 0.11f, 0.96f);
        public static readonly Color VelvetMid     = new Color(0.34f, 0.07f, 0.17f, 0.96f);
        public static readonly Color RibbonBg      = new Color(0.16f, 0.03f, 0.08f, 0.95f);
        public static readonly Color MagentaSel    = new Color(0.78f, 0.20f, 0.48f, 0.95f);
        public static readonly Color DividerRose   = new Color(0.65f, 0.32f, 0.45f, 0.70f);
        private static Sprite _diamondSprite;

        public static Sprite GetDiamondSprite()
            => _diamondSprite != null ? _diamondSprite : (_diamondSprite = Resources.Load<Sprite>("UI/Icons/Icon_Diamond"));

        public static void AttachDiamondIcon(Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var sp = GetDiamondSprite();
            if (sp == null || parent == null) return;
            var go = new GameObject("DiamondIcon", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        public static void BuildWalletHeader(Transform parent, int cash, int diamonds, float yMin = 0.80f, float yMax = 0.89f)
        {
            float mid = (yMin + yMax) * 0.5f;
            MakeTMP(parent, $"<b>CLUB CASH:</b> <color=#FFD766>¥{cash:N0}</color>", 15, Color.white,
                new Vector2(0.06f, mid), new Vector2(0.94f, yMax), TextAlignmentOptions.MidlineLeft);
            AttachDiamondIcon(parent, new Vector2(0.06f, yMin + 0.004f), new Vector2(0.15f, mid - 0.004f));
            MakeTMP(parent, $"<color=#66DDFF><b>{diamonds:N0}</b></color>", 15, Color.white,
                new Vector2(0.17f, yMin), new Vector2(0.94f, mid), TextAlignmentOptions.MidlineLeft);
        }

        public static bool IsHeadliner(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            return id == "h1" || id == "h2" || id == "h3" || id == "h4" || id == "h5" || id == "h6" || id == "h7" || id == "h8"
                || id == "hos_01" || id == "hos_02" || id == "hos_03" || id == "hos_04" || id == "hos_05" || id == "hos_06" || id == "hos_07" || id == "hos_08";
        }

        public static string GetRarityCode(HostessData h)
        {
            if (h == null) return "-";
            if (IsHeadliner(h.id)) return "H";
            var rec = RecruitRosterCatalog.FindById(h.id);
            if (rec == null) return "B";
            return rec.tier switch { RecruitTier.Gold => "G", RecruitTier.Silver => "S", _ => "B" };
        }

        public static string GetRarityBanner(HostessData h) => GetRarityCode(h) switch
        {
            "H" => "HEADLINER HOSTESS",
            "G" => "GOLD HOSTESS",
            "S" => "SILVER HOSTESS",
            _   => "BRONZE HOSTESS"
        };

        public static Color GetRarityColor(string code) => code switch
        {
            "H" => new Color(0.92f, 0.96f, 1.00f, 1f),
            "G" => new Color(0.96f, 0.78f, 0.26f, 1f),
            "S" => new Color(0.68f, 0.74f, 0.84f, 1f),
            _   => new Color(0.74f, 0.46f, 0.26f, 1f),
        };

        public static int GetFatigueLevel(HostessData h)
        {
            if (h == null || h.maxStamina <= 0f) return 0;
            float ratio = Mathf.Clamp01(h.currentStamina / h.maxStamina);
            if (ratio < 0.50f) return 2;
            if (ratio < 0.80f) return 1;
            return 0;
        }

        public static float GetEffectivePreShiftStamina(HostessData h)
        {
            if (h == null || h.maxStamina <= 0f) return 0f;
            return Mathf.Clamp(h.currentStamina, 0f, h.maxStamina);
        }

        public static (Color col, string sym) GetSmiley(HostessData h)
        {
            if (h == null || h.maxStamina <= 0f) return (new Color(0.30f, 0.92f, 0.36f), "RESTED");
            float ratio = GetEffectivePreShiftStamina(h) / h.maxStamina;
            if (ratio < 0.50f) return (new Color(1.00f, 0.35f, 0.31f), "FATIGUED");
            if (ratio < 0.80f) return (new Color(1.00f, 0.82f, 0.28f), "TIRED");
            return (new Color(0.30f, 0.92f, 0.36f), "RESTED");
        }

        public static Sprite GetRankBadgeSprite(string rarityCode)
        {
            string c = string.IsNullOrEmpty(rarityCode) ? "B" : rarityCode.Trim().ToUpperInvariant();
            if (c == "P") c = "H";
            if (c != "H" && c != "G" && c != "S" && c != "B") c = "B";
            return Resources.Load<Sprite>($"UI/Icons/Rank_Badge_{c}");
        }

        public static Sprite GetPortraitFrameSprite() => Resources.Load<Sprite>("UI/Icons/Portrait_Frame_Cabaret");

        public static void AddRankBadge(Transform parent, string rarityCode, Color fallbackCol, Vector2 min, Vector2 max)
        {
            var sp = GetRankBadgeSprite(rarityCode);
            if (sp != null)
            {
                var go = new GameObject($"RankBadge_{rarityCode}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = min; rt.anchorMax = max;
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                var img = go.GetComponent<Image>();
                img.sprite = sp;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
            else
            {
                MakeTMP(parent, $"<b>{rarityCode}</b>", 15, fallbackCol, min, max, TextAlignmentOptions.TopLeft);
            }
        }

        public static void AddPortraitFrame(Transform parent, Color tint, Vector2 min, Vector2 max)
        {
            var sp = GetPortraitFrameSprite();
            if (sp == null) return;
            var go = new GameObject("PortraitFrame", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = sp;
            img.color = tint;
            img.preserveAspect = false;
            img.raycastTarget = false;
        }

        /// <summary>
        /// Universal helper: attaches Portrait_Frame_Cabaret around any hostess portrait Image
        /// and places the Rank_Badge_{P,G,S,B} crest overlapping the top-left corner of the frame.
        /// Safe to call repeatedly on pooled/reused UI slots.
        /// </summary>
        public static void ApplyFrameAndCrest(Image portraitImg, HostessData h, bool showCrest = true)
        {
            if (portraitImg == null) return;
            if (h == null)
            {
                HideFrameAndCrest(portraitImg);
                return;
            }
            string code = GetRarityCode(h);
            Color rCol = GetRarityColor(code);
            ApplyFrameAndCrest(portraitImg, code, rCol, showCrest);
        }

        public static void HideFrameAndCrest(Image portraitImg)
        {
            if (portraitImg == null || portraitImg.transform.parent == null) return;
            Transform hostParent = portraitImg.transform.parent;
            int pid = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(portraitImg.rectTransform);
            var fTf = hostParent.Find($"PortraitFrame_{pid}");
            if (fTf != null) fTf.gameObject.SetActive(false);
            var cTf = hostParent.Find($"RankCrest_{pid}");
            if (cTf != null) cTf.gameObject.SetActive(false);
        }

        public static void ApplyFrameAndCrest(Image portraitImg, string rarityCode, Color rCol, bool showCrest = true)
        {
            if (portraitImg == null || portraitImg.transform.parent == null) return;
            RectTransform prt = portraitImg.rectTransform;
            Transform hostParent = prt.parent;
            int pid = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(prt);
            string frameName = $"PortraitFrame_{pid}";
            string crestName = $"RankCrest_{pid}";
            Color frameTint = Color.Lerp(Color.white, rCol, 0.35f);

            var fTf = hostParent.Find(frameName);
            bool firstAttach = (fTf == null);

            var frameSp = GetPortraitFrameSprite();
            if (frameSp != null)
            {
                GameObject fGo = fTf != null ? fTf.gameObject : new GameObject(frameName, typeof(RectTransform), typeof(Image));
                if (fTf == null)
                {
                    fGo.transform.SetParent(hostParent, false);
                    var frt = fGo.GetComponent<RectTransform>();
                    frt.anchorMin = prt.anchorMin;
                    frt.anchorMax = prt.anchorMax;
                    frt.offsetMin = prt.offsetMin;
                    frt.offsetMax = prt.offsetMax;
                    frt.anchoredPosition = prt.anchoredPosition;
                    frt.sizeDelta = prt.sizeDelta;
                }
                var fImg = fGo.GetComponent<Image>();
                fImg.sprite = frameSp;
                fGo.SetActive(true);
                fImg.color = frameTint;
                fImg.preserveAspect = false;
                fImg.raycastTarget = false;
                fGo.transform.SetSiblingIndex(prt.GetSiblingIndex() + 1);
            }

            // Shrink the portrait image once so the character sits cleanly inside the frame window
            if (firstAttach)
            {
                Vector2 span = prt.anchorMax - prt.anchorMin;
                if (span.x > 0.01f && span.y > 0.01f)
                {
                    prt.anchorMin += new Vector2(span.x * 0.11f, span.y * 0.08f);
                    prt.anchorMax -= new Vector2(span.x * 0.11f, span.y * 0.08f);
                }
                else
                {
                    prt.sizeDelta *= 0.80f;
                }
            }

            var crestSp = showCrest ? GetRankBadgeSprite(rarityCode) : null;
            if (!showCrest)
            {
                var oldCrest = hostParent.Find(crestName);
                if (oldCrest != null) oldCrest.gameObject.SetActive(false);
            }
            if (crestSp != null)
            {
                var cTf = hostParent.Find(crestName);
                GameObject cGo = cTf != null ? cTf.gameObject : new GameObject(crestName, typeof(RectTransform), typeof(Image));
                if (cTf == null)
                {
                    cGo.transform.SetParent(hostParent, false);
                    var fRect = hostParent.Find(frameName) as RectTransform ?? prt;
                    Vector2 fMin = fRect.anchorMin;
                    Vector2 fMax = fRect.anchorMax;
                    Vector2 fSpan = fMax - fMin;
                    var crt = cGo.GetComponent<RectTransform>();
                    if (fSpan.x > 0.01f && fSpan.y > 0.01f)
                    {
                        crt.anchorMin = new Vector2(fMin.x - fSpan.x * 0.08f, fMax.y - fSpan.y * 0.30f);
                        crt.anchorMax = new Vector2(fMin.x + fSpan.x * 0.30f, fMax.y + fSpan.y * 0.08f);
                        crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
                    }
                    else
                    {
                        crt.anchorMin = fRect.anchorMin; crt.anchorMax = fRect.anchorMax;
                        crt.sizeDelta = fRect.sizeDelta * 0.36f;
                        crt.anchoredPosition = fRect.anchoredPosition + new Vector2(-fRect.sizeDelta.x * 0.36f, fRect.sizeDelta.y * 0.36f);
                    }
                }
                var cImg = cGo.GetComponent<Image>();
                cImg.sprite = crestSp;
                cGo.SetActive(true);
                cImg.color = Color.white;
                cImg.preserveAspect = true;
                cImg.raycastTarget = false;
                cGo.transform.SetAsLastSibling();
            }
        }

        public static Sprite GetLookIconSprite(int val, bool allowStar = true)
        {
            string path = (allowStar && val >= 90) ? "UI/Icons/Match_Star"
                        : val >= 76 ? "UI/Icons/Match_DoubleCircle"
                        : val >= 56 ? "UI/Icons/Match_Circle"
                        : val >= 38 ? "UI/Icons/Match_Triangle"
                        : "UI/Icons/Match_Cross";
            return Resources.Load<Sprite>(path);
        }

        public static string GetLookSym(int val, bool allowStar = true) =>
            (allowStar && val >= 90) ? "<color=#FFD700>★</color>" :
            val >= 76 ? "<color=#FFD700>◎</color>" :
            val >= 56 ? "<color=#2ECC71>●</color>" :
            val >= 38 ? "<color=#F1C40F>▲</color>" : "<color=#E74C3C>×</color>";

        public static RectTransform CreatePanelFrame(Transform parent, string name, float xMin, float xMax, string headerTitle, bool transparentCenter = false)
        {
            var outer = new GameObject(name, typeof(RectTransform));
            outer.transform.SetParent(parent, false);
            var ort = outer.GetComponent<RectTransform>();
            ort.anchorMin = new Vector2(xMin, 0.04f);
            ort.anchorMax = new Vector2(xMax, 0.95f);
            ort.offsetMin = Vector2.zero; ort.offsetMax = Vector2.zero;

            // Ginza Art-Deco Midnight Noir-Plum scalloped-fan velvet backdrop
            var bgImg = outer.AddComponent<Image>();
            var velvetSp = LoadMakeoverSprite("Makeover_VelvetArgyle");
            if (velvetSp != null)
            {
                bgImg.sprite = velvetSp;
                bgImg.color = transparentCenter ? new Color(1f, 1f, 1f, 0.52f) : new Color(1f, 1f, 1f, 0.96f);
            }
            else
            {
                bgImg.color = transparentCenter ? new Color(0.09f, 0.03f, 0.08f, 0.45f) : new Color(0.09f, 0.03f, 0.08f, 0.94f);
            }

            // 9-sliced stepped geometric champagne-gold Art-Deco corner frame
            AddMakeoverGoldFrameOverlay(ort);
            if (outer.GetComponent<PanelSpringReveal>() == null)
                outer.AddComponent<PanelSpringReveal>();

            if (!string.IsNullOrEmpty(headerTitle))
            {
                var txt = MakeTMP(outer.transform, headerTitle, 20, new Color(0.99f, 0.93f, 0.74f, 1f),
                    new Vector2(0.05f, 0.914f), new Vector2(0.90f, 0.972f), TextAlignmentOptions.MidlineLeft, new Vector4(4f, 0, 4f, 0));
                txt.font = CabaretUITheme.FlareStatFont;
                txt.fontStyle = FontStyles.Bold;
                txt.characterSpacing = 1.6f;
                txt.enableAutoSizing = true;
                txt.fontSizeMin = 14f;
                txt.fontSizeMax = 20f;

                var wingSp = LoadMakeoverSprite("Makeover_WingRule");
                var ruleObj = new GameObject("HeaderRule", typeof(RectTransform));
                ruleObj.transform.SetParent(outer.transform, false);
                var rrt = ruleObj.GetComponent<RectTransform>();
                rrt.anchorMin = new Vector2(0.04f, 0.896f); rrt.anchorMax = new Vector2(0.96f, 0.936f);
                rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
                var rImg = ruleObj.AddComponent<Image>();
                if (wingSp != null) rImg.sprite = wingSp;
                else rImg.color = new Color(0.92f, 0.80f, 0.52f, 0.75f);
                rImg.raycastTarget = false;
            }
            return ort;
        }

        public static void BuildOverallStatusContent(RectTransform parent, List<HostessData> lineup, int diamonds = 0)
        {
            int count = 0;
            int totalWage = 0;
            int curHp = 0, maxHp = 0;
            int sumTalk = 0, sumParty = 0, sumLove = 0, sumSkill = 0;

            if (lineup != null)
            {
                foreach (var h in lineup)
                {
                    if (h == null) continue;
                    count++;
                    totalWage += h.hourlyWage;
                    curHp += Mathf.RoundToInt(GetEffectivePreShiftStamina(h));
                    maxHp += Mathf.RoundToInt(h.maxStamina);
                    sumTalk  += h.GetEffectiveServiceStat(ServiceStat.Talk);
                    sumParty += h.GetEffectiveServiceStat(ServiceStat.Party);
                    sumLove  += h.GetEffectiveServiceStat(ServiceStat.Love);
                    sumSkill += h.GetEffectiveServiceStat(ServiceStat.Skill);
                }
            }

            MakeRowPair(parent, "FLOOR LINEUP", count.ToString(), 0.81f, 0.88f, Color.white);
            MakeRowPair(parent, "SHIFT WAGE", $"¥{totalWage:N0}", 0.74f, 0.81f, new Color(1f, 0.88f, 0.45f));

            // Lineup HP
            MakeTMP(parent, "<color=#FFCC55><b>HP</b></color>", 18, Color.white, new Vector2(0.06f, 0.665f), new Vector2(0.30f, 0.715f), TextAlignmentOptions.MidlineLeft).fontStyle = FontStyles.Bold;
            MakeTMP(parent, $"<b>{curHp}/{maxHp}</b>", 17, Color.white, new Vector2(0.32f, 0.665f), new Vector2(0.94f, 0.715f), TextAlignmentOptions.MidlineRight).fontStyle = FontStyles.Bold;
            MakeBar(parent, maxHp > 0 ? curHp / (float)maxHp : 0f, 1f, new Color(0.96f, 0.60f, 0.14f), new Vector2(0.06f, 0.635f), new Vector2(0.94f, 0.660f));

            // 4-Axis Diamond Radar Chart (explicit CanvasRenderer!)
            var radarObj = new GameObject("RadarChart", typeof(RectTransform), typeof(CanvasRenderer));
            radarObj.transform.SetParent(parent, false);
            var rrt = radarObj.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.14f, 0.19f);
            rrt.anchorMax = new Vector2(0.86f, 0.53f);
            rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
            var radar = radarObj.AddComponent<DiamondRadarGraphic>();
            radar.SetValues(sumTalk, sumParty, sumLove, sumSkill, 600f);

            MakeTMP(parent, $"<b>ENERGY</b>\n<b>{sumParty}</b>",  16, Color.white, new Vector2(0.25f, 0.530f), new Vector2(0.75f, 0.605f), TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;
            MakeTMP(parent, $"<b>ROMANCE</b>\n<b>{sumLove}</b>",  16, Color.white, new Vector2(0.74f, 0.315f), new Vector2(0.99f, 0.405f), TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;
            MakeTMP(parent, $"<b>SERVICE</b>\n<b>{sumSkill}</b>", 16, Color.white, new Vector2(0.25f, 0.110f), new Vector2(0.75f, 0.185f), TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;
            MakeTMP(parent, $"<b>BANTER</b>\n<b>{sumTalk}</b>",   16, Color.white, new Vector2(0.01f, 0.315f), new Vector2(0.26f, 0.405f), TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;
        }

        public static void BuildHoverStatsContent(RectTransform parent, HostessData h)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
            if (h == null) return;

            var (smCol, smSym) = GetSmiley(h);
            int curHp = Mathf.RoundToInt(GetEffectivePreShiftStamina(h));
            int maxHp = Mathf.RoundToInt(h.maxStamina);
            int pct = maxHp > 0 ? Mathf.RoundToInt((curHp / (float)maxHp) * 100f) : 100;
            string smHex = ColorUtility.ToHtmlStringRGB(smCol);
            string rCode = GetRarityCode(h);
            Color rCol = GetRarityColor(rCode);

            // Header row: Name · Lv · Wage | Condition
            MakeTMP(parent, $"<b>{h.displayName}</b>  · Lv.{h.level}  <color=#FFD766>¥{h.hourlyWage:N0}</color>",
                16, Color.white, new Vector2(0.20f, 0.78f), new Vector2(0.62f, 0.96f), TextAlignmentOptions.MidlineLeft);
            MakeTMP(parent, $"<color=#{smHex}><b>{smSym}</b></color>",
                16, Color.white, new Vector2(0.62f, 0.78f), new Vector2(0.97f, 0.96f), TextAlignmentOptions.MidlineRight);

            // Portrait on left with universal frame + overlapping top-left crest
            var port = new GameObject("HoverPortrait", typeof(RectTransform));
            port.transform.SetParent(parent, false);
            var prt = port.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.025f, 0.08f); prt.anchorMax = new Vector2(0.175f, 0.86f);
            prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
            var pImg = port.AddComponent<Image>();
            pImg.preserveAspect = true;
            pImg.sprite = PortraitCache.Get(h.id);
            pImg.raycastTarget = false;
            ApplyFrameAndCrest(pImg, rCode, rCol);

            // Middle column: Universal Neon Ability Bars (actual numbers only, no /100 or /maxHp)
            (string lbl, int val, float sc, Color col)[] rows = {
                ("HP",      curHp,                                        220f, new Color(1.00f, 0.58f, 0.14f)),
                ("BANTER",  h.GetEffectiveServiceStat(ServiceStat.Talk),  100f, new Color(0.18f, 0.86f, 1.00f)),
                ("ENERGY",  h.GetEffectiveServiceStat(ServiceStat.Party), 100f, new Color(1.00f, 0.92f, 0.20f)),
                ("ROMANCE", h.GetEffectiveServiceStat(ServiceStat.Love),  100f, new Color(0.84f, 0.34f, 1.00f)),
                ("SERVICE", h.GetEffectiveServiceStat(ServiceStat.Skill), 100f, new Color(0.26f, 0.94f, 0.42f)),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float y0 = 0.61f - i * 0.135f;
                DrawAbilityRowBounds(parent, rows[i].lbl, rows[i].val, rows[i].sc, rows[i].col, 0.20f, 0.63f, y0, y0 + 0.12f);
            }

            // Right column: Universal Borderless Looks Table (Bold / Elegant / Sweet / Playful)
            MakeTMP(parent, "<b>Looks</b>", 15, new Color(1f, 0.94f, 0.97f), new Vector2(0.66f, 0.58f), new Vector2(0.97f, 0.72f), TextAlignmentOptions.MidlineLeft);
            BuildLooksTable(parent, h, new Vector2(0.66f, 0.16f), new Vector2(0.97f, 0.56f), fontSize: 13f);
        }

        public static void BuildProfileCardContent(RectTransform parent, HostessData h, string roleTag = null, Color? roleColor = null)
        {
            if (h == null)
            {
                if (!string.IsNullOrEmpty(roleTag))
                    MakeSubHeader(parent, roleTag, 0.855f);
                MakeTMP(parent, "[ EMPTY SLOT ]\nDouble-tap a slot to add", 15, new Color(0.75f, 0.65f, 0.72f), new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.70f), TextAlignmentOptions.Center);
                return;
            }

            string code = GetRarityCode(h);
            Color rCol = GetRarityColor(code);

            // Profile / Role Sub-Header (OUT · CURRENT / IN · NEW) — no extra RarityBanner bar
            MakeSubHeader(parent, !string.IsNullOrEmpty(roleTag) ? roleTag : "Profile", 0.905f);

            // Portrait Box
            var pFrame = new GameObject("PortraitFrame", typeof(RectTransform));
            pFrame.transform.SetParent(parent, false);
            var prt = pFrame.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.06f, 0.70f); prt.anchorMax = new Vector2(0.45f, 0.89f);
            prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
            pFrame.AddComponent<Image>().color = rCol;

            var pBgObj = new GameObject("PortraitBg", typeof(RectTransform));
            pBgObj.transform.SetParent(pFrame.transform, false);
            var pbgrt = pBgObj.GetComponent<RectTransform>();
            pbgrt.anchorMin = Vector2.zero; pbgrt.anchorMax = Vector2.one;
            pbgrt.offsetMin = new Vector2(2f, 2f); pbgrt.offsetMax = new Vector2(-2f, -2f);
            pBgObj.AddComponent<Image>().color = new Color(0.14f, 0.03f, 0.08f, 0.96f);

            var pImgObj = new GameObject("Portrait", typeof(RectTransform));
            pImgObj.transform.SetParent(pFrame.transform, false);
            var pirt = pImgObj.GetComponent<RectTransform>();
            pirt.anchorMin = Vector2.zero; pirt.anchorMax = Vector2.one;
            pirt.offsetMin = new Vector2(2f, 2f); pirt.offsetMax = new Vector2(-2f, -2f);
            var pImg = pImgObj.AddComponent<Image>();
            pImg.preserveAspect = true;
            pImg.sprite = PortraitCache.Get(h.id);

            // Rarity letter
            MakeTMP(pFrame.transform, $"<b>{code}</b>", 15, rCol, new Vector2(0.04f, 0.74f), new Vector2(0.30f, 0.98f), TextAlignmentOptions.TopLeft);

            // Name, Lv, XP, Wage
            MakeTMP(parent, $"<b>{h.displayName}</b>", 21, Color.white, new Vector2(0.48f, 0.79f), new Vector2(0.95f, 0.86f), TextAlignmentOptions.MidlineLeft);
            string xpLabel = h.level >= 30 ? "<color=#FFD766>MAX</color>" : $"<size=11><color=#B8D8FF>XP {h.xp}/{h.GetXpRequiredForNextLevel()}</color></size>";
            MakeTMP(parent, $"Lv. <size=26><b>{h.level}</b></size>  {xpLabel}", 16, Color.white, new Vector2(0.48f, 0.705f), new Vector2(0.95f, 0.79f), TextAlignmentOptions.MidlineLeft);
            var (smCol, smSym) = GetSmiley(h);
            MakeTMP(parent, $"<color=#{ColorUtility.ToHtmlStringRGB(smCol)}><b>{smSym}</b></color>   <color=#FFD766><b>¥{h.hourlyWage:N0}</b></color>", 15, Color.white, new Vector2(0.48f, 0.655f), new Vector2(0.95f, 0.705f), TextAlignmentOptions.MidlineLeft);

            if (!string.IsNullOrEmpty(h.bio))
            {
                var bioTmp = MakeTMP(parent, $"{h.bio}", 14, new Color(0.95f, 0.92f, 0.94f),
                    new Vector2(0.06f, 0.595f), new Vector2(0.94f, 0.655f), TextAlignmentOptions.MidlineLeft);
                bioTmp.enableAutoSizing = true;
                bioTmp.fontSizeMin = 12.5f;
                bioTmp.fontSizeMax = 14.5f;
            }

            // Ability Sub-Header + 5 Two-Layer Bars (including per-stat caps)
            MakeSubHeader(parent, "Ability", 0.55f);
            int cap = Mathf.Clamp(h.maxStatCap, 1, 100);
            DrawAbilityRow(parent, "HP",    Mathf.RoundToInt(GetEffectivePreShiftStamina(h)), Mathf.RoundToInt(h.maxStamina), 220f, new Color(0.96f, 0.60f, 0.14f), 0.495f, showCap: true);
            DrawAbilityRow(parent, "BANTER",  h.GetEffectiveServiceStat(ServiceStat.Talk),  h.GetServiceStatCap(ServiceStat.Talk),  100f, new Color(0.22f, 0.78f, 1.00f), 0.435f, showCap: true);
            DrawAbilityRow(parent, "ENERGY",  h.GetEffectiveServiceStat(ServiceStat.Party), h.GetServiceStatCap(ServiceStat.Party), 100f, new Color(1.00f, 0.86f, 0.22f), 0.375f, showCap: true);
            DrawAbilityRow(parent, "ROMANCE", h.GetEffectiveServiceStat(ServiceStat.Love),  h.GetServiceStatCap(ServiceStat.Love),  100f, new Color(0.80f, 0.24f, 1.00f), 0.315f, showCap: true);
            DrawAbilityRow(parent, "SERVICE", h.GetEffectiveServiceStat(ServiceStat.Skill), h.GetServiceStatCap(ServiceStat.Skill), 100f, new Color(0.24f, 0.90f, 0.40f), 0.255f, showCap: true);

            // Personality Sub-Header + Clean 4-Column Looks Table
            MakeSubHeader(parent, "Looks", 0.215f);
            string[] lbls = { "Bold", "Elegant", "Sweet", "Playful" };
            AppealTrait[] traits = { AppealTrait.Sexy, AppealTrait.Beauty, AppealTrait.Cute, AppealTrait.Funny };

            var tableBg = new GameObject("LooksTable", typeof(RectTransform));
            tableBg.transform.SetParent(parent, false);
            var tbrt = tableBg.GetComponent<RectTransform>();
            tbrt.anchorMin = new Vector2(0.06f, 0.090f); tbrt.anchorMax = new Vector2(0.94f, 0.202f);
            tbrt.offsetMin = Vector2.zero; tbrt.offsetMax = Vector2.zero;

            // Top, middle (header/icon split), and bottom hairline rules
            MakeTableRule(tableBg.transform, new Vector2(0f, 0.985f), new Vector2(1f, 1f), new Color(0.92f, 0.84f, 0.88f, 0.75f));
            MakeTableRule(tableBg.transform, new Vector2(0f, 0.54f),  new Vector2(1f, 0.56f), DividerRose);
            MakeTableRule(tableBg.transform, new Vector2(0f, 0f),     new Vector2(1f, 0.015f), new Color(0.92f, 0.84f, 0.88f, 0.75f));

            for (int i = 0; i < 4; i++)
            {
                float x0 = i * 0.25f;
                float x1 = x0 + 0.25f;
                if (i > 0)
                    MakeTableRule(tableBg.transform, new Vector2(x0 - 0.003f, 0.02f), new Vector2(x0 + 0.003f, 0.98f), DividerRose);

                var cell = new GameObject($"Look_{lbls[i]}", typeof(RectTransform));
                cell.transform.SetParent(parent, false);
                var crt = cell.GetComponent<RectTransform>();
                crt.anchorMin = new Vector2(0.06f + x0 * 0.88f, 0.090f);
                crt.anchorMax = new Vector2(0.06f + x1 * 0.88f, 0.202f);
                crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;

                var lookLbl = MakeTMP(cell.transform, lbls[i], 13.5f, Color.white, new Vector2(0.04f, 0.56f), new Vector2(0.96f, 0.98f), TextAlignmentOptions.Center);
                lookLbl.enableAutoSizing = true; lookLbl.fontSizeMin = 10f; lookLbl.fontSizeMax = 14f;
                int curVal = h.GetEffectiveLookAppeal(traits[i]);
                Sprite curSp = GetLookIconSprite(curVal, false);
                AddLookIconImage(cell.transform, "CurIcon", curSp, new Vector2(0.18f, 0.08f), new Vector2(0.68f, 0.52f));
            }
        }

        private static void MakeTableRule(Transform parent, Vector2 min, Vector2 max, Color col)
        {
            var go = new GameObject("Rule", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
        }

        private static void AddLookIconImage(Transform parent, string name, Sprite sp, Vector2 min, Vector2 max)
        {
            if (sp == null) return;
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        private static void MakeFooterTag(RectTransform parent, string text, Color col)
        {
            var tag = new GameObject("FooterTag", typeof(RectTransform));
            tag.transform.SetParent(parent, false);
            var trt = tag.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.06f, 0.02f); trt.anchorMax = new Vector2(0.94f, 0.07f);
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            tag.AddComponent<Image>().color = col;
            MakeTMP(tag.transform, $"<b>{text}</b>", 16, Color.white, Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
        }

        private static readonly Dictionary<string, Sprite> _makeoverSpriteCache = new Dictionary<string, Sprite>();

        public static Sprite LoadMakeoverSprite(string name, Vector4 border = default)
        {
            string key = $"{name}_{border.x}_{border.y}_{border.z}_{border.w}";
            if (_makeoverSpriteCache.TryGetValue(key, out var cached) && cached != null)
                return cached;
            var tex = Resources.Load<Texture2D>($"UI/Makeover/{name}");
            if (tex == null) return null;
            var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sp.name = name;
            _makeoverSpriteCache[key] = sp;
            return sp;
        }

        public static RectTransform CreateMakeoverPanelFrame(Transform parent, string name, float xMin, float xMax, bool useVelvetBackdrop = true)
        {
            var outer = new GameObject(name, typeof(RectTransform));
            outer.transform.SetParent(parent, false);
            var ort = outer.GetComponent<RectTransform>();
            ort.anchorMin = new Vector2(xMin, 0.04f);
            ort.anchorMax = new Vector2(xMax, 0.96f);
            ort.offsetMin = Vector2.zero; ort.offsetMax = Vector2.zero;

            if (useVelvetBackdrop)
            {
                var bgImg = outer.AddComponent<Image>();
                var velvetSp = LoadMakeoverSprite("Makeover_VelvetArgyle");
                if (velvetSp != null) { bgImg.sprite = velvetSp; bgImg.color = Color.white; }
                else bgImg.color = VelvetDark;
            }
            return ort;
        }

        public static void AddMakeoverGoldFrameOverlay(RectTransform panel)
        {
            var frameSp = LoadMakeoverSprite("Makeover_GoldFrame", new Vector4(86f, 86f, 86f, 86f));
            if (frameSp == null) return;
            var go = new GameObject("GoldFiligreeFrame", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(panel, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = frameSp;
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
        }

        public static void AddMakeoverCenterArchOverlay(RectTransform panel)
        {
            var archSp = LoadMakeoverSprite("Makeover_CenterArch");
            if (archSp == null) return;
            var go = new GameObject("CenterGoldArch", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(panel, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = archSp;
            img.raycastTarget = false;
        }

        private static void MakeWingSubHeader(RectTransform parent, string title, float y)
        {
            var t = MakeTMP(parent, $"<i><b>{title}</b></i>", 16.5f, new Color(1f, 0.94f, 0.97f),
                new Vector2(0.07f, y + 0.004f), new Vector2(0.55f, y + 0.044f), TextAlignmentOptions.MidlineLeft);
            t.fontStyle = FontStyles.Bold | FontStyles.Italic;

            var wingSp = LoadMakeoverSprite("Makeover_WingRule");
            if (wingSp != null)
            {
                var go = new GameObject($"WingRule_{title}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.06f, y - 0.004f); rt.anchorMax = new Vector2(0.94f, y + 0.036f);
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                var img = go.GetComponent<Image>();
                img.sprite = wingSp;
                img.raycastTarget = false;
            }
            else
            {
                MakeTableRule(parent, new Vector2(0.06f, y - 0.002f), new Vector2(0.94f, y + 0.002f), DividerRose);
            }
        }

        public static void BuildMakeoverProfileCard(RectTransform parent, HostessData h)
        {
            if (h == null) return;
            string code = GetRarityCode(h);

            // 1. Profile Header at top (no extra HEADLINER HOSTESS horizontal bar)
            MakeWingSubHeader(parent, "Profile", 0.910f);

            // 2. Portrait Box with corner H badge + sparkle accents
            var pFrame = new GameObject("PortraitFrame", typeof(RectTransform));
            pFrame.transform.SetParent(parent, false);
            var prt = pFrame.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.07f, 0.715f); prt.anchorMax = new Vector2(0.46f, 0.895f);
            prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
            pFrame.AddComponent<Image>().color = new Color(0.96f, 0.90f, 0.96f, 0.95f);

            var pBgObj = new GameObject("PortraitBg", typeof(RectTransform));
            pBgObj.transform.SetParent(pFrame.transform, false);
            var pbgrt = pBgObj.GetComponent<RectTransform>();
            pbgrt.anchorMin = Vector2.zero; pbgrt.anchorMax = Vector2.one;
            pbgrt.offsetMin = new Vector2(3f, 3f); pbgrt.offsetMax = new Vector2(-3f, -3f);
            pBgObj.AddComponent<Image>().color = new Color(0.18f, 0.03f, 0.10f, 0.96f);

            var pImgObj = new GameObject("Portrait", typeof(RectTransform));
            pImgObj.transform.SetParent(pFrame.transform, false);
            var pirt = pImgObj.GetComponent<RectTransform>();
            pirt.anchorMin = Vector2.zero; pirt.anchorMax = Vector2.one;
            pirt.offsetMin = new Vector2(3f, 3f); pirt.offsetMax = new Vector2(-3f, -3f);
            var pImg = pImgObj.AddComponent<Image>();
            pImg.preserveAspect = true;
            pImg.sprite = PortraitCache.Get(h.id);
            pImg.raycastTarget = false;

            MakeTMP(pFrame.transform, $"<b>{code}</b>", 17, Color.white, new Vector2(0.05f, 0.76f), new Vector2(0.32f, 0.98f), TextAlignmentOptions.TopLeft);
            MakeTMP(pFrame.transform, "✦", 14, new Color(1f, 0.95f, 0.82f), new Vector2(0.72f, 0.76f), new Vector2(0.96f, 0.98f), TextAlignmentOptions.TopRight);

            // Name + Lv
            MakeTMP(parent, $"<b>{h.displayName}</b>", 20, Color.white, new Vector2(0.49f, 0.775f), new Vector2(0.94f, 0.835f), TextAlignmentOptions.MidlineLeft);
            MakeTMP(parent, $"Lv.  <size=32><b>{h.level}</b></size>", 17, Color.white, new Vector2(0.49f, 0.680f), new Vector2(0.94f, 0.775f), TextAlignmentOptions.MidlineLeft);

            // 4. Dedicated Condition (RESTED / TIRED / FATIGUED) + Yen Coin Icon + Wage Row under Portrait
            var (condCol, condLabel) = GetSmiley(h);
            MakeTMP(parent, $"<b>{condLabel}</b>", 15, condCol, new Vector2(0.07f, 0.616f), new Vector2(0.44f, 0.664f), TextAlignmentOptions.MidlineLeft);
            var yenSp = LoadMakeoverSprite("Makeover_YenBadge");
            if (yenSp != null) AddLookIconImage(parent, "YenBadge", yenSp, new Vector2(0.46f, 0.618f), new Vector2(0.56f, 0.662f));
            MakeTMP(parent, $"<b>{h.hourlyWage:N0}</b>", 18, Color.white, new Vector2(0.58f, 0.616f), new Vector2(0.93f, 0.664f), TextAlignmentOptions.MidlineRight);
            MakeTableRule(parent, new Vector2(0.06f, 0.610f), new Vector2(0.94f, 0.613f), new Color(1f, 0.78f, 0.88f, 0.55f));

            // 5. Ability Header + 5 Neon Glow Bars (bar starts directly underneath label!)
            MakeWingSubHeader(parent, "Ability", 0.555f);
            DrawAbilityRow(parent, "HP",      Mathf.RoundToInt(GetEffectivePreShiftStamina(h)), Mathf.RoundToInt(h.maxStamina), 220f, new Color(1.00f, 0.58f, 0.14f), 0.498f, showCap: true);
            DrawAbilityRow(parent, "BANTER",  h.GetEffectiveServiceStat(ServiceStat.Talk),  h.GetServiceStatCap(ServiceStat.Talk),  100f, new Color(0.18f, 0.86f, 1.00f), 0.440f, showCap: true);
            DrawAbilityRow(parent, "ENERGY",  h.GetEffectiveServiceStat(ServiceStat.Party), h.GetServiceStatCap(ServiceStat.Party), 100f, new Color(1.00f, 0.92f, 0.20f), 0.382f, showCap: true);
            DrawAbilityRow(parent, "ROMANCE", h.GetEffectiveServiceStat(ServiceStat.Love),  h.GetServiceStatCap(ServiceStat.Love),  100f, new Color(0.84f, 0.34f, 1.00f), 0.324f, showCap: true);
            DrawAbilityRow(parent, "SERVICE", h.GetEffectiveServiceStat(ServiceStat.Skill), h.GetServiceStatCap(ServiceStat.Skill), 100f, new Color(0.26f, 0.94f, 0.42f), 0.266f, showCap: true);

            // 6. Looks Wing Header + Borderless 4-Column Table + Gold Stacked Chevrons
            MakeWingSubHeader(parent, "Looks", 0.212f);
            string[] lbls = { "Bold", "Elegant", "Sweet", "Playful" };
            AppealTrait[] traits = { AppealTrait.Sexy, AppealTrait.Beauty, AppealTrait.Cute, AppealTrait.Funny };

            var tableBg = new GameObject("LooksTable", typeof(RectTransform));
            tableBg.transform.SetParent(parent, false);
            var tbrt = tableBg.GetComponent<RectTransform>();
            tbrt.anchorMin = new Vector2(0.06f, 0.095f); tbrt.anchorMax = new Vector2(0.94f, 0.200f);
            tbrt.offsetMin = Vector2.zero; tbrt.offsetMax = Vector2.zero;

            MakeTableRule(tableBg.transform, new Vector2(0f, 0.985f), new Vector2(1f, 1f), new Color(1f, 0.92f, 0.96f, 0.85f));
            MakeTableRule(tableBg.transform, new Vector2(0f, 0.54f),  new Vector2(1f, 0.56f), new Color(1f, 0.78f, 0.88f, 0.55f));
            MakeTableRule(tableBg.transform, new Vector2(0f, 0f),     new Vector2(1f, 0.015f), new Color(1f, 0.92f, 0.96f, 0.85f));

            for (int i = 0; i < 4; i++)
            {
                float x0 = i * 0.25f;
                float x1 = x0 + 0.25f;
                if (i > 0)
                    MakeTableRule(tableBg.transform, new Vector2(x0 - 0.003f, 0.04f), new Vector2(x0 + 0.003f, 0.96f), new Color(1f, 0.78f, 0.88f, 0.45f));

                var cell = new GameObject($"Look_{lbls[i]}", typeof(RectTransform));
                cell.transform.SetParent(parent, false);
                var cellRt = cell.GetComponent<RectTransform>();
                cellRt.anchorMin = new Vector2(0.06f + x0 * 0.88f, 0.095f);
                cellRt.anchorMax = new Vector2(0.06f + x1 * 0.88f, 0.200f);
                cellRt.offsetMin = Vector2.zero; cellRt.offsetMax = Vector2.zero;

                var lookLbl = MakeTMP(cell.transform, lbls[i], 13.5f, Color.white, new Vector2(0.04f, 0.56f), new Vector2(0.96f, 0.98f), TextAlignmentOptions.Center);
                lookLbl.enableAutoSizing = true; lookLbl.fontSizeMin = 10f; lookLbl.fontSizeMax = 14f;
                int curVal = h.GetEffectiveLookAppeal(traits[i]);
                Sprite curSp = GetLookIconSprite(curVal, false);
                AddLookIconImage(cell.transform, "CurIcon", curSp, new Vector2(0.14f, 0.08f), new Vector2(0.62f, 0.52f));

                int delta = h.GetAccessoryLookDelta(traits[i]);
                if (delta != 0)
                {
                    string chevName = delta >= 3 ? "Makeover_ChevronUp2" : delta > 0 ? "Makeover_ChevronUp" : delta <= -3 ? "Makeover_ChevronDown2" : "Makeover_ChevronDown";
                    var chevSp = LoadMakeoverSprite(chevName);
                    if (chevSp != null)
                        AddLookIconImage(cell.transform, "DeltaChev", chevSp, new Vector2(0.58f, 0.08f), new Vector2(0.94f, 0.50f));
                }
            }
        }

        public static void DrawAbilityRowBounds(RectTransform parent, string label, int cur, float scale, Color col, float xMin, float xMax, float yMin, float yMax, float fontSize = 14f)
        {
            float w = xMax - xMin;
            float h = yMax - yMin;
            float barEnd = xMin + w * 0.83f;
            MakeBar(parent, cur / Mathf.Max(1f, scale), 0f, col, new Vector2(xMin, yMin + h * 0.08f), new Vector2(barEnd, yMin + h * 0.40f));
            var lblTmp = MakeTMP(parent, $"<b>{label}</b>", fontSize, Color.Lerp(col, Color.white, 0.28f),
                new Vector2(xMin, yMin + h * 0.16f), new Vector2(xMin + w * 0.45f, yMax), TextAlignmentOptions.MidlineLeft);
            lblTmp.font = CabaretUITheme.FlareStatFont;
            MakeTMP(parent, $"<b>{cur}</b>", fontSize, Color.white,
                new Vector2(xMin + w * 0.72f, yMin + h * 0.14f), new Vector2(xMax - w * 0.015f, yMax), TextAlignmentOptions.MidlineRight);
            var lineCol = new Color(1f, 0.78f, 0.88f, 0.65f);
            MakeTableRule(parent, new Vector2(xMin, yMin + h * 0.02f), new Vector2(xMax, yMin + h * 0.07f), lineCol);
            MakeTableRule(parent, new Vector2(xMax - w * 0.006f, yMin + h * 0.04f), new Vector2(xMax, yMin + h * 0.34f), lineCol);
        }

        public static void BuildLooksTable(Transform parent, HostessData h, Vector2 min, Vector2 max, float fontSize = 13.5f)
        {
            if (h == null) return;
            string[] lbls = { "Bold", "Elegant", "Sweet", "Playful" };
            AppealTrait[] traits = { AppealTrait.Sexy, AppealTrait.Beauty, AppealTrait.Cute, AppealTrait.Funny };

            var tableBg = new GameObject("LooksTable", typeof(RectTransform));
            tableBg.transform.SetParent(parent, false);
            var tbrt = tableBg.GetComponent<RectTransform>();
            tbrt.anchorMin = min; tbrt.anchorMax = max;
            tbrt.offsetMin = Vector2.zero; tbrt.offsetMax = Vector2.zero;

            MakeTableRule(tableBg.transform, new Vector2(0f, 0.975f), new Vector2(1f, 1f), new Color(1f, 0.92f, 0.96f, 0.85f));
            MakeTableRule(tableBg.transform, new Vector2(0f, 0.53f),  new Vector2(1f, 0.56f), new Color(1f, 0.78f, 0.88f, 0.55f));
            MakeTableRule(tableBg.transform, new Vector2(0f, 0f),     new Vector2(1f, 0.025f), new Color(1f, 0.92f, 0.96f, 0.85f));

            for (int i = 0; i < 4; i++)
            {
                float x0 = i * 0.25f;
                float x1 = x0 + 0.25f;
                if (i > 0)
                    MakeTableRule(tableBg.transform, new Vector2(x0 - 0.004f, 0.04f), new Vector2(x0 + 0.004f, 0.96f), new Color(1f, 0.78f, 0.88f, 0.45f));

                var lookLbl = MakeTMP(tableBg.transform, lbls[i], fontSize, Color.white,
                    new Vector2(x0 + 0.01f, 0.56f), new Vector2(x1 - 0.01f, 0.97f), TextAlignmentOptions.Center);
                lookLbl.enableAutoSizing = true; lookLbl.fontSizeMin = 9.5f; lookLbl.fontSizeMax = fontSize;
                int curVal = h.GetEffectiveLookAppeal(traits[i]);
                Sprite curSp = GetLookIconSprite(curVal, false);
                if (curSp != null)
                    AddLookIconImage(tableBg.transform, $"LookIcon_{lbls[i]}", curSp, new Vector2(x0 + 0.04f, 0.08f), new Vector2(x1 - 0.04f, 0.50f));
                else
                    MakeTMP(tableBg.transform, GetLookSym(curVal, false), fontSize + 2f, Color.white,
                        new Vector2(x0 + 0.01f, 0.06f), new Vector2(x1 - 0.01f, 0.52f), TextAlignmentOptions.Center);
            }
        }

        private static void DrawAbilityRow(RectTransform parent, string label, int cur, int max, float scale, Color col, float y, bool showCap = true)
        {
            // Ginza Art-Deco Ability Row:
            // 1. Borderless glowing neon bar starts ALL THE WAY ON THE LEFT (x=0.06) directly underneath the label!
            MakeBar(parent, cur / scale, showCap ? max / scale : 0f, col, new Vector2(0.06f, y + 0.004f), new Vector2(0.79f, y + 0.020f));
            // 2. Bold glowing stat label sits right on top of the left end of the bar
            var lblTmp = MakeTMP(parent, $"<b>{label}</b>", 15.5f, Color.Lerp(col, Color.white, 0.28f), new Vector2(0.06f, y + 0.008f), new Vector2(0.38f, y + 0.049f), TextAlignmentOptions.MidlineLeft);
            lblTmp.font = CabaretUITheme.FlareStatFont;
            // 3. Actual number only on the right (never /100)
            MakeTMP(parent, $"<b>{cur}</b>", 15.5f, Color.white, new Vector2(0.78f, y + 0.006f), new Vector2(0.93f, y + 0.048f), TextAlignmentOptions.MidlineRight);
            // 4. Crisp ledger underline + right-end upward L-tick
            var lineCol = new Color(1f, 0.78f, 0.88f, 0.65f);
            MakeTableRule(parent, new Vector2(0.06f, y + 0.001f), new Vector2(0.94f, y + 0.003f), lineCol);
            MakeTableRule(parent, new Vector2(0.937f, y + 0.002f), new Vector2(0.94f, y + 0.016f), lineCol);
        }

        public static void MakeBar(RectTransform parent, float curNorm, float capNorm, Color col, Vector2 min, Vector2 max)
        {
            // Clean borderless neon-bloom bar showing actual stat value only (no dark max/cap shade)
            var track = new GameObject("BarTrack", typeof(RectTransform));
            track.transform.SetParent(parent, false);
            var trt = track.GetComponent<RectTransform>();
            trt.anchorMin = min; trt.anchorMax = max;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;

            var glowSp = LoadMakeoverSprite("Makeover_NeonBarGlow");

            float curC = Mathf.Clamp01(curNorm);
            if (curC > 0.005f)
            {
                var fillObj = new GameObject("CurFill", typeof(RectTransform));
                fillObj.transform.SetParent(track.transform, false);
                var frt = fillObj.GetComponent<RectTransform>();
                frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(curC, 1f);
                frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
                var fImg = fillObj.AddComponent<Image>();
                if (glowSp != null) fImg.sprite = glowSp;
                fImg.color = col;

                // Bright hot inner core strip
                var core = new GameObject("CurCore", typeof(RectTransform));
                core.transform.SetParent(fillObj.transform, false);
                var corert = core.GetComponent<RectTransform>();
                corert.anchorMin = new Vector2(0f, 0.36f); corert.anchorMax = new Vector2(1f, 0.66f);
                corert.offsetMin = Vector2.zero; corert.offsetMax = Vector2.zero;
                core.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.42f);
            }
        }

        private static void MakeSubHeader(RectTransform parent, string title, float y)
        {
            MakeTMP(parent, $"<i><b>{title}</b></i>", 16, new Color(0.98f, 0.86f, 0.92f), new Vector2(0.06f, y), new Vector2(0.94f, y + 0.045f), TextAlignmentOptions.MidlineLeft);
            var line = new GameObject("Line", typeof(RectTransform));
            line.transform.SetParent(parent, false);
            var lrt = line.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.06f, y - 0.002f); lrt.anchorMax = new Vector2(0.94f, y + 0.002f);
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            line.AddComponent<Image>().color = DividerRose;
        }

        private static void MakeRowPair(RectTransform parent, string left, string right, float yMin, float yMax, Color rightCol)
        {
            MakeTMP(parent, $"<b>{left}</b>", 16, new Color(0.96f, 0.86f, 0.90f), new Vector2(0.06f, yMin), new Vector2(0.62f, yMax), TextAlignmentOptions.MidlineLeft);
            MakeTMP(parent, $"<b>{right}</b>", 22, rightCol, new Vector2(0.55f, yMin), new Vector2(0.94f, yMax), TextAlignmentOptions.MidlineRight);
        }

        private static Material _crispMat;
        public static TMP_Text MakeTMP(Transform parent, string text, float size, Color col, Vector2 min, Vector2 max, TextAlignmentOptions align, Vector4? margin = null)
        {
            if (_crispMat == null) _crispMat = Resources.Load<Material>("UI/Studio_TMP_Crisp");
            var go = new GameObject("Txt", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            var cleanFont = CabaretUITheme.CleanSansFont;
            if (cleanFont != null) tmp.font = cleanFont;
            else if (_crispMat != null) tmp.fontSharedMaterial = _crispMat;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = Mathf.Max(11f, size * 0.68f);
            tmp.fontSizeMax = size * 1.15f;
            tmp.color = col;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.extraPadding = true;
            if (margin.HasValue) tmp.margin = margin.Value;
            return tmp;
        }
    }

    /// <summary>
    /// Crisp Riot-style spring overshoot entrance (0.94 -> 1.025 -> 1.0) and fade-in
    /// whenever a Cabaret menu panel is activated.
    /// </summary>
    public class PanelSpringReveal : MonoBehaviour
    {
        private float elapsed = 0f;
        private const float Duration = 0.18f;
        private CanvasGroup cg;

        private void OnEnable()
        {
            elapsed = 0f;
            if (cg == null) cg = GetComponent<CanvasGroup>();
            if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 0.01f;
            transform.localScale = Vector3.one * 0.94f;
        }

        private void Update()
        {
            if (elapsed >= Duration) return;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Duration);
            float s = t < 0.6f
                ? Mathf.Lerp(0.94f, 1.025f, t / 0.6f)
                : Mathf.Lerp(1.025f, 1.00f, (t - 0.6f) / 0.4f);
            transform.localScale = Vector3.one * s;
            if (cg != null) cg.alpha = Mathf.Clamp01(t * 1.6f);
            if (t >= 1f)
            {
                transform.localScale = Vector3.one;
                if (cg != null) cg.alpha = 1f;
            }
        }
    }

    /// <summary>
    /// Cached 128x128 Art-Deco UI icon loader and >=48dp touch-target helper.
    /// </summary>
    public static class CabaretIconCatalog
    {
        private static readonly System.Collections.Generic.Dictionary<string, Sprite> Cache =
            new System.Collections.Generic.Dictionary<string, Sprite>();

        public static Sprite Load(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (Cache.TryGetValue(key, out var sp) && sp != null) return sp;
            sp = Resources.Load<Sprite>($"UI/Icons/{key}") ?? Resources.Load<Sprite>($"UI/{key}");
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetTraitIcon(AppealTrait trait) => trait switch
        {
            AppealTrait.Sexy => Load("Trait_Sexy"),
            AppealTrait.Beauty => Load("Trait_Beauty"),
            AppealTrait.Cute => Load("Trait_Cute"),
            _ => Load("Trait_Funny")
        };

        public static Sprite GetStatIcon(ServiceStat stat) => stat switch
        {
            ServiceStat.Talk => Load("Stat_Talk"),
            ServiceStat.Party => Load("Stat_Party"),
            ServiceStat.Love => Load("Stat_Love"),
            _ => Load("Stat_Skill")
        };

        public static Sprite GetHandSignalIcon(HandSignalType sig) => sig switch
        {
            HandSignalType.GuestGlass => Load("Signal_GuestGlass"),
            HandSignalType.LadysGlass => Load("Signal_GuestGlass"),
            HandSignalType.Ashtray => Load("Signal_GuestAshtray"),
            HandSignalType.Menu => Load("Signal_GuestMenu"),
            HandSignalType.Towel => Load("Signal_OshiboriTowel"),
            _ => Load("Signal_IceBucket")
        };

        public static Sprite GetBarIcon(string itemId)
        {
            string l = (itemId ?? "").ToLowerInvariant();
            if (l.Contains("whisky") || l.Contains("whiskey")) return Load("Bar_Whisky");
            if (l.Contains("cocktail")) return Load("Bar_Cocktail");
            if (l.Contains("fruit")) return Load("Bar_Fruit");
            return Load("Bar_Champagne");
        }

        public static void EnforceMinTouchTarget(RectTransform rt, float minDp = 48f)
        {
            if (rt == null) return;
            float px = minDp * Mathf.Max(1f, Screen.dpi > 0f ? Screen.dpi / 160f : 1f);
            var sz = rt.sizeDelta;
            if (sz.x > 0f && sz.x < px) sz.x = px;
            if (sz.y > 0f && sz.y < px) sz.y = px;
            rt.sizeDelta = sz;
        }
    }
}
