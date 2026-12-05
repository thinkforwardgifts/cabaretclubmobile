using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// Top HUD for the landscape shift: animated rolling money counter,
    /// shift timer progress bar, and Fever Time gauge + trigger button.
    /// </summary>
    public class ShiftHudUI : MonoBehaviour
    {
        [Header("References")]
        public ClubGameManager gameManager;

        [Header("Money Counter")]
        public TMP_Text moneyText;
        public float moneyRollSpeed = 95000f;
        private float displayedMoney = 0f;
        private float moneyPopTimer = -1f;
        private int lastTargetRevenue = 0;

        [Header("Shift Timer & Standby")]
        public Slider shiftTimerBar;
        public TMP_Text shiftTimerText;
        public TMP_Text standbyCountText;

        [Header("Fever Gauge")]
        public Slider feverBar;
        public Slider feverSubBar;
        public Button feverButton;
        public TMP_Text feverLevelText;
        public GameObject feverActiveBanner;
        public GameObject feverSlashBanner;
        private bool wasFeverActive = false;
        private float slashTimer = 0f;
        private float feverMaxDuration = 15f;
        private int lastShownYen = -1;
        private int lastShownSec = -1;
        private int lastShownStandby = -1;
        private int lastShownFeverLv = -1;
        private string lastButtonKey = "";
        private string lastBannerTier = "";
        private Club3DCameraController cachedCamCtrl;
        private GameObject standbyRuleObj;

        // Stylized Classic Cabaret Fever visual elements
        private Image feverBarFillImg;
        private RectTransform feverBarGlintRt;
        private Image feverLvBgImg;
        private Image feverBtnBgImg;
        private Image feverBtnCrownImg;
        private Image feverBurstHaloImg;
        private RectTransform feverBurstHaloRt;
        private RectTransform feverBtnGlintRt;
        private TMP_Text feverMainLbl;
        private TMP_Text feverTierLbl;
        private TMP_Text feverSlashTierTxt;
        private RectTransform feverSlashLBurstRt;
        private RectTransform feverSlashRBurstRt;
        private Image feverEdgeTopImg;
        private Image feverEdgeBotImg;

        private static Sprite s_starburstSprite;
        private static Sprite s_glintSprite;

        private void Start()
        {
            if (feverButton != null && gameManager != null)
                feverButton.onClick.AddListener(gameManager.ActivateFever);
            var ruleTr = transform.Find("StandbyRule");
            if (ruleTr != null) standbyRuleObj = ruleTr.gameObject;
            cachedCamCtrl = FindAnyObjectByType<Club3DCameraController>();
            EnsurecabaretDualFeverSubBar();
            BuildFeverButtonEmblem();
            EnhanceFeverSlashBanner();
            EnsureFeverEdgeGlow();
            ApplyTypographyAndTightBoxes();
            CreatePauseHudButton();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            CreateDevQaHudButton();
#endif
            if (transform.root != null)
                CabaretUITheme.ApplyToHierarchy(transform.root);
            // Re-apply italic arcade slant after theme pass
            if (feverMainLbl != null) feverMainLbl.fontStyle = FontStyles.Bold | FontStyles.Italic;
            if (feverTierLbl != null) feverTierLbl.fontStyle = FontStyles.Bold;
            if (feverLevelText != null) feverLevelText.fontStyle = FontStyles.Bold | FontStyles.Italic;
        }

        private static Sprite GetStarburstSprite()
        {
            if (s_starburstSprite != null) return s_starburstSprite;
            const int sz = 128;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float half = (sz - 1) * 0.5f;
            var px = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r >= 1f) { px[y * sz + x] = Color.clear; continue; }
                    float ang = Mathf.Atan2(dy, dx);
                    float rays = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 6f)), 3.2f);
                    float subRays = Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 12f)), 4.5f) * 0.45f;
                    float core = Mathf.SmoothStep(0.55f, 0.08f, r);
                    float ring = Mathf.Exp(-Mathf.Pow((r - 0.66f) / 0.085f, 2f)) * 0.65f;
                    float fade = Mathf.SmoothStep(1.0f, 0.22f, r);
                    float a = Mathf.Clamp01((rays * 0.85f + subRays) * fade + core * 0.55f + ring * (0.45f + 0.55f * rays));
                    px[y * sz + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            s_starburstSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            return s_starburstSprite;
        }

        private static Sprite GetGlintSprite()
        {
            if (s_glintSprite != null) return s_glintSprite;
            const int w = 64, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float diag = (nx - 0.5f) + (ny - 0.5f) * 0.55f;
                    float band = Mathf.Exp(-Mathf.Pow(diag / 0.14f, 2f));
                    px[y * w + x] = new Color(1f, 0.98f, 0.90f, band * 0.85f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            s_glintSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return s_glintSprite;
        }

        private static RectTransform CreateUIObject(Transform parent, string name, Vector2 aMin, Vector2 aMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static void ConfigureHudText(TMP_Text t, float maxSize, float minSize)
        {
            if (t == null) return;
            t.fontSize = maxSize;
            t.enableAutoSizing = true;
            t.fontSizeMin = minSize;
            t.fontSizeMax = maxSize;
            t.margin = new Vector4(2f, 0f, 2f, 0f);
        }

        private void ApplyTypographyAndTightBoxes()
        {
            ConfigureHudText(standbyCountText, 26f, 20f);
            ConfigureHudText(shiftTimerText, 28f, 21f);
            ConfigureHudText(moneyText, 30f, 22f);
            ConfigureHudText(feverLevelText, 22f, 15f);

            var chargesLbl = transform.Find("ChargesLbl")?.GetComponent<TMP_Text>();
            ConfigureHudText(chargesLbl, 23f, 18f);
            if (chargesLbl != null) chargesLbl.color = new Color(0.94f, 0.90f, 0.80f, 0.92f);

            if (transform.Find("ChargesBox") is RectTransform cbRt)
            {
                cbRt.anchorMin = new Vector2(0.765f, 0.20f);
                cbRt.anchorMax = new Vector2(0.985f, 0.86f);
                cbRt.offsetMin = Vector2.zero; cbRt.offsetMax = Vector2.zero;
                if (cbRt.TryGetComponent<Image>(out var boxImg))
                {
                    var goldSp = Resources.Load<Sprite>("UI/Cabaret_BubbleGold");
                    if (goldSp != null)
                    {
                        boxImg.sprite = goldSp;
                        boxImg.type = Image.Type.Sliced;
                        boxImg.pixelsPerUnitMultiplier = 1f;
                        boxImg.color = new Color(1f, 0.96f, 0.84f, 0.96f);
                    }
                }
                var yenBadge = cbRt.Find("YenBadge");
                if (yenBadge != null)
                {
                    if (yenBadge.TryGetComponent<Image>(out var ybImg))
                        ybImg.color = new Color(0.98f, 0.80f, 0.22f, 1f);
                    var yenSym = yenBadge.Find("YenSym")?.GetComponent<TMP_Text>();
                    ConfigureHudText(yenSym, 22f, 16f);
                    if (yenSym != null) yenSym.color = new Color(0.14f, 0.08f, 0.01f, 1f);
                }
            }

            if (feverMainLbl != null)
                ConfigureHudText(feverMainLbl, 25f, 16f);
            if (feverTierLbl != null)
                ConfigureHudText(feverTierLbl, 16f, 11f);
        }

        private void EnsurecabaretDualFeverSubBar()
        {
            if (feverBar == null) return;
            var parent = feverBar.transform.parent;
            if (parent == null) return;

            // 1. Sleek smoky backing deck behind the Fever gauge + Lv pill (x: 0.660..0.873, bottom-right)
            if (parent.Find("FeverDeckBg") == null)
            {
                var deckRt = CreateUIObject(parent, "FeverDeckBg", new Vector2(0.660f, -8.88f), new Vector2(0.873f, -7.95f));
                deckRt.SetSiblingIndex(feverBar.transform.GetSiblingIndex());
                var deckImg = deckRt.gameObject.AddComponent<Image>();
                var bubbleSp = Resources.Load<Sprite>("UI/Cabaret_Bubble") ?? Resources.Load<Sprite>("UI/Studio_HairlineBox");
                if (bubbleSp != null) { deckImg.sprite = bubbleSp; deckImg.type = Image.Type.Sliced; deckImg.pixelsPerUnitMultiplier = 1f; }
                deckImg.color = new Color(0.16f, 0.09f, 0.18f, 0.86f);
                deckImg.raycastTarget = false;
            }

            // 2. Main 3-tier FeverBar with Lv.1 / Lv.2 segment ticks and sweeping glint
            if (feverBar.TryGetComponent<RectTransform>(out var fbRt))
            {
                fbRt.anchorMin = new Vector2(0.672f, -8.27f);
                fbRt.anchorMax = new Vector2(0.863f, -8.01f);
                fbRt.offsetMin = Vector2.zero; fbRt.offsetMax = Vector2.zero;
            }
            if (feverBar.fillRect != null)
                feverBarFillImg = feverBar.fillRect.GetComponent<Image>();

            if (feverBar.transform.Find("TierTick1") == null)
            {
                int idx = 1;
                foreach (float tx in new[] { 0.333f, 0.666f })
                {
                    var tickRt = CreateUIObject(feverBar.transform, $"TierTick{idx++}", new Vector2(tx, 0f), new Vector2(tx, 1f));
                    tickRt.sizeDelta = new Vector2(2f, 0f);
                    var tImg = tickRt.gameObject.AddComponent<Image>();
                    tImg.color = new Color(0.06f, 0.04f, 0.08f, 0.85f);
                    tImg.raycastTarget = false;
                }
            }

            if (feverBar.fillRect != null && feverBar.fillRect.parent != null)
            {
                var fillArea = feverBar.fillRect.parent;
                if (fillArea.GetComponent<RectMask2D>() == null)
                    fillArea.gameObject.AddComponent<RectMask2D>();
                if (fillArea.Find("FeverBarGlint") == null)
                {
                    feverBarGlintRt = CreateUIObject(fillArea, "FeverBarGlint", new Vector2(0f, 0f), new Vector2(0.24f, 1f));
                    var gImg = feverBarGlintRt.gameObject.AddComponent<Image>();
                    gImg.sprite = GetGlintSprite();
                    gImg.color = new Color(1f, 0.98f, 0.84f, 0.65f);
                    gImg.raycastTarget = false;
                }
            }

            // 3. Styled slanted Lv.0-Lv.3 badge pill
            if (feverLevelText != null && feverLevelText.TryGetComponent<RectTransform>(out var lvRt))
            {
                lvRt.anchorMin = new Vector2(0.670f, -8.81f);
                lvRt.anchorMax = new Vector2(0.722f, -8.33f);
                lvRt.offsetMin = Vector2.zero; lvRt.offsetMax = Vector2.zero;
                lvRt.localRotation = Quaternion.Euler(0f, 0f, -4f);
                feverLevelText.alignment = TextAlignmentOptions.Center;

                var existingBadge = parent.Find("FeverLvBadge");
                if (existingBadge == null)
                {
                    var bRt = CreateUIObject(parent, "FeverLvBadge", lvRt.anchorMin, lvRt.anchorMax);
                    bRt.SetSiblingIndex(lvRt.GetSiblingIndex());
                    bRt.localRotation = Quaternion.Euler(0f, 0f, -4f);
                    feverLvBgImg = bRt.gameObject.AddComponent<Image>();
                    var pillSp = Resources.Load<Sprite>("UI/Cabaret_AlertPill") ?? Resources.Load<Sprite>("UI/Cabaret_BubbleGold");
                    if (pillSp != null) { feverLvBgImg.sprite = pillSp; feverLvBgImg.type = Image.Type.Sliced; feverLvBgImg.pixelsPerUnitMultiplier = 1f; }
                    feverLvBgImg.color = new Color(0.18f, 0.17f, 0.24f, 0.96f);
                    feverLvBgImg.raycastTarget = false;
                }
                else
                {
                    feverLvBgImg = existingBadge.GetComponent<Image>();
                }
            }

            if (feverSubBar == null)
            {
                var existing = parent.Find("FeverMagentaSubBar");
                if (existing != null)
                {
                    feverSubBar = existing.GetComponent<Slider>();
                }
                else
                {
                    // Build the authentic Classic Cabaret thin 3-segment Magenta Fever Sub-Bar next to the Lv badge
                    var subObj = new GameObject("FeverMagentaSubBar", typeof(RectTransform));
                    subObj.transform.SetParent(parent, false);
                    var srt = subObj.GetComponent<RectTransform>();
                    srt.anchorMin = new Vector2(0.728f, -8.64f);
                    srt.anchorMax = new Vector2(0.863f, -8.38f);
                    srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;

                    var trackSp = Resources.Load<Sprite>("UI/Studio_GaugeTrack");
                    var fillSp  = Resources.Load<Sprite>("UI/Studio_GaugeFill");
                    var tImg = subObj.AddComponent<Image>();
                    if (trackSp != null) { tImg.sprite = trackSp; tImg.type = Image.Type.Sliced; tImg.pixelsPerUnitMultiplier = 1f; }
                    else tImg.color = new Color(0.08f, 0.05f, 0.08f, 0.92f);
                    tImg.raycastTarget = false;

                    var fillArea = CreateUIObject(subObj.transform, "FillArea", Vector2.zero, Vector2.one);
                    var flrt = CreateUIObject(fillArea, "Fill", Vector2.zero, Vector2.one);
                    var fImg = flrt.gameObject.AddComponent<Image>();
                    if (fillSp != null) { fImg.sprite = fillSp; fImg.type = Image.Type.Sliced; fImg.pixelsPerUnitMultiplier = 1f; }
                    fImg.color = new Color(0.95f, 0.22f, 0.72f, 1f);
                    fImg.raycastTarget = false;

                    foreach (float tx in new[] { 0.333f, 0.666f })
                    {
                        var trt = CreateUIObject(subObj.transform, "Tick", new Vector2(tx, 0f), new Vector2(tx, 1f));
                        trt.sizeDelta = new Vector2(1.5f, 0f);
                        var tkImg = trt.gameObject.AddComponent<Image>();
                        tkImg.color = new Color(0.92f, 0.90f, 0.95f, 0.85f);
                        tkImg.raycastTarget = false;
                    }

                    feverSubBar = subObj.AddComponent<Slider>();
                    feverSubBar.interactable = false;
                    feverSubBar.fillRect = flrt;
                    feverSubBar.value = 0f;
                }
            }
        }

        private void BuildFeverButtonEmblem()
        {
            if (feverButton == null) return;
            var btnRt = feverButton.GetComponent<RectTransform>();
            var parent = feverButton.transform.parent;

            btnRt.anchorMin = new Vector2(0.878f, -8.84f);
            btnRt.anchorMax = new Vector2(0.988f, -7.92f);
            btnRt.offsetMin = Vector2.zero; btnRt.offsetMax = Vector2.zero;
            btnRt.localRotation = Quaternion.Euler(0f, 0f, -3.5f);

            // Prevent Unity's default disabledColor from turning the Fever crest into a washed-out grey box
            var cb = feverButton.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.10f, 1.04f, 1f);
            cb.pressedColor = new Color(0.88f, 0.84f, 0.80f, 1f);
            cb.selectedColor = new Color(1.06f, 1.04f, 1.00f, 1f);
            cb.disabledColor = Color.white;
            feverButton.colors = cb;

            feverBtnBgImg = feverButton.GetComponent<Image>();
            if (feverBtnBgImg != null)
            {
                var bubbleGold = Resources.Load<Sprite>("UI/Cabaret_BubbleGold") ?? Resources.Load<Sprite>("UI/Btn_Gold");
                if (bubbleGold != null)
                {
                    feverBtnBgImg.sprite = bubbleGold;
                    feverBtnBgImg.type = Image.Type.Sliced;
                    feverBtnBgImg.pixelsPerUnitMultiplier = 1f;
                }
            }

            if (feverButton.GetComponent<RectMask2D>() == null)
                feverButton.gameObject.AddComponent<RectMask2D>();

            // Rotating radial starburst crest behind FeverBtn
            if (parent != null && parent.Find("FeverBurstHalo") == null)
            {
                feverBurstHaloRt = CreateUIObject(parent, "FeverBurstHalo",
                    new Vector2(0.858f, -9.04f), new Vector2(1.008f, -7.72f));
                feverBurstHaloRt.SetSiblingIndex(feverButton.transform.GetSiblingIndex());
                feverBurstHaloImg = feverBurstHaloRt.gameObject.AddComponent<Image>();
                feverBurstHaloImg.sprite = GetStarburstSprite();
                feverBurstHaloImg.preserveAspect = true;
                feverBurstHaloImg.color = new Color(0.75f, 0.35f, 0.95f, 0.16f);
                feverBurstHaloImg.raycastTarget = false;
            }

            // Crown icon inside button
            if (feverButton.transform.Find("FeverCrownIcon") == null)
            {
                var crownSp = Resources.Load<Sprite>("UI/Icons/Icon_Crown");
                if (crownSp != null)
                {
                    var cRt = CreateUIObject(feverButton.transform, "FeverCrownIcon",
                        new Vector2(0.06f, 0.18f), new Vector2(0.32f, 0.84f));
                    feverBtnCrownImg = cRt.gameObject.AddComponent<Image>();
                    feverBtnCrownImg.sprite = crownSp;
                    feverBtnCrownImg.preserveAspect = true;
                    feverBtnCrownImg.raycastTarget = false;
                }
            }
            else
            {
                feverBtnCrownImg = feverButton.transform.Find("FeverCrownIcon")?.GetComponent<Image>();
            }

            // Main headline label + dynamic sub-tier readout
            var existingLbl = feverButton.transform.Find("Label")?.GetComponent<TMP_Text>()
                              ?? feverButton.GetComponentInChildren<TMP_Text>(true);
            if (existingLbl != null)
            {
                existingLbl.gameObject.name = "FeverMainLbl";
                var lrt = existingLbl.rectTransform;
                lrt.anchorMin = new Vector2(0.32f, 0.38f);
                lrt.anchorMax = new Vector2(0.95f, 0.94f);
                lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
                existingLbl.alignment = TextAlignmentOptions.Center;
                existingLbl.fontStyle = FontStyles.Bold | FontStyles.Italic;
                feverMainLbl = existingLbl;
            }

            if (feverButton.transform.Find("FeverTierLbl") == null)
            {
                var tRt = CreateUIObject(feverButton.transform, "FeverTierLbl",
                    new Vector2(0.30f, 0.08f), new Vector2(0.95f, 0.44f));
                feverTierLbl = tRt.gameObject.AddComponent<TextMeshProUGUI>();
                feverTierLbl.text = "0%";
                feverTierLbl.fontSize = 15f;
                feverTierLbl.alignment = TextAlignmentOptions.Center;
                feverTierLbl.color = new Color(0.55f, 0.92f, 1f, 0.95f);
                feverTierLbl.raycastTarget = false;
            }
            else
            {
                feverTierLbl = feverButton.transform.Find("FeverTierLbl")?.GetComponent<TMP_Text>();
            }

            // Sweeping diagonal shine inside button
            if (feverButton.transform.Find("FeverBtnGlint") == null)
            {
                feverBtnGlintRt = CreateUIObject(feverButton.transform, "FeverBtnGlint",
                    new Vector2(-0.4f, 0f), new Vector2(-0.1f, 1f));
                var gImg = feverBtnGlintRt.gameObject.AddComponent<Image>();
                gImg.sprite = GetGlintSprite();
                gImg.color = new Color(1f, 0.98f, 0.85f, 0.72f);
                gImg.raycastTarget = false;
            }
        }

        private void EnhanceFeverSlashBanner()
        {
            if (feverSlashBanner == null) return;
            var rt = feverSlashBanner.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.14f, 0.39f);
            rt.anchorMax = new Vector2(0.86f, 0.61f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            rt.localRotation = Quaternion.Euler(0f, 0f, -3.5f);

            if (feverSlashBanner.TryGetComponent<Image>(out var bg))
            {
                var sp = Resources.Load<Sprite>("UI/Cabaret_BubbleGold") ?? Resources.Load<Sprite>("UI/Studio_SelectedRow");
                if (sp != null) { bg.sprite = sp; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 1f; }
                bg.color = new Color(0.54f, 0.06f, 0.34f, 0.96f);
                bg.raycastTarget = false;
            }

            if (feverSlashBanner.transform.Find("BannerBurstL") == null)
            {
                var burstSp = GetStarburstSprite();
                var crownSp = Resources.Load<Sprite>("UI/Icons/Icon_Crown");

                feverSlashLBurstRt = CreateUIObject(feverSlashBanner.transform, "BannerBurstL",
                    new Vector2(-0.04f, -0.25f), new Vector2(0.16f, 1.25f));
                var lbImg = feverSlashLBurstRt.gameObject.AddComponent<Image>();
                lbImg.sprite = burstSp; lbImg.preserveAspect = true;
                lbImg.color = new Color(1f, 0.85f, 0.25f, 0.82f); lbImg.raycastTarget = false;

                feverSlashRBurstRt = CreateUIObject(feverSlashBanner.transform, "BannerBurstR",
                    new Vector2(0.84f, -0.25f), new Vector2(1.04f, 1.25f));
                var rbImg = feverSlashRBurstRt.gameObject.AddComponent<Image>();
                rbImg.sprite = burstSp; rbImg.preserveAspect = true;
                rbImg.color = new Color(1f, 0.35f, 0.82f, 0.82f); rbImg.raycastTarget = false;

                if (crownSp != null)
                {
                    var lc = CreateUIObject(feverSlashBanner.transform, "CrownL", new Vector2(0.04f, 0.18f), new Vector2(0.13f, 0.82f));
                    var lcImg = lc.gameObject.AddComponent<Image>();
                    lcImg.sprite = crownSp; lcImg.preserveAspect = true; lcImg.color = new Color(1f, 0.90f, 0.32f, 1f); lcImg.raycastTarget = false;

                    var rc = CreateUIObject(feverSlashBanner.transform, "CrownR", new Vector2(0.87f, 0.18f), new Vector2(0.96f, 0.82f));
                    var rcImg = rc.gameObject.AddComponent<Image>();
                    rcImg.sprite = crownSp; rcImg.preserveAspect = true; rcImg.color = new Color(1f, 0.90f, 0.32f, 1f); rcImg.raycastTarget = false;
                }

                var ruleSp = Resources.Load<Sprite>("UI/Studio_GoldRule");
                foreach (var tuple in new[] { ("TopRule", 0.90f, 0.96f), ("BotRule", 0.04f, 0.10f) })
                {
                    var rRt = CreateUIObject(feverSlashBanner.transform, tuple.Item1, new Vector2(0.05f, tuple.Item2), new Vector2(0.95f, tuple.Item3));
                    var rImg = rRt.gameObject.AddComponent<Image>();
                    if (ruleSp != null) rImg.sprite = ruleSp;
                    rImg.color = new Color(1f, 0.88f, 0.32f, 0.95f); rImg.raycastTarget = false;
                }

                var mainTxt = feverSlashBanner.transform.Find("Txt")?.GetComponent<TMP_Text>();
                if (mainTxt != null)
                {
                    mainTxt.text = "CHAMPAGNE TIME!!";
                    var mRt = mainTxt.rectTransform;
                    mRt.anchorMin = new Vector2(0.13f, 0.24f);
                    mRt.anchorMax = new Vector2(0.87f, 0.78f);
                    mRt.offsetMin = Vector2.zero; mRt.offsetMax = Vector2.zero;
                    mainTxt.fontStyle = FontStyles.Bold | FontStyles.Italic;
                    mainTxt.characterSpacing = 3.5f;
                    ConfigureHudText(mainTxt, 56f, 34f);
                }

                var kickerRt = CreateUIObject(feverSlashBanner.transform, "FeverKickerTxt", new Vector2(0.18f, 0.74f), new Vector2(0.82f, 0.92f));
                var kicker = kickerRt.gameObject.AddComponent<TextMeshProUGUI>();
                kicker.text = "CABARET CLIMAX";
                kicker.fontSize = 18f;
                kicker.characterSpacing = 6f;
                kicker.alignment = TextAlignmentOptions.Center;
                kicker.color = new Color(0.46f, 0.94f, 1f, 1f);
                kicker.raycastTarget = false;

                var tierRt = CreateUIObject(feverSlashBanner.transform, "FeverTierSubTxt", new Vector2(0.18f, 0.09f), new Vector2(0.82f, 0.28f));
                feverSlashTierTxt = tierRt.gameObject.AddComponent<TextMeshProUGUI>();
                feverSlashTierTxt.text = "CHAMPAGNE TIME!";
                feverSlashTierTxt.fontSize = 20f;
                feverSlashTierTxt.characterSpacing = 2f;
                feverSlashTierTxt.alignment = TextAlignmentOptions.Center;
                feverSlashTierTxt.color = new Color(1f, 0.93f, 0.56f, 1f);
                feverSlashTierTxt.raycastTarget = false;
            }
            else
            {
                feverSlashTierTxt = feverSlashBanner.transform.Find("FeverTierSubTxt")?.GetComponent<TMP_Text>();
                var existingMainTxt = feverSlashBanner.transform.Find("Txt")?.GetComponent<TMP_Text>();
                if (existingMainTxt != null) existingMainTxt.text = "CHAMPAGNE TIME!!";
                feverSlashLBurstRt = feverSlashBanner.transform.Find("BannerBurstL")?.GetComponent<RectTransform>();
                feverSlashRBurstRt = feverSlashBanner.transform.Find("BannerBurstR")?.GetComponent<RectTransform>();
            }
        }

        private void EnsureFeverEdgeGlow()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            if (canvas.transform.Find("FeverEdgeTop") == null)
            {
                var topRt = CreateUIObject(canvas.transform, "FeverEdgeTop", new Vector2(0f, 0.993f), new Vector2(1f, 1f));
                feverEdgeTopImg = topRt.gameObject.AddComponent<Image>();
                feverEdgeTopImg.color = new Color(1f, 0.78f, 0.24f, 0f);
                feverEdgeTopImg.raycastTarget = false;
                feverEdgeTopImg.gameObject.SetActive(false);

                var botRt = CreateUIObject(canvas.transform, "FeverEdgeBot", new Vector2(0f, 0f), new Vector2(1f, 0.007f));
                feverEdgeBotImg = botRt.gameObject.AddComponent<Image>();
                feverEdgeBotImg.color = new Color(1f, 0.25f, 0.75f, 0f);
                feverEdgeBotImg.raycastTarget = false;
                feverEdgeBotImg.gameObject.SetActive(false);
            }
            else
            {
                feverEdgeTopImg = canvas.transform.Find("FeverEdgeTop")?.GetComponent<Image>();
                feverEdgeBotImg = canvas.transform.Find("FeverEdgeBot")?.GetComponent<Image>();
            }
        }

        private void Update()
        {
            if (gameManager == null)
                return;

            UpdateBossBattleHud();

            if (gameManager.totalShiftRevenue > lastTargetRevenue)
                moneyPopTimer = 0.24f;
            lastTargetRevenue = gameManager.totalShiftRevenue;

            // Smoothly roll the money counter up toward the actual revenue
            displayedMoney = Mathf.MoveTowards(
                displayedMoney,
                gameManager.totalShiftRevenue,
                Mathf.Max(moneyRollSpeed, Mathf.Abs(gameManager.totalShiftRevenue - displayedMoney) * 6f) * Time.deltaTime
            );

            int roundedYen = Mathf.RoundToInt(displayedMoney);
            if (moneyText != null)
            {
                if (roundedYen != lastShownYen)
                {
                    lastShownYen = roundedYen;
                    moneyText.text = $"{roundedYen:N0}¥";
                }
                if (moneyPopTimer > 0f)
                {
                    moneyPopTimer -= Time.deltaTime;
                    float k = Mathf.Clamp01(moneyPopTimer / 0.24f);
                    moneyText.rectTransform.localScale = Vector3.one * (1f + 0.14f * k);
                }
                else if (moneyText.rectTransform.localScale != Vector3.one)
                {
                    moneyText.rectTransform.localScale = Vector3.one;
                }
            }

            // Shift timer bar & MM:SS text (quiet label + bright bold popped countdown numerals)
            if (shiftTimerBar != null && gameManager.shiftDurationSeconds > 0f)
                shiftTimerBar.value = gameManager.shiftTimeRemaining / gameManager.shiftDurationSeconds;

            if (shiftTimerText != null)
            {
                int totalSec = Mathf.Max(0, Mathf.CeilToInt(gameManager.shiftTimeRemaining));
                int key = gameManager.isClosingShift ? -1 : totalSec;
                if (key != lastShownSec)
                {
                    lastShownSec = key;
                    if (gameManager.isClosingShift)
                    {
                        shiftTimerText.text = "Time Left  <color=#FFE878><b>CLOSING</b></color>";
                    }
                    else
                    {
                        string numCol = totalSec <= 20 ? "#FF6E7A" : "#FFE878";
                        shiftTimerText.text = $"Time Left  <color={numCol}><b><mspace=0.60em>{totalSec / 60:00}:{totalSec % 60:00}</mspace></b></color>";
                    }
                }
            }

            if (cachedCamCtrl == null) cachedCamCtrl = FindAnyObjectByType<Club3DCameraController>();
            bool isZoomed = cachedCamCtrl != null && cachedCamCtrl.IsZoomedIntoBooth;

            if (standbyCountText != null)
            {
                if (standbyCountText.gameObject.activeSelf == isZoomed)
                    standbyCountText.gameObject.SetActive(!isZoomed);
                if (standbyRuleObj != null && standbyRuleObj.activeSelf == isZoomed)
                    standbyRuleObj.SetActive(!isZoomed);

                int total = Mathf.Min(8, gameManager.roster.Count);
                int busy = 0;
                foreach (var t in gameManager.tables)
                    if (t != null && t.currentState != CabaretClub.Floor.TableState.Empty && t.assignedHostess != null)
                        busy++;
                int avail = Mathf.Max(0, total - busy);
                if (avail != lastShownStandby)
                {
                    lastShownStandby = avail;
                    standbyCountText.text = $"Standby  <color=#FFE878><b><mspace=0.60em>{avail} / {total}</mspace></b></color>";
                }
            }

            UpdateFeverVisuals();
            UpdateSlashBannerAnimation();
        }

        private void UpdateFeverVisuals()
        {
            bool active = gameManager.isFeverActive;
            if (active && !wasFeverActive)
                feverMaxDuration = Mathf.Max(15f, gameManager.feverTimeRemaining);

            float feverFill = active
                ? Mathf.Clamp01(gameManager.feverTimeRemaining / Mathf.Max(1f, feverMaxDuration))
                : Mathf.Clamp01(gameManager.feverGauge / 300f);

            if (feverBar != null) feverBar.value = feverFill;
            if (feverSubBar != null) feverSubBar.value = feverFill;

            int lv = active ? 99 : (gameManager.feverGauge >= 300f ? 3 : gameManager.feverGauge >= 200f ? 2 : gameManager.feverGauge >= 100f ? 1 : 0);

            // Dynamic Fever bar color & glint sweep
            if (feverBarFillImg != null)
            {
                if (active)
                {
                    float s = 0.5f + 0.5f * Mathf.Sin(Time.time * 10f);
                    feverBarFillImg.color = Color.Lerp(new Color(1f, 0.84f, 0.22f, 1f), new Color(1f, 0.34f, 0.78f, 1f), s);
                }
                else
                {
                    feverBarFillImg.color = lv == 3 ? new Color(1f, 0.96f, 0.54f, 1f) :
                                            lv == 2 ? new Color(1f, 0.42f, 0.82f, 1f) :
                                            lv == 1 ? new Color(1f, 0.84f, 0.22f, 1f) :
                                                      new Color(0.92f, 0.58f, 0.20f, 1f);
                }
            }

            if (feverBarGlintRt != null)
            {
                bool showBarGlint = active || lv >= 1;
                if (feverBarGlintRt.gameObject.activeSelf != showBarGlint)
                    feverBarGlintRt.gameObject.SetActive(showBarGlint);
                if (showBarGlint)
                {
                    float speed = active ? 1.55f : 0.85f;
                    float t = Mathf.Repeat(Time.time * speed, 1.5f) - 0.25f;
                    feverBarGlintRt.anchorMin = new Vector2(t, 0f);
                    feverBarGlintRt.anchorMax = new Vector2(t + 0.22f, 1f);
                }
            }

            // Styled Lv.0..Lv.3 / Active Multiplier pill badge
            if (feverLevelText != null)
            {
                string lvText = active ? $"x{gameManager.activeFeverMult:0.0}" : $"Lv.{lv}";
                int lvKey = active ? Mathf.RoundToInt(gameManager.activeFeverMult * 100f) : lv;
                if (lvKey != lastShownFeverLv)
                {
                    lastShownFeverLv = lvKey;
                    feverLevelText.text = lvText;
                    feverLevelText.color = active ? new Color(1f, 0.96f, 0.62f, 1f) :
                                           lv == 3 ? new Color(1f, 0.95f, 0.46f, 1f) :
                                           lv == 2 ? new Color(1f, 0.64f, 0.92f, 1f) :
                                           lv == 1 ? new Color(0.54f, 0.96f, 1f, 1f) :
                                                     new Color(0.76f, 0.80f, 0.92f, 0.95f);
                }
            }
            if (feverLvBgImg != null)
            {
                feverLvBgImg.color = active ? new Color(0.68f, 0.12f, 0.44f, 0.98f) :
                                     lv == 3 ? new Color(0.60f, 0.40f, 0.06f, 0.98f) :
                                     lv == 2 ? new Color(0.54f, 0.10f, 0.40f, 0.96f) :
                                     lv == 1 ? new Color(0.10f, 0.42f, 0.56f, 0.96f) :
                                               new Color(0.18f, 0.16f, 0.24f, 0.94f);
            }

            // Custom animated Fever Crest Button (never dead grey!)
            if (feverButton != null)
            {
                bool ready = !active && !gameManager.isClosingShift && gameManager.shiftTimeRemaining > 0f && gameManager.feverGauge >= 100f;
                feverButton.interactable = ready;

                float pulse = active ? (1.01f + Mathf.Sin(Time.time * 11f) * 0.03f) :
                              ready  ? (1.02f + Mathf.Sin(Time.time * 6.5f) * 0.055f) : 1f;
                feverButton.transform.localScale = Vector3.one * pulse;

                if (feverBurstHaloRt != null && feverBurstHaloImg != null)
                {
                    float spin = active ? -120f : ready ? -58f : -12f;
                    feverBurstHaloRt.Rotate(0f, 0f, spin * Time.deltaTime);
                    float haloScale = active ? (1.06f + Mathf.Sin(Time.time * 9f) * 0.08f) :
                                      ready  ? (1.00f + Mathf.Sin(Time.time * 5f) * 0.06f) : 0.86f;
                    feverBurstHaloRt.localScale = Vector3.one * haloScale;
                    feverBurstHaloImg.color = active ? new Color(1f, 0.34f, 0.82f, 0.92f) :
                                              lv == 3 ? new Color(1f, 0.92f, 0.38f, 0.85f) :
                                              lv == 2 ? new Color(1f, 0.42f, 0.84f, 0.78f) :
                                              lv == 1 ? new Color(1f, 0.82f, 0.24f, 0.68f) :
                                                        new Color(0.62f, 0.36f, 0.88f, 0.16f);
                }

                if (feverBtnBgImg != null)
                {
                    feverBtnBgImg.color = active ? new Color(0.76f, 0.14f, 0.48f, 0.98f) :
                                          lv == 3 ? new Color(1.00f, 0.92f, 0.36f, 1f) :
                                          lv == 2 ? new Color(0.96f, 0.42f, 0.78f, 1f) :
                                          lv == 1 ? new Color(1.00f, 0.80f, 0.22f, 1f) :
                                                    new Color(0.20f, 0.13f, 0.26f, 0.96f);
                }

                if (feverBtnCrownImg != null)
                {
                    float crownBounce = ready || active ? Mathf.Sin(Time.time * 8f) * 6f : 0f;
                    feverBtnCrownImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, crownBounce);
                    feverBtnCrownImg.color = active ? new Color(1f, 0.95f, 0.45f, 1f) :
                                             ready  ? Color.white :
                                                      new Color(0.72f, 0.66f, 0.86f, 0.82f);
                }

                if (feverBtnGlintRt != null)
                {
                    bool showGlint = ready || active;
                    if (feverBtnGlintRt.gameObject.activeSelf != showGlint)
                        feverBtnGlintRt.gameObject.SetActive(showGlint);
                    if (showGlint)
                    {
                        float t = Mathf.Repeat(Time.time * (active ? 1.4f : 0.95f), 2.2f) - 0.5f;
                        feverBtnGlintRt.anchorMin = new Vector2(t, 0f);
                        feverBtnGlintRt.anchorMax = new Vector2(t + 0.32f, 1f);
                    }
                }

                int gaugePct = Mathf.Clamp(Mathf.RoundToInt(gameManager.feverGauge / 300f * 100f), 0, 100);
                int secLeft = active ? Mathf.Max(0, Mathf.CeilToInt(gameManager.feverTimeRemaining)) : 0;
                string key = active ? $"A_{secLeft}_{gameManager.activeFeverLevel}" : $"R_{lv}_{gaugePct}";
                if (key != lastButtonKey)
                {
                    lastButtonKey = key;
                    if (feverMainLbl != null)
                    {
                        feverMainLbl.enableVertexGradient = active || ready;
                        feverMainLbl.color = (active || ready) ? Color.white : new Color(0.84f, 0.80f, 0.94f, 0.95f);
                        feverMainLbl.text = active ? "CHAMPAGNE" : ready ? "CHAMPAGNE!" : "CHAMPAGNE";
                    }
                    if (feverTierLbl != null)
                    {
                        feverTierLbl.text = active ? $"{gameManager.feverTimeRemaining:0}s  x{gameManager.activeFeverMult:0.0}" :
                                            lv == 3 ? "MAX • ALL!" :
                                            lv == 2 ? "LV.2 • 4 TBL" :
                                            lv == 1 ? "LV.1 • 2 TBL" :
                                                      $"{gaugePct}%";
                        feverTierLbl.color = active ? new Color(1f, 0.95f, 0.58f, 1f) :
                                             ready  ? new Color(1f, 0.98f, 0.86f, 1f) :
                                                      new Color(0.55f, 0.90f, 1f, 0.92f);
                    }
                }
            }

            if (feverActiveBanner != null)
                feverActiveBanner.SetActive(active);

            // Subtle pulsing neon top & bottom screen-edge trim while Fever Time is active
            if (feverEdgeTopImg != null && feverEdgeBotImg != null)
            {
                if (feverEdgeTopImg.gameObject.activeSelf != active)
                {
                    feverEdgeTopImg.gameObject.SetActive(active);
                    feverEdgeBotImg.gameObject.SetActive(active);
                }
                if (active)
                {
                    float a = 0.45f + 0.35f * Mathf.Sin(Time.time * 8f);
                    feverEdgeTopImg.color = new Color(1f, 0.82f, 0.24f, a);
                    feverEdgeBotImg.color = new Color(1f, 0.28f, 0.78f, a);
                }
            }
        }

        private void UpdateSlashBannerAnimation()
        {
            if (gameManager.isFeverActive && !wasFeverActive && feverSlashBanner != null)
            {
                feverSlashBanner.SetActive(true);
                slashTimer = 1.8f;
                if (feverSlashTierTxt != null)
                {
                    int lv = Mathf.Clamp(gameManager.activeFeverLevel, 1, 3);
                    string desc = lv == 3 ? "LV.3 MAX  •  ALL TABLES" :
                                  lv == 2 ? "LV.2  •  4 TABLES" :
                                            "LV.1  •  2 TABLES";
                    string tierTag = $"{desc}  x{gameManager.activeFeverMult:0.0}!!";
                    if (tierTag != lastBannerTier)
                    {
                        lastBannerTier = tierTag;
                        feverSlashTierTxt.text = tierTag;
                    }
                }
            }
            wasFeverActive = gameManager.isFeverActive;

            if (slashTimer > 0f && feverSlashBanner != null)
            {
                slashTimer -= Time.deltaTime;
                float elapsed = 1.8f - Mathf.Max(0f, slashTimer);
                Vector3 sc;
                if (elapsed < 0.18f)
                {
                    float t = elapsed / 0.18f;
                    float s = Mathf.Lerp(1.52f, 0.98f, t * t);
                    sc = new Vector3(s, s, 1f);
                }
                else if (elapsed < 1.48f)
                {
                    float t = (elapsed - 0.18f) / 1.30f;
                    float s = 1f + 0.03f * Mathf.Sin(t * Mathf.PI);
                    sc = new Vector3(s, s, 1f);
                }
                else
                {
                    float t = Mathf.Clamp01((elapsed - 1.48f) / 0.32f);
                    sc = new Vector3(Mathf.Lerp(1.0f, 1.28f, t), Mathf.Lerp(1.0f, 0.02f, t), 1f);
                }
                feverSlashBanner.transform.localScale = sc;

                if (feverSlashLBurstRt != null) feverSlashLBurstRt.Rotate(0f, 0f, 110f * Time.deltaTime);
                if (feverSlashRBurstRt != null) feverSlashRBurstRt.Rotate(0f, 0f, -110f * Time.deltaTime);

                if (slashTimer <= 0f)
                {
                    feverSlashBanner.transform.localScale = Vector3.one;
                    feverSlashBanner.SetActive(false);
                }
            }
        }

        private GameObject bossHudRoot;
        private TMP_Text bossYenLabel;
        private Image bossYourFill;
        private Image bossRivalFill;
        private TMP_Text bossAttackLabel;
        private Image bossAttackFill;
        private GameObject bossAlertGo;
        private TMP_Text bossAlertText;

        private void UpdateBossBattleHud()
        {
            bool show = gameManager != null && gameManager.isShiftRunning && gameManager.activeRival != null;
            if (!show)
            {
                if (bossHudRoot != null && bossHudRoot.activeSelf) bossHudRoot.SetActive(false);
                if (bossAlertGo != null && bossAlertGo.activeSelf) bossAlertGo.SetActive(false);
                return;
            }

            if (bossHudRoot == null)
            {
                var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
                bossHudRoot = new GameObject("BossBattleHud", typeof(RectTransform), typeof(Image));
                bossHudRoot.transform.SetParent(transform, false);
                var rt = bossHudRoot.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.27f, 0.805f); rt.anchorMax = new Vector2(0.73f, 0.900f);
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                var bg = bossHudRoot.GetComponent<Image>();
                if (boxSp != null) { bg.sprite = boxSp; bg.type = Image.Type.Sliced; bg.color = new Color(0.10f, 0.04f, 0.08f, 0.94f); }
                else bg.color = new Color(0.10f, 0.04f, 0.08f, 0.94f);

                bossYenLabel = CabaretMenuChrome.MakeTMP(bossHudRoot.transform, "", 13, Color.white,
                    new Vector2(0.03f, 0.66f), new Vector2(0.97f, 0.96f), TextAlignmentOptions.Center);
                bossYenLabel.enableAutoSizing = true; bossYenLabel.fontSizeMin = 11f; bossYenLabel.fontSizeMax = 14f;

                // Yen comparison bar track
                var yTrack = new GameObject("YenTrack", typeof(RectTransform), typeof(Image));
                yTrack.transform.SetParent(bossHudRoot.transform, false);
                var ytrt = yTrack.GetComponent<RectTransform>();
                ytrt.anchorMin = new Vector2(0.03f, 0.48f); ytrt.anchorMax = new Vector2(0.97f, 0.63f);
                ytrt.offsetMin = Vector2.zero; ytrt.offsetMax = Vector2.zero;
                yTrack.GetComponent<Image>().color = new Color(0.05f, 0.03f, 0.06f, 0.95f);

                bossRivalFill = MakeBarFill(yTrack.transform, "RivalFill", new Color(0.88f, 0.20f, 0.36f, 0.85f));
                bossYourFill  = MakeBarFill(yTrack.transform, "YourFill",  new Color(0.98f, 0.80f, 0.24f, 0.95f));

                bossAttackLabel = CabaretMenuChrome.MakeTMP(bossHudRoot.transform, "", 12, new Color(1f, 0.78f, 0.84f),
                    new Vector2(0.03f, 0.20f), new Vector2(0.97f, 0.44f), TextAlignmentOptions.Center);
                bossAttackLabel.enableAutoSizing = true; bossAttackLabel.fontSizeMin = 10f; bossAttackLabel.fontSizeMax = 13f;

                var aTrack = new GameObject("AttackTrack", typeof(RectTransform), typeof(Image));
                aTrack.transform.SetParent(bossHudRoot.transform, false);
                var atrt = aTrack.GetComponent<RectTransform>();
                atrt.anchorMin = new Vector2(0.03f, 0.06f); atrt.anchorMax = new Vector2(0.97f, 0.19f);
                atrt.offsetMin = Vector2.zero; atrt.offsetMax = Vector2.zero;
                aTrack.GetComponent<Image>().color = new Color(0.05f, 0.03f, 0.06f, 0.95f);

                bossAttackFill = MakeBarFill(aTrack.transform, "AttackFill", new Color(0.32f, 0.82f, 1.00f, 0.95f));

                bossAlertGo = new GameObject("BossAttackAlert", typeof(RectTransform), typeof(Image));
                bossAlertGo.transform.SetParent(transform, false);
                var art = bossAlertGo.GetComponent<RectTransform>();
                art.anchorMin = new Vector2(0.24f, 0.725f); art.anchorMax = new Vector2(0.76f, 0.795f);
                art.offsetMin = Vector2.zero; art.offsetMax = Vector2.zero;
                bossAlertGo.GetComponent<Image>().color = new Color(0.55f, 0.08f, 0.22f, 0.94f);
                bossAlertText = CabaretMenuChrome.MakeTMP(bossAlertGo.transform, "", 15, new Color(1f, 0.94f, 0.80f),
                    Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
                bossAlertText.enableAutoSizing = true; bossAlertText.fontSizeMin = 12f; bossAlertText.fontSizeMax = 16f;
                bossAlertGo.SetActive(false);
            }

            if (!bossHudRoot.activeSelf) bossHudRoot.SetActive(true);
            var rival = gameManager.activeRival;
            float denom = Mathf.Max(1f, Mathf.Max(rival.targetRevenue, Mathf.Max(gameManager.totalShiftRevenue, gameManager.rivalLiveRevenue)));
            if (bossYenLabel != null)
                bossYenLabel.text = $"<color=#FFD766>YOU: ¥{gameManager.totalShiftRevenue:N0}</color>  vs  <color=#FF6688>{rival.clubName}: ¥{gameManager.rivalLiveRevenue:N0}</color>";
            if (bossYourFill != null)
                bossYourFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(gameManager.totalShiftRevenue / denom), 1f);
            if (bossRivalFill != null)
                bossRivalFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(gameManager.rivalLiveRevenue / denom), 1f);

            float atkNorm = Mathf.Clamp01(gameManager.rivalAttackGauge / 100f);
            if (bossAttackLabel != null)
                bossAttackLabel.text = $"BOSS CHAMPAGNE ATTACK · NEXT KICKS {gameManager.NextBossKickCount} GUESTS ({Mathf.RoundToInt(atkNorm * 100f)}%)";
            if (bossAttackFill != null)
            {
                bossAttackFill.rectTransform.anchorMax = new Vector2(atkNorm, 1f);
                bossAttackFill.color = atkNorm >= 0.80f ? new Color(1f, 0.24f, 0.36f, 0.98f) : new Color(0.32f, 0.82f, 1.00f, 0.95f);
            }

            bool showAlert = gameManager.rivalAttackBannerTimer > 0f && !string.IsNullOrEmpty(gameManager.rivalAttackBannerText);
            if (bossAlertGo != null)
            {
                if (bossAlertGo.activeSelf != showAlert) bossAlertGo.SetActive(showAlert);
                if (showAlert && bossAlertText != null) bossAlertText.text = $"<b>{gameManager.rivalAttackBannerText}</b>";
            }
        }

        private static Image MakeBarFill(Transform parent, string name, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(0f, 1f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private void CreatePauseHudButton()
        {
            if (transform.Find("Btn_PauseShift") != null) return;
            var pGo = new GameObject("Btn_PauseShift", typeof(RectTransform));
            pGo.transform.SetParent(transform, false);
            var prt = pGo.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.935f, 0.915f); prt.anchorMax = new Vector2(0.992f, 0.985f);
            prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            var pImg = pGo.AddComponent<Image>();
            if (boxSp != null) { pImg.sprite = boxSp; pImg.type = Image.Type.Sliced; pImg.pixelsPerUnitMultiplier = 1f; pImg.color = Color.white; }
            else pImg.color = new Color(0.08f, 0.06f, 0.10f, 0.88f);
            var pBtn = pGo.AddComponent<Button>();
            pBtn.targetGraphic = pImg;
            pBtn.onClick.AddListener(PauseMenuUI.OpenOrToggle);
            pGo.AddComponent<StudioButtonPolish>();
            var pTxt = CabaretMenuChrome.MakeTMP(pGo.transform, "<b>II</b>", 17, new Color(0.99f, 0.95f, 0.84f), Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
            pTxt.raycastTarget = false;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void CreateDevQaHudButton()
        {
            if (transform.Find("Btn_DevQA") != null) return;
            var qaGo = new GameObject("Btn_DevQA", typeof(RectTransform));
            qaGo.transform.SetParent(transform, false);
            var qrt = qaGo.GetComponent<RectTransform>();
            qrt.anchorMin = new Vector2(0.008f, 0.895f); qrt.anchorMax = new Vector2(0.056f, 0.945f);
            qrt.offsetMin = Vector2.zero; qrt.offsetMax = Vector2.zero;
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            var qImg = qaGo.AddComponent<Image>();
            if (boxSp != null) { qImg.sprite = boxSp; qImg.type = Image.Type.Sliced; qImg.pixelsPerUnitMultiplier = 1f; qImg.color = Color.white; }
            else qImg.color = new Color(0.08f, 0.06f, 0.10f, 0.85f);
            var qBtn = qaGo.AddComponent<Button>();
            qBtn.targetGraphic = qImg;
            qBtn.onClick.AddListener(() => DevQADrawerUI.Open(transform.root));
            qaGo.AddComponent<StudioButtonPolish>();
            var qTxt = CabaretMenuChrome.MakeTMP(qaGo.transform, "QA", 12, new Color(0.65f, 0.95f, 0.78f), Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
            qTxt.raycastTarget = false;
        }
#endif
    }
}
