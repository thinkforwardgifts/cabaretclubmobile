using UnityEngine;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.Audio
{
    /// <summary>
    /// Automatically plays synthesized SFX (sfx_cash, sfx_ding, sfx_fever) from Resources/Audio
    /// on table payouts, urgent requests, and Fever Time activation.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class ClubAudioEvents : MonoBehaviour
    {
        public ClubGameManager gameManager;
        private AudioSource sfx;
        private AudioClip cashClip, dingClip, feverClip;
        private bool wasFever = false;

        private void Awake()
        {
            sfx = GetComponent<AudioSource>();
            cashClip  = Resources.Load<AudioClip>("Audio/sfx_cash");
            dingClip  = Resources.Load<AudioClip>("Audio/sfx_ding");
            feverClip = Resources.Load<AudioClip>("Audio/sfx_fever");
        }

        private void Start()
        {
            if (gameManager == null) return;
            gameManager.OnRevenueChanged += _ => Play(cashClip, 0.8f);
            foreach (var t in gameManager.tables)
            {
                if (t == null) continue;
                t.OnTableNeedsAttentionChanged += tbl =>
                {
                    if (tbl.currentState == TableState.NeedsAttention)
                        Play(dingClip, 0.7f);
                };
            }
        }

        private void Update()
        {
            if (gameManager == null) return;
            if (gameManager.isFeverActive && !wasFever)
                Play(feverClip, 0.9f);
            wasFever = gameManager.isFeverActive;
        }

        private void Play(AudioClip clip, float vol)
        {
            if (clip != null && sfx != null)
                sfx.PlayOneShot(clip, vol);
        }
    }
}
