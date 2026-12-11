using System;
using System.Collections.Generic;
using UnityEngine;
using CabaretClub.Floor;
using CabaretClub.Monetization;

namespace CabaretClub.Core
{
    /// <summary>
    /// Orchestrates the 3-minute cabaret shift: customer spawning, table updates,
    /// Fever Time gauge, payouts, and Paid/Free table activation.
    /// </summary>
    public class ClubGameManager : MonoBehaviour
    {
        [Header("Configuration")]
        public ClubTierConfig tierConfig;
        public float shiftDurationSeconds = 180f;
        public float customerSpawnInterval = 7f;

        [Header("Scene References")]
        public FloorScrollController floorScrollController;
        public ClubProgressionManager progression;
        public List<TableController> tables = new List<TableController>();

        public enum ShiftExpenseCategory { GuestGift, GirlGift, StaffCost, ClubRent, FoodBevCost }

        [Serializable]
        public class ShiftHostessResult
        {
            public string hostessId;
            public string displayName;
            public int sales;
            public bool worked;
            public int prevLevel;
            public int newLevel;
            public int xpBefore;
            public int xpNeededBefore;
            public int xpAfter;
            public int xpNeeded;
            public int talkBefore, talkAfter;
            public int partyBefore, partyAfter;
            public int loveBefore, loveAfter;
            public int skillBefore, skillAfter;
            public float maxHpBefore, maxHpAfter;
        }

        [Header("Runtime State")]
        public bool isShiftRunning = false;
        public bool isLastOrderMode = false;
        public bool isClosingShift = false;
        public float shiftTimeRemaining = 0f;
        public int totalShiftRevenue = 0;
        public float feverGauge = 0f; // 0..300 (Lv.1 / Lv.2 / Lv.3)
        public bool isFeverActive = false;
        [HideInInspector] public bool isFeverCutInActive = false;
        private float feverCutInTimer = 0f;
        private const float FeverCutInDuration = 1.25f;
        public float feverTimeRemaining = 0f;
        public float activeFeverMult = 1.5f;
        public int activeFeverLevel = 0;
        [NonSerialized] public RivalLeagueData activeRival;
        [NonSerialized] public int lastShiftGuestsServed = 0;
        [NonSerialized] public int lastShiftCoverCharges = 0;
        [NonSerialized] public int lastShiftFoodDrinkSales = 0;
        [NonSerialized] public int lastShiftGrossRevenue = 0;
        [NonSerialized] public int lastShiftCastWages = 0;
        [NonSerialized] public int lastShiftGirlGifts = 0;
        [NonSerialized] public int lastShiftGuestGifts = 0;
        [NonSerialized] public int lastShiftRentCost = 0;
        [NonSerialized] public int lastShiftFoodBevCost = 0;
        [NonSerialized] public int lastShiftNetProfit = 0;
        [NonSerialized] public int lastShiftFansBefore = 0;
        [NonSerialized] public int lastShiftFansAfter = 0;
        [NonSerialized] public bool lastShiftHadRival = false;
        [NonSerialized] public bool lastShiftWasTutorial = false;
        [NonSerialized] public bool isTutorialShift = false;
        [NonSerialized] public bool isTutorialPaused = false;
        [NonSerialized] public bool tutorialSuppressAutoEvents = false;
        [NonSerialized] public bool lastShiftRivalWon = false;
        [NonSerialized] public string lastShiftRivalClubName = "";
        [NonSerialized] public int lastShiftRivalTargetRevenue = 0;
        [NonSerialized] public int lastShiftRivalWinBonus = 0;
        [NonSerialized] public List<ShiftHostessResult> lastShiftHostessResults = new List<ShiftHostessResult>();

        [Header("Boss Battle Live AI")]
        [NonSerialized] public int rivalLiveRevenue = 0;
        [NonSerialized] public float rivalAttackGauge = 0f; // 0..100%
        [NonSerialized] public int rivalAttackTier = 1; // 1->2, 2->4, 3->6 guests kicked
        [NonSerialized] public string rivalAttackBannerText = "";
        [NonSerialized] public float rivalAttackBannerTimer = 0f;
        private float rivalRevAccum = 0f;
        public int NextBossKickCount => rivalAttackTier == 1 ? 2 : rivalAttackTier == 2 ? 4 : 6;

        private int shiftGuestsServed = 0;
        private int shiftCoverCharges = 0;
        private int shiftFoodDrinkSales = 0;
        private int shiftGirlGifts = 0;
        private int shiftGuestGifts = 0;
        private int shiftFoodBevCost = 0;
        private int shiftFansStart = 0;
        private bool suppressNextPayoutLedgerAdd = false;
        private float sabotageTimer = 55f;
        private float rowdyFloorCooldown = 40f;
        private int shiftTroubleCount = 0;
        private int maxTroublesPerShift = 2;
        private readonly Dictionary<string, float> hostessWorkSeconds = new Dictionary<string, float>();

        public float GetEconomyScale()
        {
            var reg = activeRival ?? progression?.GetSelectedDistrictLeague();
            int regIdx = (progression != null && reg != null) ? progression.leagues.IndexOf(reg) : 0;
            regIdx = Mathf.Max(0, regIdx);
            return 0.064f + regIdx * 0.036f;
        }

        public void RecordHostessWorkTime(string hostessId, float seconds)
        {
            if (string.IsNullOrEmpty(hostessId) || seconds <= 0f) return;
            hostessWorkSeconds.TryGetValue(hostessId, out float cur);
            hostessWorkSeconds[hostessId] = cur + seconds;
        }

        public void AddCheckoutFans(int fans)
        {
            if (fans <= 0 || progression == null) return;
            progression.totalFans += fans;
            var reg = IsValidRival(activeRival) ? activeRival : progression.GetSelectedDistrictLeague();
            if (reg != null) reg.regionFans += fans;
        }
        private float closingSequenceTimer = 0f;

        /// <summary>True only for genuine Boss/Rival League encounters (ignores Unity-serialized empty RivalLeagueData instances).</summary>
        public static bool IsValidRival(RivalLeagueData rival)
        {
            return rival != null
                && (!string.IsNullOrEmpty(rival.id) || !string.IsNullOrEmpty(rival.clubName))
                && rival.targetRevenue > 0;
        }

        // Per-hostess shift tracking for between-shift fatigue rotation & Classic Cabaret sales milestones!
        private readonly HashSet<string> hostessesWorkedThisShift = new HashSet<string>();
        private readonly HashSet<string> promptedRestockIdsThisShift = new HashSet<string>();
        private readonly Dictionary<string, int> hostessShiftSales = new Dictionary<string, int>();
        private readonly Dictionary<string, int> hostessLastMilestone = new Dictionary<string, int>();
        private int clubLastMilestone = 0;

        public event Action<string> OnClubLogMessage;
        public event Action<HostessData, string> OnHostessOneLiner;

        // Active mid-game hook state for the running shift
        [NonSerialized] public RivalBossGimmickDef activeRivalGimmick;
        [NonSerialized] public int activeRivalPhaseIndex = 0;
        [NonSerialized] public bool goldenCriticSpawnedThisShift = false;
        [NonSerialized] public bool goldenCriticPlannedThisShift = false;
        [NonSerialized] public string lastShiftGoldenCriticHeadline = "";
        private float lastOneLinerTime = -20f;
        private AudioSource hookVoiceSource;

        [NonSerialized] public int handSignalStreak = 0;

        public int GetActiveRegionIndex()
        {
            var reg = IsValidRival(activeRival) ? activeRival : progression?.GetSelectedDistrictLeague();
            return (progression != null && reg != null && progression.leagues != null)
                ? Mathf.Max(0, progression.leagues.IndexOf(reg))
                : 0;
        }

        public void ResetHandSignalStreak()
        {
            if (handSignalStreak >= 3)
                OnClubLogMessage?.Invoke("<color=#FF8899>Service Streak broken!</color>");
            handSignalStreak = 0;
        }

        public void TriggerHostessOneLiner(HostessData h, string line, bool playVoice = true)
        {
            if (h == null || string.IsNullOrEmpty(line)) return;
            if (Time.unscaledTime - lastOneLinerTime < 6.5f) return;
            lastOneLinerTime = Time.unscaledTime;
            OnHostessOneLiner?.Invoke(h, line);
            if (playVoice)
            {
                var vm = ClubSceneServices.Get<CabaretClub.Audio.HostessVoiceManager>(true);
                vm?.PlayGreeting(h.id);
            }
        }

        public void PlayHookVoiceClip(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return;
            var clip = Resources.Load<AudioClip>(resourcePath);
            if (clip == null) return;
            if (hookVoiceSource == null)
            {
                hookVoiceSource = gameObject.AddComponent<AudioSource>();
                hookVoiceSource.playOnAwake = false;
                hookVoiceSource.spatialBlend = 0f;
            }
            hookVoiceSource.PlayOneShot(clip, 0.95f);
        }

        public void LogClubEvent(string msg)
        {
            if (!string.IsNullOrEmpty(msg))
                OnClubLogMessage?.Invoke(msg);
        }

        public const int MaxStandbyLineup = 8;
        public static bool AllRecruitsUnlockedForTesting = false;
        public List<HostessData> roster = new List<HostessData>();
        public List<string> activeLineupIds = new List<string>();
        private float spawnTimer = 0f;

        public event Action<int> OnRevenueChanged;
        public event Action<float> OnShiftEnded;

        private void Awake()
        {
            ClubSceneServices.Register(this);
            Time.timeScale = 1f;
            // Enforce landscape orientation on mobile devices
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;

            if (tierConfig != null)
                tierConfig.LoadSavedTier();

            if (!IsValidRival(activeRival))
                activeRival = null;

            LoadRosterFromJson();
        }

        private void OnDestroy()
        {
            ClubSceneServices.Unregister(this);
        }

        private Club3DCameraController cachedCamCtrl;

        private void Start()
        {
            SyncRecruitedHostessesFromProgression();
            cachedCamCtrl = ClubSceneServices.Get<Club3DCameraController>();
            ConfigureActiveTables();

            if (floorScrollController != null)
                floorScrollController.RegisterTables(tables);
        }

        public int GetActiveTableCountForRegion()
        {
            if (activeLineupIds.Count == 0 && roster.Count > 0)
                LoadActiveLineupFromPrefs();
            int lineupCount = activeLineupIds.Count > 0 ? activeLineupIds.Count : roster.Count;
            if (lineupCount >= 7 || (progression != null && progression.IsDistrictUnlocked(6)))
                return 8;
            return 6;
        }

        public void ConfigureActiveTables()
        {
            var env = GameObject.Find("ClubInterior_StudioGLB");
            if (env != null)
            {
                foreach (var tr in env.GetComponentsInChildren<Transform>(true))
                {
                    if (tr == null) continue;
                    string n = tr.name;
                    if (n.StartsWith("ServiceCredenza") || n.StartsWith("Credenza")
                        || n.StartsWith("ForeChampStandR") || n.StartsWith("PlanterForeL") || n.StartsWith("ForeStanchionR"))
                        tr.gameObject.SetActive(false);
                }
            }
            var leftWall = GameObject.Find("LeftWall");
            if (leftWall != null && leftWall.transform.position.x > -12f)
                leftWall.transform.position = new Vector3(-19.5f, leftWall.transform.position.y, leftWall.transform.position.z);
            int maxTables = GetActiveTableCountForRegion();
            ClubDecorManager.EnsureBlenderRoomForTier(progression);
            var blenderRoom = GameObject.Find("ClubRoom_BlenderV2");
            bool hasBlenderRoom = blenderRoom != null;
            string[] targetNames = maxTables == 6
                ? new[] { "CurvedBooth_1_TableTop", "Booth_1_TableTop", "Booth_2_TableTop", "CurvedBooth_2_TableTop", "Booth_3_TableTop", "Booth_4_TableTop" }
                : new[] { "CurvedBooth_1_TableTop", "BoothRow_Front_TableTop_0", "BoothRow_Front_TableTop_1", "BoothRow_Front_TableTop_2", "CurvedBooth_2_TableTop", "BoothRow_Back_TableTop_0", "BoothRow_Back_TableTop_1", "BoothRow_Back_TableTop_2" };
            var tableTopRenderers = new Dictionary<string, Renderer>();
            if (hasBlenderRoom)
            {
                foreach (var br in blenderRoom.GetComponentsInChildren<Renderer>(true))
                {
                    if (br != null && br.gameObject.name.Contains("TableTop") && !tableTopRenderers.ContainsKey(br.gameObject.name))
                        tableTopRenderers[br.gameObject.name] = br;
                }
            }
            for (int i = 0; i < tables.Count; i++)
            {
                if (tables[i] == null) continue;
                bool shouldEnable = i < maxTables;
                tables[i].gameObject.SetActive(shouldEnable);
                if (shouldEnable && hasBlenderRoom)
                {
                    if (i < targetNames.Length && tableTopRenderers.TryGetValue(targetNames[i], out var ttRend))
                    {
                        var b = ttRend.bounds;
                        tables[i].transform.position = new Vector3(b.center.x, Mathf.Max(0f, b.min.y - 0.65f), b.center.z);
                    }
                    foreach (var r in tables[i].GetComponentsInChildren<Renderer>(true))
                    {
                        if (r == null) continue;
                        string rn = r.transform.root != tables[i].transform ? r.gameObject.name : r.gameObject.name;
                        bool isCharacter = false;
                        for (Transform p = r.transform; p != null && p != tables[i].transform; p = p.parent)
                        {
                            if (p.name.StartsWith("Customer3D_") || p.name.StartsWith("Hostess3D_"))
                            {
                                isCharacter = true;
                                break;
                            }
                        }
                        if (!isCharacter)
                            r.enabled = false;
                    }
                }
                tables[i].OnTablePayout -= HandleTablePayout;
                tables[i].OnHandSignalCorrect -= HandleHandSignalCorrect;
                tables[i].OnHandSignalMissed -= HandleHandSignalMissed;
                tables[i].OnHostessSwapped -= HandleHostessSwapped;
                tables[i].OnRowdyEventStarted -= HandleRowdyEventStarted;
                tables[i].OnRowdyEventResolved -= HandleRowdyEventResolved;
                tables[i].OnGuestWalkedOutUnhappy -= HandleGuestWalkedOutUnhappy;
                if (shouldEnable)
                {
                    tables[i].OnTablePayout += HandleTablePayout;
                    tables[i].OnHandSignalCorrect += HandleHandSignalCorrect;
                    tables[i].OnHandSignalMissed += HandleHandSignalMissed;
                    tables[i].OnHostessSwapped += HandleHostessSwapped;
                    tables[i].OnRowdyEventStarted += HandleRowdyEventStarted;
                    tables[i].OnRowdyEventResolved += HandleRowdyEventResolved;
                    tables[i].OnGuestWalkedOutUnhappy += HandleGuestWalkedOutUnhappy;
                }
            }
        }

        public void StartShift()
        {
            if (!IsValidRival(activeRival))
                activeRival = null;

            ConfigureActiveTables();
            CabaretClub.Floor.ClubDecorManager.ApplyDecor(progression);
            promptedRestockIdsThisShift.Clear();
            isTutorialShift = !PlayerPrefs.HasKey("CabaretClub_TutorialDone")
                              && (progression == null || progression.shiftsCompleted == 0)
                              && activeRival == null;
            isTutorialPaused = false;
            tutorialSuppressAutoEvents = isTutorialShift;
            isShiftRunning = true;
            isLastOrderMode = false;
            isClosingShift = false;
            closingSequenceTimer = 0f;
            shiftTimeRemaining = shiftDurationSeconds;
            totalShiftRevenue = 0;
            feverGauge = 0f;
            isFeverActive = false;
            feverTimeRemaining = 0f;
            activeFeverLevel = 0;
            rivalLiveRevenue = 0;
            rivalRevAccum = 0f;
            rivalAttackGauge = 0f;
            rivalAttackTier = 1;
            rivalAttackBannerText = "";
            rivalAttackBannerTimer = 0f;
            shiftTroubleCount = 0;
            handSignalStreak = 0;
            drinkServeStreak = 0;
            globalDrinkSpawnCooldown = 3.5f;
            var troubleReg = activeRival ?? progression?.GetSelectedDistrictLeague();
            int troubleRegIdx = (progression != null && troubleReg != null) ? progression.leagues.IndexOf(troubleReg) : 0;
            // Rowdy customers do not appear in Level 1 or Level 2 (regIdx < 2) on regular shifts
            maxTroublesPerShift = IsValidRival(activeRival)
                ? 3
                : (troubleRegIdx < 2 ? 0 : ((progression != null && progression.shiftsCompleted < 2) ? 1 : 2));
            rowdyFloorCooldown = 40f; // Opening grace period so Trouble paces naturally across the shift rather than hitting early
            sabotageTimer = 55f;
            spawnTimer = 1.5f; // Spawn first guest quickly
            hostessesWorkedThisShift.Clear();
            hostessShiftSales.Clear();
            hostessLastMilestone.Clear();
            lastShiftHostessResults.Clear();
            clubLastMilestone = 0;
            shiftGuestsServed = 0;
            shiftCoverCharges = 0;
            shiftFoodDrinkSales = 0;
            shiftGirlGifts = 0;
            shiftGuestGifts = 0;
            shiftFoodBevCost = 0;
            shiftFansStart = progression != null ? progression.totalFans : 100;
            suppressNextPayoutLedgerAdd = false;
            hostessWorkSeconds.Clear();

            // No between-shift overnight HP recovery: keep each hostess's actual persisted HP (clamped 0..maxStamina).
            for (int i = 0; i < roster.Count; i++)
            {
                var h = roster[i];
                if (h == null) continue;
                h.currentStamina = Mathf.Clamp(h.currentStamina, 0f, h.maxStamina);
            }

            foreach (var table in tables)
                if (table != null) table.ClearTable();

            // Staggered opening arrival: first guest enters right as the doors open, second guest follows ~4.8-6.0s later
            // (never dumping multiple guests through the doorway on the same frame!)
            if (!isTutorialShift)
            {
                TrySpawnCustomer();
                spawnTimer = UnityEngine.Random.Range(4.8f, 6.2f);
            }
            else
            {
                spawnTimer = 999f;
            }

            var shiftLeague = activeRival ?? progression?.GetSelectedDistrictLeague();
            ClubProgressionManager.GetLeagueVibePriorities(shiftLeague, out var lTrait1, out var lTrait2, out var lSvc1, out var lSvc2);
            string leagueLabel = shiftLeague != null ? shiftLeague.leagueTitle : "Standard District";
            OnClubLogMessage?.Invoke($"<color=#F2CE6B>Tonight's Trend ({leagueLabel}): {lTrait1.GetDisplayName()} & {lTrait2.GetDisplayName()} vibes / {lSvc1.GetDisplayName()} & {lSvc2.GetDisplayName()} service in demand!</color>");

            // Phase 2: Rival Boss Gimmick + Voiced Pre-Shift Taunt
            activeRivalGimmick = IsValidRival(activeRival) ? MidGameHooksCatalog.GetRivalGimmick(activeRival.id) : null;
            activeRivalPhaseIndex = 0;
            if (activeRivalGimmick != null)
            {
                rivalAttackBannerText = $"★ BOSS GIMMICK: {activeRivalGimmick.gimmickName} — {activeRivalGimmick.shortDesc}";
                rivalAttackBannerTimer = 6.5f;
                OnClubLogMessage?.Invoke($"<color=#FF7799><b>{activeRival.bossName} ({activeRival.clubName}):</b> \"{activeRivalGimmick.tauntLine}\"</color>");
                OnClubLogMessage?.Invoke($"<color=#FFD766><b>BOSS GIMMICK — {activeRivalGimmick.gimmickName}:</b> {activeRivalGimmick.shortDesc}</color>");
                PlayHookVoiceClip(activeRivalGimmick.voiceResourcePath);
                CabaretClub.UI.MidGameHooksOverlayUI.Instance?.ShowRivalShowdownSplash(activeRival, activeRivalGimmick);
            }

            // Phase 3B: Announce active Office Rumor Event bonus for this shift
            if (!string.IsNullOrEmpty(MidGameHooksCatalog.ActiveOfficeEventLabel))
                OnClubLogMessage?.Invoke($"<color=#7CEEFF><b>OFFICE EVENT ACTIVE:</b> {MidGameHooksCatalog.ActiveOfficeEventLabel}</color>");

            // Phase 3A: Plan Shift 15+ Gold-Jacket Mystery VIP ("The Golden Critic")
            goldenCriticSpawnedThisShift = false;
            lastShiftGoldenCriticHeadline = "";
            int shiftsDone = progression != null ? progression.shiftsCompleted : 0;
            bool eligibleCritic = !IsValidRival(activeRival) && (MidGameHooksCatalog.ForceGoldenCriticNextShift || (shiftsDone >= 15 && !MidGameHooksCatalog.GoldenCriticAppearedLastShift && UnityEngine.Random.value < 0.35f));
            goldenCriticPlannedThisShift = eligibleCritic;
            if (MidGameHooksCatalog.ForceGoldenCriticNextShift)
                MidGameHooksCatalog.ForceGoldenCriticNextShift = false;

            OnRevenueChanged?.Invoke(totalShiftRevenue);

            // Reset any residual Fever/cut-in flags on shift start & pre-warm lineup hostess GLBs
            isFeverCutInActive = false;
            feverCutInTimer = 0f;
            isFeverActive = false;
            var lineup = GetActiveStandbyRoster();
            for (int ti = 0; ti < tables.Count; ti++)
            {
                var tbl = tables[ti];
                if (tbl != null && tbl.gameObject.activeInHierarchy)
                {
                    var vis = tbl.GetComponent<CabaretClub.Floor.Booth3DVisuals>();
                    if (vis != null) { vis.PrewarmShiftModels(lineup); break; }
                }
            }
        }

        /// <summary>
        /// Computes staggered guest arrival interval scaled by total Fan count (with natural ±16% cadence jitter):
        /// - 0..149 Fans (Starter Club):   ~12.5s - 14.0s (calm onboarding pace)
        /// - 150..399 Fans (Growing Club): ~9.8s - 12.5s
        /// - 400..999 Fans (Popular Spot): ~7.2s - 9.8s
        /// - 1000..2500+ Fans (Hit Club):  ~5.2s - 7.2s
        /// </summary>
        /// <summary>
        /// Customer arrival cadence driven by the active Tokyo region, regional rank progress, and Street Partner awareness.
        /// </summary>
        public float GetFanScaledSpawnInterval()
        {
            var reg = activeRival ?? progression?.GetSelectedDistrictLeague();
            int aware = (progression != null && reg != null) ? progression.GetRegionAwarenessPct(reg.id) : 0;
            ClubProgressionManager.GetRegionCustomerPacing(reg, aware, out float regMin, out float regMax, out _);

            float regProgress = (reg != null && reg.bossUnlockFans > 0)
                ? Mathf.Clamp01(reg.regionFans / (float)reg.bossUnlockFans)
                : 0f;
            float fanOverflowBonus = (reg != null && reg.bossUnlockFans > 0 && reg.regionFans > reg.bossUnlockFans)
                ? Mathf.Clamp01((reg.regionFans - reg.bossUnlockFans) / (float)reg.bossUnlockFans) * 0.15f
                : 0f;
            float baseTarget = Mathf.Lerp(regMax, regMin, regProgress) * (1f - fanOverflowBonus);
            float jittered = baseTarget * UnityEngine.Random.Range(0.92f, 1.08f);
            if (activeRivalGimmick != null)
                jittered *= activeRivalGimmick.spawnIntervalMult;
            return Mathf.Clamp(jittered, 1.8f, regMax);
        }

        private void Update()
        {
            if (!isShiftRunning)
                return;

            if (cachedCamCtrl == null) cachedCamCtrl = ClubSceneServices.Get<Club3DCameraController>();

            // Hard closing beat after timer hits 0:00 — Fever & spend are frozen while everyone bows and leaves
            if (isClosingShift)
            {
                if (cachedCamCtrl != null && cachedCamCtrl.IsZoomedIntoBooth)
                    cachedCamCtrl.ClearBoothZoom();

                closingSequenceTimer -= Time.deltaTime;
                if (closingSequenceTimer <= 0f)
                {
                    isClosingShift = false;
                    foreach (var table in tables)
                        if (table != null) table.ClearTable();
                    EndShift();
                }
                return;
            }

            // Authentic Classic Cabaret Booth-Zoom Clock Rule:
            // Keep Time.timeScale = 1f so 3D VRoid animations, VRM facial expressions, VFX & tabletop physics run live,
            // while freezing the 3-minute shift clock & background table timers whenever zoomed into a booth popup!
            if ((cachedCamCtrl != null && cachedCamCtrl.IsZoomedIntoBooth) || isTutorialPaused)
                return;

            // Brief Fever Time cut-in pose pauses shift clock, fever timer & table drain so it never costs in-game time
            if (isFeverCutInActive)
            {
                feverCutInTimer -= Time.unscaledDeltaTime;
                if (feverCutInTimer <= 0f)
                {
                    isFeverCutInActive = false;
                    feverCutInTimer = 0f;
                }
                return;
            }

            float dt = Time.deltaTime;
            if (globalDrinkSpawnCooldown > 0f)
                globalDrinkSpawnCooldown = Mathf.Max(0f, globalDrinkSpawnCooldown - dt);
            shiftTimeRemaining -= dt;
            if (shiftTimeRemaining <= 0f)
            {
                shiftTimeRemaining = 0f;
                BeginClosingSequence();
                return;
            }

            if (isFeverActive)
            {
                feverTimeRemaining -= dt;
                if (feverTimeRemaining <= 0f)
                    EndFeverImmediately();
            }

            if (activeRival != null)
                TickBossBattleAI(dt);

            // Customers keep arriving right up until the shift clock hits 0:00 (suppressed during scripted tutorial steps)
            if (!isLastOrderMode && !tutorialSuppressAutoEvents && shiftTimeRemaining > 0f)
            {
                spawnTimer -= dt;
                if (spawnTimer <= 0f)
                {
                    // Stagger guard: if a guest just stepped through the foyer doorway, wait a brief beat so they never bunch up
                    if (IsEntranceDoorwayCrowded())
                    {
                        spawnTimer = 2.4f;
                    }
                    else
                    {
                        TrySpawnCustomer();
                        spawnTimer = GetFanScaledSpawnInterval();
                    }
                }
            }

            // Standby hostess passive HP recovery (+4.5% HP / sec while resting on bench)
            for (int ri = 0; ri < roster.Count; ri++)
            {
                var h = roster[ri];
                if (h == null || h.currentStamina >= h.maxStamina) continue;
                bool seated = false;
                for (int ti = 0; ti < tables.Count; ti++)
                {
                    if (tables[ti] != null && tables[ti].currentState != TableState.Empty && tables[ti].assignedHostess == h)
                    {
                        seated = true;
                        break;
                    }
                }
                if (!seated)
                    h.currentStamina = Mathf.Min(h.maxStamina, h.currentStamina + dt * 0.42f);
            }

            // Phase 2: Rotating 30s phases for Final Boss (r10 Mizuno)
            if (activeRivalGimmick != null && activeRivalGimmick.isRotatingPhases)
            {
                float elapsed = shiftDurationSeconds - shiftTimeRemaining;
                int phaseIdx = Mathf.FloorToInt(elapsed / 30f) % 3;
                if (phaseIdx != activeRivalPhaseIndex)
                {
                    activeRivalPhaseIndex = phaseIdx;
                    string pName = phaseIdx == 0 ? "HIGH-ROLLER SURGE" : phaseIdx == 1 ? "EXECUTIVE SERVICE RUSH" : "SOVEREIGN FEVER TEST";
                    rivalAttackBannerText = $"★ FINAL PHASE {phaseIdx + 1}: {pName} ★";
                    rivalAttackBannerTimer = 4.5f;
                    OnClubLogMessage?.Invoke($"<color=#FFD766><b>MIZUNO PHASE SHIFT:</b> {pName}!</color>");
                }
            }

            float decorMult = (progression != null ? 1f + progression.GetUpgradeLevel("decor") * 0.15f : 1f)
                            * CabaretClub.Floor.ClubDecorCatalog.GetGuestSpendMult(progression)
                            * MidGameHooksCatalog.NextShiftSpendMult;
            float phaseDecayMult = (activeRivalGimmick != null && activeRivalGimmick.isRotatingPhases && activeRivalPhaseIndex == 1) ? 1.22f : 1f;
            float decayMult = (progression != null ? Mathf.Max(0.25f, 1f - progression.GetUpgradeLevel("ambiance") * 0.15f) : 1f)
                            * CabaretClub.Floor.ClubDecorCatalog.GetMoodDecayMult(progression)
                            * (activeRivalGimmick != null ? activeRivalGimmick.moodDecayMult : 1f)
                            * phaseDecayMult;
            float stamMult  = (progression != null ? Mathf.Max(0.25f, 1f - progression.GetUpgradeLevel("spa") * 0.15f) : 1f)
                            * CabaretClub.Floor.ClubDecorCatalog.GetStaminaDrainMult(progression)
                            * MidGameHooksCatalog.NextShiftStaminaMult
                            * ((activeRivalGimmick != null && !isFeverActive) ? activeRivalGimmick.staminaDrainOutsideFeverMult : 1f);

            if (rowdyFloorCooldown > 0f)
                rowdyFloorCooldown = Mathf.Max(0f, rowdyFloorCooldown - dt);

            if (IsValidRival(activeRival))
            {
                sabotageTimer -= dt;
                if (sabotageTimer <= 0f)
                {
                    sabotageTimer = 50f;
                    // Strictly honor opening grace, cooldown, 1-active lock, and hard per-shift Trouble cap
                    if (rowdyFloorCooldown <= 0f && shiftTroubleCount < maxTroublesPerShift && !HasActiveRowdyTable())
                    {
                        var active = tables.FindAll(t => t.gameObject.activeInHierarchy && t.currentState == TableState.ActiveService);
                        if (active.Count > 0)
                            active[UnityEngine.Random.Range(0, active.Count)].TriggerSabotage();
                    }
                }
            }

            foreach (var table in tables)
            {
                if (table.gameObject.activeInHierarchy)
                {
                    if (table.assignedHostess != null)
                        hostessesWorkedThisShift.Add(table.assignedHostess.id);
                    bool canFloorAllowRowdy = !tutorialSuppressAutoEvents && rowdyFloorCooldown <= 0f && shiftTroubleCount < maxTroublesPerShift && !HasActiveRowdyTable();
                    table.Tick(dt, isFeverActive, activeFeverMult, decorMult, decayMult, stamMult, activeFeverLevel, canFloorAllowRowdy);
                }
            }

            if (floorScrollController != null)
                floorScrollController.UpdateOffscreenAlerts();
        }

        private void EndFeverImmediately()
        {
            isFeverActive = false;
            isFeverCutInActive = false;
            feverCutInTimer = 0f;
            feverTimeRemaining = 0f;
            activeFeverLevel = 0;
            for (int ti = 0; ti < tables.Count; ti++)
                if (tables[ti] != null) tables[ti].isInFever = false;
        }

        private void BeginClosingSequence()
        {
            if (isClosingShift) return;
            isClosingShift = true;
            isLastOrderMode = true;
            closingSequenceTimer = 2.15f;

            // Cancel Fever immediately and freeze all guest spending when clock hits 0:00
            EndFeverImmediately();
            feverGauge = 0f;

            ClubSceneServices.Get<CabaretClub.UI.HandSignalPopupUI>()?.Close();
            ClubSceneServices.Get<CabaretClub.UI.CheckoutPopupUI>()?.Close();
            if (cachedCamCtrl != null)
            {
                cachedCamCtrl.ClearBoothZoom();
                cachedCamCtrl.ResetZoom();
            }

            for (int ti = 0; ti < tables.Count; ti++)
            {
                var table = tables[ti];
                if (table == null || !table.gameObject.activeInHierarchy || table.currentState == TableState.Empty)
                    continue;
                table.GetComponent<Booth3DVisuals>()?.TriggerClosingBowAndLeave();
            }

            OnClubLogMessage?.Invoke("<color=#F5D033>Time's up! Hostesses and guests bow and take their leave.</color>");
        }

        private void TickBossBattleAI(float dt)
        {
            if (activeRival == null) return;
            if (rivalAttackBannerTimer > 0f)
                rivalAttackBannerTimer = Mathf.Max(0f, rivalAttackBannerTimer - dt);

            float dur = Mathf.Max(30f, shiftDurationSeconds);
            float elapsed = Mathf.Clamp01(1f - (shiftTimeRemaining / dur));
            float baseRate = activeRival.targetRevenue / dur;

            // Pacing curve: slow opening, mid-shift surges, strong finish + subtle rubber-banding (hard, not impossible)
            float curve = elapsed < 0.25f ? 0.85f
                        : elapsed < 0.75f ? (1.03f + 0.16f * Mathf.Sin(elapsed * 18f))
                        : 1.12f;
            if (totalShiftRevenue > rivalLiveRevenue * 1.22f) curve *= 1.12f;
            else if (totalShiftRevenue < rivalLiveRevenue * 0.72f) curve *= 0.90f;

            rivalRevAccum += baseRate * curve * dt;
            if (rivalRevAccum >= 1f)
            {
                int add = Mathf.FloorToInt(rivalRevAccum);
                rivalRevAccum -= add;
                rivalLiveRevenue += add;
            }

            int regIdx = progression != null && progression.leagues != null ? Mathf.Max(0, progression.leagues.IndexOf(activeRival)) : 0;
            float attackRate = 3.5f + regIdx * 0.14f;
            rivalAttackGauge += attackRate * dt;
            if (rivalAttackGauge >= 100f)
            {
                rivalAttackGauge = 0f;
                int maxKick = NextBossKickCount;
                rivalAttackTier = rivalAttackTier >= 3 ? 1 : rivalAttackTier + 1;

                var occupied = new List<TableController>();
                foreach (var t in tables)
                {
                    if (t != null && t.gameObject.activeInHierarchy && t.currentCustomer != null && t.currentState != TableState.Empty)
                        occupied.Add(t);
                }
                for (int i = occupied.Count - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    (occupied[i], occupied[j]) = (occupied[j], occupied[i]);
                }

                int kicked = 0;
                int shielded = 0;
                for (int i = 0; i < occupied.Count; i++)
                {
                    var t = occupied[i];
                    if (isFeverActive && t.isInFever)
                    {
                        shielded++;
                        continue;
                    }
                    if (kicked < maxKick)
                    {
                        t.ForceBossKickOut();
                        kicked++;
                    }
                }

                if (kicked > 0)
                    rivalLiveRevenue += kicked * 4500;

                rivalAttackBannerText = shielded > 0
                    ? $"CHAMPAGNE ATTACK! Kicked {kicked}/{maxKick} ({shielded} SHIELDED by CHAMPAGNE TIME!)"
                    : $"CHAMPAGNE ATTACK! {activeRival.clubName} kicked {kicked} guests!";
                rivalAttackBannerTimer = 4.2f;
                OnClubLogMessage?.Invoke($"<color=#FF6688>{rivalAttackBannerText}</color>");
            }
        }

        public void ActivateFever()
        {
            if (!isShiftRunning || isClosingShift || shiftTimeRemaining <= 0f || feverGauge < 100f || isFeverActive || isFeverCutInActive)
                return;

            int lv = feverGauge >= 300f ? 3 : feverGauge >= 200f ? 2 : 1;
            activeFeverLevel = lv;
            activeFeverMult = lv == 3 ? 2.2f : lv == 2 ? 1.8f : 1.5f;
            feverGauge = 0f;
            isFeverActive = true;
            isFeverCutInActive = true;
            feverCutInTimer = FeverCutInDuration;
            int soundLvl = progression != null ? progression.GetUpgradeLevel("sound") : 0;
            feverTimeRemaining = 15f + soundLvl * 3f;

            // Authentic Classic Cabaret 3-Tier Fever Targeting: Lv.1 = 2 tables, Lv.2 = 4 tables, Lv.3 = ALL active tables!
            int maxTables = lv == 3 ? 12 : lv == 2 ? 4 : 2;
            foreach (var table in tables)
            {
                if (table == null) continue;
                table.isInFever = false;
                if (maxTables > 0 && table.gameObject.activeInHierarchy &&
                    (table.currentState == TableState.ActiveService || table.currentState == TableState.NeedsAttention))
                {
                    table.isInFever = true;
                    table.customerMood = 100f;
                    table.isRowdyEvent = false;
                    table.activeSignal = null;
                    table.currentState = TableState.ActiveService;
                    maxTables--;
                }
            }
            OnClubLogMessage?.Invoke($"<color=#F5D033>CHAMPAGNE TIME Lv.{lv}! Spend multiplier active!</color>");
            // Phase 4A: Non-blocking Fever 1-liner from an active seated Headliner
            for (int ti = 0; ti < tables.Count; ti++)
            {
                var t = tables[ti];
                if (t != null && t.isInFever && t.assignedHostess != null)
                {
                    TriggerHostessOneLiner(t.assignedHostess, MidGameHooksCatalog.GetFeverLine(t.assignedHostess.id), true);
                    break;
                }
            }
        }

        private bool IsEntranceDoorwayCrowded()
        {
            for (int i = 0; i < tables.Count; i++)
            {
                var t = tables[i];
                if (t == null || !t.gameObject.activeInHierarchy || !t.isGuestWalkingIn) continue;
                var vis = t.GetComponent<Booth3DVisuals>();
                if (vis != null && vis.customerMover != null && vis.customerMover.transform.position.x > 5.2f)
                    return true;
            }
            return false;
        }

        public int GetMaxSimultaneousOccupiedTables()
        {
            int activeMax = GetActiveTableCountForRegion();
            int lineupCount = activeLineupIds.Count > 0 ? activeLineupIds.Count : roster.Count;
            return Mathf.Min(activeMax, Mathf.Max(1, lineupCount));
        }

        public CustomerData CreateTutorialCustomer(AppealTrait preferredTrait)
        {
            int occIdx = System.Array.FindIndex(CustomerData.AllOccupations, o => o.archetype == CustomerArchetype.Businessman);
            var occ = CustomerData.AllOccupations[occIdx >= 0 ? occIdx : 0];
            return new CustomerData
            {
                customerName = occ.displayName,
                archetype = occ.archetype,
                portraitKey = $"cust_{occ.portraitIndex:00}",
                tier = occ.tier,
                preferredTrait = preferredTrait,
                preferredService = ServiceStat.Talk,
                isLongSession = false,
                patienceSeconds = occ.patienceSeconds,
                baseSpendPerMinute = occ.baseSpendPerMinute,
                troubleMultiplier = occ.troubleMultiplier,
                outfitStyle = occ.outfitStyle,
                hairStyle = occ.hairStyle,
                headProp = occ.headProp,
                eyeProp = occ.eyeProp,
                chestProp = occ.chestProp,
                heightScaleOverride = occ.heightScale,
                customSuitColor = occ.suitColor,
                customHairColor = occ.hairColor
            };
        }

        public TableController SpawnPresetTutorialCustomer(CustomerData presetCustomer, int tableIndex = 0)
        {
            if (presetCustomer == null || tables == null || tables.Count == 0) return null;
            TableController chosen = (tableIndex >= 0 && tableIndex < tables.Count && tables[tableIndex] != null && tables[tableIndex].gameObject.activeInHierarchy)
                ? tables[tableIndex]
                : tables.Find(t => t != null && t.gameObject.activeInHierarchy && t.currentState == TableState.Empty);
            if (chosen == null) return null;
            chosen.SeatCustomer(presetCustomer);
            return chosen;
        }

        public void CompleteOrSkipTutorial()
        {
            PlayerPrefs.SetInt("CabaretClub_TutorialDone", 1);
            PlayerPrefs.Save();
            tutorialSuppressAutoEvents = false;
            isTutorialPaused = false;
            isFeverCutInActive = false;
            feverCutInTimer = 0f;
            if (isFeverActive) EndFeverImmediately();
            feverGauge = 0f;
            shiftTimeRemaining = shiftDurationSeconds;
            spawnTimer = 1.5f;
        }

        private readonly List<TableController> _emptyTablesBuf = new List<TableController>(12);
        private readonly List<TableController> _restedTablesBuf = new List<TableController>(12);

        private void TrySpawnCustomer()
        {
            int occupied = 0;
            for (int i = 0; i < tables.Count; i++)
            {
                var t = tables[i];
                if (t != null && t.gameObject.activeInHierarchy && t.currentState != TableState.Empty)
                    occupied++;
            }
            if (occupied >= GetMaxSimultaneousOccupiedTables()) return;

            // Vary seating across all open tables (front and back) instead of always filling 1..3 first
            _emptyTablesBuf.Clear();
            _restedTablesBuf.Clear();
            var emptyTables = _emptyTablesBuf;
            var restedEmptyTables = _restedTablesBuf;
            float now = Time.time;
            for (int i = 0; i < tables.Count; i++)
            {
                var t = tables[i];
                if (t == null || !t.gameObject.activeInHierarchy || t.currentState != TableState.Empty) continue;
                emptyTables.Add(t);
                if (t.lastClearedTime <= 0f || (now - t.lastClearedTime) >= 1.5f)
                    restedEmptyTables.Add(t);
            }
            var pool = restedEmptyTables.Count > 0 ? restedEmptyTables : emptyTables;
            if (pool.Count > 0)
            {
                var chosen = pool[UnityEngine.Random.Range(0, pool.Count)];
                chosen.SeatCustomer(GenerateRandomCustomer());
            }
        }

        private CustomerData GenerateRandomCustomer()
        {
            return GenerateCustomer(null);
        }

        private CustomerData GenerateCustomer(CustomerTier? forcedTier)
        {
            // 1. Dynamic Vibe Priorities governed by current League (never locked to tier or occupation!)
            var districtLeague = activeRival ?? progression?.GetSelectedDistrictLeague();
            ClubProgressionManager.GetLeagueVibePriorities(districtLeague, out var pTrait1, out var pTrait2, out var pSvc1, out var pSvc2);

            float tRoll = UnityEngine.Random.value;
            AppealTrait trait;
            if (tRoll < 0.50f)      trait = pTrait1;
            else if (tRoll < 0.78f) trait = pTrait2;
            else                    trait = (AppealTrait)UnityEngine.Random.Range(0, 4);

            float sRoll = UnityEngine.Random.value;
            ServiceStat prefSvc;
            if (sRoll < 0.48f)      prefSvc = pSvc1;
            else if (sRoll < 0.76f) prefSvc = pSvc2;
            else                    prefSvc = (ServiceStat)UnityEngine.Random.Range(0, Enum.GetValues(typeof(ServiceStat)).Length);

            // 2. Roll Customer Wealth Tier by Tokyo Region (Poor -> Average -> Wealthy -> MegaRich -> VIP)
            int awarePct = (progression != null && districtLeague != null) ? progression.GetRegionAwarenessPct(districtLeague.id) : 0;
            int barBoostPct = progression != null ? Mathf.Min(3, progression.CountDistinctHighTierStock()) : 0;
            // Phase 3A: Spawn the Shift 15+ Gold-Jacket Mystery VIP once around 35%-65% through the shift
            float shiftElapsedRatio = shiftDurationSeconds > 0f ? (shiftDurationSeconds - shiftTimeRemaining) / shiftDurationSeconds : 0f;
            if (!forcedTier.HasValue && goldenCriticPlannedThisShift && !goldenCriticSpawnedThisShift && shiftElapsedRatio >= 0.25f)
            {
                goldenCriticSpawnedThisShift = true;
                MidGameHooksCatalog.GoldenCriticAppearedLastShift = true;
                OnClubLogMessage?.Invoke($"<color=#FFD766><b>★ MYSTERY VIP ARRIVED:</b> The Golden Critic enters seeking <b>{trait.GetDisplayName()}</b>!</color>");
                PlayHookVoiceClip("Audio/Voices/VIP_GoldenCritic_Enter");
                CabaretClub.UI.MidGameHooksOverlayUI.Instance?.ShowGoldenCriticBanner(
                    $"★ MYSTERY VIP · THE GOLDEN CRITIC — WANTS {trait.GetDisplayName().ToUpperInvariant()} ★",
                    $"Show me if this lounge deserves Ginza's crown... bring me someone truly {trait.GetDisplayName()}.",
                    4.6f);
                return new CustomerData
                {
                    customerName = "★ The Golden Critic",
                    archetype = CustomerArchetype.CorporateCEO,
                    portraitKey = "vip_golden_critic",
                    tier = CustomerTier.VIP,
                    preferredTrait = trait,
                    preferredService = prefSvc,
                    isLongSession = false,
                    patienceSeconds = 52f,
                    baseSpendPerMinute = 220000,
                    troubleMultiplier = 0.25f,
                    outfitStyle = CustomerOutfitStyle.DesignerBlazer,
                    hairStyle = CustomerHairStyle.Pompadour,
                    eyeProp = CustomerEyeProp.DarkShades,
                    heightScaleOverride = 1.05f,
                    customSuitColor = new Color(0.92f, 0.76f, 0.24f),
                    customHairColor = new Color(0.14f, 0.12f, 0.10f),
                    isGoldenCritic = true
                };
            }

            float fanProgress = (districtLeague != null && districtLeague.bossUnlockFans > 0)
                ? Mathf.Clamp01(districtLeague.regionFans / (float)districtLeague.bossUnlockFans)
                : 0f;
            int fanTierBoostPct = Mathf.RoundToInt(fanProgress * 12f);
            float extraVipRoll = (activeRivalGimmick != null ? activeRivalGimmick.vipWeightBonus : 0f)
                + ((activeRivalGimmick != null && activeRivalGimmick.isRotatingPhases && activeRivalPhaseIndex == 0) ? 0.20f : 0f)
                + MidGameHooksCatalog.NextShiftVipBonus
                + fanProgress * 0.08f;
            CustomerTier tier = forcedTier ?? ClubProgressionManager.RollRegionCustomerTier(districtLeague, Mathf.Min(100, awarePct + barBoostPct + fanTierBoostPct));
            if (!forcedTier.HasValue && extraVipRoll > 0f && tier != CustomerTier.VIP && tier != CustomerTier.MegaRich && UnityEngine.Random.value < extraVipRoll)
                tier = UnityEngine.Random.value < 0.45f ? CustomerTier.MegaRich : CustomerTier.Wealthy;
            if (!forcedTier.HasValue && progression != null)
            {
                if ((tier == CustomerTier.VIP || tier == CustomerTier.MegaRich) && !progression.HasTopShelfBarStock())
                    tier = progression.HasWealthyBarStock() ? CustomerTier.Wealthy : CustomerTier.Average;
                if (tier == CustomerTier.Wealthy && !progression.HasWealthyBarStock())
                    tier = CustomerTier.Average;
            }

            var matchingProfiles = new List<OccupationProfile>();
            var allOccs = CustomerData.AllOccupations;
            for (int i = 0; i < allOccs.Length; i++)
            {
                if (allOccs[i].tier == tier && (forcedTier.HasValue || progression == null || progression.HasRequiredStockForArchetype(allOccs[i].archetype, tier)))
                    matchingProfiles.Add(allOccs[i]);
            }
            if (matchingProfiles.Count == 0 && !forcedTier.HasValue && progression != null)
            {
                // Fallback down if specific VIP/MegaRich signature item is out of stock
                tier = progression.HasWealthyBarStock() ? CustomerTier.Wealthy : CustomerTier.Average;
                for (int i = 0; i < allOccs.Length; i++)
                {
                    if (allOccs[i].tier == tier && progression.HasRequiredStockForArchetype(allOccs[i].archetype, tier))
                        matchingProfiles.Add(allOccs[i]);
                }
            }
            if (matchingProfiles.Count == 0)
                matchingProfiles.Add(allOccs[0]);

            var occ = matchingProfiles[UnityEngine.Random.Range(0, matchingProfiles.Count)];
            string portKey = $"cust_{occ.portraitIndex:00}";

            // Fan-scaled Specific Hostess REQUEST! chance (0% below 40 region fans, scaling 3%..20% with reputation)
            string reqId = null;
            string reqName = null;
            int regFans = districtLeague != null ? districtLeague.regionFans : 0;
            int regGoal = (districtLeague != null && districtLeague.bossUnlockFans > 0) ? districtLeague.bossUnlockFans : 380;
            float reqChance = regFans >= 40
                ? Mathf.Lerp(0.03f, 0.20f, Mathf.Clamp01((regFans - 40f) / Mathf.Max(1f, regGoal - 40f)))
                : 0f;
            if (reqChance > 0f && UnityEngine.Random.value < reqChance)
            {
                var pool = activeLineupIds.Count > 0
                    ? roster.FindAll(h => h != null && activeLineupIds.Contains(h.id))
                    : roster;
                if (pool.Count > 0)
                {
                    int pick = UnityEngine.Random.Range(0, pool.Count);
                    reqId = pool[pick].id;
                    reqName = pool[pick].displayName;
                }
            }

            return new CustomerData
            {
                customerName = occ.displayName,
                archetype = occ.archetype,
                portraitKey = portKey,
                tier = occ.tier,
                preferredTrait = trait,
                preferredService = prefSvc,
                isLongSession = false, // Uniform session duration ("the moon running down")
                requestedHostessId = reqId,
                requestedHostessName = reqName,
                patienceSeconds = occ.patienceSeconds,
                baseSpendPerMinute = occ.baseSpendPerMinute,
                troubleMultiplier = occ.troubleMultiplier,
                outfitStyle = occ.outfitStyle,
                hairStyle = occ.hairStyle,
                headProp = occ.headProp,
                eyeProp = occ.eyeProp,
                chestProp = occ.chestProp,
                heightScaleOverride = occ.heightScale,
                customSuitColor = occ.suitColor,
                customHairColor = occ.hairColor
            };
        }

        /// <summary>True if ANY active table on the floor is currently in a Rowdy/Trouble state.</summary>
        public bool HasActiveRowdyTable()
        {
            for (int i = 0; i < tables.Count; i++)
            {
                var t = tables[i];
                if (t != null && t.gameObject.activeInHierarchy && t.currentState != TableState.Empty && t.isRowdyEvent)
                    return true;
            }
            return false;
        }

        private void HandleRowdyEventStarted(TableController table)
        {
            shiftTroubleCount++;
        }

        private void HandleRowdyEventResolved(TableController table)
        {
            // Generous post-Trouble breathing room & bleed down queued tables so Trouble spaces across the shift!
            rowdyFloorCooldown = 50f;
            for (int i = 0; i < tables.Count; i++)
            {
                var t = tables[i];
                if (t != null && t != table && t.currentState != TableState.Empty)
                    t.troubleMeter = Mathf.Min(t.troubleMeter, 35f);
            }
        }

        private void HandleHandSignalCorrect(TableController table)
        {
            handSignalStreak++;
            float streakFeverMult = 1f;
            if (GetActiveRegionIndex() >= 2 && handSignalStreak >= 3)
            {
                streakFeverMult = 1f + Mathf.Min(0.40f, (handSignalStreak - 2) * 0.10f);
                int streakTip = Mathf.Min(15000, handSignalStreak * 2000);
                totalShiftRevenue += streakTip;
                if (progression != null) progression.clubCash += streakTip;
                OnRevenueChanged?.Invoke(totalShiftRevenue);
                int pct = Mathf.RoundToInt((streakFeverMult - 1f) * 100f);
                OnClubLogMessage?.Invoke($"<color=#FFD766><b>✦ SERVICE STREAK x{handSignalStreak}!</b> (+{pct}% Fever & +¥{streakTip:N0} tip!)</color>");
            }

            if (!isFeverActive)
            {
                float showtimeMult = CabaretClub.Floor.ClubDecorCatalog.GetShowtimeChargeMult(progression)
                    * MidGameHooksCatalog.NextShiftFeverMult
                    * streakFeverMult
                    * (activeRivalGimmick != null ? activeRivalGimmick.feverChargeMult : 1f)
                    * (table != null ? MidGameHooksCatalog.GetHostessBondFeverMult(table.assignedHostess) : 1f);
                feverGauge = Mathf.Min(300f, feverGauge + 18f * showtimeMult); // +6% Showtime per correct hand signal
                if (activeRivalGimmick != null && activeRivalGimmick.signalBonusTipMult > 1f && table != null && table.currentCustomer != null)
                {
                    int sigTip = Mathf.RoundToInt(4500 * (activeRivalGimmick.signalBonusTipMult - 1f));
                    totalShiftRevenue += sigTip;
                    if (progression != null) progression.clubCash += sigTip;
                    OnRevenueChanged?.Invoke(totalShiftRevenue);
                }
            }
        }

        private void HandleHandSignalMissed(TableController table)
        {
            ResetHandSignalStreak();
            if (table != null)
                OnClubLogMessage?.Invoke($"<color=#FF4455>Missed help request at table No. {table.tableNumber}!</color>");
        }

        private void HandleHostessSwapped(TableController table)
        {
            if (table != null && table.assignedHostess != null)
                OnClubLogMessage?.Invoke($"<color=#88DDFF>Rotated {table.assignedHostess.displayName} to table No. {table.tableNumber}.</color>");
        }

        private void HandleGuestWalkedOutUnhappy(TableController table)
        {
            if (progression != null)
                progression.totalFans = Mathf.Max(0, progression.totalFans - 12);
            if (activeRivalGimmick != null && activeRivalGimmick.feverDrainOnWalkout > 0f && !isFeverActive)
                feverGauge = Mathf.Max(0f, feverGauge - activeRivalGimmick.feverDrainOnWalkout);
            OnClubLogMessage?.Invoke($"<color=#FF4455>Guest at Table No. {table.tableNumber} left unhappy! (-12 Fans)</color>");
        }

        public int AvailableClubFunds => progression != null ? progression.clubCash : totalShiftRevenue;

        public bool CanAffordShiftExpense(int amount) => amount <= 0 || AvailableClubFunds >= amount;

        public bool SpendShiftExpense(int amount, ShiftExpenseCategory category = ShiftExpenseCategory.GuestGift)
        {
            if (isClosingShift || !isShiftRunning) return false;
            if (amount <= 0) return true;
            if (!CanAffordShiftExpense(amount)) return false;

            if (category == ShiftExpenseCategory.GirlGift) shiftGirlGifts += amount;
            else if (category == ShiftExpenseCategory.GuestGift) shiftGuestGifts += amount;
            else if (category == ShiftExpenseCategory.FoodBevCost) shiftFoodBevCost += amount;

            totalShiftRevenue = Mathf.Max(0, totalShiftRevenue - amount);
            if (progression != null)
                progression.clubCash = Mathf.Max(0, progression.clubCash - amount);
            OnRevenueChanged?.Invoke(totalShiftRevenue);
            return true;
        }

        public void RecordGuestCoverCharge(CustomerData customer)
        {
            if (isClosingShift || !isShiftRunning) return;
            shiftGuestsServed++;
            int rawCover = customer != null ? customer.tier switch
            {
                CustomerTier.VIP      => 40000,
                CustomerTier.MegaRich => 25000,
                CustomerTier.Wealthy  => 15000,
                CustomerTier.Average  => 8000,
                _                     => 5000
            } : 5000;
            int cover = Mathf.Max(300, Mathf.RoundToInt(rawCover * GetEconomyScale()));
            shiftCoverCharges += cover;
            shiftFoodBevCost += 300; // Complimentary table ice, mixer & oshibori overhead per guest
            totalShiftRevenue = Mathf.Max(0, totalShiftRevenue + cover);
            if (progression != null)
            {
                progression.clubCash = Mathf.Max(0, progression.clubCash + cover);
                progression.BumpChallenge("c5", cover);
            }
            OnRevenueChanged?.Invoke(totalShiftRevenue);
        }

        public void RecordFoodBevWholesaleCost(int wholesaleCost)
        {
            if (isClosingShift || !isShiftRunning) return;
            if (wholesaleCost > 0)
                shiftFoodBevCost += wholesaleCost;
        }

        private int drinkServeStreak = 0;
        private float globalDrinkSpawnCooldown = 3.5f;
        private const float DrinkSpawnStaggerSeconds = 4.5f;

        public int GetDrinkServeStreak() => drinkServeStreak;
        public void ResetDrinkServeStreak() => drinkServeStreak = 0;
        public void IncrementDrinkServeStreak() => drinkServeStreak++;

        public float GetDrinkStreakMultiplier()
        {
            if (drinkServeStreak <= 0) return 1.0f;
            if (drinkServeStreak == 1) return 1.25f;
            if (drinkServeStreak == 2) return 1.50f;
            return 2.0f;
        }

        public void NotifyDrinkOrderSpawned() => globalDrinkSpawnCooldown = DrinkSpawnStaggerSeconds;

        public void GrantDrinkFeverBonus(float amount)
        {
            if (!isShiftRunning || isClosingShift || isFeverActive || amount <= 0f) return;
            feverGauge = Mathf.Min(300f, feverGauge + amount);
        }

        public int GetTotalBarStock()
        {
            if (progression == null || progression.inventory == null) return 0;
            int total = 0;
            foreach (var item in progression.inventory)
                if (item != null && item.unlocked && item.stock > 0) total += item.stock;
            return total;
        }

        public InventoryItem FindBarItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || progression == null || progression.inventory == null) return null;
            foreach (var item in progression.inventory)
                if (item != null && item.id == itemId) return item;
            return null;
        }

        public bool CanTableSpawnDrinkOrder(TableController target)
        {
            if (!isShiftRunning || isClosingShift || isLastOrderMode || tutorialSuppressAutoEvents) return false;
            if (globalDrinkSpawnCooldown > 0f || target == null || !target.gameObject.activeInHierarchy) return false;
            if (GetTotalBarStock() <= 0) return false;

            int maxConcurrent = GetActiveTableCountForRegion() >= 8 ? 3 : 2;
            int activeOrders = 0;
            foreach (var t in tables)
            {
                if (t != null && t.gameObject.activeInHierarchy && t.drinkOrderState == DrinkOrderState.Requested)
                    activeOrders++;
            }
            return activeOrders < maxConcurrent;
        }

        public InventoryItem PickInStockBarItem(CustomerData customer)
        {
            if (progression == null || progression.inventory == null) return null;
            var candidates = new List<InventoryItem>();
            bool isVip = customer != null && (customer.tier == CustomerTier.VIP || customer.tier == CustomerTier.MegaRich);
            foreach (var item in progression.inventory)
            {
                if (item == null || !item.unlocked || item.stock <= 0) continue;
                if (isVip && (item.id == "wine" || item.id == "champagne" || item.id == "cuban" || item.id == "sake"))
                    candidates.Add(item);
                else if (!isVip && item.category == "Liquor")
                    candidates.Add(item);
            }
            if (candidates.Count == 0)
            {
                foreach (var item in progression.inventory)
                    if (item != null && item.unlocked && item.stock > 0)
                        candidates.Add(item);
            }
            if (candidates.Count == 0) return null;
            return candidates[UnityEngine.Random.Range(0, candidates.Count)];
        }

        public void RecordCheckoutBreakdown(int grossBill, int giftOrRewardCost, ShiftExpenseCategory costCategory)
        {
            if (isClosingShift || !isShiftRunning) return;
            if (grossBill > 0) shiftFoodDrinkSales += grossBill;
            if (giftOrRewardCost > 0)
            {
                if (costCategory == ShiftExpenseCategory.GirlGift) shiftGirlGifts += giftOrRewardCost;
                else shiftGuestGifts += giftOrRewardCost;
            }
            suppressNextPayoutLedgerAdd = true;
        }

        private void HandleTablePayout(TableController table, int amount)
        {
            if (isClosingShift || !isShiftRunning)
            {
                suppressNextPayoutLedgerAdd = false;
                return;
            }
            if (suppressNextPayoutLedgerAdd)
            {
                suppressNextPayoutLedgerAdd = false;
            }
            else if (amount > 0)
            {
                shiftFoodDrinkSales += amount;
            }

            totalShiftRevenue = Mathf.Max(0, totalShiftRevenue + amount);
            if (progression != null)
            {
                progression.clubCash = Mathf.Max(0, progression.clubCash + amount);
                if (amount > 0) progression.BumpChallenge("c5", amount);
            }
            if (amount > 0 && !isFeverActive)
            {
                int soundLvl = progression != null ? progression.GetUpgradeLevel("sound") : 0;
                float showtimeMult = CabaretClub.Floor.ClubDecorCatalog.GetShowtimeChargeMult(progression)
                    * MidGameHooksCatalog.NextShiftFeverMult
                    * (activeRivalGimmick != null ? activeRivalGimmick.feverChargeMult : 1f)
                    * (table != null ? MidGameHooksCatalog.GetHostessBondFeverMult(table.assignedHostess) : 1f);
                feverGauge = Mathf.Min(300f, feverGauge + 14f * (1f + soundLvl * 0.15f) * showtimeMult);
            }

            // Per-hostess & club sales milestone callouts (authentic Classic Cabaret Event Log!)
            if (amount > 0 && table != null && table.assignedHostess != null)
            {
                string hid = table.assignedHostess.id;
                hostessShiftSales.TryGetValue(hid, out int prevSales);
                int newSales = prevSales + amount;
                hostessShiftSales[hid] = newSales;

                int[] hostessMilestones = { 50000, 150000, 300000, 500000, 1000000 };
                hostessLastMilestone.TryGetValue(hid, out int lastM);
                for (int mi = 0; mi < hostessMilestones.Length; mi++)
                {
                    int m = hostessMilestones[mi];
                    if (newSales >= m && lastM < m)
                    {
                        hostessLastMilestone[hid] = m;
                        OnClubLogMessage?.Invoke($"{table.assignedHostess.displayName}'s sales have reached {m:N0} yen.");
                    }
                }
            }
            int[] clubMilestones = { 100000, 250000, 500000, 1000000, 2000000 };
            for (int ci = 0; ci < clubMilestones.Length; ci++)
            {
                int cm = clubMilestones[ci];
                if (totalShiftRevenue >= cm && clubLastMilestone < cm)
                {
                    clubLastMilestone = cm;
                    OnClubLogMessage?.Invoke($"<color=#F5D033>Club sales have reached {cm:N0} yen! Sales quota bonus!</color>");
                }
            }

            OnRevenueChanged?.Invoke(totalShiftRevenue);
        }

        private void EndShift()
        {
            isShiftRunning = false;

            // Calculate Classic Cabaret itemized overhead: Staff Costs (scaled by region tier so r1-r2 stay healthy), Club Rent, Food & Beverage Cost
            int endRegIdx = GetActiveRegionIndex();
            float wageMult = endRegIdx <= 1 ? 1.60f : endRegIdx <= 3 ? 1.90f : 2.20f;
            int rentPerTable = endRegIdx <= 1 ? 600 : endRegIdx <= 4 ? 900 : 1200;

            int totalWages = 0;
            for (int i = 0; i < roster.Count; i++)
            {
                var h = roster[i];
                if (h != null && hostessesWorkedThisShift.Contains(h.id))
                    totalWages += Mathf.Max(900, Mathf.RoundToInt(h.hourlyWage * wageMult));
            }

            int activeTableCount = GetActiveTableCountForRegion();
            int rentCost = activeTableCount * rentPerTable;
            int foodBevCost = shiftFoodBevCost;
            int endOverhead = totalWages + rentCost + foodBevCost;

            lastShiftGuestsServed = shiftGuestsServed;
            lastShiftCoverCharges = shiftCoverCharges;
            lastShiftFoodDrinkSales = shiftFoodDrinkSales;
            lastShiftGrossRevenue = shiftCoverCharges + shiftFoodDrinkSales;
            lastShiftGirlGifts = shiftGirlGifts;
            lastShiftGuestGifts = shiftGuestGifts;
            lastShiftCastWages = totalWages;
            lastShiftRentCost = rentCost;
            lastShiftFoodBevCost = foodBevCost;
            lastShiftNetProfit = lastShiftGrossRevenue - shiftGirlGifts - shiftGuestGifts - totalWages - rentCost - foodBevCost;

            if (progression != null)
            {
                int settled = Mathf.Min(endOverhead, Mathf.Max(0, progression.clubCash));
                progression.clubCash = Mathf.Max(0, progression.clubCash - settled);
            }

            // Apply XP & Level-Ups for the Hostess Stable and capture Before/After stats for the upgrade card!
            lastShiftHostessResults.Clear();
            for (int i = 0; i < roster.Count; i++)
            {
                var h = roster[i];
                if (h == null) continue;
                bool worked = hostessesWorkedThisShift.Contains(h.id);
                hostessShiftSales.TryGetValue(h.id, out int sales);

                int prevLv = h.level;
                int xpBefore = h.xp;
                int xpNeedBefore = h.GetXpRequiredForNextLevel();
                int talkBefore = h.GetEffectiveServiceStat(ServiceStat.Talk);
                int partyBefore = h.GetEffectiveServiceStat(ServiceStat.Party);
                int loveBefore = h.GetEffectiveServiceStat(ServiceStat.Love);
                int skillBefore = h.GetEffectiveServiceStat(ServiceStat.Skill);
                float hpBefore = h.maxStamina;

                // Shift XP: time worked + revenue earned
                hostessWorkSeconds.TryGetValue(h.id, out float workedSecs);
                if (workedSecs > 0f || sales > 0) h.AddTimeWorkedExperience(workedSecs, sales);
                h.ApplyXpAndCheckLevelUps();
                if (h.level > prevLv)
                    CabaretClub.Audio.ClubAudioEvents.Instance?.PlayHostessLevelUpFanfare();
                if (progression != null && h.IsHeadliner)
                {
                    if (prevLv < 10 && h.level >= 10)
                        progression.AddNews($"st_{h.id}_lv10", "SPECIAL TRAINING",
                            $"{h.displayName} Date 2 Unlocked!",
                            $"{h.displayName} reached Lv.10! Open SPECIAL TRAINING in the Hub Menu.");
                    if (prevLv < 15 && h.level >= 15)
                        progression.AddNews($"st_{h.id}_lv15", "SPECIAL TRAINING",
                            $"{h.displayName} Date 3 Unlocked!",
                            $"{h.displayName} reached Lv.15! Open SPECIAL TRAINING in the Hub Menu.");
                }
                if (progression != null) progression.SaveHostessState(h);
                else h.SaveProgressToPrefs();

                lastShiftHostessResults.Add(new ShiftHostessResult
                {
                    hostessId = h.id,
                    displayName = h.displayName,
                    sales = sales,
                    worked = worked,
                    prevLevel = prevLv,
                    newLevel = h.level,
                    xpBefore = xpBefore,
                    xpNeededBefore = xpNeedBefore,
                    xpAfter = h.xp,
                    xpNeeded = h.GetXpRequiredForNextLevel(),
                    talkBefore = talkBefore,
                    talkAfter = h.GetEffectiveServiceStat(ServiceStat.Talk),
                    partyBefore = partyBefore,
                    partyAfter = h.GetEffectiveServiceStat(ServiceStat.Party),
                    loveBefore = loveBefore,
                    loveAfter = h.GetEffectiveServiceStat(ServiceStat.Love),
                    skillBefore = skillBefore,
                    skillAfter = h.GetEffectiveServiceStat(ServiceStat.Skill),
                    maxHpBefore = hpBefore,
                    maxHpAfter = h.maxStamina
                });
            }
            lastShiftHostessResults.Sort((a, b) =>
            {
                int sc = b.sales.CompareTo(a.sales);
                return sc != 0 ? sc : b.newLevel.CompareTo(a.newLevel);
            });

            // Update Fatigue Condition purely from end-of-shift HP % (not binary worked/not-worked)!
            for (int i = 0; i < roster.Count; i++)
            {
                var h = roster[i];
                if (h == null) continue;
                float hpRatio = h.maxStamina > 0f ? Mathf.Clamp01(h.currentStamina / h.maxStamina) : 1f;
                int nextFatigue = hpRatio < 0.25f ? 2 : hpRatio < 0.65f ? 1 : 0;
                if (progression != null) progression.SaveHostessState(h, nextFatigue);
                else PlayerPrefs.SetInt($"KOC_Fatigue_{h.id}", nextFatigue);
            }
            if (progression == null) PlayerPrefs.Save();

            bool hadRival = IsValidRival(activeRival);
            lastShiftHadRival = hadRival;
            lastShiftWasTutorial = isTutorialShift;
            isTutorialShift = false;
            isTutorialPaused = false;
            tutorialSuppressAutoEvents = false;
            lastShiftRivalWon = false;
            lastShiftRivalClubName = hadRival ? activeRival.clubName : "";
            lastShiftRivalTargetRevenue = hadRival ? activeRival.targetRevenue : 0;
            lastShiftRivalWinBonus = hadRival ? activeRival.winBonus : 0;

            lastShiftFansBefore = shiftFansStart;
            if (progression != null)
            {
                progression.shiftsCompleted++;
                progression.BumpChallenge("c2", 1);
                if (shiftGuestsServed > 0 && lastShiftNetProfit > 0)
                    progression.totalFans += shiftGuestsServed * 3;
                var playedRegion = hadRival ? activeRival : progression.GetSelectedDistrictLeague();
                if (playedRegion != null && shiftGuestsServed > 0)
                {
                    int passiveFans = progression.GetRegionPassiveFans(playedRegion.id);
                    int baseReg = shiftGuestsServed * 4 + (lastShiftNetProfit > 0 ? 18 : 6) + passiveFans;
                    int gainedReg = Mathf.RoundToInt(baseReg * CabaretClub.Floor.ClubDecorCatalog.GetRegionFanMult(progression));
                    playedRegion.regionFans += gainedReg;
                    progression.totalFans += passiveFans;
                    if (!playedRegion.defeated && ClubProgressionManager.CanChallengeBoss(playedRegion))
                    {
                        progression.AddNews($"boss_ready_{playedRegion.id}", "BOSS",
                            $"Boss Battle Ready: {playedRegion.clubName}!",
                            $"Reached Rank #2 in {playedRegion.leagueTitle}. Challenge {playedRegion.bossName} via BOSS BATTLE!");
                    }
                }
                if (totalShiftRevenue > progression.bestShiftRecord)
                    progression.bestShiftRecord = totalShiftRevenue;
                if (hadRival && totalShiftRevenue >= activeRival.targetRevenue)
                {
                    activeRival.defeated = true;
                    lastShiftRivalWon = true;
                    progression.clubCash += activeRival.winBonus;
                    progression.totalFans += 80;
                    progression.AdvanceAfterBossVictory(activeRival);
                    SyncRecruitedHostessesFromProgression();
                    int regIdx = progression.leagues != null ? Mathf.Max(0, progression.leagues.IndexOf(activeRival)) : 0;
                    int postChapter = Mathf.Clamp(regIdx * 2 + 3, 3, 21);
                    CabaretClub.UI.StorylineCutscenePlayer.PlayChapterIfUnseen(postChapter);
                }
                lastShiftFansAfter = progression.totalFans;
                activeRival = null;
                activeRivalGimmick = null;
                if (!goldenCriticSpawnedThisShift)
                    MidGameHooksCatalog.GoldenCriticAppearedLastShift = false;
                MidGameHooksCatalog.ClearNextShiftOfficeModifiers();
                progression.ConsumeSessionBarStock();
                progression.CheckAndPostLowStockNews();
                progression.SaveGame();
            }
            else
            {
                lastShiftFansAfter = shiftFansStart;
            }
            OnShiftEnded?.Invoke(totalShiftRevenue);
        }

        private readonly List<HostessData> _allHeadlinersFromJson = new List<HostessData>();

        private bool IsHeadlinerUnlocked(string id)
        {
            if (AllRecruitsUnlockedForTesting || string.IsNullOrEmpty(id)) return true;
            if (id == "hos_01") return true;
            if (progression == null || progression.leagues == null) return false;
            int reqDistrictIdx = id switch
            {
                "hos_02" => 0,
                "hos_03" => 1,
                "hos_04" => 2,
                "hos_05" => 3,
                "hos_06" => 4,
                "hos_07" => 5,
                "hos_08" => 6,
                _        => -1
            };
            if (reqDistrictIdx < 0) return true;
            return reqDistrictIdx < progression.leagues.Count && progression.leagues[reqDistrictIdx] != null && progression.leagues[reqDistrictIdx].defeated;
        }

        private void LoadRosterFromJson()
        {
            TextAsset jsonFile = Resources.Load<TextAsset>("Data/hostesses");
            if (jsonFile == null)
                return;

            var wrapper = JsonUtility.FromJson<HostessRosterWrapper>(jsonFile.text);
            if (wrapper != null && wrapper.hostesses != null)
            {
                _allHeadlinersFromJson.Clear();
                _allHeadlinersFromJson.AddRange(wrapper.hostesses);
                roster.Clear();
                foreach (var h in _allHeadlinersFromJson)
                {
                    if (h == null || !IsHeadlinerUnlocked(h.id)) continue;
                    if (progression != null) progression.LoadHostessState(h);
                    else h.LoadProgressFromPrefs();
                    roster.Add(h);
                }
                SyncRecruitedHostessesFromProgression();
            }
        }

        public void SyncRecruitedHostessesFromProgression()
        {
            foreach (var h in _allHeadlinersFromJson)
            {
                if (h == null || !IsHeadlinerUnlocked(h.id) || roster.Exists(r => r != null && r.id == h.id)) continue;
                if (progression != null) progression.LoadHostessState(h);
                else h.LoadProgressFromPrefs();
                roster.Add(h);
            }
            if (AllRecruitsUnlockedForTesting)
            {
                foreach (var p in RecruitRosterCatalog.AllRecruits)
                {
                    if (p == null || roster.Exists(h => h != null && h.id == p.id)) continue;
                    var h = RecruitRosterCatalog.CreateHostessData(p);
                    if (progression != null) progression.LoadHostessState(h);
                    else h.LoadProgressFromPrefs();
                    roster.Add(h);
                }
            }
            if (progression != null && progression.recruitedHostessIds != null)
            {
                foreach (string recId in progression.recruitedHostessIds)
                {
                    if (string.IsNullOrEmpty(recId) || roster.Exists(h => h != null && h.id == recId)) continue;
                    var profile = RecruitRosterCatalog.FindById(recId);
                    if (profile != null)
                    {
                        var h = RecruitRosterCatalog.CreateHostessData(profile);
                        progression.LoadHostessState(h);
                        roster.Add(h);
                    }
                }
            }
            LoadActiveLineupFromPrefs();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool DebugSpawnCustomerOfTier(CustomerTier tier)
        {
            if (!isShiftRunning) return false;
            TableController best = null;
            for (int i = 0; i < tables.Count; i++)
            {
                var t = tables[i];
                if (t == null || !t.gameObject.activeInHierarchy || t.currentState != TableState.Empty) continue;
                if (best == null || t.lastClearedTime < best.lastClearedTime)
                    best = t;
            }
            if (best == null) return false;
            best.SeatCustomer(GenerateCustomer(tier));
            return true;
        }

        public int DebugFillAllTablesWithGuests()
        {
            if (!isShiftRunning) return 0;
            int spawned = 0;
            for (int i = 0; i < tables.Count; i++)
            {
                var t = tables[i];
                if (t == null || !t.gameObject.activeInHierarchy || t.currentState != TableState.Empty) continue;
                t.SeatCustomer(GenerateRandomCustomer());
                spawned++;
            }
            return spawned;
        }

        public void DebugInstantWinShift()
        {
            if (!isShiftRunning) return;
            int goal = IsValidRival(activeRival) ? activeRival.targetRevenue : 300000;
            if (totalShiftRevenue < goal) totalShiftRevenue = goal;
            if (lastShiftNetProfit <= 0) lastShiftNetProfit = goal;
            if (shiftGuestsServed < 6) shiftGuestsServed = 6;
            EndShift();
        }
#endif

        public void LoadActiveLineupFromPrefs()
        {
            activeLineupIds.Clear();
            bool hasSavedKey = (progression != null && progression.hasCustomLineup) || PlayerPrefs.HasKey("KOC_ActiveLineup");
            if (progression != null && progression.hasCustomLineup)
            {
                foreach (var tid in progression.activeLineupIds)
                {
                    if (!string.IsNullOrEmpty(tid) && roster.Exists(h => h != null && h.id == tid) && !activeLineupIds.Contains(tid))
                    {
                        activeLineupIds.Add(tid);
                        if (activeLineupIds.Count >= MaxStandbyLineup) break;
                    }
                }
            }
            else
            {
                string saved = PlayerPrefs.GetString("KOC_ActiveLineup", "");
                if (!string.IsNullOrEmpty(saved))
                {
                    foreach (var id in saved.Split(','))
                    {
                        string tid = id.Trim();
                        if (!string.IsNullOrEmpty(tid) && roster.Exists(h => h != null && h.id == tid) && !activeLineupIds.Contains(tid))
                        {
                            activeLineupIds.Add(tid);
                            if (activeLineupIds.Count >= MaxStandbyLineup) break;
                        }
                    }
                }
            }
            if (!hasSavedKey && activeLineupIds.Count == 0)
            {
                for (int i = 0; i < roster.Count && activeLineupIds.Count < MaxStandbyLineup; i++)
                    if (roster[i] != null && !activeLineupIds.Contains(roster[i].id))
                        activeLineupIds.Add(roster[i].id);
            }
        }

        public void SaveActiveLineupToPrefs()
        {
            if (progression != null)
            {
                progression.activeLineupIds = new List<string>(activeLineupIds);
                progression.hasCustomLineup = true;
                progression.SaveGame();
            }
            else
            {
                PlayerPrefs.SetString("KOC_ActiveLineup", string.Join(",", activeLineupIds));
                PlayerPrefs.Save();
            }
        }

        public bool IsInActiveLineup(string id) => !string.IsNullOrEmpty(id) && activeLineupIds.Contains(id);

        public bool ToggleActiveLineup(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (activeLineupIds.Contains(id))
            {
                activeLineupIds.Remove(id);
                SaveActiveLineupToPrefs();
                return true;
            }
            if (activeLineupIds.Count >= MaxStandbyLineup) return false;
            activeLineupIds.Add(id);
            SaveActiveLineupToPrefs();
            return true;
        }

        public bool RemoveFromActiveLineup(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= activeLineupIds.Count) return false;
            activeLineupIds.RemoveAt(slotIndex);
            SaveActiveLineupToPrefs();
            return true;
        }

        public List<HostessData> GetActiveStandbyRoster()
        {
            if (activeLineupIds.Count == 0) LoadActiveLineupFromPrefs();
            var result = new List<HostessData>(MaxStandbyLineup);
            for (int i = 0; i < activeLineupIds.Count && result.Count < MaxStandbyLineup; i++)
            {
                var h = roster.Find(x => x != null && x.id == activeLineupIds[i]);
                if (h != null) result.Add(h);
            }
            return result;
        }
    }
}
