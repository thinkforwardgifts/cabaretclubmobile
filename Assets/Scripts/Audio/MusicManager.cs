using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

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

    /// <summary>
    /// Swappable BGM manager. Defaults to built-in Japanese lounge/city-pop tracks,
    /// and automatically scans persistentDataPath/AIMusic so players/creators can swap in
    /// new AI-generated .mp3, .wav, or .ogg tracks without rebuilding the app.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class MusicManager : MonoBehaviour
    {
        [Header("Default Built-in Playlist (Japanese Lounge / Jazz-Funk)")]
        public List<MusicTrackInfo> playlist = new List<MusicTrackInfo>();

        [Header("Settings")]
        [Range(0f, 1f)] public float volume = 0.75f;
        public bool autoScanExternalAIMusic = true;

        private AudioSource audioSource;
        private int currentTrackIndex = 0;
        public string ExternalMusicFolder => Path.Combine(Application.persistentDataPath, "AIMusic");

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            audioSource.loop = true;
            audioSource.volume = volume;

            if (playlist.Count == 0)
            {
                TryAddResourceTrack("Japanese City-Pop Lounge", "Japanese City-Pop", "Audio/lounge_citypop");
                TryAddResourceTrack("Ginza Jazz Lounge", "Japanese Jazz", "Audio/ginza_jazz");
                TryAddResourceTrack("Fever Time Disco", "Fever Synth", "Audio/fever_disco");
            }

            if (autoScanExternalAIMusic)
                ScanExternalMusicFolder();
        }

        private void TryAddResourceTrack(string title, string genre, string resourcePath)
        {
            var clip = Resources.Load<AudioClip>(resourcePath);
            if (clip != null)
                playlist.Add(new MusicTrackInfo { trackTitle = title, genreTag = genre, builtInClip = clip });
        }

        private void Start()
        {
            if (playlist.Count > 0)
                PlayTrack(0);
        }

        public void ScanExternalMusicFolder()
        {
            if (!Directory.Exists(ExternalMusicFolder))
            {
                Directory.CreateDirectory(ExternalMusicFolder);
                return;
            }

            string[] extensions = { "*.mp3", "*.wav", "*.ogg" };
            foreach (string ext in extensions)
            {
                foreach (string filePath in Directory.GetFiles(ExternalMusicFolder, ext))
                {
                    string fileName = Path.GetFileNameWithoutExtension(filePath);
                    bool alreadyAdded = playlist.Exists(t => t.externalFilePath == filePath);
                    if (!alreadyAdded)
                    {
                        playlist.Add(new MusicTrackInfo
                        {
                            trackTitle = fileName,
                            genreTag = "AI Custom",
                            externalFilePath = filePath
                        });
                    }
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
                AudioClip clip = DownloadHandlerAudioClip.GetContent(req);
                audioSource.clip = clip;
                audioSource.Play();
            }
            else
            {
                Debug.LogWarning($"[MusicManager] Failed to load AI track '{filePath}': {req.error}");
            }
        }

        private static AudioType GetAudioType(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            return ext switch
            {
                ".mp3" => AudioType.MPEG,
                ".ogg" => AudioType.OGGVORBIS,
                _ => AudioType.WAV
            };
        }
    }
}
