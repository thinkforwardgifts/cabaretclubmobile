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
        [NonSerialized] public bool lastShiftRivalWon = false;
        [NonSerialized] public string lastShiftRivalClubName = "";
        [NonSerialized] public int lastShiftRivalTargetRevenue = 0;
        [NonSerialized] public int lastShiftRivalWinBonus = 0;
        [NonSerialized] public List<ShiftHostessResult> lastShiftHostessResults = new List<ShiftHostessResult>();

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
        private float closingSequenceTimer = 0f;

        /// <summary>True only for genuine Boss/Rival League encounters (ignores Unity-serialized empty RivalLeagueData instances).</summary>
        public static bool IsValidRival(RivalLeagueData rival)
        {
            return rival != null
                && (!string.IsNullOrEmpty(rival.id) || !string.IsNullOrEmpty(rival.clubName))
                && rival.targetRevenue > 0;
        }

        // Per-hostess shift tracking for between-shift fatigue rotation & Yakuza 0 sales milestones!
        private readonly HashSet<string> hostessesWorkedThisShift = new HashSet<string>();
        private readonly Dictionary<string, int> hostessShiftSales = new Dictionary<string, int>();
        private readonly Dictionary<string, int> hostessLastMilestone = new Dictionary<string, int>();
        private int clubLastMilestone = 0;

        public event Action<string> OnClubLogMessage;

        public void LogClubEvent(string msg)
        {
            if (!string.IsNullOrEmpty(msg))
                OnClubLogMessage?.Invoke(msg);
        }

        public const int MaxStandbyLineup = 8;
        public static bool AllRecruitsUnlockedForTesting = true;
        public List<HostessData> roster = new List<HostessData>();
        public List<string> activeLineupIds = new List<string>();
        private float spawnTimer = 0f;

        public event Action<int> OnRevenueChanged;
        public event Action<float> OnShiftEnded;

        private void Awake()
        {
            Time.timeScale = 1f;
            // Enforce landscape orientation on mobile devices
            Screen.orientation = ScreenOrientation.LandscapeLeft;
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

        private Club3DCameraController cachedCamCtrl;

        private void Start()
        {
            SyncRecruitedHostessesFromProgression();
            cachedCamCtrl = FindAnyObjectByType<Club3DCameraController>();
            ConfigureActiveTables();

            if (floorScrollController != null)
                floorScrollController.RegisterTables(tables);
        }

        public void ConfigureActiveTables()
        {
            int maxTables = tierConfig != null ? tierConfig.ActiveMaxTables : 6;
            for (int i = 0; i < tables.Count; i++)
            {
                if (tables[i] == null) continue;
                bool shouldEnable = i < maxTables;
                tables[i].gameObject.SetActive(shouldEnable);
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
            shiftTroubleCount = 0;
            maxTroublesPerShift = IsValidRival(activeRival) ? 3 : ((progression != null && progression.shiftsCompleted < 2) ? 1 : 2);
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

            // Apply Between-Shift Fatigue Condition: Ecstatic (0) = 100% HP, Normal (1) = 85% HP, Tired (2+) = 65% HP!
            for (int i = 0; i < roster.Count; i++)
            {
                var h = roster[i];
                if (h == null) continue;
                int fatigue = PlayerPrefs.GetInt($"KOC_Fatigue_{h.id}", 0);
                float startRatio = fatigue >= 2 ? 0.65f : fatigue == 1 ? 0.85f : 1.0f;
                h.currentStamina = h.maxStamina * startRatio;
            }

            foreach (var table in tables)
                if (table != null) table.ClearTable();

            // Staggered opening arrival: first guest enters right as the doors open, second guest follows ~4.8-6.0s later
            // (never dumping multiple guests through the doorway on the same frame!)
            TrySpawnCustomer();
            spawnTimer = UnityEngine.Random.Range(4.8f, 6.2f);

            var shiftLeague = activeRival ?? progression?.GetCurrentDistrictLeague();
            ClubProgressionManager.GetLeagueVibePriorities(shiftLeague, out var lTrait1, out var lTrait2, out var lSvc1, out _);
            string leagueLabel = shiftLeague != null ? shiftLeague.leagueTitle : "Standard District";
            OnClubLogMessage?.Invoke($"<color=#F2CE6B>Tonight's Trend ({leagueLabel}): {lTrait1} & {lTrait2} vibes / {lSvc1} service in demand!</color>");

            OnRevenueChanged?.Invoke(totalShiftRevenue);
        }

        /// <summary>
        /// Computes staggered guest arrival interval scaled by total Fan count (with natural ±16% cadence jitter):
        /// - 0..149 Fans (Starter Club):   ~12.5s - 14.0s (calm onboarding pace)
        /// - 150..399 Fans (Growing Club): ~9.8s - 12.5s
        /// - 400..999 Fans (Popular Spot): ~7.2s - 9.8s
        /// - 1000..2500+ Fans (Hit Club):  ~5.2s - 7.2s
        /// </summary>
        public float GetFanScaledSpawnInterval()
        {
            int fans = progression != null ? Mathf.Max(0, progression.totalFans) : 100;
            float baseInterval;
            if (fans < 150)       baseInterval = Mathf.Lerp(14.0f, 12.5f, fans / 150f);
            else if (fans < 400)  baseInterval = Mathf.Lerp(12.5f, 9.8f, (fans - 150f) / 250f);
            else if (fans < 1000) baseInterval = Mathf.Lerp(9.8f, 7.2f, (fans - 400f) / 600f);
            else                  baseInterval = Mathf.Lerp(7.2f, 5.2f, Mathf.Clamp01((fans - 1000f) / 1500f));

            return Mathf.Max(3.5f, baseInterval * UnityEngine.Random.Range(0.84f, 1.16f));
        }

        private void Update()
        {
            if (!isShiftRunning)
                return;

            if (cachedCamCtrl == null) cachedCamCtrl = FindAnyObjectByType<Club3DCameraController>();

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

            // Authentic Yakuza 0 Booth-Zoom Clock Rule:
            // Keep Time.timeScale = 1f so 3D VRoid animations, VRM facial expressions, VFX & tabletop physics run live,
            // while freezing the 3-minute shift clock & background table timers whenever zoomed into a booth popup!
            if (cachedCamCtrl != null && cachedCamCtrl.IsZoomedIntoBooth)
                return;

            float dt = Time.deltaTime;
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

            // Last Order arrival cutoff: halt new guest arrivals with <= 25s remaining
            if (!isLastOrderMode && shiftTimeRemaining > 25f)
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
                    h.currentStamina = Mathf.Min(h.maxStamina, h.currentStamina + dt * 4.5f);
            }

            float decorMult = progression != null ? 1f + progression.GetUpgradeLevel("decor") * 0.15f : 1f;
            float decayMult = progression != null ? Mathf.Max(0.25f, 1f - progression.GetUpgradeLevel("ambiance") * 0.15f) : 1f;
            float stamMult  = progression != null ? Mathf.Max(0.25f, 1f - progression.GetUpgradeLevel("spa") * 0.15f) : 1f;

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
                    bool canFloorAllowRowdy = rowdyFloorCooldown <= 0f && shiftTroubleCount < maxTroublesPerShift && !HasActiveRowdyTable();
                    table.Tick(dt, isFeverActive, activeFeverMult, decorMult, decayMult, stamMult, activeFeverLevel, canFloorAllowRowdy);
                }
            }

            if (floorScrollController != null)
                floorScrollController.UpdateOffscreenAlerts();
        }

        private void EndFeverImmediately()
        {
            isFeverActive = false;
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

            FindAnyObjectByType<CabaretClub.UI.HandSignalPopupUI>()?.Close();
            FindAnyObjectByType<CabaretClub.UI.CheckoutPopupUI>()?.Close();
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

        public void ActivateFever()
        {
            if (!isShiftRunning || isClosingShift || shiftTimeRemaining <= 0f || feverGauge < 100f || isFeverActive)
                return;

            int lv = feverGauge >= 300f ? 3 : feverGauge >= 200f ? 2 : 1;
            activeFeverLevel = lv;
            activeFeverMult = lv == 3 ? 2.2f : lv == 2 ? 1.8f : 1.5f;
            feverGauge = 0f;
            isFeverActive = true;
            int soundLvl = progression != null ? progression.GetUpgradeLevel("sound") : 0;
            feverTimeRemaining = 15f + soundLvl * 3f;

            // Authentic Yakuza 0 3-Tier Fever Targeting: Lv.1 = 2 tables, Lv.2 = 4 tables, Lv.3 = ALL active tables!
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
            OnClubLogMessage?.Invoke($"<color=#F5D033>FEVER TIME Lv.{lv}! Guests put in fever!</color>");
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

        private void TrySpawnCustomer()
        {
            // Prefer the empty table that has been empty longest for even floor distribution
            TableController best = null;
            for (int i = 0; i < tables.Count; i++)
            {
                var t = tables[i];
                if (t == null || !t.gameObject.activeInHierarchy || t.currentState != TableState.Empty) continue;
                if (best == null || t.lastClearedTime < best.lastClearedTime)
                    best = t;
            }
            if (best != null)
                best.SeatCustomer(GenerateRandomCustomer());
        }

        private CustomerData GenerateRandomCustomer()
        {
            // 1. Dynamic Vibe Priorities governed by current League (never locked to tier or occupation!)
            var districtLeague = activeRival ?? progression?.GetCurrentDistrictLeague();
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

            // 2. Roll Customer Wealth Tier scaled by Club Fans, then pick a random Occupation within that Tier
            int fans = progression != null ? progression.totalFans : 100;
            float roll = UnityEngine.Random.value;

            CustomerTier tier = CustomerTier.Poor;
            if (fans >= 800 && roll > 0.85f)       tier = CustomerTier.MegaRich;
            else if (fans >= 250 && roll > 0.55f)  tier = CustomerTier.Wealthy;
            else if (roll > 0.45f)                 tier = CustomerTier.Average;

            var matchingProfiles = new List<OccupationProfile>();
            var allOccs = CustomerData.AllOccupations;
            for (int i = 0; i < allOccs.Length; i++)
            {
                if (allOccs[i].tier == tier)
                    matchingProfiles.Add(allOccs[i]);
            }
            if (matchingProfiles.Count == 0)
                matchingProfiles.Add(allOccs[0]);

            var occ = matchingProfiles[UnityEngine.Random.Range(0, matchingProfiles.Count)];
            string portKey = $"cust_{occ.portraitIndex:00}";

            // 12% chance for a Specific Hostess REQUEST! guest nominating a roster hostess
            string reqId = null;
            string reqName = null;
            if (roster.Count > 0 && UnityEngine.Random.value < 0.12f)
            {
                int pick = UnityEngine.Random.Range(0, Mathf.Min(8, roster.Count));
                reqId = roster[pick].id;
                reqName = roster[pick].displayName;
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
            if (!isFeverActive)
                feverGauge = Mathf.Min(300f, feverGauge + 36f); // +12% Fever bonus per correct hand signal
        }

        private void HandleHandSignalMissed(TableController table)
        {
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
            int cover = customer != null ? customer.tier switch
            {
                CustomerTier.MegaRich => 25000,
                CustomerTier.Wealthy  => 15000,
                CustomerTier.Average  => 8000,
                _                     => 5000
            } : 5000;
            shiftCoverCharges += cover;
            shiftFoodBevCost += 1200; // Complimentary table ice, mixer & oshibori overhead per guest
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
                feverGauge = Mathf.Min(300f, feverGauge + 25f * (1f + soundLvl * 0.2f));
            }

            // Per-hostess & club sales milestone callouts (authentic Yakuza 0 Event Log!) + Level-Up XP Placeholder
            if (amount > 0 && table != null && table.assignedHostess != null)
            {
                table.assignedHostess.AddShiftExperiencePlaceholder(amount);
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

            // Calculate Yakuza 0 itemized overhead: Staff Costs (hostess pay), Club Rent, Food & Beverage Cost
            int totalWages = 0;
            for (int i = 0; i < roster.Count; i++)
            {
                var h = roster[i];
                if (h != null && hostessesWorkedThisShift.Contains(h.id))
                    totalWages += Mathf.Max(5000, h.hourlyWage * 10);
            }

            int activeTableCount = tierConfig != null ? tierConfig.ActiveMaxTables : 6;
            int rentCost = activeTableCount * 3500;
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
                int talkBefore = h.GetEffectiveServiceStat(ServiceStat.Talk);
                int partyBefore = h.GetEffectiveServiceStat(ServiceStat.Party);
                int loveBefore = h.GetEffectiveServiceStat(ServiceStat.Love);
                int skillBefore = h.GetEffectiveServiceStat(ServiceStat.Skill);
                float hpBefore = h.maxStamina;

                // Ensure active cast always earn baseline shift XP even on quieter shifts
                if (worked) h.AddShiftExperiencePlaceholder(Mathf.Max(25000, sales / 2));
                h.ApplyXpAndCheckLevelUps();
                h.SaveProgressToPrefs();

                lastShiftHostessResults.Add(new ShiftHostessResult
                {
                    hostessId = h.id,
                    displayName = h.displayName,
                    sales = sales,
                    worked = worked,
                    prevLevel = prevLv,
                    newLevel = h.level,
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

            // Update Between-Shift Fatigue Condition for every roster hostess!
            // Worked -> +1 fatigue (+2 if finished < 25% HP); Rested off-floor -> recovers to 0 (Ecstatic)!
            for (int i = 0; i < roster.Count; i++)
            {
                var h = roster[i];
                if (h == null) continue;
                int prevFatigue = PlayerPrefs.GetInt($"KOC_Fatigue_{h.id}", 0);
                int nextFatigue;
                if (hostessesWorkedThisShift.Contains(h.id))
                {
                    float hpRatio = h.maxStamina > 0f ? h.currentStamina / h.maxStamina : 1f;
                    nextFatigue = Mathf.Min(2, prevFatigue + (hpRatio < 0.25f ? 2 : 1));
                }
                else
                {
                    nextFatigue = 0; // Full shift of rest restores Ecstatic condition!
                }
                PlayerPrefs.SetInt($"KOC_Fatigue_{h.id}", nextFatigue);
            }
            PlayerPrefs.Save();

            bool hadRival = IsValidRival(activeRival);
            lastShiftHadRival = hadRival;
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
                if (totalShiftRevenue > progression.bestShiftRecord)
                    progression.bestShiftRecord = totalShiftRevenue;
                if (hadRival && totalShiftRevenue >= activeRival.targetRevenue)
                {
                    activeRival.defeated = true;
                    lastShiftRivalWon = true;
                    progression.clubCash += activeRival.winBonus;
                    progression.totalFans += 80;
                }
                lastShiftFansAfter = progression.totalFans;
                activeRival = null;
                progression.SaveGame();
            }
            else
            {
                lastShiftFansAfter = shiftFansStart;
            }
            OnShiftEnded?.Invoke(totalShiftRevenue);
        }

        private void LoadRosterFromJson()
        {
            TextAsset jsonFile = Resources.Load<TextAsset>("Data/hostesses");
            if (jsonFile == null)
                return;

            var wrapper = JsonUtility.FromJson<HostessRosterWrapper>(jsonFile.text);
            if (wrapper != null && wrapper.hostesses != null)
            {
                roster = wrapper.hostesses;
                for (int i = 0; i < roster.Count; i++)
                    roster[i]?.LoadProgressFromPrefs();
                SyncRecruitedHostessesFromProgression();
            }
        }

        public void SyncRecruitedHostessesFromProgression()
        {
            if (AllRecruitsUnlockedForTesting)
            {
                foreach (var p in RecruitRosterCatalog.AllRecruits)
                {
                    if (p == null || roster.Exists(h => h != null && h.id == p.id)) continue;
                    var h = RecruitRosterCatalog.CreateHostessData(p);
                    h.LoadProgressFromPrefs();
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
                        h.LoadProgressFromPrefs();
                        roster.Add(h);
                    }
                }
            }
            LoadActiveLineupFromPrefs();
        }

        public void LoadActiveLineupFromPrefs()
        {
            activeLineupIds.Clear();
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
            if (activeLineupIds.Count == 0)
            {
                for (int i = 0; i < roster.Count && activeLineupIds.Count < MaxStandbyLineup; i++)
                    if (roster[i] != null && !activeLineupIds.Contains(roster[i].id))
                        activeLineupIds.Add(roster[i].id);
            }
        }

        public void SaveActiveLineupToPrefs()
        {
            PlayerPrefs.SetString("KOC_ActiveLineup", string.Join(",", activeLineupIds));
            PlayerPrefs.Save();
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
