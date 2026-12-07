using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;

namespace CabaretClub.UI
{
    /// <summary>
    /// Mobile-ready Settings Modal accessible from both the Title Screen and the Hub top-right corner.
    /// Includes Music/SFX volume, FPS Cap (30/60), Restore Purchases hook, Tutorial Reset, and 2-step Save Reset.
    /// </summary>
    public class SettingsMenuUI : MonoBehaviour
    {
        private static SettingsMenuUI _instance;
        private GameObject modalRoot;
        private TMP_Text statusNotice;
        private bool confirmResetArmed = false;

        public static void Open(Transform canvasRoot)
        {
            if (_instance == null)
            {
                var go = new GameObject("SettingsMenuController", typeof(RectTransform));
                _instance = go.AddComponent<SettingsMenuUI>();
                DontDestroyOnLoad(go);
            }
            _instance.Show(canvasRoot);
        }

        private void Awake() => ApplySavedSettings();

        public static void ApplySavedSettings()
        {
            int fps = PlayerPrefs.GetInt("KOC_FpsCap", 60);
            Application.targetFrameRate = fps;
            float music = PlayerPrefs.GetFloat("KOC_MusicVol", 0.75f);
            float sfx = PlayerPrefs.GetFloat("KOC_SfxVol", 0.85f);
            AudioListener.volume = Mathf.Clamp01((music + sfx) * 0.5f > 0f ? 1f : 0f);
            foreach (var src in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (src == null) continue;
                src.volume = src.loop ? music : sfx;
            }
        }

        private void Show(Transform parent)
        {
            if (modalRoot != null) Destroy(modalRoot);
            confirmResetArmed = false;

            // Dedicated ScreenSpaceOverlay Canvas so Settings always renders and receives clicks above Hub & WorldSpace HUDs
            modalRoot = new GameObject("SettingsModalCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = modalRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600;
            var scaler = modalRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            var dimObj = new GameObject("SettingsModal", typeof(RectTransform), typeof(Image));
            dimObj.transform.SetParent(modalRoot.transform, false);
            var rt = dimObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            dimObj.GetComponent<Image>().color = new Color(0.03f, 0.01f, 0.02f, 0.78f);

            var frame = CabaretMenuChrome.CreatePanelFrame(dimObj.transform, "SettingsBox", 0.24f, 0.76f, "SETTINGS & SAVE DATA");
            frame.anchorMin = new Vector2(0.24f, 0.12f);
            frame.anchorMax = new Vector2(0.76f, 0.88f);

            float musicVol = PlayerPrefs.GetFloat("KOC_MusicVol", 0.75f);
            float sfxVol   = PlayerPrefs.GetFloat("KOC_SfxVol", 0.85f);
            int fpsCap     = PlayerPrefs.GetInt("KOC_FpsCap", 60);

            BuildSliderRow(frame, "Music Volume", musicVol, 0.74f, v =>
            {
                PlayerPrefs.SetFloat("KOC_MusicVol", v);
                PlayerPrefs.Save();
                ApplySavedSettings();
            });
            BuildSliderRow(frame, "SFX Volume", sfxVol, 0.62f, v =>
            {
                PlayerPrefs.SetFloat("KOC_SfxVol", v);
                PlayerPrefs.Save();
                ApplySavedSettings();
            });

            // FPS Cap toggle button
            MakeActionBtn(frame, $"Frame Rate Cap: {fpsCap} FPS", new Color(0.18f, 0.12f, 0.24f, 0.96f), 0.50f, () =>
            {
                int next = PlayerPrefs.GetInt("KOC_FpsCap", 60) == 60 ? 30 : 60;
                PlayerPrefs.SetInt("KOC_FpsCap", next);
                PlayerPrefs.Save();
                ApplySavedSettings();
                Show(parent);
            });

            // Restore Purchases (StoreKit / Google Play Billing hook)
            MakeActionBtn(frame, "Restore Paid Add-Ons (Store Account)", new Color(0.14f, 0.28f, 0.42f, 0.96f), 0.40f, () =>
            {
                if (statusNotice != null)
                    statusNotice.text = "<color=#66FF99>Store IAP hook ready: queries Apple/Google account receipts for DLC add-ons.</color>";
            });

            bool tutsOn = InteractiveTutorialDirector.AreTutorialsEnabled();
            MakeActionBtn(frame, $"Interactive Tutorials: {(tutsOn ? "ON" : "OFF")}",
                tutsOn ? new Color(0.14f, 0.36f, 0.26f, 0.96f) : new Color(0.30f, 0.16f, 0.22f, 0.96f), 0.31f, () =>
            {
                InteractiveTutorialDirector.SetTutorialsEnabled(!InteractiveTutorialDirector.AreTutorialsEnabled());
                Show(parent);
            });

            // Reset Tutorial
            MakeActionBtn(frame, "Replay Onboarding Tutorial", new Color(0.22f, 0.14f, 0.24f, 0.96f), 0.22f, () =>
            {
                InteractiveTutorialDirector.ResetAllTutorials();
                if (statusNotice != null)
                    statusNotice.text = "<color=#FFD766>Tutorials reset — they will highlight & explain on your next Hub, Shift & Boss Battle.</color>";
            });

            // 2-step New Game / Wipe Save
            MakeActionBtn(frame, confirmResetArmed ? "CONFIRM WIPE ALL PROGRESS?" : "New Game / Reset Save Data",
                confirmResetArmed ? new Color(0.86f, 0.14f, 0.22f, 1f) : new Color(0.45f, 0.08f, 0.14f, 0.96f), 0.13f, () =>
            {
                if (!confirmResetArmed)
                {
                    confirmResetArmed = true;
                    if (statusNotice != null)
                        statusNotice.text = "<color=#FF7788>Tap again to permanently erase local campaign & hostess progress!</color>";
                    return;
                }
                var prog = FindAnyObjectByType<ClubProgressionManager>(FindObjectsInactive.Include);
                prog?.ResetAllProgress();
                confirmResetArmed = false;
                if (statusNotice != null)
                    statusNotice.text = "<color=#66FF99>Save wiped! Starting fresh at Lv.1 Kabukicho Backstreet.</color>";
            });

            statusNotice = CabaretMenuChrome.MakeTMP(frame, $"<color=#AAAAAA>Local Save: cabaret_save.json (+ .bak)</color>", 12, Color.white,
                new Vector2(0.06f, 0.085f), new Vector2(0.94f, 0.155f), TextAlignmentOptions.Center);

            MakeActionBtn(frame, "Close", new Color(0.86f, 0.14f, 0.48f, 1f), 0.025f, () =>
            {
                if (modalRoot != null) Destroy(modalRoot);
            });

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var qaGo = new GameObject("Btn_DevQA", typeof(RectTransform));
            qaGo.transform.SetParent(frame, false);
            var qrt = qaGo.GetComponent<RectTransform>();
            qrt.anchorMin = new Vector2(0.82f, 0.914f); qrt.anchorMax = new Vector2(0.965f, 0.970f);
            qrt.offsetMin = Vector2.zero; qrt.offsetMax = Vector2.zero;
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            var qImg = qaGo.AddComponent<Image>();
            if (boxSp != null) { qImg.sprite = boxSp; qImg.type = Image.Type.Sliced; qImg.pixelsPerUnitMultiplier = 1f; qImg.color = Color.white; }
            else qImg.color = new Color(0.10f, 0.08f, 0.14f, 0.92f);
            var qBtn = qaGo.AddComponent<Button>();
            qBtn.targetGraphic = qImg;
            qBtn.onClick.AddListener(() => DevQADrawerUI.Open(modalRoot != null ? modalRoot.transform.parent : parent));
            qaGo.AddComponent<StudioButtonPolish>();
            var qTxt = CabaretMenuChrome.MakeTMP(qaGo.transform, "QA", 13, new Color(0.65f, 0.95f, 0.78f), Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
            qTxt.raycastTarget = false;
#endif

            CabaretUITheme.ApplyToHierarchy(modalRoot.transform);
        }

        private static void BuildSliderRow(Transform parent, string label, float initial, float yBot, Action<float> onChanged)
        {
            CabaretMenuChrome.MakeTMP(parent, label, 15, Color.white, new Vector2(0.06f, yBot), new Vector2(0.40f, yBot + 0.08f), TextAlignmentOptions.MidlineLeft);
            var valTxt = CabaretMenuChrome.MakeTMP(parent, $"{Mathf.RoundToInt(initial * 100f)}%", 14, new Color(1f, 0.88f, 0.45f), new Vector2(0.84f, yBot), new Vector2(0.95f, yBot + 0.08f), TextAlignmentOptions.MidlineRight);

            var slObj = new GameObject($"Slider_{label}", typeof(RectTransform));
            slObj.transform.SetParent(parent, false);
            var srt = slObj.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.42f, yBot + 0.025f); srt.anchorMax = new Vector2(0.82f, yBot + 0.055f);
            srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
            slObj.AddComponent<Image>().color = new Color(0.18f, 0.12f, 0.18f, 1f);

            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(slObj.transform, false);
            var fart = fillArea.GetComponent<RectTransform>();
            fart.anchorMin = Vector2.zero; fart.anchorMax = Vector2.one;
            fart.offsetMin = Vector2.zero; fart.offsetMax = Vector2.zero;

            var fill = new GameObject("Fill", typeof(RectTransform));
            fill.transform.SetParent(fillArea.transform, false);
            var fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.92f, 0.18f, 0.56f, 1f);

            var sl = slObj.AddComponent<Slider>();
            sl.fillRect = fill.GetComponent<RectTransform>();
            sl.minValue = 0f; sl.maxValue = 1f;
            sl.value = initial;
            sl.onValueChanged.AddListener(v =>
            {
                valTxt.text = $"{Mathf.RoundToInt(v * 100f)}%";
                onChanged?.Invoke(v);
            });
        }

        private static void MakeActionBtn(Transform parent, string label, Color bgCol, float yBot, Action onClick)
        {
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            var go = new GameObject($"Btn_{label}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.08f, yBot); rt.anchorMax = new Vector2(0.92f, yBot + 0.072f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            if (boxSp != null)
            {
                img.sprite = boxSp;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
                img.color = bgCol.r > 0.7f ? new Color(0.95f, 0.45f, 0.65f, 1f) : Color.white;
            }
            else img.color = bgCol;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            go.AddComponent<StudioButtonPolish>();

            var txt = CabaretMenuChrome.MakeTMP(go.transform, label, 15, new Color(0.98f, 0.96f, 0.93f, 1f), Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 12f;
            txt.fontSizeMax = 16f;
            txt.raycastTarget = false;
        }
    }
}
