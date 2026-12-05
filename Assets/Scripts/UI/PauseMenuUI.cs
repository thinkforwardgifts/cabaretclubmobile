using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Audio;

namespace CabaretClub.UI
{
    /// <summary>
    /// In-shift Pause Menu for Unity: freezes Time.timeScale, adjusts volume,
    /// switches music tracks, restarts, or quits the shift.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        public GameObject panelRoot;
        public ClubGameManager gameManager;
        public MusicManager musicManager;

        public Button resumeButton;
        public Button nextTrackButton;
        public Button restartButton;
        public Button quitShiftButton;
        public Slider volumeSlider;

        public static bool IsPaused { get; private set; }
        private bool isPaused = false;

        private void Awake()
        {
            if (panelRoot != null)
                panelRoot.SetActive(false);

            if (resumeButton != null)
                resumeButton.onClick.AddListener(TogglePause);

            if (nextTrackButton != null && musicManager != null)
                nextTrackButton.onClick.AddListener(musicManager.NextTrack);

            if (restartButton != null && gameManager != null)
                restartButton.onClick.AddListener(() => { TogglePause(); gameManager.StartShift(); });

            if (quitShiftButton != null && gameManager != null)
                quitShiftButton.onClick.AddListener(() =>
                {
                    if (isPaused) TogglePause();
                    gameManager.isShiftRunning = false;
                    gameManager.isClosingShift = false;
                    gameManager.activeRival = null;
                    FindAnyObjectByType<ClubOfficeScreen>(FindObjectsInactive.Include)?.ShowOffice();
                });

            if (volumeSlider != null && musicManager != null)
            {
                volumeSlider.value = PlayerPrefs.GetFloat("KOC_MusicVol", musicManager.volume);
                volumeSlider.onValueChanged.AddListener(v =>
                {
                    musicManager.volume = v;
                    var src = musicManager.GetComponent<AudioSource>();
                    if (src != null) src.volume = v;
                    PlayerPrefs.SetFloat("KOC_MusicVol", v);
                    PlayerPrefs.Save();
                });
            }
        }

        private static PauseMenuUI _runtimeInstance;
        private GameObject _runtimeCanvas;

        public static void OpenOrToggle()
        {
            var existing = FindAnyObjectByType<PauseMenuUI>(FindObjectsInactive.Include);
            if (existing != null && existing.panelRoot != null)
            {
                existing.TogglePause();
                return;
            }
            if (_runtimeInstance == null)
            {
                var go = new GameObject("RuntimePauseMenuUI");
                _runtimeInstance = go.AddComponent<PauseMenuUI>();
            }
            _runtimeInstance.ToggleRuntimeModal();
        }

        private void ToggleRuntimeModal()
        {
            if (_runtimeCanvas != null)
            {
                IsPaused = false;
                isPaused = false;
                Time.timeScale = 1f;
                Destroy(_runtimeCanvas);
                _runtimeCanvas = null;
                return;
            }

            isPaused = true;
            IsPaused = true;
            Time.timeScale = 0f;

            var gm = gameManager != null ? gameManager : FindAnyObjectByType<ClubGameManager>();
            var mm = musicManager != null ? musicManager : FindAnyObjectByType<MusicManager>();

            var canvasGo = new GameObject("PauseModalCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _runtimeCanvas = canvasGo;
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 510;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            var backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(canvasGo.transform, false);
            var bdrt = backdrop.GetComponent<RectTransform>();
            bdrt.anchorMin = Vector2.zero; bdrt.anchorMax = Vector2.one; bdrt.offsetMin = Vector2.zero; bdrt.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = new Color(0.04f, 0.02f, 0.05f, 0.74f);

            var modal = new GameObject("PauseCard", typeof(RectTransform), typeof(Image));
            modal.transform.SetParent(canvasGo.transform, false);
            var mrt = modal.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.32f, 0.16f); mrt.anchorMax = new Vector2(0.68f, 0.84f);
            mrt.offsetMin = Vector2.zero; mrt.offsetMax = Vector2.zero;
            var mImg = modal.GetComponent<Image>();
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            if (boxSp != null) { mImg.sprite = boxSp; mImg.type = Image.Type.Sliced; mImg.color = new Color(0.11f, 0.06f, 0.09f, 0.98f); }
            else mImg.color = new Color(0.11f, 0.06f, 0.09f, 0.98f);

            CabaretMenuChrome.MakeTMP(modal.transform, "<b>SHIFT PAUSED</b>", 24, new Color(0.97f, 0.82f, 0.42f),
                new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.96f), TextAlignmentOptions.Center);

            MakeRuntimeBtn(modal.transform, "Resume Shift", new Color(0.78f, 0.16f, 0.42f, 1f), 0.67f, 0.79f, ToggleRuntimeModal);
            MakeRuntimeBtn(modal.transform, "Next Music Track", new Color(0.16f, 0.12f, 0.18f, 1f), 0.52f, 0.64f, () => mm?.NextTrack());

            float curVol = PlayerPrefs.GetFloat("KOC_MusicVol", mm != null ? mm.volume : 0.75f);
            var volLbl = CabaretMenuChrome.MakeTMP(modal.transform, $"Music Volume: {Mathf.RoundToInt(curVol * 100)}%", 16, Color.white,
                new Vector2(0.08f, 0.41f), new Vector2(0.92f, 0.49f), TextAlignmentOptions.MidlineLeft);
            MakeRuntimeBtn(modal.transform, "Volume - / +", new Color(0.16f, 0.12f, 0.18f, 1f), 0.34f, 0.41f, () =>
            {
                curVol = curVol >= 0.95f ? 0f : Mathf.Clamp01(curVol + 0.25f);
                if (mm != null)
                {
                    mm.volume = curVol;
                    var src = mm.GetComponent<AudioSource>();
                    if (src != null) src.volume = curVol;
                }
                PlayerPrefs.SetFloat("KOC_MusicVol", curVol);
                PlayerPrefs.Save();
                volLbl.text = $"Music Volume: {Mathf.RoundToInt(curVol * 100)}%";
            });

            MakeRuntimeBtn(modal.transform, "Restart Shift", new Color(0.24f, 0.14f, 0.22f, 1f), 0.19f, 0.31f, () =>
            {
                ToggleRuntimeModal();
                gm?.StartShift();
            });
            MakeRuntimeBtn(modal.transform, "Quit to Hub", new Color(0.38f, 0.10f, 0.16f, 1f), 0.05f, 0.16f, () =>
            {
                ToggleRuntimeModal();
                if (gm != null)
                {
                    gm.isShiftRunning = false;
                    gm.isClosingShift = false;
                    gm.activeRival = null;
                }
                FindAnyObjectByType<ClubOfficeScreen>(FindObjectsInactive.Include)?.ShowOffice();
            });

            CabaretUITheme.ApplyToHierarchy(canvasGo.transform);
        }

        private static void MakeRuntimeBtn(Transform parent, string label, Color bgCol, float yMin, float yMax, System.Action onClick)
        {
            var go = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.08f, yMin); rt.anchorMax = new Vector2(0.92f, yMax);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = bgCol;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            go.AddComponent<StudioButtonPolish>();
            CabaretMenuChrome.MakeTMP(go.transform, $"<b>{label}</b>", 18, Color.white, Vector2.zero, Vector2.one, TextAlignmentOptions.Center).raycastTarget = false;
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
            IsPaused = isPaused;
            Time.timeScale = isPaused ? 0f : 1f;
            if (panelRoot != null)
                panelRoot.SetActive(isPaused);
        }
    }
}
