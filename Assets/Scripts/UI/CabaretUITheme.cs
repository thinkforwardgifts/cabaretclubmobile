using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CabaretClub.UI
{
    /// <summary>
    /// Enforces the authentic Classic Cabaret Club UI typography & 1px thin-border aesthetic
    /// uniformly from Title Screen -> Club Office -> Modals -> Floor HUD -> Popups:
    /// - Clean slender modern sans-serif (CabaretCleanSans) for all HUD, menus, numbers, and logs (ZERO Times New Roman).
    /// - High-contrast flare-sans (CabaretFlareStat) exclusively on stat tags (HP / TALK / PARTY / LOVE / SKILL).
    /// </summary>
    public class CabaretUITheme : MonoBehaviour
    {
        private static TMP_FontAsset s_cleanSans;
        private static TMP_FontAsset s_flareStat;
        private static TMP_FontAsset s_symbolFallback;
        private static bool s_initialized;

        /// <summary>Glyphs pre-added to both font atlases (ellipsis is required by TMP's Ellipsis overflow mode).</summary>
        public const string PrebakedGlyphs =
            "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
            ".,:;!?'\"()[]<>/\\-+=_*&%#@~|·¥$\u2014\u2013\u00D7\u25CF\u25C6\u2715\u2716\u2713\u2022\u2026\u25CB\u25CE\u25B3▶◀▲▼★♥→";

        private static void PrebakeGlyphs(TMP_FontAsset fa)
        {
            if (fa == null) return;
            fa.TryAddCharacters(PrebakedGlyphs, out _);
        }

        public static TMP_FontAsset CleanSansFont
        {
            get { EnsureFonts(); return s_cleanSans; }
        }

        public static TMP_FontAsset FlareStatFont
        {
            get { EnsureFonts(); return s_flareStat != null ? s_flareStat : s_cleanSans; }
        }

        private static void EnsureFonts()
        {
            if (s_initialized && s_cleanSans != null && s_cleanSans.material != null && s_cleanSans.atlasTexture != null) return;
            s_initialized = true;

            // Build universal dynamic SDF from CabaretCleanSans.ttf (Bahnschrift) so every screen shares one crisp font
            var ttf = Resources.Load<Font>("Fonts/CabaretCleanSans");
            if (ttf != null)
            {
                s_cleanSans = TMP_FontAsset.CreateFontAsset(ttf, 64, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
                s_cleanSans.name = "CabaretCleanSans_UniversalSDF";
                s_cleanSans.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                StyleFontMaterial(s_cleanSans.material, isFlareStat: false);

                // Share the same universal Bahnschrift family for stat tags with pop-out outline/underlay
                s_flareStat = TMP_FontAsset.CreateFontAsset(ttf, 64, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
                s_flareStat.name = "CabaretFlareStat_UniversalSDF";
                s_flareStat.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                StyleFontMaterial(s_flareStat.material, isFlareStat: true);
            }

            if (s_cleanSans == null)
            {
                s_cleanSans = Resources.Load<TMP_FontAsset>("UI/CabaretCleanSans_SDF");
                if (s_cleanSans != null && s_cleanSans.material != null)
                    StyleFontMaterial(s_cleanSans.material, isFlareStat: false);
            }
            if (s_flareStat == null)
            {
                s_flareStat = Resources.Load<TMP_FontAsset>("UI/CabaretFlareStat_SDF");
                if (s_flareStat != null && s_flareStat.material != null)
                    StyleFontMaterial(s_flareStat.material, isFlareStat: true);
            }

            // Attach symbol fallback (Segoe UI Symbol) so ★, ✖, ✓, ◎, ●, ▲, ◆, → never render as missing □ boxes
            var symTtf = Resources.Load<Font>("Fonts/CabaretSymbols");
            if (symTtf != null)
            {
                s_symbolFallback = TMP_FontAsset.CreateFontAsset(symTtf, 64, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 512, 512);
                s_symbolFallback.name = "CabaretSymbols_FallbackSDF";
                s_symbolFallback.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                StyleFontMaterial(s_symbolFallback.material, isFlareStat: false);
                PrebakeGlyphs(s_symbolFallback);
                if (s_cleanSans != null)
                {
                    if (s_cleanSans.fallbackFontAssetTable == null) s_cleanSans.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
                    if (!s_cleanSans.fallbackFontAssetTable.Contains(s_symbolFallback)) s_cleanSans.fallbackFontAssetTable.Add(s_symbolFallback);
                }
                if (s_flareStat != null)
                {
                    if (s_flareStat.fallbackFontAssetTable == null) s_flareStat.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
                    if (!s_flareStat.fallbackFontAssetTable.Contains(s_symbolFallback)) s_flareStat.fallbackFontAssetTable.Add(s_symbolFallback);
                }
            }

            PrebakeGlyphs(s_cleanSans);
            PrebakeGlyphs(s_flareStat);
        }

        public static void StyleFontMaterial(Material mat, bool isFlareStat)
        {
            if (mat == null) return;
            if (isFlareStat)
            {
                // Pop-out Classic Cabaret arcade display profile (Currency, Stat Tags, Names, Alerts, Titles)
                if (mat.HasProperty("_FaceDilate")) mat.SetFloat("_FaceDilate", 0.05f);
                mat.EnableKeyword("OUTLINE_ON");
                if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", 0.14f);
                if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", new Color(0f, 0f, 0f, 0.94f));
                mat.EnableKeyword("UNDERLAY_ON");
                if (mat.HasProperty("_UnderlayColor")) mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.92f));
                if (mat.HasProperty("_UnderlayOffsetX")) mat.SetFloat("_UnderlayOffsetX", 0.34f);
                if (mat.HasProperty("_UnderlayOffsetY")) mat.SetFloat("_UnderlayOffsetY", -0.50f);
                if (mat.HasProperty("_UnderlayDilate")) mat.SetFloat("_UnderlayDilate", 0.16f);
                if (mat.HasProperty("_UnderlaySoftness")) mat.SetFloat("_UnderlaySoftness", 0.08f);
            }
            else
            {
                // Clean crisp readable profile matching Title Screen (Choice Menus, Logs, Body Descriptions, Sub-labels)
                if (mat.HasProperty("_FaceDilate")) mat.SetFloat("_FaceDilate", 0.03f);
                mat.EnableKeyword("OUTLINE_ON");
                if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", 0.05f);
                if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", new Color(0f, 0f, 0f, 0.85f));
                mat.EnableKeyword("UNDERLAY_ON");
                if (mat.HasProperty("_UnderlayColor")) mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.80f));
                if (mat.HasProperty("_UnderlayOffsetX")) mat.SetFloat("_UnderlayOffsetX", 0.12f);
                if (mat.HasProperty("_UnderlayOffsetY")) mat.SetFloat("_UnderlayOffsetY", -0.18f);
                if (mat.HasProperty("_UnderlayDilate")) mat.SetFloat("_UnderlayDilate", 0.00f);
                if (mat.HasProperty("_UnderlaySoftness")) mat.SetFloat("_UnderlaySoftness", 0.04f);
            }
        }

        public static bool IsStatTagObject(TMP_Text tmp)
        {
            if (tmp == null) return false;
            string n = tmp.gameObject.name;
            if (n == "ServiceHdr" || n == "LblHP" || n == "LblTalk" || n == "LblParty" || n == "LblLove" || n == "LblSkill")
                return true;
            string raw = tmp.text;
            if (!string.IsNullOrEmpty(raw) && (raw == "BANTER" || raw == "ENERGY" || raw == "ROMANCE" || raw == "SERVICE" || raw == "TALK" || raw == "PARTY" || raw == "LOVE" || raw == "SKILL" || raw == "HP"))
                return true;
            return false;
        }

        public static bool IsPopOutDisplayObject(TMP_Text tmp)
        {
            if (tmp == null) return false;
            string n = tmp.gameObject.name;
            if (n == "MoneyText" || n == "Cash" || n == "DetailName" || n == "HelpBanner" ||
                n == "BannerText" || n == "ToastText" || n == "FloatingBonusText" ||
                n == "FeverLv" || n == "FeverMainLbl" || n == "FeverTierLbl" ||
                n == "FeverKickerTxt" || n == "FeverTierSubTxt" ||
                n == "VsLabel" || n == "MainTitle" || n == "ClubTitle" ||
                n == "CountTxt" || n == "Num" || n == "RankTxt" || n == "YenSym")
                return true;
            string pName = tmp.transform.parent != null ? tmp.transform.parent.name : "";
            return pName == "FeverBtn" || pName == "FeverSlashBanner" || pName == "OpenShiftBanner";
        }

        public static bool IsGoldGradientObject(TMP_Text tmp)
        {
            if (tmp == null) return false;
            string n = tmp.gameObject.name;
            if (n == "MoneyText" || n == "Cash" || n == "MainTitle" || n == "ClubTitle" || n == "FeverMainLbl")
                return true;
            string pName = tmp.transform.parent != null ? tmp.transform.parent.name : "";
            return (pName == "FeverBtn" && (n == "Label" || n == "Txt")) ||
                   (pName == "FeverSlashBanner" && n == "Txt");
        }

        public static void ApplyToHierarchy(Transform root)
        {
            if (root == null) return;
            EnsureFonts();
            if (s_cleanSans == null) return;

            // Ensure all sliced thin-border Images render at crisp 1.0x pixel density and never blow out as blinding white boxes
            var imgs = root.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < imgs.Length; i++)
            {
                var img = imgs[i];
                if (img != null && img.sprite != null)
                {
                    string sn = img.sprite.name;
                    if (img.type == Image.Type.Sliced && (sn.StartsWith("Studio_") || sn.StartsWith("Cabaret_") || sn == "Panel_Glass" || sn.StartsWith("Btn_")))
                        img.pixelsPerUnitMultiplier = 1f;

                    bool isWhitePlaque = sn == "Studio_HairlineBox" || sn == "Studio_ThinCell" || sn == "Studio_Plaque";
                    if (isWhitePlaque && img.color.a > 0.5f && img.color.r > 0.65f && img.color.g > 0.65f && img.color.b > 0.65f)
                        img.color = new Color(0.11f, 0.04f, 0.14f, 0.94f);
                }
            }

            var topGold = new Color(1.00f, 0.99f, 0.86f, 1f);
            var botGold = new Color(0.95f, 0.74f, 0.16f, 1f);

            var texts = root.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                var t = texts[i];
                if (t == null) continue;
                bool isStat = IsStatTagObject(t);
                bool isPop  = !isStat && IsPopOutDisplayObject(t);
                var targetFont = (isStat || isPop) ? FlareStatFont : s_cleanSans;
                if (targetFont != null && (t.font != targetFont || t.fontSharedMaterial != targetFont.material))
                {
                    t.font = targetFont;
                    if (targetFont.material != null)
                        t.fontSharedMaterial = targetFont.material;
                }
                if (isStat)
                {
                    t.characterSpacing = 3.2f; // Crisp wide Classic Cabaret letter-spacing on TALK / PARTY / LOVE / SKILL
                    t.fontStyle |= FontStyles.Bold;
                }
                else if (isPop)
                {
                    t.characterSpacing = 0.6f;
                    t.fontStyle |= FontStyles.Bold;
                    if (IsGoldGradientObject(t))
                    {
                        t.color = Color.white;
                        t.enableVertexGradient = true;
                        t.colorGradient = new VertexGradient(topGold, topGold, botGold, botGold);
                    }
                }

                // Universal contrast rule: any text inside a bright/gold button uses dark obsidian ink
                var parentBtn = t.GetComponentInParent<Button>(true);
                if (parentBtn != null && parentBtn.TryGetComponent<Image>(out var btnImg))
                {
                    string bsn = btnImg.sprite != null ? btnImg.sprite.name : "";
                    float lum = 0.299f * btnImg.color.r + 0.587f * btnImg.color.g + 0.114f * btnImg.color.b;
                    bool isGoldBtn = bsn == "Btn_Gold" || bsn.Contains("GoldBtn") || bsn == "Cabaret_BubbleGold"
                                  || (btnImg.color.a > 0.5f && lum > 0.58f && bsn != "Btn_DarkGlass");
                    if (isGoldBtn)
                    {
                        t.enableVertexGradient = false;
                        t.color = new Color(0.11f, 0.05f, 0.06f, 1f);
                        t.fontStyle |= FontStyles.Bold;
                    }
                }
            }
        }

        /// <summary>
        /// Styles a top-left menu's prompt box ("She's giving a signal.", "Looks like trouble.", "Time for the check.")
        /// as an authentic Classic Cabaret speech-bubble caption visually separated from the 4 selectable choices below it.
        /// </summary>
        public static void StylePromptHeaderBox(Transform stackRoot, TMP_Text headerText, bool addGapSpacer = true)
        {
            if (stackRoot == null || headerText == null) return;
            Transform headerBox = headerText.transform.parent;
            if (headerBox == null) return;

            headerBox.SetSiblingIndex(0);
            if (headerBox.TryGetComponent<Image>(out var hImg))
            {
                var bubbleSp = Resources.Load<Sprite>("UI/Cabaret_Bubble") ?? Resources.Load<Sprite>("UI/Studio_HairlineBox");
                if (bubbleSp != null)
                {
                    hImg.sprite = bubbleSp;
                    hImg.type = Image.Type.Sliced;
                    hImg.pixelsPerUnitMultiplier = 1f;
                }
                hImg.color = new Color(0.95f, 0.96f, 1.0f, 0.98f);
                hImg.raycastTarget = false;
            }

            // Left gold accent bar distinguishing the non-clickable speech prompt from button rows
            if (headerBox.Find("PromptAccentBar") == null)
            {
                var bar = new GameObject("PromptAccentBar", typeof(RectTransform));
                bar.transform.SetParent(headerBox, false);
                var brt = bar.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.01f, 0.14f);
                brt.anchorMax = new Vector2(0.028f, 0.86f);
                brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
                var bImg = bar.AddComponent<Image>();
                bImg.color = new Color(0.96f, 0.82f, 0.30f, 0.95f);
                bImg.raycastTarget = false;
            }

            // Bottom-left Classic Cabaret speech-bubble pointer triangle ("▼")
            if (headerBox.Find("PromptSpeechTail") == null)
            {
                var tailSp = Resources.Load<Sprite>("UI/Cabaret_TailDown");
                if (tailSp != null)
                {
                    var tail = new GameObject("PromptSpeechTail", typeof(RectTransform));
                    tail.transform.SetParent(headerBox, false);
                    var trt = tail.GetComponent<RectTransform>();
                    trt.anchorMin = new Vector2(0.07f, -0.25f);
                    trt.anchorMax = new Vector2(0.14f, 0.02f);
                    trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
                    var tImg = tail.AddComponent<Image>();
                    tImg.sprite = tailSp;
                    tImg.preserveAspect = true;
                    tImg.color = new Color(0.95f, 0.96f, 1.0f, 0.98f);
                    tImg.raycastTarget = false;
                }
            }

            if (!headerBox.TryGetComponent<LayoutElement>(out var hLe))
                hLe = headerBox.gameObject.AddComponent<LayoutElement>();
            hLe.preferredHeight = 46f;
            hLe.flexibleHeight = 0.85f;

            var hrt = headerText.rectTransform;
            hrt.anchorMin = new Vector2(0.055f, 0.04f);
            hrt.anchorMax = new Vector2(0.96f, 0.96f);
            hrt.offsetMin = Vector2.zero; hrt.offsetMax = Vector2.zero;
            headerText.color = new Color(1f, 0.94f, 0.74f, 1f);
            headerText.fontSize = 26f;
            headerText.enableAutoSizing = true;
            headerText.fontSizeMin = 19f;
            headerText.fontSizeMax = 27f;
            headerText.margin = new Vector4(4f, 1f, 4f, 1f);
            headerText.raycastTarget = false;

            if (addGapSpacer)
            {
                var spacerTr = stackRoot.Find("HeaderSpacer");
                if (spacerTr == null)
                {
                    var spObj = new GameObject("HeaderSpacer", typeof(RectTransform));
                    spObj.transform.SetParent(stackRoot, false);
                    spacerTr = spObj.transform;
                    var sLe = spObj.AddComponent<LayoutElement>();
                    sLe.minHeight = 14f;
                    sLe.preferredHeight = 14f;
                    sLe.flexibleHeight = 0f;
                }
                spacerTr.SetSiblingIndex(1);
            }
        }

        private void Awake()
        {
            ApplyToHierarchy(transform);
        }

        private void Start()
        {
            ApplyToHierarchy(transform);
        }
    }
}
