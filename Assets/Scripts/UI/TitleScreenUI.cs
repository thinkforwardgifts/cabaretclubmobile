using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using CabaretClub.Core;

namespace CabaretClub.UI
{
    /// <summary>
    /// Sleek 2D Classic Cabaret-style Title Screen over the live 3D club backdrop:
    /// - Removes chunky 3D carpet plaques completely.
    /// - Uses uniform 1px thin-bordered dark-glass menu rows with magenta-fuchsia hover highlight & clean sans typography.
    /// </summary>
    public class TitleScreenUI : MonoBehaviour
    {
        public GameObject titleRoot;
        public GameObject titleWorldRoot;
        public GameObject introRoot;
        public ClubOfficeScreen clubOffice;
        public ClubProgressionManager progression;
        public CinematicIntroDirector introDirector;
        public GameObject[] gameplayHudObjects;
        public string gameplaySceneName = "";

        public Button continueBtn;
        public Button newGameBtn;
        public Button creditsBtn;
        public GameObject creditsModalRoot;
        public Button nextIntroBtn;
        public Button skipIntroBtn;
        public TMP_Text introBodyText;

        private int introStep = 0;
        private readonly string[] introSlides =
        {
            "<b>A City of Neon & Ambition...</b>\n\nClub Velvet was once the crown jewel of the nightlife district—until rival syndicates drove it to the brink.",
            "<b>Your Mission as Manager:</b>\n\nScout unique hostesses, customize your Headliner aces, read live hand signals, and win over the city.",
            "<b>Claim the Crown!</b>\n\nConquer all 10 Cabaret Leagues—from Rookie Alley to the Grand Prix Final—and become the <b>KING OF CABARET</b>!"
        };

        private void Start()
        {
            if (titleRoot != null) titleRoot.SetActive(true);
            if (introRoot != null) introRoot.SetActive(false);

            // Permanently hide legacy chunky 3D carpet plaques!
            if (titleWorldRoot != null) titleWorldRoot.SetActive(false);
            var strayPlaques = GameObject.Find("TitlePlaques3D");
            if (strayPlaques != null) strayPlaques.SetActive(false);

            if (gameplayHudObjects != null)
                foreach (var g in gameplayHudObjects)
                    if (g != null) g.SetActive(false);

            bool hasSave = HasLocalSave();
            EnsureSleek2DcabaretTitleMenu(hasSave);

            if (continueBtn != null)
            {
                continueBtn.gameObject.SetActive(hasSave);
                continueBtn.onClick.RemoveAllListeners();
                continueBtn.onClick.AddListener(EnterOffice);
            }
            if (newGameBtn != null)
            {
                newGameBtn.onClick.RemoveAllListeners();
                newGameBtn.onClick.AddListener(OnStartGameClicked);
            }
            if (creditsBtn != null)
            {
                creditsBtn.onClick.RemoveAllListeners();
                creditsBtn.onClick.AddListener(OpenCreditsModal);
            }
            if (nextIntroBtn != null) nextIntroBtn.onClick.AddListener(AdvanceIntro);
            if (skipIntroBtn != null) skipIntroBtn.onClick.AddListener(EnterOffice);

            if (transform.root != null)
                CabaretUITheme.ApplyToHierarchy(transform.root);

            if (introDirector != null)
                introDirector.SkipToTitle();
        }

        private void EnsureSleek2DcabaretTitleMenu(bool hasSave)
        {
            if (titleRoot == null) return;

            // Hide legacy LogoBanner / TitleMenuGroup if present
            var oldLogo = titleRoot.transform.Find("LogoBanner");
            if (oldLogo != null) oldLogo.gameObject.SetActive(false);
            var oldMenu = titleRoot.transform.Find("TitleMenuGroup");
            if (oldMenu != null) oldMenu.gameObject.SetActive(false);

            if (titleRoot.transform.Find("Cabaret2DTitleOverlay") != null)
                return;

            var overlay = new GameObject("Cabaret2DTitleOverlay", typeof(RectTransform));
            overlay.transform.SetParent(titleRoot.transform, false);
            SetAnchors(overlay, Vector2.zero, Vector2.one);

            // 1. Full-Bleed Animated Anime Key Visual (Ken Burns zoom/drift inside RectMask2D)
            var bgMask = new GameObject("KeyVisualMask", typeof(RectTransform), typeof(RectMask2D));
            bgMask.transform.SetParent(overlay.transform, false);
            SetAnchors(bgMask, Vector2.zero, Vector2.one);

            var kvGo = new GameObject("TitleKeyVisual", typeof(RectTransform), typeof(Image));
            kvGo.transform.SetParent(bgMask.transform, false);
            SetAnchors(kvGo, Vector2.zero, Vector2.one);
            var kvImg = kvGo.GetComponent<Image>();
            var kvSp = LoadTitleSprite("Title_BG_EmptyLounge") ?? LoadTitleSprite("Title_KeyVisual_Anime");
            if (kvSp != null) { kvImg.sprite = kvSp; kvImg.color = Color.white; kvImg.preserveAspect = false; }
            else kvImg.color = new Color(0.08f, 0.03f, 0.08f, 1f);
            kvImg.raycastTarget = false;

            // 1B. Individual Sequential Character Pop-In Layers (Girl1 -> Girl2 -> Girl3 -> Renji over Empty Lounge!)
            GameObject CreateCastLayer(string goName, string spriteName)
            {
                var go = new GameObject(goName, typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
                go.transform.SetParent(bgMask.transform, false);
                SetAnchors(go, Vector2.zero, Vector2.one);
                var im = go.GetComponent<Image>();
                var sp = LoadTitleSprite(spriteName);
                if (sp != null) { im.sprite = sp; im.color = Color.white; im.preserveAspect = false; }
                else im.color = Color.clear;
                im.raycastTarget = false;
                return go;
            }

            var girl1Go = CreateCastLayer("TitleLayer_Girl1", "Title_Layer_Girl1");
            var girl2Go = CreateCastLayer("TitleLayer_Girl2", "Title_Layer_Girl2");
            var girl3Go = CreateCastLayer("TitleLayer_Girl3", "Title_Layer_Girl3");
            var renjiGo = CreateCastLayer("TitleLayer_Renji", "Title_Layer_Renji");

            // 2. Rising Champagne-Gold Sparkle Particles Layer
            var spLayer = new GameObject("TitleSparkles", typeof(RectTransform));
            spLayer.transform.SetParent(overlay.transform, false);
            SetAnchors(spLayer, Vector2.zero, Vector2.one);
            var sparkleSp = LoadTitleSprite("Title_Sparkle");

            // 3. Outer Thin Champagne-Gold Cinema Frame
            CabaretMenuChrome.AddMakeoverGoldFrameOverlay(overlay.GetComponent<RectTransform>());

            // 4. Center-Top Animated Title Logo (CABARET KING + Glint Sweep + Subtitle)
            var logoGroup = new GameObject("TitleLogoGroup", typeof(RectTransform), typeof(CanvasGroup));
            logoGroup.transform.SetParent(overlay.transform, false);
            SetAnchors(logoGroup, new Vector2(0.22f, 0.67f), new Vector2(0.78f, 0.94f));

            var logoMask = new GameObject("LogoMask", typeof(RectTransform), typeof(RectMask2D));
            logoMask.transform.SetParent(logoGroup.transform, false);
            SetAnchors(logoMask, new Vector2(0.04f, 0.24f), new Vector2(0.96f, 1.00f));

            var logoImgGo = new GameObject("LogoArt", typeof(RectTransform), typeof(Image));
            logoImgGo.transform.SetParent(logoMask.transform, false);
            SetAnchors(logoImgGo, Vector2.zero, Vector2.one);
            var logoImg = logoImgGo.GetComponent<Image>();
            var logoSp = LoadTitleSprite("Title_Logo_CabaretKing");
            if (logoSp != null) { logoImg.sprite = logoSp; logoImg.preserveAspect = true; logoImg.color = Color.white; }
            else
            {
                logoImg.color = Color.clear;
                CreateCleanText(logoMask.transform, "MainTitleFallback", "CABARET KING", 52f, new Color(1f, 0.90f, 0.58f), Vector2.zero, Vector2.one, FontStyles.Bold);
            }
            logoImg.raycastTarget = false;

            // Periodic diagonal light-glint streak sweeping across CABARET KING
            var glintGo = new GameObject("LogoGlint", typeof(RectTransform), typeof(Image));
            glintGo.transform.SetParent(logoMask.transform, false);
            SetAnchors(glintGo, new Vector2(-0.25f, 0.05f), new Vector2(-0.02f, 0.72f));
            var glintImg = glintGo.GetComponent<Image>();
            var glintSp = LoadTitleSprite("Title_GlintStreak");
            if (glintSp != null) glintImg.sprite = glintSp;
            glintImg.color = new Color(1f, 0.98f, 0.88f, 0.65f);
            glintImg.raycastTarget = false;

            // Tapered champagne-gold rule + subtitle
            var wingSp = CabaretMenuChrome.LoadMakeoverSprite("Makeover_WingRule");
            var ruleObj = new GameObject("TitleRule", typeof(RectTransform), typeof(Image));
            ruleObj.transform.SetParent(logoGroup.transform, false);
            SetAnchors(ruleObj, new Vector2(0.24f, 0.16f), new Vector2(0.76f, 0.26f));
            var rImg = ruleObj.GetComponent<Image>();
            if (wingSp != null) rImg.sprite = wingSp;
            else rImg.color = new Color(0.95f, 0.85f, 0.58f, 0.85f);
            rImg.raycastTarget = false;

            var subTmp = CreateCleanText(logoGroup.transform, "SubTitle", "TOKYO NIGHTLIFE MANAGEMENT", 18f, new Color(0.98f, 0.91f, 0.75f, 0.96f),
                new Vector2(0.08f, 0.00f), new Vector2(0.92f, 0.18f), FontStyles.Normal);
            subTmp.characterSpacing = 6f;
            subTmp.raycastTarget = false;

            // 5. Lower-Center Ginza Art-Deco Champagne-Noir Menu Panel
            var menuPanel = new GameObject("TitleMenuPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            menuPanel.transform.SetParent(overlay.transform, false);
            SetAnchors(menuPanel, new Vector2(0.38f, 0.08f), new Vector2(0.62f, hasSave ? 0.35f : 0.29f));
            var mpImg = menuPanel.GetComponent<Image>();
            var velvetSp = CabaretMenuChrome.LoadMakeoverSprite("Makeover_VelvetArgyle");
            if (velvetSp != null) { mpImg.sprite = velvetSp; mpImg.color = new Color(1f, 1f, 1f, 0.90f); }
            else mpImg.color = new Color(0.08f, 0.02f, 0.06f, 0.86f);
            CabaretMenuChrome.AddMakeoverGoldFrameOverlay(menuPanel.GetComponent<RectTransform>());

            var stack = new GameObject("cabaretMenuStack", typeof(RectTransform));
            stack.transform.SetParent(menuPanel.transform, false);
            SetAnchors(stack, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f));
            var vlg = stack.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.childControlWidth = true; vlg.childForceExpandWidth = true;
            vlg.childControlHeight = true; vlg.childForceExpandHeight = true;

            var hiSp = CabaretMenuChrome.LoadMakeoverSprite("Makeover_RowHighlight");
            continueBtn = CreatecabaretMenuRow(stack.transform, "ContinueRow", "CONTINUE", hiSp, defaultSelected: hasSave);
            RefreshContinueLabel();
            newGameBtn  = CreatecabaretMenuRow(stack.transform, "NewGameRow",  "NEW GAME", hiSp, defaultSelected: !hasSave);
            var settingsBtn = CreatecabaretMenuRow(stack.transform, "SettingsRow", "SETTINGS", hiSp, defaultSelected: false);
            settingsBtn.onClick.AddListener(() => SettingsMenuUI.Open(transform.root));
            creditsBtn  = CreatecabaretMenuRow(stack.transform, "CreditsRow",  "CREDITS", hiSp, defaultSelected: false);

            // 6. Pulsing Bottom Prompt
            var promptTmp = CreateCleanText(overlay.transform, "EnterPrompt", "CLICK OR TAP TO ENTER CLUB VELVET", 15f,
                new Color(0.98f, 0.89f, 0.70f, 0.88f), new Vector2(0.28f, 0.025f), new Vector2(0.72f, 0.065f), FontStyles.Normal);
            promptTmp.characterSpacing = 3.5f;
            promptTmp.raycastTarget = false;

            // 7. Smooth Black Opening Fade Overlay
            var fadeGo = new GameObject("OpeningBlackFade", typeof(RectTransform), typeof(Image));
            fadeGo.transform.SetParent(overlay.transform, false);
            SetAnchors(fadeGo, Vector2.zero, Vector2.one);
            var fadeImg = fadeGo.GetComponent<Image>();
            fadeImg.color = Color.black;
            fadeImg.raycastTarget = false;

            // Attach continuous TitleCardAnimator driver (lounge -> girl1 -> girl2 -> girl3 -> renji -> logo -> menu!)
            var anim = overlay.AddComponent<TitleCardAnimator>();
            anim.Init(kvGo.GetComponent<RectTransform>(),
                girl1Go.GetComponent<RectTransform>(), girl1Go.GetComponent<CanvasGroup>(),
                girl2Go.GetComponent<RectTransform>(), girl2Go.GetComponent<CanvasGroup>(),
                girl3Go.GetComponent<RectTransform>(), girl3Go.GetComponent<CanvasGroup>(),
                renjiGo.GetComponent<RectTransform>(), renjiGo.GetComponent<CanvasGroup>(),
                logoGroup.GetComponent<RectTransform>(), logoGroup.GetComponent<CanvasGroup>(),
                glintGo.GetComponent<RectTransform>(), menuPanel.GetComponent<RectTransform>(), menuPanel.GetComponent<CanvasGroup>(),
                promptTmp, fadeImg, spLayer.transform, sparkleSp);

            if (creditsModalRoot == null && transform.root != null)
            {
                var cm = transform.root.Find("CreditsModal");
                if (cm != null) creditsModalRoot = cm.gameObject;
            }
        }

        private static Sprite LoadTitleSprite(string name)
        {
            var tex = Resources.Load<Texture2D>($"UI/Title/{name}");
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private void OpenCreditsModal()
        {
            if (creditsModalRoot == null && transform.root != null)
            {
                var cm = transform.root.Find("CreditsModal");
                if (cm != null) creditsModalRoot = cm.gameObject;
            }
            if (creditsModalRoot != null)
            {
                creditsModalRoot.SetActive(true);
                CabaretUITheme.ApplyToHierarchy(creditsModalRoot.transform);
            }
        }

        private static GameObject CreateThinPanel(Transform parent, string name, Vector2 min, Vector2 max, Sprite sp)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SetAnchors(go, min, max);
            var img = go.AddComponent<Image>();
            if (sp != null) { img.sprite = sp; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; img.color = Color.white; }
            else img.color = new Color(0.05f, 0.04f, 0.06f, 0.82f);
            return go;
        }

        private static Button CreatecabaretMenuRow(Transform parent, string name, string label, Sprite hiSp, bool defaultSelected = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            if (hiSp != null) img.sprite = hiSp;
            img.color = defaultSelected ? Color.white : new Color(1f, 1f, 1f, 0.01f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor      = img.color;
            cb.highlightedColor = Color.white;
            cb.pressedColor     = new Color(0.85f, 0.24f, 0.54f, 0.95f);
            cb.selectedColor    = Color.white;
            btn.colors = cb;
            go.AddComponent<StudioButtonPolish>();

            var txt = CreateCleanText(go.transform, "Label", label, 23f, new Color(0.99f, 0.96f, 0.93f, 1f), new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.96f), FontStyles.Normal);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 17f;
            txt.fontSizeMax = 24f;
            txt.margin = new Vector4(4f, 1f, 4f, 1f);
            txt.alignment = TextAlignmentOptions.Center;
            txt.raycastTarget = false;
            return btn;
        }

        private sealed class TitleCardAnimator : MonoBehaviour
        {
            private RectTransform _kvRt, _girl1Rt, _girl2Rt, _girl3Rt, _renjiRt, _logoRt, _glintRt, _menuRt;
            private CanvasGroup _girl1Cg, _girl2Cg, _girl3Cg, _renjiCg, _logoCg, _menuCg;
            private TMP_Text _promptTmp;
            private Image _fadeImg;
            private float _t;
            private float _menuBaseMinY, _menuBaseMaxY;

            private struct SparkleItem
            {
                public RectTransform rt;
                public Image img;
                public float x, y, speed, phase, size;
            }
            private readonly System.Collections.Generic.List<SparkleItem> _sparkles = new System.Collections.Generic.List<SparkleItem>(22);

            public void Init(RectTransform kvRt,
                             RectTransform girl1Rt, CanvasGroup girl1Cg,
                             RectTransform girl2Rt, CanvasGroup girl2Cg,
                             RectTransform girl3Rt, CanvasGroup girl3Cg,
                             RectTransform renjiRt, CanvasGroup renjiCg,
                             RectTransform logoRt, CanvasGroup logoCg, RectTransform glintRt,
                             RectTransform menuRt, CanvasGroup menuCg, TMP_Text promptTmp, Image fadeImg,
                             Transform sparkleParent, Sprite sparkleSp)
            {
                _kvRt = kvRt;
                _girl1Rt = girl1Rt; _girl1Cg = girl1Cg;
                _girl2Rt = girl2Rt; _girl2Cg = girl2Cg;
                _girl3Rt = girl3Rt; _girl3Cg = girl3Cg;
                _renjiRt = renjiRt; _renjiCg = renjiCg;
                _logoRt = logoRt; _logoCg = logoCg; _glintRt = glintRt;
                _menuRt = menuRt; _menuCg = menuCg; _promptTmp = promptTmp; _fadeImg = fadeImg;
                if (_menuRt != null) { _menuBaseMinY = _menuRt.anchorMin.y; _menuBaseMaxY = _menuRt.anchorMax.y; }
                if (_girl1Cg != null) _girl1Cg.alpha = 0f;
                if (_girl2Cg != null) _girl2Cg.alpha = 0f;
                if (_girl3Cg != null) _girl3Cg.alpha = 0f;
                if (_renjiCg != null) _renjiCg.alpha = 0f;
                if (_logoCg != null) _logoCg.alpha = 0f;
                if (_menuCg != null) _menuCg.alpha = 0f;

                if (sparkleParent != null && sparkleSp != null)
                {
                    var rng = new System.Random(77);
                    for (int i = 0; i < 22; i++)
                    {
                        var go = new GameObject($"Sparkle_{i}", typeof(RectTransform), typeof(Image));
                        go.transform.SetParent(sparkleParent, false);
                        var rt = go.GetComponent<RectTransform>();
                        float sz = 10f + (float)rng.NextDouble() * 18f;
                        rt.sizeDelta = new Vector2(sz, sz);
                        var im = go.GetComponent<Image>();
                        im.sprite = sparkleSp;
                        im.raycastTarget = false;
                        _sparkles.Add(new SparkleItem
                        {
                            rt = rt, img = im,
                            x = 0.08f + (float)rng.NextDouble() * 0.84f,
                            y = (float)rng.NextDouble(),
                            speed = 0.018f + (float)rng.NextDouble() * 0.032f,
                            phase = (float)rng.NextDouble() * 6.28f,
                            size = sz
                        });
                    }
                }
            }

            private void Update()
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                _t += dt;

                // 1. Fade from black (0..0.80s)
                if (_fadeImg != null)
                {
                    float a = Mathf.Clamp01(1f - _t / 0.80f);
                    _fadeImg.color = new Color(0f, 0f, 0f, a);
                    if (a <= 0.001f && _fadeImg.gameObject.activeSelf)
                        _fadeImg.gameObject.SetActive(false);
                }

                // 2. Smooth Ken Burns zoom & drift on empty lounge background + subtle parallax on characters
                float zoom = 1.024f + 0.022f * Mathf.Sin(_t * 0.24f - 1.2f);
                Vector2 drift = new Vector2(Mathf.Sin(_t * 0.16f) * 12f, Mathf.Cos(_t * 0.13f) * 6f);
                if (_kvRt != null)
                {
                    _kvRt.localScale = new Vector3(zoom, zoom, 1f);
                    _kvRt.anchoredPosition = drift;
                }

                // 2B. Individual Character Pop-Ins: Girl 1 -> Girl 2 -> Girl 3 -> Renji
                void AnimatePopIn(RectTransform rt, CanvasGroup cg, float startT, float dur, float offsetX, float offsetY)
                {
                    if (cg == null || rt == null) return;
                    float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_t - startT) / dur));
                    cg.alpha = p;
                    float sx = Mathf.Lerp(offsetX, 0f, p);
                    float sy = Mathf.Lerp(offsetY, 0f, p);
                    float cScale = zoom * Mathf.Lerp(0.95f, 1.0f, p);
                    rt.localScale = new Vector3(cScale, cScale, 1f);
                    rt.anchoredPosition = drift + new Vector2(sx, sy);
                }

                AnimatePopIn(_girl1Rt, _girl1Cg, 0.85f, 0.50f, -64f, -12f); // Girl 1 (left champagne dress)
                AnimatePopIn(_girl2Rt, _girl2Cg, 1.45f, 0.50f,  64f, -12f); // Girl 2 (black hair tiara)
                AnimatePopIn(_girl3Rt, _girl3Cg, 2.05f, 0.50f,  76f, -12f); // Girl 3 (blonde red dress)
                AnimatePopIn(_renjiRt, _renjiCg, 2.65f, 0.55f, -52f, -22f); // Renji (front-left suit)

                // 3. Title logo fade + scale settle (3.25s..3.85s)
                if (_logoCg != null && _logoRt != null)
                {
                    float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_t - 3.25f) / 0.60f));
                    _logoCg.alpha = p;
                    float sc = Mathf.Lerp(1.10f, 1.0f, p);
                    _logoRt.localScale = new Vector3(sc, sc, 1f);
                }

                // 4. Periodic light-glint sweep across CABARET KING every 4.5s
                if (_glintRt != null)
                {
                    float cycle = Mathf.Repeat(_t + 2.5f, 4.5f);
                    float sweep = Mathf.Clamp01(cycle / 0.85f);
                    float gx = Mathf.Lerp(-0.30f, 1.25f, sweep);
                    _glintRt.anchorMin = new Vector2(gx, 0.05f);
                    _glintRt.anchorMax = new Vector2(gx + 0.22f, 0.72f);
                }

                // 5. Menu panel slide-up & fade-in (3.90s..4.50s)
                if (_menuCg != null && _menuRt != null)
                {
                    float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_t - 3.90f) / 0.60f));
                    _menuCg.alpha = p;
                    float slide = (1f - p) * -0.04f;
                    _menuRt.anchorMin = new Vector2(_menuRt.anchorMin.x, _menuBaseMinY + slide);
                    _menuRt.anchorMax = new Vector2(_menuRt.anchorMax.x, _menuBaseMaxY + slide);
                }

                // 6. Gentle pulsing prompt
                if (_promptTmp != null)
                {
                    float pa = Mathf.Clamp01((_t - 3.60f) / 0.55f) * (0.55f + 0.40f * (0.5f + 0.5f * Mathf.Sin(_t * 2.4f)));
                    var c = _promptTmp.color;
                    c.a = pa;
                    _promptTmp.color = c;
                }

                // 7. Drifting champagne-gold sparkle particles
                for (int i = 0; i < _sparkles.Count; i++)
                {
                    var s = _sparkles[i];
                    s.y += s.speed * dt;
                    if (s.y > 1.06f) s.y = -0.06f;
                    float sway = s.x + Mathf.Sin(_t * 0.9f + s.phase) * 0.015f;
                    s.rt.anchorMin = new Vector2(sway, s.y);
                    s.rt.anchorMax = new Vector2(sway, s.y);
                    float twinkle = (0.25f + 0.75f * (0.5f + 0.5f * Mathf.Sin(_t * 2.8f + s.phase))) * Mathf.Sin(Mathf.Clamp01(s.y) * Mathf.PI);
                    s.img.color = new Color(1f, 0.94f, 0.74f, twinkle * 0.75f);
                    _sparkles[i] = s;
                }
            }
        }

        private static TMP_Text CreateCleanText(Transform parent, string name, string content, float size, Color col, Vector2 min, Vector2 max, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SetAnchors(go, min, max);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = size;
            tmp.color = col;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Center;
            if (CabaretUITheme.CleanSansFont != null)
                tmp.font = CabaretUITheme.CleanSansFont;
            return tmp;
        }

        private static void SetAnchors(GameObject go, Vector2 min, Vector2 max)
        {
            if (!go.TryGetComponent<RectTransform>(out var rt))
                rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private static bool HasLocalSave()
        {
            string savePath = System.IO.Path.Combine(Application.persistentDataPath, "cabaret_save.json");
            string bakPath  = System.IO.Path.Combine(Application.persistentDataPath, "cabaret_save.json.bak");
            return System.IO.File.Exists(savePath)
                || System.IO.File.Exists(bakPath)
                || PlayerPrefs.HasKey("CabaretClub_UnitySave_v1");
        }

        private GameObject confirmNewGameModal;

        private void RefreshContinueLabel()
        {
            if (continueBtn == null) return;
            var lbl = continueBtn.GetComponentInChildren<TMP_Text>(true);
            if (lbl == null) return;
            string summary = ClubProgressionManager.ReadSaveSummary();
            lbl.text = string.IsNullOrEmpty(summary)
                ? "Continue"
                : $"Continue\n<size=13><color=#FFD766>{summary}</color></size>";
            lbl.fontSizeMin = 12f;
        }

        private void OnStartGameClicked()
        {
            if (!HasLocalSave())
            {
                StartNewGame();
                return;
            }
            ShowNewGameConfirmModal();
        }

        private void ShowNewGameConfirmModal()
        {
            if (confirmNewGameModal != null) Destroy(confirmNewGameModal);
            Transform parent = titleRoot != null ? titleRoot.transform : transform;
            confirmNewGameModal = new GameObject("ConfirmNewGameModal", typeof(RectTransform), typeof(Image));
            confirmNewGameModal.transform.SetParent(parent, false);
            SetAnchors(confirmNewGameModal, Vector2.zero, Vector2.one);
            confirmNewGameModal.GetComponent<Image>().color = new Color(0.02f, 0.01f, 0.03f, 0.80f);
            confirmNewGameModal.transform.SetAsLastSibling();

            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            var card = CreateThinPanel(confirmNewGameModal.transform, "ConfirmCard", new Vector2(0.30f, 0.30f), new Vector2(0.70f, 0.70f), boxSp);
            CreateCleanText(card.transform, "Title", "START NEW GAME?", 28f, new Color(1f, 0.85f, 0.28f), new Vector2(0.06f, 0.76f), new Vector2(0.94f, 0.94f), FontStyles.Bold);

            string summary = ClubProgressionManager.ReadSaveSummary();
            string bodyStr = string.IsNullOrEmpty(summary)
                ? "Your existing save data will be overwritten.\nAre you sure you want to start fresh?"
                : $"Your existing save will be overwritten:\n\n<color=#FFD766>{summary}</color>\n\nAre you sure you want to start fresh?";
            var body = CreateCleanText(card.transform, "Body", bodyStr, 17f, new Color(0.96f, 0.94f, 0.92f), new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.74f), FontStyles.Normal);
            body.enableAutoSizing = true; body.fontSizeMin = 13f; body.fontSizeMax = 18f;

            var confirmBtn = CreatecabaretMenuRow(card.transform, "ConfirmBtn", "Start New Game", boxSp);
            SetAnchors(confirmBtn.gameObject, new Vector2(0.06f, 0.07f), new Vector2(0.48f, 0.23f));
            var cImg = confirmBtn.GetComponent<Image>();
            if (cImg != null) cImg.color = new Color(0.78f, 0.14f, 0.36f, 0.95f);
            confirmBtn.onClick.AddListener(() =>
            {
                if (confirmNewGameModal != null) Destroy(confirmNewGameModal);
                StartNewGame();
            });

            var cancelBtn = CreatecabaretMenuRow(card.transform, "CancelBtn", "Cancel", boxSp);
            SetAnchors(cancelBtn.gameObject, new Vector2(0.52f, 0.07f), new Vector2(0.94f, 0.23f));
            cancelBtn.onClick.AddListener(() =>
            {
                if (confirmNewGameModal != null) Destroy(confirmNewGameModal);
            });

            CabaretUITheme.ApplyToHierarchy(confirmNewGameModal.transform);
        }

        private void StartNewGame()
        {
            if (clubOffice != null && clubOffice.progression != null)
            {
                clubOffice.progression.ResetAllProgress();
            }
            else
            {
                try
                {
                    string savePath = System.IO.Path.Combine(Application.persistentDataPath, "cabaret_save.json");
                    string bakPath  = System.IO.Path.Combine(Application.persistentDataPath, "cabaret_save.json.bak");
                    if (System.IO.File.Exists(savePath)) System.IO.File.Delete(savePath);
                    if (System.IO.File.Exists(bakPath))  System.IO.File.Delete(bakPath);
                }
                catch { }
                PlayerPrefs.DeleteKey("KOC_ActiveLineup");
                PlayerPrefs.DeleteKey("CabaretClub_TutorialDone");
                PlayerPrefs.DeleteKey("CabaretClub_HubTutorialDone");
                PlayerPrefs.DeleteKey("CabaretClub_DressingTutorialDone");
                PlayerPrefs.Save();
            }

            EnterOffice();
        }

        private void AdvanceIntro()
        {
            introStep++;
            if (introStep >= introSlides.Length)
                EnterOffice();
            else
                ShowIntroSlide();
        }

        private void ShowIntroSlide()
        {
            if (introBodyText != null && introStep < introSlides.Length)
                introBodyText.text = introSlides[introStep];
        }

        private void EnterOffice()
        {
            if (!string.IsNullOrEmpty(gameplaySceneName))
            {
                SceneManager.LoadScene(gameplaySceneName);
                return;
            }
            if (titleRoot != null) titleRoot.SetActive(false);
            if (titleWorldRoot != null) titleWorldRoot.SetActive(false);
            if (introRoot != null) introRoot.SetActive(false);
            if (clubOffice != null) clubOffice.ShowOffice();
        }

        public void ReturnToTitle()
        {
            if (clubOffice != null && clubOffice.officeRoot != null)
                clubOffice.officeRoot.SetActive(false);
            if (gameplayHudObjects != null)
                foreach (var g in gameplayHudObjects)
                    if (g != null) g.SetActive(false);
            if (introRoot != null) introRoot.SetActive(false);
            if (titleRoot != null) titleRoot.SetActive(true);
            if (continueBtn != null)
            {
                bool hasSave = HasLocalSave();
                continueBtn.gameObject.SetActive(hasSave);
                if (hasSave) RefreshContinueLabel();
            }
        }
    }
}
