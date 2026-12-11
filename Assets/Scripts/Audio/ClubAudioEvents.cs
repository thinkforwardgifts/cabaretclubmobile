using UnityEngine;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.Audio
{
    /// <summary>
    /// Plays our complete original copyright-free Environment Ambience, Gameplay Action,
    /// UI, and Character/Table Foley SFX library from Resources/Audio/SFX/.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class ClubAudioEvents : MonoBehaviour
    {
        public static ClubAudioEvents Instance { get; private set; }
        public ClubGameManager gameManager;

        private AudioSource sfx;
        private AudioSource ambienceSource;

        private AudioClip ambRoomTone, ambGlassware, sfxDoor;
        private AudioClip sfxGuestArrive, sfxAssignConfirm, sfxMatchPos, sfxMatchNeg;
        private AudioClip sfxCashRegister, sfxFeverBurst, sfxShowtimeAnnouncer, sfxFeverTick, sfxTimerWarn, sfxTroubleSoft;
        private AudioClip sfxUiClick, sfxUiConfirm, sfxUiTransition;
        private AudioClip sfxGlassPour, sfxGlassClink, sfxFabricSeat, sfxFootstep, sfxLeatherCreak;
        private AudioClip sfxHandSignalPrompt, sfxHandSignalSuccess, sfxChampagnePop, sfxMakeoverEquip, sfxHpRecoverRest;

        private bool wasFever = false;
        private float lastFeverVal = 0f;
        private float glassAmbienceTimer = 7f;
        private float lastTimerWarnSec = 99f;
        private float lastTroubleSfxTime = -10f;

        private void Awake()
        {
            Instance = this;
            sfx = GetComponent<AudioSource>();

            ambRoomTone      = Resources.Load<AudioClip>("Audio/SFX/AMB_Club_RoomTone_Loop");
            ambGlassware     = Resources.Load<AudioClip>("Audio/SFX/AMB_Distant_Glassware");
            sfxDoor          = Resources.Load<AudioClip>("Audio/SFX/SFX_Door_GrandEntrance");
            sfxGuestArrive   = Resources.Load<AudioClip>("Audio/SFX/SFX_Guest_Arrive_Chime");
            sfxAssignConfirm = Resources.Load<AudioClip>("Audio/SFX/SFX_Hostess_Assign_Confirm");
            sfxMatchPos      = Resources.Load<AudioClip>("Audio/SFX/SFX_Match_Positive_Sting");
            sfxMatchNeg      = Resources.Load<AudioClip>("Audio/SFX/SFX_Match_Negative_Tone");
            sfxCashRegister  = Resources.Load<AudioClip>("Audio/SFX/SFX_Cash_Checkout_Register");
            sfxFeverBurst         = Resources.Load<AudioClip>("Audio/SFX/SFX_Fever_Activate_Burst");
            sfxShowtimeAnnouncer  = Resources.Load<AudioClip>("Audio/SFX/SFX_Showtime_Announcer");
            sfxFeverTick     = Resources.Load<AudioClip>("Audio/SFX/SFX_Fever_Gauge_Tick");
            sfxTimerWarn     = Resources.Load<AudioClip>("Audio/SFX/SFX_Timer_Warning_Pulse");
            sfxTroubleSoft   = Resources.Load<AudioClip>("Audio/SFX/SFX_Trouble_Alert_Soft");
            sfxUiClick       = Resources.Load<AudioClip>("Audio/SFX/SFX_UI_Click_Soft");
            sfxUiConfirm     = Resources.Load<AudioClip>("Audio/SFX/SFX_UI_Confirm_Gold");
            sfxUiTransition  = Resources.Load<AudioClip>("Audio/SFX/SFX_UI_Panel_Transition");
            sfxGlassPour     = Resources.Load<AudioClip>("Audio/SFX/SFX_Glass_Pour_Whisky");
            sfxGlassClink    = Resources.Load<AudioClip>("Audio/SFX/SFX_Glass_Clink_Toast");
            sfxFabricSeat    = Resources.Load<AudioClip>("Audio/SFX/SFX_Fabric_Seat_Rustle");
            sfxFootstep      = Resources.Load<AudioClip>("Audio/SFX/SFX_Footstep_Carpet");
            sfxLeatherCreak  = Resources.Load<AudioClip>("Audio/SFX/SFX_Booth_Leather_Creak");
            sfxHandSignalPrompt  = Resources.Load<AudioClip>("Audio/SFX/SFX_HandSignal_Prompt");
            sfxHandSignalSuccess = Resources.Load<AudioClip>("Audio/SFX/SFX_HandSignal_Success");
            sfxChampagnePop      = Resources.Load<AudioClip>("Audio/SFX/SFX_Champagne_Pop");
            sfxMakeoverEquip     = Resources.Load<AudioClip>("Audio/SFX/SFX_Makeover_Equip");
            sfxHpRecoverRest     = Resources.Load<AudioClip>("Audio/SFX/SFX_HP_Recover_Rest");

            if (ambRoomTone != null)
            {
                var ambObj = new GameObject("ClubAmbienceLoop");
                ambObj.transform.SetParent(transform, false);
                ambienceSource = ambObj.AddComponent<AudioSource>();
                ambienceSource.clip = ambRoomTone;
                ambienceSource.loop = true;
                ambienceSource.volume = 0.22f;
                ambienceSource.Play();
            }
        }

        private void Start()
        {
            if (gameManager == null) return;
            gameManager.OnRevenueChanged += _ => { Play(sfxCashRegister, 0.78f); CabaretHaptics.MediumImpact(); };

            foreach (var t in gameManager.tables)
            {
                if (t == null) continue;
                t.OnTableNeedsAttentionChanged += tbl =>
                {
                    if (tbl.currentState == TableState.WaitingForHostess)
                    {
                        Play(sfxDoor, 0.45f);
                        Play(sfxGuestArrive, 0.65f);
                    }
                    else if (tbl.currentState == TableState.NeedsAttention)
                    {
                        if (tbl.isRowdyEvent)
                            PlayTroubleAlert(0.32f, minCooldown: 1.5f);
                        else
                            Play(sfxHandSignalPrompt != null ? sfxHandSignalPrompt : sfxGuestArrive, 0.56f);
                    }
                    else if (tbl.currentState == TableState.ActiveService && tbl.assignedHostess != null)
                    {
                        Play(sfxAssignConfirm, 0.70f);
                        Play(sfxFabricSeat, 0.42f);
                        Play(tbl.currentMatchScore >= 62f ? sfxMatchPos : sfxMatchNeg, 0.45f);
                    }
                };
                t.OnHandSignalCorrect += _ =>
                {
                    Play(sfxHandSignalSuccess != null ? sfxHandSignalSuccess : sfxMatchPos, 0.80f);
                    Play(sfxGlassPour, 0.48f);
                    CabaretHaptics.LightTap();
                };
            }
        }

        private void Update()
        {
            if (gameManager == null) return;

            if (gameManager.isFeverActive && !wasFever)
            {
                Play(sfxChampagnePop, 0.80f);
                Play(sfxFeverBurst, 0.90f);
                Play(sfxShowtimeAnnouncer, 1.00f);
                CabaretHaptics.FeverBurst();
            }
            wasFever = gameManager.isFeverActive;

            if (gameManager.feverGauge >= lastFeverVal + 10f && !gameManager.isFeverActive)
            {
                Play(sfxFeverTick, 0.50f);
                lastFeverVal = gameManager.feverGauge;
            }
            else if (gameManager.feverGauge < lastFeverVal)
            {
                lastFeverVal = gameManager.feverGauge;
            }

            // Subtle periodic distant glassware & crystal toast foley during shifts
            if (gameManager.isShiftRunning)
            {
                glassAmbienceTimer -= Time.deltaTime;
                if (glassAmbienceTimer <= 0f)
                {
                    glassAmbienceTimer = Random.Range(7.5f, 15.0f);
                    Play(Random.value > 0.5f ? ambGlassware : sfxGlassClink, Random.Range(0.22f, 0.36f));
                }

                // Final 15-second subtle timer warning pulse
                float rem = gameManager.shiftTimeRemaining;
                if (rem > 0f && rem <= 15f)
                {
                    float sec = Mathf.Floor(rem);
                    if (sec < lastTimerWarnSec)
                    {
                        lastTimerWarnSec = sec;
                        if (sec <= 10f || sec == 15f)
                            Play(sfxTimerWarn, 0.55f);
                    }
                }
                else
                {
                    lastTimerWarnSec = 99f;
                }
            }
        }

        public void PlayUiClick()       => Play(sfxUiClick, 0.55f);
        public void PlayUiConfirm()     => Play(sfxUiConfirm, 0.72f);
        public void PlayUiTransition()  => Play(sfxUiTransition, 0.50f);
        public void PlayFootstep()      => Play(sfxFootstep, 0.28f);
        public void PlayGlassClink()    => Play(sfxGlassClink, 0.72f);
        public void PlaySeatSettle()    { Play(sfxFabricSeat, 0.36f); Play(sfxLeatherCreak, 0.30f); }
        public void PlayMakeoverEquip() => Play(sfxMakeoverEquip != null ? sfxMakeoverEquip : sfxUiConfirm, 0.65f);
        public void PlayChampagnePop()  => Play(sfxChampagnePop != null ? sfxChampagnePop : sfxGlassClink, 0.82f);
        public void PlayHpRecoverRest() => Play(sfxHpRecoverRest, 0.60f);
        public void PlayTroubleZoomCue() => PlayTroubleAlert(0.28f, minCooldown: 0.45f);

        private void PlayTroubleAlert(float vol, float minCooldown)
        {
            if (Time.unscaledTime - lastTroubleSfxTime < minCooldown) return;
            lastTroubleSfxTime = Time.unscaledTime;
            Play(sfxTroubleSoft != null ? sfxTroubleSoft : sfxUiTransition, vol);
        }

        private void Play(AudioClip clip, float vol)
        {
            if (clip != null && sfx != null)
                sfx.PlayOneShot(clip, vol);
        }
    }
}
