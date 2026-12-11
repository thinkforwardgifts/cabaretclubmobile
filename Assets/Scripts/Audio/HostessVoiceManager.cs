using System;
using System.Collections.Generic;
using UnityEngine;

namespace CabaretClub.Audio
{
    [Serializable]
    public class HostessVoiceProfile
    {
        public string hostessId;
        public string displayName;
        [Range(0.7f, 1.5f)] public float pitch = 1.15f;
        public AudioClip greetingClip;
        public AudioClip requestClip;
        public AudioClip checkoutClip;
    }

    /// <summary>
    /// Plays per-hostess voice clips (greetings, table requests, thank-yous) with unique pitch.
    /// Drop recorded/AI Japanese .wav/.mp3 clips into each hostess profile in the Inspector.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class HostessVoiceManager : MonoBehaviour
    {
        public static HostessVoiceManager Instance { get; private set; }
        private static float _externalDuckUntil = 0f;

        public static bool IsAnyVoicePlaying =>
            (Instance != null && Instance.sfxSource != null && Instance.sfxSource.isPlaying)
            || Time.unscaledTime < _externalDuckUntil;

        public static void NotifyExternalVoicePlaying(float durationSeconds)
        {
            _externalDuckUntil = Mathf.Max(_externalDuckUntil, Time.unscaledTime + Mathf.Max(0.1f, durationSeconds));
        }

        public List<HostessVoiceProfile> voiceProfiles = new List<HostessVoiceProfile>();
        private AudioSource sfxSource;

        private void Awake()
        {
            Instance = this;
            sfxSource = GetComponent<AudioSource>();
            if (voiceProfiles.Count == 0)
            {
                voiceProfiles.AddRange(new[]
                {
                    new HostessVoiceProfile { hostessId="hos_01", displayName="Yuzuki",  pitch=1.20f },
                    new HostessVoiceProfile { hostessId="hos_03", displayName="Hinata",  pitch=1.32f },
                    new HostessVoiceProfile { hostessId="hos_05", displayName="Koharu",  pitch=1.42f },
                    new HostessVoiceProfile { hostessId="hos_02", displayName="Sakura",  pitch=1.05f },
                    new HostessVoiceProfile { hostessId="hos_06", displayName="Ayaka",   pitch=1.00f },
                    new HostessVoiceProfile { hostessId="hos_04", displayName="Reiko",   pitch=0.92f },
                    new HostessVoiceProfile { hostessId="hos_07", displayName="Natsuki", pitch=1.12f },
                    new HostessVoiceProfile { hostessId="hos_08", displayName="Kaguya",  pitch=1.08f }
                });
            }
        }

        public void PlayGreeting(string hostessId) => PlayClip(hostessId, p => p.greetingClip);
        public void PlayRequest(string hostessId)  => PlayClip(hostessId, p => p.requestClip);
        public void PlayCheckout(string hostessId) => PlayClip(hostessId, p => p.checkoutClip);

        private void PlayClip(string hostessId, Func<HostessVoiceProfile, AudioClip> selector)
        {
            var profile = voiceProfiles.Find(v => v.hostessId == hostessId);
            if (profile == null) return;
            var clip = selector(profile);
            if (clip == null) return;

            sfxSource.pitch = profile.pitch;
            sfxSource.PlayOneShot(clip);
        }
    }
}
