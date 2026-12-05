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

            // Hide legacy LogoBanner / TitleMenuGroup if present and build clean uniform Classic Cabaret 1px Title Stack
            var oldLogo = titleRoot.transform.Find("LogoBanner");
            if (oldLogo != null) oldLogo.gameObject.SetActive(false);
            var oldMenu = titleRoot.transform.Find("TitleMenuGroup");
            if (oldMenu != null) oldMenu.gameObject.SetActive(false);

            if (titleRoot.transform.Find("Cabaret2DTitleOverlay") != null)
                return;

            var boxSp  = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            var ruleSp = Resources.Load<Sprite>("UI/Studio_GoldRule");

            var overlay = new GameObject("Cabaret2DTitleOverlay", typeof(RectTransform));
            overlay.transform.SetParent(titleRoot.transform, false);
            SetAnchors(overlay, Vector2.zero, Vector2.one);

            // Top-Center Sleek Classic Cabaret Title Header Box (1px hairline border + diamond rule, tight around large type)
            var hdrBox = CreateThinPanel(overlay.transform, "TitleHeaderBox", new Vector2(0.30f, 0.72f), new Vector2(0.70f, 0.89f), boxSp);
            CreateCleanText(hdrBox.transform, "MainTitle", "KING OF CABARET", 44f, new Color(0.99f, 0.95f, 0.84f, 1f), new Vector2(0.04f, 0.40f), new Vector2(0.96f, 0.94f), FontStyles.Bold);
            var ruleObj = new GameObject("DiamondRule", typeof(RectTransform));
            ruleObj.transform.SetParent(hdrBox.transform, false);
            SetAnchors(ruleObj, new Vector2(0.14f, 0.34f), new Vector2(0.86f, 0.40f));
            var rImg = ruleObj.AddComponent<Image>();
            if (ruleSp != null) rImg.sprite = ruleSp;
            else rImg.color = new Color(0.95f, 0.94f, 0.96f, 0.85f);
            rImg.raycastTarget = false;
            CreateCleanText(hdrBox.transform, "SubTitle", "CABARET CLUB MANAGEMENT", 18f, new Color(0.90f, 0.86f, 0.78f, 0.92f), new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.34f), FontStyles.Normal).characterSpacing = 4f;

            // Bottom-Center Vertical Classic Cabaret Menu Stack (compact slim rows hugging crisp 26px text)
            var stack = new GameObject("cabaretMenuStack", typeof(RectTransform));
            stack.transform.SetParent(overlay.transform, false);
            SetAnchors(stack, new Vector2(0.35f, 0.12f), new Vector2(0.65f, hasSave ? 0.34f : 0.27f));
            var vlg = stack.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(0, 0, 0, 0);
            vlg.childControlWidth = true; vlg.childForceExpandWidth = true;
            vlg.childControlHeight = true; vlg.childForceExpandHeight = true;

            continueBtn = CreatecabaretMenuRow(stack.transform, "ContinueRow", "Continue", boxSp);
            RefreshContinueLabel();
            newGameBtn  = CreatecabaretMenuRow(stack.transform, "NewGameRow",  "Start Game", boxSp);
            var settingsBtn = CreatecabaretMenuRow(stack.transform, "SettingsRow", "Settings", boxSp);
            settingsBtn.onClick.AddListener(() => SettingsMenuUI.Open(transform.root));
            creditsBtn  = CreatecabaretMenuRow(stack.transform, "CreditsRow",  "Credits & Licenses", boxSp);

            if (creditsModalRoot == null && transform.root != null)
            {
                var cm = transform.root.Find("CreditsModal");
                if (cm != null) creditsModalRoot = cm.gameObject;
            }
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

        private static Button CreatecabaretMenuRow(Transform parent, string name, string label, Sprite boxSp)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            if (boxSp != null) { img.sprite = boxSp; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; img.color = Color.white; }
            else img.color = new Color(0.06f, 0.05f, 0.08f, 0.85f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor      = Color.white;
            cb.highlightedColor = new Color(0.92f, 0.22f, 0.56f, 1f);
            cb.pressedColor     = new Color(0.72f, 0.12f, 0.42f, 1f);
            cb.selectedColor    = new Color(0.92f, 0.22f, 0.56f, 1f);
            btn.colors = cb;
            go.AddComponent<StudioButtonPolish>();

            var txt = CreateCleanText(go.transform, "Label", label, 26f, new Color(0.98f, 0.96f, 0.93f, 1f), new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), FontStyles.Normal);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 20f;
            txt.fontSizeMax = 27f;
            txt.margin = new Vector4(4f, 1f, 4f, 1f);
            txt.alignment = TextAlignmentOptions.Center;
            txt.raycastTarget = false;
            return btn;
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
            try
            {
                string savePath = System.IO.Path.Combine(Application.persistentDataPath, "cabaret_save.json");
                string bakPath  = System.IO.Path.Combine(Application.persistentDataPath, "cabaret_save.json.bak");
                if (System.IO.File.Exists(savePath)) System.IO.File.Delete(savePath);
                if (System.IO.File.Exists(bakPath))  System.IO.File.Delete(bakPath);
            }
            catch { }

            float music = PlayerPrefs.GetFloat("KOC_MusicVol", 0.75f);
            float sfx   = PlayerPrefs.GetFloat("KOC_SfxVol", 0.85f);
            int fps     = PlayerPrefs.GetInt("KOC_FpsCap", 60);
            int paid    = PlayerPrefs.GetInt("Cabaret_PaidUnlocked", 0);
            PlayerPrefs.DeleteAll();
            PlayerPrefs.SetFloat("KOC_MusicVol", music);
            PlayerPrefs.SetFloat("KOC_SfxVol", sfx);
            PlayerPrefs.SetInt("KOC_FpsCap", fps);
            if (paid != 0) PlayerPrefs.SetInt("Cabaret_PaidUnlocked", paid);
            PlayerPrefs.Save();

            if (clubOffice != null && clubOffice.progression != null)
                clubOffice.progression.ResetAllProgress();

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
