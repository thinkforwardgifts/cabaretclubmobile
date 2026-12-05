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
            if (h == null || string.IsNullOrEmpty(h.id)) return 0;
            return PlayerPrefs.GetInt($"KOC_Fatigue_{h.id}", 0);
        }

        public static float GetEffectivePreShiftStamina(HostessData h)
        {
            if (h == null || h.maxStamina <= 0f) return 0f;
            int fat = GetFatigueLevel(h);
            float fatRatio = fat >= 2 ? 0.65f : fat == 1 ? 0.85f : 1.0f;
            float fatCap = h.maxStamina * fatRatio;
            return h.currentStamina > 0f ? Mathf.Min(h.currentStamina, fatCap) : fatCap;
        }

        public static (Color col, string sym) GetSmiley(HostessData h)
        {
            if (h == null || h.maxStamina <= 0f) return (new Color(0.30f, 0.92f, 0.36f), "RESTED");
            int fat = GetFatigueLevel(h);
            float ratio = GetEffectivePreShiftStamina(h) / h.maxStamina;
            if (fat >= 2 || ratio < 0.72f) return (new Color(1.00f, 0.35f, 0.31f), "FATIGUED");
            if (fat == 1 || ratio < 0.92f) return (new Color(1.00f, 0.82f, 0.28f), "TIRED");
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
            var boxSp  = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            var ruleSp = Resources.Load<Sprite>("UI/Studio_GoldRule");

            var outer = new GameObject(name, typeof(RectTransform));
            outer.transform.SetParent(parent, false);
            var ort = outer.GetComponent<RectTransform>();
            ort.anchorMin = new Vector2(xMin, 0.04f);
            ort.anchorMax = new Vector2(xMax, 0.95f);
            ort.offsetMin = Vector2.zero; ort.offsetMax = Vector2.zero;

            var bgImg = outer.AddComponent<Image>();
            if (boxSp != null)
            {
                bgImg.sprite = boxSp;
                bgImg.type = Image.Type.Sliced;
                bgImg.pixelsPerUnitMultiplier = 1f;
                bgImg.color = transparentCenter ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            }
            else
            {
                bgImg.color = transparentCenter ? new Color(0.05f, 0.04f, 0.06f, 0.35f) : new Color(0.05f, 0.04f, 0.06f, 0.88f);
            }

            if (!string.IsNullOrEmpty(headerTitle))
            {
                var txt = MakeTMP(outer.transform, headerTitle, 20, new Color(0.99f, 0.95f, 0.84f, 1f),
                    new Vector2(0.04f, 0.912f), new Vector2(0.95f, 0.972f), TextAlignmentOptions.MidlineLeft, new Vector4(4f, 0, 4f, 0));
                txt.fontStyle = FontStyles.Bold;
                txt.characterSpacing = 1.5f;
                txt.enableAutoSizing = true;
                txt.fontSizeMin = 15f;
                txt.fontSizeMax = 20f;

                var ruleObj = new GameObject("HeaderRule", typeof(RectTransform));
                ruleObj.transform.SetParent(outer.transform, false);
                var rrt = ruleObj.GetComponent<RectTransform>();
                rrt.anchorMin = new Vector2(0.03f, 0.900f); rrt.anchorMax = new Vector2(0.97f, 0.908f);
                rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
                var rImg = ruleObj.AddComponent<Image>();
                if (ruleSp != null) rImg.sprite = ruleSp;
                else rImg.color = new Color(0.92f, 0.84f, 0.64f, 0.55f);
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

            // Header row: Name · Lv · Wage | Condition (% HP)
            MakeTMP(parent, $"<b>{h.displayName}</b>  · Lv.{h.level}  <color=#FFD766>¥{h.hourlyWage:N0}</color>",
                16, Color.white, new Vector2(0.20f, 0.78f), new Vector2(0.62f, 0.96f), TextAlignmentOptions.MidlineLeft);
            MakeTMP(parent, $"<color=#{smHex}><b>{smSym} ({pct}% HP)</b></color>",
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

            // Middle column: HP + 4 Service Bars
            MakeTMP(parent, "<color=#FFCC55><b>HP</b></color>", 15, Color.white, new Vector2(0.20f, 0.59f), new Vector2(0.30f, 0.73f), TextAlignmentOptions.MidlineLeft);
            MakeBar(parent, maxHp > 0 ? curHp / (float)maxHp : 0f, 1f, smCol, new Vector2(0.31f, 0.62f), new Vector2(0.49f, 0.70f));
            MakeTMP(parent, $"<b>{curHp}/{maxHp}</b>", 14, smCol, new Vector2(0.50f, 0.59f), new Vector2(0.63f, 0.73f), TextAlignmentOptions.MidlineRight);

            (string lbl, int val, Color col)[] svc = {
                ("BANTER",  h.GetEffectiveServiceStat(ServiceStat.Talk),  new Color(0.22f, 0.78f, 1.00f)),
                ("ENERGY",  h.GetEffectiveServiceStat(ServiceStat.Party), new Color(1.00f, 0.86f, 0.22f)),
                ("ROMANCE", h.GetEffectiveServiceStat(ServiceStat.Love),  new Color(0.80f, 0.24f, 1.00f)),
                ("SERVICE", h.GetEffectiveServiceStat(ServiceStat.Skill), new Color(0.24f, 0.90f, 0.40f)),
            };
            for (int i = 0; i < svc.Length; i++)
            {
                float y0 = 0.44f - i * 0.125f;
                MakeTMP(parent, svc[i].lbl, 14, new Color(0.94f, 0.90f, 0.94f), new Vector2(0.20f, y0), new Vector2(0.33f, y0 + 0.11f), TextAlignmentOptions.MidlineLeft);
                MakeBar(parent, Mathf.Clamp01(svc[i].val / 100f), 1f, svc[i].col, new Vector2(0.34f, y0 + 0.025f), new Vector2(0.54f, y0 + 0.085f));
                MakeTMP(parent, $"<b>{svc[i].val}</b>", 14, Color.white, new Vector2(0.55f, y0), new Vector2(0.63f, y0 + 0.11f), TextAlignmentOptions.MidlineRight);
            }

            // Right column: 4 Personality traits
            MakeTMP(parent, "<color=#E2C890><b>PERSONALITY</b></color>", 14, Color.white, new Vector2(0.66f, 0.59f), new Vector2(0.97f, 0.73f), TextAlignmentOptions.MidlineLeft);
            (string lbl, AppealTrait tr)[] looks = {
                ("Sexy", AppealTrait.Sexy), ("Beauty", AppealTrait.Beauty), ("Cute", AppealTrait.Cute), ("Funny", AppealTrait.Funny)
            };
            for (int i = 0; i < looks.Length; i++)
            {
                float y0 = 0.44f - i * 0.125f;
                int v = h.GetEffectiveLookAppeal(looks[i].tr);
                MakeTMP(parent, looks[i].lbl, 14, new Color(0.92f, 0.88f, 0.92f), new Vector2(0.66f, y0), new Vector2(0.84f, y0 + 0.11f), TextAlignmentOptions.MidlineLeft);
                var iconSp = GetLookIconSprite(v);
                if (iconSp != null)
                {
                    var icGo = new GameObject($"HoverLook_{looks[i].lbl}", typeof(RectTransform), typeof(Image));
                    icGo.transform.SetParent(parent, false);
                    var icRt = icGo.GetComponent<RectTransform>();
                    icRt.anchorMin = new Vector2(0.85f, y0 + 0.005f);
                    icRt.anchorMax = new Vector2(0.95f, y0 + 0.105f);
                    icRt.offsetMin = Vector2.zero; icRt.offsetMax = Vector2.zero;
                    var icImg = icGo.GetComponent<Image>();
                    icImg.sprite = iconSp;
                    icImg.preserveAspect = true;
                    icImg.raycastTarget = false;
                }
                else
                {
                    MakeTMP(parent, GetLookSym(v), 14, Color.white, new Vector2(0.84f, y0), new Vector2(0.96f, y0 + 0.11f), TextAlignmentOptions.MidlineRight);
                }
            }
        }

        public static void BuildProfileCardContent(RectTransform parent, HostessData h, string roleTag = null, Color? roleColor = null, HostessOutfitPlaceholder previewOutfit = null)
        {
            if (h == null)
            {
                if (!string.IsNullOrEmpty(roleTag))
                    MakeSubHeader(parent, roleTag, 0.855f);
                MakeTMP(parent, "[ EMPTY SLOT ]\nSelect a hostess to assign", 15, new Color(0.75f, 0.65f, 0.72f), new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.70f), TextAlignmentOptions.Center);
                return;
            }

            string code = GetRarityCode(h);
            Color rCol = GetRarityColor(code);

            // Top Rarity Crown Banner
            var ban = new GameObject("RarityBanner", typeof(RectTransform));
            ban.transform.SetParent(parent, false);
            var brt = ban.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.04f, 0.905f); brt.anchorMax = new Vector2(0.96f, 0.965f);
            brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
            ban.AddComponent<Image>().color = new Color(rCol.r * 0.35f, rCol.g * 0.35f, rCol.b * 0.35f, 0.95f);
            MakeTMP(ban.transform, GetRarityBanner(h), 17, rCol, Vector2.zero, Vector2.one, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;

            // Profile / Role Sub-Header (OUT · CURRENT / IN · NEW)
            MakeSubHeader(parent, !string.IsNullOrEmpty(roleTag) ? roleTag : "Profile", 0.855f);

            // Portrait Box
            var pFrame = new GameObject("PortraitFrame", typeof(RectTransform));
            pFrame.transform.SetParent(parent, false);
            var prt = pFrame.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.06f, 0.67f); prt.anchorMax = new Vector2(0.45f, 0.85f);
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
            DrawAbilityRow(parent, "HP",    Mathf.RoundToInt(GetEffectivePreShiftStamina(h)), Mathf.RoundToInt(h.maxStamina), Mathf.Max(1f, h.maxStamina), new Color(0.96f, 0.60f, 0.14f), 0.495f, showCap: true);
            DrawAbilityRow(parent, "BANTER",  h.GetEffectiveServiceStat(ServiceStat.Talk),  h.GetServiceStatCap(ServiceStat.Talk),  100f, new Color(0.22f, 0.78f, 1.00f), 0.435f, showCap: true);
            DrawAbilityRow(parent, "ENERGY",  h.GetEffectiveServiceStat(ServiceStat.Party), h.GetServiceStatCap(ServiceStat.Party), 100f, new Color(1.00f, 0.86f, 0.22f), 0.375f, showCap: true);
            DrawAbilityRow(parent, "ROMANCE", h.GetEffectiveServiceStat(ServiceStat.Love),  h.GetServiceStatCap(ServiceStat.Love),  100f, new Color(0.80f, 0.24f, 1.00f), 0.315f, showCap: true);
            DrawAbilityRow(parent, "SERVICE", h.GetEffectiveServiceStat(ServiceStat.Skill), h.GetServiceStatCap(ServiceStat.Skill), 100f, new Color(0.24f, 0.90f, 0.40f), 0.255f, showCap: true);

            // Personality Sub-Header + 4-Column Table
            MakeSubHeader(parent, "Personality", 0.205f);
            string[] lbls = { "Bold", "Elegant", "Sweet", "Playful" };
            AppealTrait[] traits = { AppealTrait.Sexy, AppealTrait.Beauty, AppealTrait.Cute, AppealTrait.Funny };
            int[] previewVals = null;
            bool curAllowStar = StylingSuiteCatalog.HasDiamondItemEquipped(h);
            bool prevAllowStar = previewOutfit != null && (previewOutfit.equippedOutfitId == "diamond_preview" || curAllowStar);
            if (previewOutfit != null)
            {
                previewVals = new int[4];
                int prevCap = prevAllowStar ? 100 : cap;
                for (int i = 0; i < 4; i++)
                {
                    int newRaw = h.stats != null ? h.stats.GetAppeal(traits[i]) + previewOutfit.GetLookBonus(traits[i]) : h.GetEffectiveLookAppeal(traits[i]);
                    previewVals[i] = Mathf.Clamp(newRaw, 0, prevCap);
                }
                StylingSuiteCatalog.EnforceLookConstraints(previewVals, prevAllowStar);
            }

            for (int i = 0; i < 4; i++)
            {
                float x0 = 0.05f + i * 0.225f;
                float x1 = x0 + 0.22f;
                var cell = new GameObject($"Look_{lbls[i]}", typeof(RectTransform));
                cell.transform.SetParent(parent, false);
                var crt = cell.GetComponent<RectTransform>();
                crt.anchorMin = new Vector2(x0, 0.085f); crt.anchorMax = new Vector2(x1, 0.195f);
                crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
                cell.AddComponent<Image>().color = new Color(0.14f, 0.03f, 0.08f, 0.92f);

                var lookLbl = MakeTMP(cell.transform, lbls[i], 14, Color.white, new Vector2(0.03f, 0.56f), new Vector2(0.97f, 1f), TextAlignmentOptions.Center);
                lookLbl.enableAutoSizing = true; lookLbl.fontSizeMin = 10f; lookLbl.fontSizeMax = 14f;
                int curVal = h.GetEffectiveLookAppeal(traits[i]);
                Sprite curSp = GetLookIconSprite(curVal, curAllowStar);
                Sprite newSp = previewVals != null ? GetLookIconSprite(previewVals[i], prevAllowStar) : curSp;
                bool changed = previewVals != null && newSp != curSp;

                if (changed)
                {
                    AddLookIconImage(cell.transform, "CurIcon", curSp, new Vector2(0.06f, 0.08f), new Vector2(0.42f, 0.54f));
                    MakeTMP(cell.transform, "→", 15, new Color(1f, 0.85f, 0.35f), new Vector2(0.38f, 0.08f), new Vector2(0.62f, 0.54f), TextAlignmentOptions.Center);
                    AddLookIconImage(cell.transform, "NewIcon", newSp, new Vector2(0.58f, 0.08f), new Vector2(0.94f, 0.54f));
                }
                else
                {
                    AddLookIconImage(cell.transform, "CurIcon", curSp, new Vector2(0.24f, 0.06f), new Vector2(0.76f, 0.56f));
                }
            }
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

        private static void DrawAbilityRow(RectTransform parent, string label, int cur, int max, float scale, Color col, float y, bool showCap = true)
        {
            MakeTMP(parent, $"<b>{label}</b>", 15, col, new Vector2(0.06f, y + 0.015f), new Vector2(0.38f, y + 0.055f), TextAlignmentOptions.MidlineLeft);
            string valStr = showCap ? $"<b>{cur}/{max}</b>" : $"<b>{cur}</b>";
            MakeTMP(parent, valStr, 15, Color.white, new Vector2(0.40f, y + 0.015f), new Vector2(0.94f, y + 0.055f), TextAlignmentOptions.MidlineRight);
            MakeBar(parent, cur / scale, showCap ? max / scale : 0f, col, new Vector2(0.06f, y), new Vector2(0.94f, y + 0.014f));
        }

        public static void MakeBar(RectTransform parent, float curNorm, float capNorm, Color col, Vector2 min, Vector2 max)
        {
            var track = new GameObject("BarTrack", typeof(RectTransform));
            track.transform.SetParent(parent, false);
            var trt = track.GetComponent<RectTransform>();
            trt.anchorMin = min; trt.anchorMax = max;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            track.AddComponent<Image>().color = new Color(0.10f, 0.02f, 0.06f, 0.95f);

            var capObj = new GameObject("CapFill", typeof(RectTransform));
            capObj.transform.SetParent(track.transform, false);
            var crt = capObj.GetComponent<RectTransform>();
            crt.anchorMin = Vector2.zero; crt.anchorMax = new Vector2(Mathf.Clamp01(capNorm), 1f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            capObj.AddComponent<Image>().color = new Color(col.r * 0.35f, col.g * 0.35f, col.b * 0.35f, 0.85f);

            var fillObj = new GameObject("CurFill", typeof(RectTransform));
            fillObj.transform.SetParent(track.transform, false);
            var frt = fillObj.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(Mathf.Clamp01(curNorm), 1f);
            frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            fillObj.AddComponent<Image>().color = col;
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
            tmp.text = text;
            tmp.fontSize = size;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = Mathf.Max(11f, size * 0.68f);
            tmp.fontSizeMax = size * 1.15f;
            tmp.color = col;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.extraPadding = true;
            if (_crispMat != null) tmp.fontSharedMaterial = _crispMat;
            if (margin.HasValue) tmp.margin = margin.Value;
            return tmp;
        }
    }
}
