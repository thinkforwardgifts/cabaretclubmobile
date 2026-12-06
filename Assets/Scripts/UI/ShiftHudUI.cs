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
        private static Sprite s_gearSprite;
        private static Sprite s_roundedPillSprite;
        private static Sprite s_roundedBorderSprite;

        private static Sprite GetRoundedPillSprite()
        {
            if (s_roundedPillSprite != null) return s_roundedPillSprite;
            const int sz = 64;
            const float rad = 22f;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - (sz - 1) * 0.5f) - ((sz - 1) * 0.5f - rad));
                    float dy = Mathf.Max(0f, Mathf.Abs(y - (sz - 1) * 0.5f) - ((sz - 1) * 0.5f - rad));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((rad - d) * 1.6f);
                    px[y * sz + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            s_roundedPillSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(24f, 24f, 24f, 24f));
            return s_roundedPillSprite;
        }

        private static Sprite GetRoundedBorderSprite()
        {
            if (s_roundedBorderSprite != null) return s_roundedBorderSprite;
            const int sz = 64;
            const float rad = 22f;
            const float thickness = 2.2f;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - (sz - 1) * 0.5f) - ((sz - 1) * 0.5f - rad));
                    float dy = Mathf.Max(0f, Mathf.Abs(y - (sz - 1) * 0.5f) - ((sz - 1) * 0.5f - rad));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float outer = Mathf.Clamp01((rad - d) * 1.6f);
                    float inner = Mathf.Clamp01(((rad - thickness) - d) * 1.6f);
                    float a = Mathf.Clamp01(outer - inner);
                    px[y * sz + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            s_roundedBorderSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(24f, 24f, 24f, 24f));
            return s_roundedBorderSprite;
        }

        private static void ApplyRoundedPill(Image img, Color fillColor, Color? borderColor = null)
        {
            if (img == null) return;
            img.sprite = GetRoundedPillSprite();
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.color = fillColor;
            if (borderColor.HasValue)
            {
                var existing = img.transform.Find("PillBorder");
                Image bImg;
                if (existing == null)
                {
                    var bRt = CreateUIObject(img.transform, "PillBorder", Vector2.zero, Vector2.one);
                    bImg = bRt.gameObject.AddComponent<Image>();
                    bImg.raycastTarget = false;
                }
                else
                {
                    bImg = existing.GetComponent<Image>();
                }
                bImg.sprite = GetRoundedBorderSprite();
                bImg.type = Image.Type.Sliced;
                bImg.pixelsPerUnitMultiplier = 1f;
                bImg.color = borderColor.Value;
            }
        }
        private static Sprite GetGearSprite()
        {
            if (s_gearSprite != null) return s_gearSprite;
            const int sz = 64;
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
                    float ang = Mathf.Atan2(dy, dx);
                    // 8 gear teeth
                    float toothWave = Mathf.Cos(ang * 8f);
                    float outerR = 0.68f + 0.16f * Mathf.Clamp01(toothWave * 2.5f);
                    float innerHole = 0.28f;
                    float ringMask = Mathf.Clamp01((outerR - r) * 18f) * Mathf.Clamp01((r - innerHole) * 18f);
                    px[y * sz + x] = new Color(1f, 1f, 1f, ringMask);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            s_gearSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            return s_gearSprite;
        }

        public void RefreshHudLayoutForQA(bool showBoss)
        {
            var ruleTr = transform.Find("StandbyRule");
            if (ruleTr != null) standbyRuleObj = ruleTr.gameObject;
            EnsurecabaretDualFeverSubBar();
            BuildFeverButtonEmblem();
            ApplyTypographyAndTightBoxes();
            CreatePauseHudButton();
            PositionTimerAndBossSingleRow(showBoss);
            if (shiftTimerText != null)
                shiftTimerText.text = "<color=#FFE878><b><mspace=0.60em>00:55</mspace></b></color>";
            if (moneyText != null)
                moneyText.text = "420,000";
            if (standbyCountText != null)
                standbyCountText.text = "Standby  <color=#FFE878><b><mspace=0.60em>4 / 8</mspace></b></color>";
            if (feverBar != null) feverBar.value = 0.68f;
            if (feverSubBar != null) feverSubBar.value = 0.68f;
            if (feverLevelText != null) feverLevelText.text = "Lv.2";
            if (showBoss)
            {
                if (bossHudRoot == null && gameManager != null)
                {
                    var prevRival = gameManager.activeRival;
                    var prevRun = gameManager.isShiftRunning;
                    int prevRev = gameManager.totalShiftRevenue;
                    int prevRivalRev = gameManager.rivalLiveRevenue;
                    float prevAtk = gameManager.rivalAttackGauge;
                    gameManager.isShiftRunning = true;
                    gameManager.totalShiftRevenue = 420000;
                    gameManager.rivalLiveRevenue = 310000;
                    gameManager.rivalAttackGauge = 42f;
                    gameManager.activeRival = new RivalLeagueData { id = "r10", clubName = "Club Crescent", targetRevenue = 500000 };
                    UpdateBossBattleHud();
                    gameManager.activeRival = prevRival;
                    gameManager.isShiftRunning = prevRun;
                    gameManager.totalShiftRevenue = prevRev;
                    gameManager.rivalLiveRevenue = prevRivalRev;
                    gameManager.rivalAttackGauge = prevAtk;
                }
                if (bossHudRoot != null) bossHudRoot.SetActive(true);
            }
            else if (bossHudRoot != null)
            {
                bossHudRoot.SetActive(false);
            }
        }

        private RectTransform timerPillBgRt;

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
            // Re-apply polished FeverMagentaSubBar colors & gold border after CabaretUITheme pass
            if (feverSubBar != null)
            {
                if (feverSubBar.TryGetComponent<Image>(out var subTrackImg))
                    subTrackImg.color = new Color(0.10f, 0.05f, 0.12f, 0.96f);
                if (feverSubBar.fillRect != null && feverSubBar.fillRect.TryGetComponent<Image>(out var subFillImg))
                    subFillImg.color = new Color(0.86f, 0.24f, 0.62f, 1f);
                var frameSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
                if (frameSp != null && feverSubBar.transform.Find("GoldFrame") == null)
                {
                    var gf = CreateUIObject(feverSubBar.transform, "GoldFrame", Vector2.zero, Vector2.one);
                    var gfImg = gf.gameObject.AddComponent<Image>();
                    gfImg.sprite = frameSp;
                    gfImg.type = Image.Type.Sliced;
                    gfImg.color = new Color(0.92f, 0.74f, 0.28f, 0.95f);
                    gfImg.raycastTarget = false;
                }
            }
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
            ConfigureHudText(standbyCountText, 21f, 15f);
            if (standbyCountText != null && standbyCountText.TryGetComponent<RectTransform>(out var sbRt))
            {
                sbRt.anchorMin = new Vector2(0.012f, 0.16f);
                sbRt.anchorMax = new Vector2(0.135f, 0.86f);
                sbRt.offsetMin = Vector2.zero; sbRt.offsetMax = Vector2.zero;
                standbyCountText.alignment = TextAlignmentOptions.Center;
                EnsureStandbyPillBackdrop();
            }
            if (standbyRuleObj != null) standbyRuleObj.SetActive(false);

            ConfigureHudText(shiftTimerText, 25f, 18f);
            EnsureTimerPillBackdrop();
            PositionTimerAndBossSingleRow(false);

            ConfigureHudText(moneyText, 28f, 20f);
            ConfigureHudText(feverLevelText, 20f, 14f);

            var chargesLbl = transform.Find("ChargesLbl");
            if (chargesLbl != null) chargesLbl.gameObject.SetActive(false);

            if (transform.Find("ChargesBox") is RectTransform cbRt)
            {
                cbRt.anchorMin = new Vector2(0.720f, 0.16f);
                cbRt.anchorMax = new Vector2(0.930f, 0.86f);
                cbRt.offsetMin = Vector2.zero; cbRt.offsetMax = Vector2.zero;
                if (cbRt.TryGetComponent<Image>(out var boxImg))
                    ApplyRoundedPill(boxImg, new Color(0.18f, 0.12f, 0.04f, 0.92f), new Color(0.98f, 0.80f, 0.24f, 0.92f));
                var yenBadge = cbRt.Find("YenBadge");
                if (yenBadge != null)
                {
                    if (yenBadge.TryGetComponent<Image>(out var ybImg))
                        ApplyRoundedPill(ybImg, new Color(0.98f, 0.80f, 0.22f, 1f));
                    var yenSym = yenBadge.Find("YenSym")?.GetComponent<TMP_Text>();
                    ConfigureHudText(yenSym, 20f, 14f);
                    if (yenSym != null) yenSym.color = new Color(0.14f, 0.08f, 0.01f, 1f);
                }
            }

            if (feverMainLbl != null)
                ConfigureHudText(feverMainLbl, 21f, 14f);
            if (feverTierLbl != null)
                ConfigureHudText(feverTierLbl, 14f, 10f);
        }

        private void EnsureStandbyPillBackdrop()
        {
            if (standbyCountText == null) return;
            var parent = standbyCountText.transform.parent;
            if (parent == null || parent.Find("StandbyPillBg") != null) return;
            var pillRt = CreateUIObject(parent, "StandbyPillBg", new Vector2(0.012f, 0.16f), new Vector2(0.135f, 0.86f));
            pillRt.SetSiblingIndex(standbyCountText.transform.GetSiblingIndex());
            var img = pillRt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            ApplyRoundedPill(img, new Color(0.12f, 0.06f, 0.10f, 0.92f), new Color(0.92f, 0.76f, 0.32f, 0.85f));
        }

        private void EnsureTimerPillBackdrop()
        {
            if (shiftTimerText == null) return;
            var parent = shiftTimerText.transform.parent;
            if (parent == null) return;
            var existing = parent.Find("TimerPillBg");
            if (existing != null)
            {
                timerPillBgRt = existing.GetComponent<RectTransform>();
                if (existing.TryGetComponent<Image>(out var exImg))
                    ApplyRoundedPill(exImg, new Color(0.12f, 0.06f, 0.10f, 0.92f), new Color(0.92f, 0.76f, 0.32f, 0.88f));
                return;
            }
            timerPillBgRt = CreateUIObject(parent, "TimerPillBg", new Vector2(0.445f, 0.16f), new Vector2(0.555f, 0.86f));
            timerPillBgRt.SetSiblingIndex(shiftTimerText.transform.GetSiblingIndex());
            var img = timerPillBgRt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            ApplyRoundedPill(img, new Color(0.12f, 0.06f, 0.10f, 0.92f), new Color(0.92f, 0.76f, 0.32f, 0.88f));
        }

        private void PositionTimerAndBossSingleRow(bool bossActive)
        {
            Vector2 aMin = bossActive ? new Vector2(0.185f, 0.16f) : new Vector2(0.445f, 0.16f);
            Vector2 aMax = bossActive ? new Vector2(0.285f, 0.86f) : new Vector2(0.555f, 0.86f);
            if (timerPillBgRt != null)
            {
                timerPillBgRt.anchorMin = aMin;
                timerPillBgRt.anchorMax = aMax;
                timerPillBgRt.offsetMin = Vector2.zero; timerPillBgRt.offsetMax = Vector2.zero;
            }
            if (shiftTimerText != null && shiftTimerText.TryGetComponent<RectTransform>(out var tRt))
            {
                tRt.anchorMin = aMin;
                tRt.anchorMax = aMax;
                tRt.offsetMin = Vector2.zero; tRt.offsetMax = Vector2.zero;
                shiftTimerText.alignment = TextAlignmentOptions.Center;
            }
            var timerRule = transform.Find("TimerRule")?.GetComponent<RectTransform>();
            if (timerRule != null) timerRule.gameObject.SetActive(false);
            if (shiftTimerBar != null) shiftTimerBar.gameObject.SetActive(false);
        }

        private void EnsurecabaretDualFeverSubBar()
        {
            if (feverBar == null) return;
            var parent = feverBar.transform.parent;
            if (parent == null) return;

            // 1. Rounded smoky backing deck behind the Top-Right Dual SHOWTIME widget (leaves bottom-right 100% open!)
            if (parent.Find("FeverDeckBg") == null)
            {
                var deckRt = CreateUIObject(parent, "FeverDeckBg", new Vector2(0.720f, -1.16f), new Vector2(0.988f, -0.08f));
                deckRt.SetSiblingIndex(feverBar.transform.GetSiblingIndex());
                var deckImg = deckRt.gameObject.AddComponent<Image>();
                deckImg.raycastTarget = false;
                ApplyRoundedPill(deckImg, new Color(0.14f, 0.07f, 0.16f, 0.90f), new Color(0.88f, 0.68f, 0.30f, 0.65f));
            }

            // 2. Top bar (feverBar): Showtime Duration Left with Lv.1/Lv.2 ticks + sweeping glint
            if (feverBar.TryGetComponent<RectTransform>(out var fbRt))
            {
                fbRt.anchorMin = new Vector2(0.730f, -0.48f);
                fbRt.anchorMax = new Vector2(0.882f, -0.18f);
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

            // 3. Styled slanted Lv.0-Lv.3 badge pill (Top-Right)
            if (feverLevelText != null && feverLevelText.TryGetComponent<RectTransform>(out var lvRt))
            {
                lvRt.anchorMin = new Vector2(0.728f, -1.04f);
                lvRt.anchorMax = new Vector2(0.780f, -0.56f);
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
                    feverLvBgImg.raycastTarget = false;
                    ApplyRoundedPill(feverLvBgImg, new Color(0.18f, 0.17f, 0.24f, 0.96f), new Color(0.92f, 0.76f, 0.32f, 0.75f));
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
                    // Bottom bar: Charge Up with 2, 4, MAX spaced cleanly across the 3 segments (ticks at 0.333f & 0.666f)
                    var subObj = new GameObject("FeverMagentaSubBar", typeof(RectTransform));
                    subObj.transform.SetParent(parent, false);
                    var srt = subObj.GetComponent<RectTransform>();
                    srt.anchorMin = new Vector2(0.784f, -0.98f);
                    srt.anchorMax = new Vector2(0.882f, -0.58f);
                    srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;

                    var trackSp = Resources.Load<Sprite>("UI/Studio_GaugeTrack");
                    var fillSp  = Resources.Load<Sprite>("UI/Studio_GaugeFill");
                    var tImg = subObj.AddComponent<Image>();
                    if (trackSp != null) { tImg.sprite = trackSp; tImg.type = Image.Type.Sliced; tImg.pixelsPerUnitMultiplier = 1f; tImg.color = new Color(0.10f, 0.05f, 0.12f, 0.96f); }
                    else tImg.color = new Color(0.10f, 0.05f, 0.12f, 0.96f);
                    tImg.raycastTarget = false;
                    var goldBorder = subObj.AddComponent<Outline>();
                    goldBorder.effectColor = new Color(0.86f, 0.68f, 0.24f, 0.90f);
                    goldBorder.effectDistance = new Vector2(1.4f, -1.4f);

                    var fillArea = CreateUIObject(subObj.transform, "FillArea", Vector2.zero, Vector2.one);
                    var flrt = CreateUIObject(fillArea, "Fill", Vector2.zero, Vector2.one);
                    var fImg = flrt.gameObject.AddComponent<Image>();
                    if (fillSp != null) { fImg.sprite = fillSp; fImg.type = Image.Type.Sliced; fImg.pixelsPerUnitMultiplier = 1f; }
                    fImg.color = new Color(0.86f, 0.24f, 0.62f, 1f);
                    fImg.raycastTarget = false;

                    foreach (float tx in new[] { 0.333f, 0.666f })
                    {
                        var trt = CreateUIObject(subObj.transform, "Tick", new Vector2(tx, 0f), new Vector2(tx, 1f));
                        trt.sizeDelta = new Vector2(1.5f, 0f);
                        var tkImg = trt.gameObject.AddComponent<Image>();
                        tkImg.color = new Color(1f, 0.88f, 0.56f, 0.65f);
                        tkImg.raycastTarget = false;
                    }

                    // Individual segment-anchored labels so 2, 4, and MAX align cleanly with the 3 segments
                    var lbl2 = CabaretMenuChrome.MakeTMP(subObj.transform, "2", 11, Color.white, new Vector2(0.18f, 0f), new Vector2(0.36f, 1f), TextAlignmentOptions.Center);
                    lbl2.fontStyle = FontStyles.Bold; lbl2.raycastTarget = false;
                    var lbl4 = CabaretMenuChrome.MakeTMP(subObj.transform, "4", 11, Color.white, new Vector2(0.52f, 0f), new Vector2(0.70f, 1f), TextAlignmentOptions.Center);
                    lbl4.fontStyle = FontStyles.Bold; lbl4.raycastTarget = false;
                    var lblMax = CabaretMenuChrome.MakeTMP(subObj.transform, "MAX", 10, Color.white, new Vector2(0.70f, 0f), new Vector2(0.97f, 1f), TextAlignmentOptions.Right);
                    lblMax.fontStyle = FontStyles.Bold; lblMax.raycastTarget = false;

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

            btnRt.anchorMin = new Vector2(0.888f, -1.10f);
            btnRt.anchorMax = new Vector2(0.985f, -0.14f);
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
                ApplyRoundedPill(feverBtnBgImg, new Color(0.20f, 0.13f, 0.26f, 0.96f), new Color(0.98f, 0.80f, 0.32f, 0.90f));

            if (feverButton.GetComponent<RectMask2D>() == null)
                feverButton.gameObject.AddComponent<RectMask2D>();

            // Rotating radial starburst crest behind FeverBtn
            if (parent != null && parent.Find("FeverBurstHalo") == null)
            {
                feverBurstHaloRt = CreateUIObject(parent, "FeverBurstHalo",
                    new Vector2(0.868f, -1.28f), new Vector2(1.005f, 0.04f));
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
                kicker.text = "VIP SHOWTIME";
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
                    moneyText.text = $"{roundedYen:N0}";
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
                        shiftTimerText.text = "<color=#FFE878><b>CLOSING</b></color>";
                    }
                    else
                    {
                        string numCol = totalSec <= 20 ? "#FF6E7A" : "#FFE878";
                        shiftTimerText.text = $"<color={numCol}><b><mspace=0.60em>{totalSec / 60:00}:{totalSec % 60:00}</mspace></b></color>";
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
                        feverMainLbl.text = active ? "SHOWTIME" : ready ? "SHOWTIME!" : "SHOWTIME";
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
        private Image bossPortraitImg;
        private Image youPortraitImg;
        private GameObject bossAlertGo;
        private TMP_Text bossAlertText;

        private static Sprite LoadBossPortraitSprite(RivalLeagueData rival)
        {
            int lvl = 1;
            if (rival != null && !string.IsNullOrEmpty(rival.id) && rival.id.StartsWith("r") && int.TryParse(rival.id.Substring(1), out int parsed))
                lvl = Mathf.Clamp(parsed, 1, 10);
            return Resources.Load<Sprite>($"Portraits/Bosses/boss_{lvl:00}")
                ?? Resources.Load<Sprite>("Portraits/Bosses/boss_01")
                ?? Resources.Load<Sprite>("Portraits/Customers/cust_08");
        }

        private void UpdateBossBattleHud()
        {
            bool show = gameManager != null && gameManager.isShiftRunning && gameManager.activeRival != null;
            PositionTimerAndBossSingleRow(show);
            if (!show)
            {
                if (bossHudRoot != null && bossHudRoot.activeSelf) bossHudRoot.SetActive(false);
                if (bossAlertGo != null && bossAlertGo.activeSelf) bossAlertGo.SetActive(false);
                return;
            }

            if (bossHudRoot == null)
            {
                var fillSp = Resources.Load<Sprite>("UI/Studio_GaugeFill");
                bossHudRoot = new GameObject("BossBattleHud", typeof(RectTransform), typeof(Image));
                bossHudRoot.transform.SetParent(transform, false);
                var rt = bossHudRoot.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.295f, 0.06f); rt.anchorMax = new Vector2(0.705f, 0.94f);
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

                // Rounded solid dark container with crisp gold/magenta border (prevents chandelier bleed-through)
                var bgImg = bossHudRoot.GetComponent<Image>();
                bgImg.raycastTarget = false;
                ApplyRoundedPill(bgImg, new Color(0.06f, 0.02f, 0.06f, 0.94f), new Color(0.95f, 0.72f, 0.34f, 0.95f));

                // Renji (Protagonist) Portrait cleanly framed in a centered square on the left (YOU) side
                var youFrameRt = CreateUIObject(bossHudRoot.transform, "YouPortraitFrame", new Vector2(0.012f, 0.5f), new Vector2(0.012f, 0.5f));
                youFrameRt.pivot = new Vector2(0f, 0.5f);
                youFrameRt.sizeDelta = new Vector2(78f, 78f);
                var yfImg = youFrameRt.gameObject.AddComponent<Image>();
                yfImg.raycastTarget = false;
                ApplyRoundedPill(yfImg, new Color(0.04f, 0.12f, 0.18f, 0.98f), new Color(0.32f, 0.88f, 1.00f, 0.95f));
                var youPortRt = CreateUIObject(youFrameRt, "YouPortrait", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                youPortRt.pivot = new Vector2(0.5f, 0.5f);
                youPortRt.sizeDelta = new Vector2(66f, 66f);
                youPortraitImg = youPortRt.gameObject.AddComponent<Image>();
                youPortraitImg.preserveAspect = true;
                youPortraitImg.raycastTarget = false;
                youPortraitImg.sprite = Resources.Load<Sprite>("Portraits/Bosses/renji")
                                     ?? Resources.Load<Sprite>("Portraits/Customers/cust_01");

                // Boss Portrait Sprite cleanly framed in a centered square on the right (RIVAL BOSS) side
                var portFrameRt = CreateUIObject(bossHudRoot.transform, "BossPortraitFrame", new Vector2(0.988f, 0.5f), new Vector2(0.988f, 0.5f));
                portFrameRt.pivot = new Vector2(1f, 0.5f);
                portFrameRt.sizeDelta = new Vector2(78f, 78f);
                var pfImg = portFrameRt.gameObject.AddComponent<Image>();
                pfImg.raycastTarget = false;
                ApplyRoundedPill(pfImg, new Color(0.14f, 0.04f, 0.10f, 0.98f), new Color(0.98f, 0.30f, 0.56f, 0.95f));
                var portRt = CreateUIObject(portFrameRt, "BossPortrait", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                portRt.pivot = new Vector2(0.5f, 0.5f);
                portRt.sizeDelta = new Vector2(66f, 66f);
                bossPortraitImg = portRt.gameObject.AddComponent<Image>();
                bossPortraitImg.preserveAspect = true;
                bossPortraitImg.raycastTarget = false;

                bossYenLabel = CabaretMenuChrome.MakeTMP(bossHudRoot.transform, "", 16, Color.white,
                    new Vector2(0.135f, 0.56f), new Vector2(0.865f, 0.94f), TextAlignmentOptions.Center);
                bossYenLabel.fontStyle = FontStyles.Bold;
                bossYenLabel.enableAutoSizing = true; bossYenLabel.fontSizeMin = 12f; bossYenLabel.fontSizeMax = 16f;

                // Yen comparison bar track
                var yTrack = new GameObject("YenTrack", typeof(RectTransform), typeof(Image));
                yTrack.transform.SetParent(bossHudRoot.transform, false);
                var ytrt = yTrack.GetComponent<RectTransform>();
                ytrt.anchorMin = new Vector2(0.135f, 0.36f); ytrt.anchorMax = new Vector2(0.865f, 0.54f);
                ytrt.offsetMin = Vector2.zero; ytrt.offsetMax = Vector2.zero;
                yTrack.GetComponent<Image>().color = new Color(0.14f, 0.08f, 0.16f, 0.98f);

                bossRivalFill = MakeBarFill(yTrack.transform, "RivalFill", new Color(0.96f, 0.22f, 0.48f, 0.95f));
                bossYourFill  = MakeBarFill(yTrack.transform, "YourFill",  new Color(0.28f, 0.88f, 1.00f, 0.98f));
                if (fillSp != null)
                {
                    bossRivalFill.sprite = fillSp; bossRivalFill.type = Image.Type.Sliced;
                    bossYourFill.sprite = fillSp; bossYourFill.type = Image.Type.Sliced;
                }

                // Bright readable sub-status text (Goal + Attack %)
                bossAttackLabel = CabaretMenuChrome.MakeTMP(bossHudRoot.transform, "", 13, new Color(0.98f, 0.94f, 0.82f),
                    new Vector2(0.135f, 0.12f), new Vector2(0.865f, 0.36f), TextAlignmentOptions.Center);
                bossAttackLabel.fontStyle = FontStyles.Bold;
                bossAttackLabel.enableAutoSizing = true; bossAttackLabel.fontSizeMin = 10f; bossAttackLabel.fontSizeMax = 13f;

                var aTrack = new GameObject("AttackTrack", typeof(RectTransform), typeof(Image));
                aTrack.transform.SetParent(bossHudRoot.transform, false);
                var atrt = aTrack.GetComponent<RectTransform>();
                atrt.anchorMin = new Vector2(0.135f, 0.04f); atrt.anchorMax = new Vector2(0.865f, 0.11f);
                atrt.offsetMin = Vector2.zero; atrt.offsetMax = Vector2.zero;
                aTrack.GetComponent<Image>().color = new Color(0.10f, 0.05f, 0.12f, 0.98f);

                bossAttackFill = MakeBarFill(aTrack.transform, "AttackFill", new Color(1.00f, 0.78f, 0.24f, 0.98f));

                bossAlertGo = new GameObject("BossAttackAlert", typeof(RectTransform), typeof(Image));
                bossAlertGo.transform.SetParent(transform, false);
                var art = bossAlertGo.GetComponent<RectTransform>();
                art.anchorMin = new Vector2(0.24f, -0.82f); art.anchorMax = new Vector2(0.76f, -0.14f);
                art.offsetMin = Vector2.zero; art.offsetMax = Vector2.zero;
                bossAlertGo.GetComponent<Image>().color = new Color(0.55f, 0.08f, 0.22f, 0.94f);
                bossAlertText = CabaretMenuChrome.MakeTMP(bossAlertGo.transform, "", 15, new Color(1f, 0.94f, 0.80f),
                    Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
                bossAlertText.enableAutoSizing = true; bossAlertText.fontSizeMin = 12f; bossAlertText.fontSizeMax = 16f;
                bossAlertGo.SetActive(false);
            }

            if (!bossHudRoot.activeSelf) bossHudRoot.SetActive(true);
            var rival = gameManager.activeRival;
            if (bossPortraitImg != null)
                bossPortraitImg.sprite = LoadBossPortraitSprite(rival);
            float denom = Mathf.Max(1f, Mathf.Max(rival.targetRevenue, Mathf.Max(gameManager.totalShiftRevenue, gameManager.rivalLiveRevenue)));
            if (bossYenLabel != null)
                bossYenLabel.text = $"<color=#55EEFF>YOU ¥{gameManager.totalShiftRevenue:N0}</color>   <color=#FFD766>VS</color>   <color=#FF4D8D>{rival.clubName.ToUpper()} ¥{gameManager.rivalLiveRevenue:N0}</color>";
            if (bossYourFill != null)
                bossYourFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(gameManager.totalShiftRevenue / denom), 1f);
            if (bossRivalFill != null)
                bossRivalFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(gameManager.rivalLiveRevenue / denom), 1f);

            float atkNorm = Mathf.Clamp01(gameManager.rivalAttackGauge / 100f);
            if (bossAttackLabel != null)
                bossAttackLabel.text = $"GOAL ¥{rival.targetRevenue:N0}   ·   RIVAL ATTACK {Mathf.RoundToInt(atkNorm * 100f)}%";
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
            prt.anchorMin = new Vector2(0.938f, 0.16f); prt.anchorMax = new Vector2(0.988f, 0.88f);
            prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
            var pImg = pGo.AddComponent<Image>();
            ApplyRoundedPill(pImg, new Color(0.10f, 0.05f, 0.10f, 0.92f), new Color(0.92f, 0.76f, 0.32f, 0.88f));
            var pBtn = pGo.AddComponent<Button>();
            pBtn.targetGraphic = pImg;
            pBtn.onClick.AddListener(PauseMenuUI.OpenOrToggle);
            pGo.AddComponent<StudioButtonPolish>();
            var gearRt = CreateUIObject(pGo.transform, "GearIcon", new Vector2(0.22f, 0.18f), new Vector2(0.78f, 0.82f));
            var gearImg = gearRt.gameObject.AddComponent<Image>();
            gearImg.sprite = GetGearSprite();
            gearImg.preserveAspect = true;
            gearImg.color = new Color(0.98f, 0.94f, 0.84f, 0.96f);
            gearImg.raycastTarget = false;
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
