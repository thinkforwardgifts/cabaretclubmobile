using System.Collections.Generic;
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
        private AudioSource glassAmbienceSource;
        private AudioSource[] variedSources;
        private int variedVoiceIndex = 0;

        private AudioClip ambRoomTone, ambGlassware, sfxDoor;
        private AudioClip sfxGuestArrive, sfxAssignConfirm, sfxMatchPos, sfxMatchNeg;
        private AudioClip sfxCashRegister, sfxCashTick, sfxFeverBurst, sfxShowtimeAnnouncer, sfxFeverTick, sfxTimerWarn, sfxTroubleSoft;
        private AudioClip sfxUiClick, sfxUiConfirm, sfxUiTransition;
        private AudioClip sfxGlassPour, sfxGlassClink, sfxFabricSeat, sfxFootstep, sfxLeatherCreak;
        private AudioClip sfxHandSignalPrompt, sfxHandSignalSuccess, sfxChampagnePop, sfxMakeoverEquip, sfxHpRecoverRest;
        private AudioClip sfxLighterSparkFlick, sfxTableSlamHeavy, sfxHostessLevelUpFanfare, sfxDressingRoomFabricSwap, sfxBarStockBottleClink;

        private bool wasFever = false;
        private float lastFeverVal = 0f;
        private float glassAmbienceTimer = 7f;
        private float lastTimerWarnSec = 99f;
        private float lastTroubleSfxTime = -10f;
        private readonly Dictionary<AudioClip, float> _lastClipPlayTime = new Dictionary<AudioClip, float>();
        private Club3DCameraController cachedCamCtrl;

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
            sfxCashTick      = Resources.Load<AudioClip>("Audio/SFX/SFX_Cash_Tick");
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
            sfxLighterSparkFlick     = Resources.Load<AudioClip>("Audio/SFX/SFX_Lighter_Spark_Flick");
            sfxTableSlamHeavy        = Resources.Load<AudioClip>("Audio/SFX/SFX_Table_Slam_Heavy");
            sfxHostessLevelUpFanfare = Resources.Load<AudioClip>("Audio/SFX/SFX_Hostess_LevelUp_Fanfare");
            sfxDressingRoomFabricSwap = Resources.Load<AudioClip>("Audio/SFX/SFX_DressingRoom_FabricSwap");
            sfxBarStockBottleClink   = Resources.Load<AudioClip>("Audio/SFX/SFX_BarStock_BottleClink");

            variedSources = new AudioSource[4];
            for (int i = 0; i < variedSources.Length; i++)
            {
                var voiceObj = new GameObject($"VariedSfxVoice_{i}");
                voiceObj.transform.SetParent(transform, false);
                var src = voiceObj.AddComponent<AudioSource>();
                src.playOnAwake = false;
                variedSources[i] = src;
            }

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

            if (ambGlassware != null)
            {
                var glassAmbObj = new GameObject("ClubGlasswareAmbienceLoop");
                glassAmbObj.transform.SetParent(transform, false);
                glassAmbienceSource = glassAmbObj.AddComponent<AudioSource>();
                glassAmbienceSource.clip = ambGlassware;
                glassAmbienceSource.loop = true;
                glassAmbienceSource.volume = 0.16f;
                glassAmbienceSource.Play();
            }
        }

        private void Start()
        {
            if (gameManager == null) return;
            gameManager.OnRevenueChanged += _ =>
            {
                PlayVaried(sfxCashTick, 0.45f);
                PlayVaried(sfxCashRegister, 0.72f, 0.97f, 1.03f, 0.12f);
                CabaretHaptics.MediumImpact();
            };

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
            UpdateSpatialAmbience();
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
                    PlayVaried(sfxGlassClink, Random.Range(0.20f, 0.34f));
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

        public void PlayUiClick()       => PlayVaried(sfxUiClick, 0.55f);
        public void PlayUiConfirm()     => Play(sfxUiConfirm, 0.72f);
        public void PlayUiTransition()  => Play(sfxUiTransition, 0.50f);
        public void PlayFootstep()      => PlayVaried(sfxFootstep, 0.28f);
        public void PlayGlassClink()    => PlayVaried(sfxGlassClink, 0.72f);
        public void PlayCashTick()      => PlayVaried(sfxCashTick, 0.45f);
        public void PlaySeatSettle()    { Play(sfxFabricSeat, 0.36f); Play(sfxLeatherCreak, 0.30f); }
        public void PlayMakeoverEquip() => Play(sfxMakeoverEquip != null ? sfxMakeoverEquip : sfxUiConfirm, 0.65f);
        public void PlayChampagnePop()  => Play(sfxChampagnePop != null ? sfxChampagnePop : sfxGlassClink, 0.82f);
        public void PlayHpRecoverRest() => Play(sfxHpRecoverRest, 0.60f);
        public void PlayTroubleZoomCue() => PlayTroubleAlert(0.28f, minCooldown: 0.45f);

        public void PlayLighterSparkFlick()    => PlayVaried(sfxLighterSparkFlick, 0.62f, 0.96f, 1.05f, 0.45f);
        public void PlayTableSlamHeavy()       => PlayVaried(sfxTableSlamHeavy, 0.76f, 0.95f, 1.05f, 0.45f);
        public void PlayHostessLevelUpFanfare() => PlayVaried(sfxHostessLevelUpFanfare, 0.80f, 0.99f, 1.02f, 0.60f);
        public void PlayDressingRoomFabricSwap() => PlayVaried(sfxDressingRoomFabricSwap != null ? sfxDressingRoomFabricSwap : sfxMakeoverEquip, 0.68f, 0.95f, 1.05f, 0.08f);
        public void PlayBarStockBottleClink()  => PlayVaried(sfxBarStockBottleClink != null ? sfxBarStockBottleClink : sfxGlassClink, 0.68f, 0.94f, 1.06f, 0.10f);

        private void UpdateSpatialAmbience()
        {
            if (ambienceSource == null && glassAmbienceSource == null) return;
            if (cachedCamCtrl == null)
                cachedCamCtrl = FindFirstObjectByType<Club3DCameraController>();

            float zoomT = 0.72f;
            if (cachedCamCtrl != null)
            {
                if (cachedCamCtrl.IsZoomedIntoBooth)
                    zoomT = 0f;
                else
                    zoomT = Mathf.InverseLerp(cachedCamCtrl.minZoomOffset, cachedCamCtrl.maxZoomOffset, cachedCamCtrl.zoomOffset);
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float blend = 1f - Mathf.Exp(-5f * dt);
            if (ambienceSource != null)
                ambienceSource.volume = Mathf.Lerp(ambienceSource.volume, Mathf.Lerp(0.14f, 0.24f, zoomT), blend);
            if (glassAmbienceSource != null)
                glassAmbienceSource.volume = Mathf.Lerp(glassAmbienceSource.volume, Mathf.Lerp(0.05f, 0.26f, zoomT), blend);
        }

        public void PlayVaried(AudioClip clip, float vol, float pitchMin = 0.94f, float pitchMax = 1.06f, float minCooldown = 0.06f)
        {
            if (clip == null) return;
            float now = Time.unscaledTime;
            if (_lastClipPlayTime.TryGetValue(clip, out float lastTime) && (now - lastTime) < minCooldown)
                return;
            _lastClipPlayTime[clip] = now;

            if (variedSources != null && variedSources.Length > 0)
            {
                var voice = variedSources[variedVoiceIndex];
                variedVoiceIndex = (variedVoiceIndex + 1) % variedSources.Length;
                if (voice != null)
                {
                    voice.pitch = Random.Range(pitchMin, pitchMax);
                    voice.PlayOneShot(clip, vol);
                    return;
                }
            }
            Play(clip, vol);
        }

        private void PlayTroubleAlert(float vol, float minCooldown)
        {
            if (Time.unscaledTime - lastTroubleSfxTime < minCooldown) return;
            lastTroubleSfxTime = Time.unscaledTime;
            Play(sfxTroubleSoft != null ? sfxTroubleSoft : sfxUiTransition, vol);
        }

        public void PlayDrinkPickup()
        {
            PlayVaried(sfxBarStockBottleClink != null ? sfxBarStockBottleClink : sfxGlassClink, 0.70f, 0.96f, 1.06f, 0.04f);
        }

        public void PlayDrinkServedPerfect(int streak, string itemId)
        {
            float pitchBoost = Mathf.Clamp(1.0f + (streak - 1) * 0.04f, 1.0f, 1.18f);
            bool bubbly = itemId == "champagne" || itemId == "wine";
            AudioClip primary = bubbly && sfxChampagnePop != null ? sfxChampagnePop : sfxGlassPour;
            PlayVaried(primary != null ? primary : sfxHandSignalSuccess, 0.85f, pitchBoost - 0.02f, pitchBoost + 0.02f, 0.04f);
            if (sfxGlassClink != null)
                PlayVaried(sfxGlassClink, 0.65f, pitchBoost, pitchBoost + 0.04f, 0.04f);
        }

        public void PlayDrinkServedWrong()
        {
            PlayVaried(sfxMatchNeg != null ? sfxMatchNeg : sfxTroubleSoft, 0.80f, 0.94f, 1.02f, 0.06f);
        }

        private void Play(AudioClip clip, float vol)
        {
            if (clip != null && sfx != null)
                sfx.PlayOneShot(clip, vol);
        }
    }
}
