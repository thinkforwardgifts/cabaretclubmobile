using System;
using System.Collections.Generic;
using UnityEngine;
using CabaretClub.Core;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;

namespace CabaretClub.UI
{
    /// <summary>
    /// Full-screen Storyline Cutscene Player (Chapters 1..21, Cutscene_001..130.mp4 + voiceovers).
    /// Tap anywhere on the screen to advance between shots/lines, or tap SKIP (bottom-right) to skip the chapter.
    /// </summary>
    public class StorylineCutscenePlayer : MonoBehaviour
    {
        [Serializable]
        private class StoryLine
        {
            public string speaker;
            public string text;
            public string voiceFile;
        }

        [Serializable]
        private class StoryShot
        {
            public int shot;
            public string videoFile;
            public List<StoryLine> lines;
        }

        [Serializable]
        private class ShotListWrapper
        {
            public List<StoryShot> shots;
        }

        private static StorylineCutscenePlayer _instance;
        private Canvas overlayCanvas;
        private RawImage videoRaw;
        private RenderTexture videoRT;
        private VideoPlayer videoPlayer;
        private AudioSource voiceSource;
        private TMP_Text subtitleTxt;
        private TMP_Text chapterTxt;

        private List<StoryShot> activeShots;
        private int shotIdx;
        private int lineIdx;
        private Action onComplete;
        private bool isPlaying;
        private float lineStartTime;
        private float lastTapAdvanceTime = -10f;
        private bool clipEnded;
        private bool hasActiveVideo;

        public static bool IsPlaying => _instance != null && _instance.isPlaying;
        public static bool HasSeenChapter(int chapter) => PlayerPrefs.GetInt($"KOC_StorySeen_{chapter}", 0) == 1;

        public static void PlayChapterIfUnseen(int chapter, Action onFinished = null)
        {
            string key = $"KOC_StorySeen_{chapter}";
            if (PlayerPrefs.GetInt(key, 0) == 1)
            {
                onFinished?.Invoke();
                return;
            }
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
            PlayChapter(chapter, onFinished);
        }

        public static void PlayChapter(int chapter, Action onFinished = null)
        {
            if (_instance == null)
            {
                var go = new GameObject("StorylineCutscenePlayer");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<StorylineCutscenePlayer>();
                _instance.BuildUI();
            }
            _instance.StartChapter(chapter, onFinished);
        }

        private void BuildUI()
        {
            overlayCanvas = gameObject.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 550;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            gameObject.AddComponent<GraphicRaycaster>();

            // Full-screen black backdrop + tap-to-advance button
            var bgGo = new GameObject("TapAdvanceArea", typeof(RectTransform));
            bgGo.transform.SetParent(transform, false);
            var bgrt = bgGo.GetComponent<RectTransform>();
            bgrt.anchorMin = Vector2.zero; bgrt.anchorMax = Vector2.one;
            bgrt.offsetMin = Vector2.zero; bgrt.offsetMax = Vector2.zero;
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = Color.black;
            bgImg.raycastTarget = true;
            var tapBtn = bgGo.AddComponent<Button>();
            tapBtn.targetGraphic = bgImg;
            tapBtn.transition = Selectable.Transition.None;
            tapBtn.onClick.AddListener(AdvanceLineOrShot);

            // Video RawImage
            var rawGo = new GameObject("CutsceneVideo", typeof(RectTransform));
            rawGo.transform.SetParent(transform, false);
            var rrt = rawGo.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.04f, 0.14f);
            rrt.anchorMax = new Vector2(0.96f, 0.94f);
            rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
            videoRaw = rawGo.AddComponent<RawImage>();
            videoRaw.raycastTarget = false;

            videoRT = new RenderTexture(1280, 720, 0);
            videoRaw.texture = videoRT;

            videoPlayer = rawGo.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.targetTexture = videoRT;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            videoPlayer.loopPointReached += OnVideoClipFinished;

            voiceSource = gameObject.AddComponent<AudioSource>();

            // Top-left Chapter Tag
            var chGo = new GameObject("ChapterBadge", typeof(RectTransform));
            chGo.transform.SetParent(transform, false);
            var crt = chGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.04f, 0.945f);
            crt.anchorMax = new Vector2(0.40f, 0.985f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            chapterTxt = chGo.AddComponent<TextMeshProUGUI>();
            chapterTxt.fontSize = 20;
            chapterTxt.fontStyle = FontStyles.Bold;
            chapterTxt.color = new Color(1f, 0.86f, 0.42f);
            chapterTxt.alignment = TextAlignmentOptions.MidlineLeft;
            chapterTxt.raycastTarget = false;

            // Bottom Subtitle Box (tap anywhere to advance)
            var subGo = new GameObject("SubtitleBar", typeof(RectTransform));
            subGo.transform.SetParent(transform, false);
            var srt = subGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.04f, 0.032f);
            srt.anchorMax = new Vector2(0.96f, 0.122f);
            srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
            var subBg = subGo.AddComponent<Image>();
            subBg.color = new Color(0.08f, 0.04f, 0.12f, 0.88f);
            subBg.raycastTarget = false;

            var stGo = new GameObject("SubtitleText", typeof(RectTransform));
            stGo.transform.SetParent(subGo.transform, false);
            var strt = stGo.GetComponent<RectTransform>();
            strt.anchorMin = Vector2.zero; strt.anchorMax = Vector2.one;
            strt.offsetMin = new Vector2(14f, 4f); strt.offsetMax = new Vector2(-14f, -4f);
            subtitleTxt = stGo.AddComponent<TextMeshProUGUI>();
            subtitleTxt.fontSize = 21;
            subtitleTxt.color = Color.white;
            subtitleTxt.alignment = TextAlignmentOptions.MidlineLeft;
            subtitleTxt.raycastTarget = false;

            gameObject.SetActive(false);
        }

        private void StartChapter(int chapter, Action onFinished)
        {
            onComplete = onFinished;
            activeShots = LoadChapterShots(chapter);
            if (activeShots == null || activeShots.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }
            shotIdx = 0;
            lineIdx = 0;
            isPlaying = true;
            if (CabaretClub.Audio.MusicManager.Instance != null)
            {
                foreach (var src in CabaretClub.Audio.MusicManager.Instance.GetComponentsInChildren<AudioSource>(true))
                    src.mute = true;
            }
            if (chapterTxt != null) chapterTxt.text = $"CHAPTER {chapter}  ·  Tap screen to advance";
            gameObject.SetActive(true);
            ShowCurrentShotAndLine(playClip: true);
        }

        private void ShowCurrentShotAndLine(bool playClip)
        {
            if (activeShots == null || shotIdx >= activeShots.Count)
            {
                FinishCutscene();
                return;
            }
            var shot = activeShots[shotIdx];
            lineStartTime = Time.unscaledTime;
            if (playClip)
            {
                clipEnded = false;
                hasActiveVideo = false;
                if (!string.IsNullOrEmpty(shot.videoFile))
                {
                    string url = CutsceneStreamCache.ResolveLocalOrCachedUrl("Cutscenes", shot.videoFile);
                    if (!string.IsNullOrEmpty(url))
                    {
                        hasActiveVideo = true;
                        videoPlayer.Stop();
                        videoPlayer.url = url;
                        videoPlayer.Play();
                    }
                    else
                    {
                        StartCoroutine(CutsceneStreamCache.EnsureCachedAsync("Cutscenes", shot.videoFile, cachedUrl =>
                        {
                            if (!isPlaying || string.IsNullOrEmpty(cachedUrl)) return;
                            hasActiveVideo = true;
                            videoPlayer.Stop();
                            videoPlayer.url = cachedUrl;
                            videoPlayer.Play();
                        }));
                    }
                }
            }

            if (shot.lines != null && lineIdx < shot.lines.Count)
            {
                var ln = shot.lines[lineIdx];
                if (subtitleTxt != null)
                    subtitleTxt.text = $"<color=#FFE878><b>{ln.speaker}:</b></color> {ln.text}";
                PlayVoice(ln.voiceFile);
            }
            else
            {
                if (voiceSource != null) { voiceSource.Stop(); voiceSource.clip = null; }
                if (subtitleTxt != null) subtitleTxt.text = "";
            }
        }

        private void PlayVoice(string voiceFile)
        {
            if (voiceSource == null) return;
            voiceSource.Stop();
            voiceSource.clip = null;
            if (string.IsNullOrEmpty(voiceFile)) return;
            string noExt = System.IO.Path.GetFileNameWithoutExtension(voiceFile);
            AudioClip clip = Resources.Load<AudioClip>($"Audio/Voices/Cutscenes/{noExt}");
#if UNITY_EDITOR
            if (clip == null)
                clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/Voices/Cutscenes/{voiceFile}");
#endif
            if (clip != null)
            {
                voiceSource.clip = clip;
                voiceSource.Play();
            }
        }

        private void Update()
        {
            if (!isPlaying || activeShots == null || shotIdx >= activeShots.Count) return;
            if ((Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space)) && (Time.unscaledTime - lineStartTime) > 0.15f)
            {
                AdvanceLineOrShot();
                return;
            }
            var shot = activeShots[shotIdx];
            float elapsed = Time.unscaledTime - lineStartTime;
            bool voiceDone = voiceSource == null || voiceSource.clip == null || (!voiceSource.isPlaying && elapsed > 0.35f);

            if (shot.lines != null && lineIdx + 1 < shot.lines.Count)
            {
                if (voiceDone && elapsed > 1.2f)
                    AdvanceLineOrShot();
                return;
            }

            bool videoStopped = !hasActiveVideo || clipEnded || (elapsed > 2.0f && videoPlayer != null && !videoPlayer.isPlaying && !videoPlayer.isPrepared);
            if ((clipEnded || videoStopped) && voiceDone && elapsed > 1.0f)
                AdvanceLineOrShot();
        }

        private void OnVideoClipFinished(VideoPlayer vp)
        {
            if (!isPlaying) return;
            clipEnded = true;
        }

        public void AdvanceLineOrShot()
        {
            if (!isPlaying || activeShots == null) return;
            if (Time.unscaledTime - lastTapAdvanceTime < 0.18f) return;
            lastTapAdvanceTime = Time.unscaledTime;
            var shot = shotIdx < activeShots.Count ? activeShots[shotIdx] : null;
            if (shot != null && shot.lines != null && lineIdx + 1 < shot.lines.Count)
            {
                lineIdx++;
                ShowCurrentShotAndLine(playClip: false);
                return;
            }
            shotIdx++;
            lineIdx = 0;
            if (shotIdx >= activeShots.Count)
            {
                FinishCutscene();
                return;
            }
            ShowCurrentShotAndLine(playClip: true);
        }

        public void FinishCutscene()
        {
            if (!isPlaying) return;
            isPlaying = false;
            if (CabaretClub.Audio.MusicManager.Instance != null)
            {
                foreach (var src in CabaretClub.Audio.MusicManager.Instance.GetComponentsInChildren<AudioSource>(true))
                    src.mute = false;
            }
            if (videoPlayer != null) videoPlayer.Stop();
            if (voiceSource != null) voiceSource.Stop();
            gameObject.SetActive(false);
            var cb = onComplete;
            onComplete = null;
            cb?.Invoke();
        }

        private void OnDestroy()
        {
            if (videoPlayer != null) videoPlayer.Stop();
            if (videoRT != null) { videoRT.Release(); Destroy(videoRT); videoRT = null; }
            if (_instance == this) _instance = null;
        }

        private static List<StoryShot> LoadChapterShots(int chapter)
        {
            var ta = Resources.Load<TextAsset>("Data/storyline_dialogue");
            if (ta == null || string.IsNullOrEmpty(ta.text)) return null;
            string json = ta.text;
            string key = $"\"{chapter}\"";
            int kIdx = json.IndexOf(key, StringComparison.Ordinal);
            if (kIdx < 0) return null;
            int arrStart = json.IndexOf('[', kIdx);
            if (arrStart < 0) return null;

            int depth = 0;
            bool inStr = false;
            int arrEnd = -1;
            for (int i = arrStart; i < json.Length; i++)
            {
                char c = json[i];
                if (c == '"' && (i == 0 || json[i - 1] != '\\')) inStr = !inStr;
                if (inStr) continue;
                if (c == '[') depth++;
                else if (c == ']')
                {
                    depth--;
                    if (depth == 0) { arrEnd = i; break; }
                }
            }
            if (arrEnd <= arrStart) return null;
            string arrJson = json.Substring(arrStart, arrEnd - arrStart + 1);
            var wrapped = JsonUtility.FromJson<ShotListWrapper>("{\"shots\":" + arrJson + "}");
            return wrapped?.shots;
        }
    }
}
