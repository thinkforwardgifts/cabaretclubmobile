using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.Audio
{
    [Serializable]
    public class MusicTrackInfo
    {
        public string trackTitle;
        public string genreTag = "Japanese Lounge";
        public AudioClip builtInClip;
        [HideInInspector] public string externalFilePath;
    }

    public enum MusicMood { Title, ClubMain, Makeover, ShiftFloor, FeverParty, BossBattle }

    /// <summary>
    /// Adaptive, crossfading BGM manager powered by our 100% original copyright-free Music Suite:
    ///   - BGM_Title_Atmosphere (Title Screen)
    ///   - BGM_Club_Main        (Office / Dressing Room / Recruitment)
    ///   - BGM_Shift_FloorLoop  (Active Shift Gameplay)
    ///   - BGM_Fever_PartyTime  (FEVER TIME!! celebratory lift)
    ///   - STING_Shift_Results  (Golden victory resolution on Shift End)
    /// Also scans persistentDataPath/AIMusic for user-dropped custom tracks.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class MusicManager : MonoBehaviour
    {
        public static MusicManager Instance { get; private set; }

        [Header("Default Built-in Playlist")]
        public List<MusicTrackInfo> playlist = new List<MusicTrackInfo>();

        [Header("Settings")]
        [Range(0f, 1f)] public float volume = 0.68f;
        public bool autoScanExternalAIMusic = true;

        private AudioSource audioSource;
        private AudioSource crossfadeSource;
        private AudioSource hiHatStemSource;
        private AudioLowPassFilter lpfMain;
        private AudioLowPassFilter lpfCrossfade;
        private AudioLowPassFilter lpfHiHat;

        private AudioClip clipTitle, clipClubMain, clipMakeover, clipShiftFloor, clipFever, clipBossBattle, clipResultsSting;
        private AudioClip clipShiftBronzeSilver, clipShiftGoldPlatinum, clipShiftDiamondLegend, clipPreFeverHiHat, clipFeverRiser;
        private MusicMood currentMood = (MusicMood)(-1);
        private int currentTrackIndex = 0;
        private int activeShiftTier = -1;
        private float currentBaseTargetVol = 0.68f;
        private float currentDuckGain = 1f;
        private float currentLowPassHz = 22000f;
        private bool isCrossfading = false;
        private ClubGameManager cachedGm;
        private Club3DCameraController cachedCamCtrl;
        private Coroutine fadeRoutine;

        public string ExternalMusicFolder => Path.Combine(Application.persistentDataPath, "AIMusic");

        private void Awake()
        {
            Instance = this;
            audioSource = GetComponent<AudioSource>();
            audioSource.loop = true;
            audioSource.volume = volume;
            currentBaseTargetVol = volume;
            lpfMain = GetOrAddLowPass(gameObject);

            var xfObj = new GameObject("MusicCrossfadeSource");
            xfObj.transform.SetParent(transform, false);
            crossfadeSource = xfObj.AddComponent<AudioSource>();
            crossfadeSource.loop = true;
            crossfadeSource.volume = 0f;
            lpfCrossfade = GetOrAddLowPass(xfObj);

            clipTitle        = Resources.Load<AudioClip>("Audio/Music/BGM_Title_Atmosphere");
            clipClubMain     = Resources.Load<AudioClip>("Audio/Music/BGM_Club_Main");
            clipMakeover     = Resources.Load<AudioClip>("Audio/Music/BGM_Makeover_Runway");
            clipShiftFloor   = Resources.Load<AudioClip>("Audio/Music/BGM_Shift_FloorLoop");
            clipShiftBronzeSilver  = Resources.Load<AudioClip>("Audio/Music/BGM_Shift_BronzeSilver");
            clipShiftGoldPlatinum  = Resources.Load<AudioClip>("Audio/Music/BGM_Shift_GoldPlatinum");
            clipShiftDiamondLegend = Resources.Load<AudioClip>("Audio/Music/BGM_Shift_DiamondLegend");
            clipPreFeverHiHat      = Resources.Load<AudioClip>("Audio/Music/BGM_PreFever_HiHatStem");
            clipFeverRiser         = Resources.Load<AudioClip>("Audio/SFX/SFX_Fever_Riser_Sweep");
            clipFever        = Resources.Load<AudioClip>("Audio/Music/BGM_Fever_PartyTime");
            clipBossBattle   = Resources.Load<AudioClip>("Audio/Music/BGM_Boss_RivalBattle");
            clipResultsSting = Resources.Load<AudioClip>("Audio/Music/STING_Shift_Results");

            var stemObj = new GameObject("PreFeverHiHatStem");
            stemObj.transform.SetParent(transform, false);
            hiHatStemSource = stemObj.AddComponent<AudioSource>();
            hiHatStemSource.clip = clipPreFeverHiHat;
            hiHatStemSource.loop = true;
            hiHatStemSource.volume = 0f;
            lpfHiHat = GetOrAddLowPass(stemObj);
            if (clipPreFeverHiHat != null)
                hiHatStemSource.Play();

            if (playlist.Count == 0)
            {
                if (clipClubMain != null)   playlist.Add(new MusicTrackInfo { trackTitle = "Velvet Night (Main Theme)", genreTag = "Japanese Lounge", builtInClip = clipClubMain });
                if (clipShiftFloor != null) playlist.Add(new MusicTrackInfo { trackTitle = "Floor Groove (Shift)", genreTag = "Jazz-House", builtInClip = clipShiftFloor });
                if (clipFever != null)      playlist.Add(new MusicTrackInfo { trackTitle = "Champagne Fever", genreTag = "Disco-Jazz", builtInClip = clipFever });
                if (clipTitle != null)      playlist.Add(new MusicTrackInfo { trackTitle = "Midnight Lobby (Title)", genreTag = "Ambient Lounge", builtInClip = clipTitle });
            }

            if (autoScanExternalAIMusic)
                ScanExternalMusicFolder();
        }

        private void Start()
        {
            cachedGm = ClubSceneServices.Get<ClubGameManager>();
            if (cachedGm != null)
                cachedGm.OnShiftEnded += _ => PlayResultsSting();

            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName.Contains("Title"))
                SetMood(MusicMood.Title);
            else
                SetMood(MusicMood.ClubMain);
        }

        private void Update()
        {
            bool cutsceneActive = CabaretClub.UI.StorylineCutscenePlayer.IsPlaying
                               || CabaretClub.UI.SpecialTrainingCinemaPlayer.IsPlaying;
            if (audioSource != null && audioSource.mute != cutsceneActive) audioSource.mute = cutsceneActive;
            if (crossfadeSource != null && crossfadeSource.mute != cutsceneActive) crossfadeSource.mute = cutsceneActive;
            if (hiHatStemSource != null && hiHatStemSource.mute != cutsceneActive) hiHatStemSource.mute = cutsceneActive;

            UpdateMixerDuckingAndFilter();

            if (cachedGm == null) return;
            if (cachedGm.isShiftRunning)
            {
                if (cachedGm.isFeverActive)
                {
                    SetMood(MusicMood.FeverParty);
                }
                else if (ClubGameManager.IsValidRival(cachedGm.activeRival))
                {
                    SetMood(MusicMood.BossBattle);
                }
                else
                {
                    int regTier = GetShiftTierForRegion(cachedGm.GetActiveRegionIndex());
                    if (currentMood == MusicMood.ShiftFloor && regTier != activeShiftTier)
                    {
                        activeShiftTier = regTier;
                        AudioClip tierClip = GetShiftClipForTier(regTier);
                        if (tierClip != null)
                        {
                            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
                            fadeRoutine = StartCoroutine(CrossfadeTo(tierClip, volume, 0.85f));
                        }
                    }
                    else
                    {
                        SetMood(MusicMood.ShiftFloor);
                    }
                }
            }
            else if (currentMood == MusicMood.ShiftFloor || currentMood == MusicMood.FeverParty || currentMood == MusicMood.BossBattle)
            {
                SetMood(MusicMood.ClubMain);
            }
        }

        public void SetMood(MusicMood mood)
        {
            if (currentMood == mood) return;
            currentMood = mood;
            if (mood == MusicMood.ShiftFloor)
                activeShiftTier = GetShiftTierForRegion(cachedGm != null ? cachedGm.GetActiveRegionIndex() : 0);

            AudioClip target = mood switch
            {
                MusicMood.Title      => clipTitle != null ? clipTitle : clipClubMain,
                MusicMood.Makeover   => clipMakeover != null ? clipMakeover : clipClubMain,
                MusicMood.ShiftFloor => GetShiftClipForTier(activeShiftTier),
                MusicMood.FeverParty => clipFever != null ? clipFever : clipShiftFloor,
                MusicMood.BossBattle => clipBossBattle != null ? clipBossBattle : clipShiftFloor,
                _                    => clipClubMain != null ? clipClubMain : clipTitle
            };
            if (target == null) return;
            if (mood == MusicMood.FeverParty && clipFeverRiser != null && audioSource != null)
                audioSource.PlayOneShot(clipFeverRiser, 0.85f);

            float targetVol = mood == MusicMood.FeverParty ? Mathf.Min(1f, volume * 1.15f) : volume;
            currentBaseTargetVol = targetVol;
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(CrossfadeTo(target, targetVol, mood == MusicMood.FeverParty ? 0.35f : 0.85f));
        }

        private static int GetShiftTierForRegion(int regionIdx)
        {
            if (regionIdx <= 2) return 0; // r1-r3 Bronze/Silver
            if (regionIdx <= 6) return 1; // r4-r7 Gold/Platinum
            return 2;                     // r8-r10 Diamond/Legend
        }

        private AudioClip GetShiftClipForTier(int tier)
        {
            AudioClip chosen = tier switch
            {
                0 => clipShiftBronzeSilver,
                1 => clipShiftGoldPlatinum,
                _ => clipShiftDiamondLegend
            };
            return chosen != null ? chosen : (clipShiftFloor != null ? clipShiftFloor : clipClubMain);
        }

        private void UpdateMixerDuckingAndFilter()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float smooth = 1f - Mathf.Exp(-8f * dt);

            // -4.5 dB BGM ducking when HostessVoiceManager plays dialogue (10^(-4.5/20) ~= 0.59566f)
            float targetDuck = HostessVoiceManager.IsAnyVoicePlaying ? 0.59566f : 1f;
            currentDuckGain = Mathf.Lerp(currentDuckGain, targetDuck, smooth);

            if (!isCrossfading && audioSource != null && audioSource.isPlaying)
                audioSource.volume = currentBaseTargetVol * currentDuckGain;

            // Soft 1400 Hz low-pass filter when pause / checkout / hand-signal popup is open
            if (cachedCamCtrl == null)
                cachedCamCtrl = FindFirstObjectByType<Club3DCameraController>();
            bool popupOpen = cachedGm != null && (cachedGm.isTutorialPaused || (cachedCamCtrl != null && cachedCamCtrl.IsZoomedIntoBooth));
            float targetHz = popupOpen ? 1400f : 22000f;
            currentLowPassHz = Mathf.Lerp(currentLowPassHz, targetHz, smooth);

            if (lpfMain != null) lpfMain.cutoffFrequency = currentLowPassHz;
            if (lpfCrossfade != null) lpfCrossfade.cutoffFrequency = currentLowPassHz;
            if (lpfHiHat != null) lpfHiHat.cutoffFrequency = currentLowPassHz;

            // Pre-Fever 80%+ hi-hat tension stem
            if (hiHatStemSource != null && clipPreFeverHiHat != null)
            {
                bool preFever = cachedGm != null && cachedGm.isShiftRunning && !cachedGm.isFeverActive && cachedGm.feverGauge >= 80f;
                float targetStemVol = preFever ? volume * 0.40f * currentDuckGain : 0f;
                hiHatStemSource.volume = Mathf.Lerp(hiHatStemSource.volume, targetStemVol, smooth);
            }
        }

        private static AudioLowPassFilter GetOrAddLowPass(GameObject go)
        {
            var lpf = go.GetComponent<AudioLowPassFilter>();
            if (lpf == null) lpf = go.AddComponent<AudioLowPassFilter>();
            lpf.cutoffFrequency = 22000f;
            return lpf;
        }

        public void PlayResultsSting()
        {
            if (clipResultsSting == null) return;
            StartCoroutine(DuckAndPlaySting(clipResultsSting));
        }

        private IEnumerator DuckAndPlaySting(AudioClip sting)
        {
            float orig = audioSource.volume;
            audioSource.volume = orig * 0.25f;
            audioSource.PlayOneShot(sting, 0.9f);
            yield return new WaitForSecondsRealtime(Mathf.Min(4.5f, sting.length));
            audioSource.volume = orig;
        }

        private IEnumerator CrossfadeTo(AudioClip nextClip, float targetVol, float duration)
        {
            currentBaseTargetVol = targetVol;
            if (audioSource.clip == nextClip && audioSource.isPlaying)
            {
                audioSource.volume = targetVol * currentDuckGain;
                yield break;
            }
            isCrossfading = true;
            crossfadeSource.clip = nextClip;
            crossfadeSource.volume = 0f;
            crossfadeSource.Play();

            float startVol = audioSource.volume;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                audioSource.volume = Mathf.Lerp(startVol, 0f, t);
                crossfadeSource.volume = Mathf.Lerp(0f, targetVol * currentDuckGain, t);
                yield return null;
            }

            audioSource.Stop();
            var tmp = audioSource;
            audioSource = crossfadeSource;
            crossfadeSource = tmp;
            var tmpLpf = lpfMain;
            lpfMain = lpfCrossfade;
            lpfCrossfade = tmpLpf;
            audioSource.volume = targetVol * currentDuckGain;
            isCrossfading = false;
        }

        public void ScanExternalMusicFolder()
        {
            if (!Directory.Exists(ExternalMusicFolder))
            {
                Directory.CreateDirectory(ExternalMusicFolder);
                return;
            }
            foreach (string ext in new[] { "*.mp3", "*.wav", "*.ogg" })
            {
                foreach (string filePath in Directory.GetFiles(ExternalMusicFolder, ext))
                {
                    string fileName = Path.GetFileNameWithoutExtension(filePath);
                    if (!playlist.Exists(t => t.externalFilePath == filePath))
                        playlist.Add(new MusicTrackInfo { trackTitle = fileName, genreTag = "Custom", externalFilePath = filePath });
                }
            }
        }

        public void NextTrack()
        {
            if (playlist.Count == 0) return;
            currentTrackIndex = (currentTrackIndex + 1) % playlist.Count;
            PlayTrack(currentTrackIndex);
        }

        public void PlayTrack(int index)
        {
            if (index < 0 || index >= playlist.Count) return;
            currentTrackIndex = index;
            MusicTrackInfo track = playlist[index];
            if (track.builtInClip != null)
            {
                audioSource.clip = track.builtInClip;
                audioSource.volume = volume;
                audioSource.Play();
            }
            else if (!string.IsNullOrEmpty(track.externalFilePath))
            {
                StartCoroutine(LoadAndPlayExternalTrack(track.externalFilePath));
            }
        }

        private IEnumerator LoadAndPlayExternalTrack(string filePath)
        {
            AudioType audioType = GetAudioType(filePath);
            using UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip("file://" + filePath, audioType);
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
            {
                audioSource.clip = DownloadHandlerAudioClip.GetContent(req);
                audioSource.Play();
            }
        }

        private static AudioType GetAudioType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".mp3" => AudioType.MPEG,
            ".ogg" => AudioType.OGGVORBIS,
            _ => AudioType.WAV
        };
    }
}
