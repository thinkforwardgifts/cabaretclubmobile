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

        [Header("Runtime State")]
        public bool isShiftRunning = false;
        public bool isLastOrderMode = false;
        public float shiftTimeRemaining = 0f;
        public int totalShiftRevenue = 0;
        public float feverGauge = 0f; // 0..300 (Lv.1 / Lv.2 / Lv.3)
        public bool isFeverActive = false;
        public float feverTimeRemaining = 0f;
        public float activeFeverMult = 1.5f;
        public RivalLeagueData activeRival;
        private float sabotageTimer = 20f;

        public List<HostessData> roster = new List<HostessData>();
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

            LoadRosterFromJson();
        }

        private Club3DCameraController cachedCamCtrl;

        private void Start()
        {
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
                if (shouldEnable)
                {
                    tables[i].OnTablePayout += HandleTablePayout;
                    tables[i].OnHandSignalCorrect += HandleHandSignalCorrect;
                }
            }
        }

        public void StartShift()
        {
            isShiftRunning = true;
            isLastOrderMode = false;
            shiftTimeRemaining = shiftDurationSeconds;
            totalShiftRevenue = 0;
            feverGauge = 0f;
            isFeverActive = false;
            spawnTimer = 1.5f; // Spawn first guest quickly

            foreach (var table in tables)
                if (table != null) table.ClearTable();

            // Immediately seat 2 opening guests so the club is alive from second 0 (like Yakuza 0)
            TrySpawnCustomer();
            TrySpawnCustomer();
            spawnTimer = 4.0f;

            OnRevenueChanged?.Invoke(totalShiftRevenue);
        }

        private void Update()
        {
            if (!isShiftRunning)
                return;

            // Exact Yakuza 0 rule: pause shift clock & table timers while zoomed into a Hand Signal or Checkout menu
            if (cachedCamCtrl != null && cachedCamCtrl.IsZoomedIntoBooth)
                return;

            float dt = Time.deltaTime;
            if (!isLastOrderMode)
            {
                shiftTimeRemaining -= dt;
                if (shiftTimeRemaining <= 0f)
                {
                    shiftTimeRemaining = 0f;
                    isLastOrderMode = true;
                }
            }

            if (isFeverActive)
            {
                feverTimeRemaining -= dt;
                if (feverTimeRemaining <= 0f)
                    isFeverActive = false;
            }

            // Last Order arrival cutoff: halt new guest arrivals with <= 25s remaining
            if (!isLastOrderMode && shiftTimeRemaining > 25f)
            {
                spawnTimer -= dt;
                if (spawnTimer <= 0f)
                {
                    TrySpawnCustomer();
                    spawnTimer = customerSpawnInterval;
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

            if (activeRival != null)
            {
                sabotageTimer -= dt;
                if (sabotageTimer <= 0f)
                {
                    sabotageTimer = 22f;
                    var active = tables.FindAll(t => t.gameObject.activeInHierarchy && t.currentState == TableState.ActiveService);
                    if (active.Count > 0)
                        active[UnityEngine.Random.Range(0, active.Count)].TriggerSabotage();
                }
            }

            foreach (var table in tables)
            {
                if (table.gameObject.activeInHierarchy)
                    table.Tick(dt, isFeverActive, activeFeverMult, decorMult, decayMult, stamMult);
            }

            if (floorScrollController != null)
                floorScrollController.UpdateOffscreenAlerts();

            if (isLastOrderMode && !tables.Exists(t => t.gameObject.activeInHierarchy && t.currentState != TableState.Empty))
            {
                EndShift();
            }
        }

        public void ActivateFever()
        {
            if (feverGauge < 100f || isFeverActive)
                return;

            int lv = feverGauge >= 300f ? 3 : feverGauge >= 200f ? 2 : 1;
            activeFeverMult = lv == 3 ? 2.2f : lv == 2 ? 1.8f : 1.5f;
            feverGauge = 0f;
            isFeverActive = true;
            int soundLvl = progression != null ? progression.GetUpgradeLevel("sound") : 0;
            feverTimeRemaining = 15f + soundLvl * 3f;

            int maxTables = lv == 3 ? 12 : lv == 2 ? 4 : 2;
            foreach (var table in tables)
            {
                if (maxTables > 0 && table.gameObject.activeInHierarchy &&
                    (table.currentState == TableState.ActiveService || table.currentState == TableState.NeedsAttention))
                {
                    table.customerMood = 100f;
                    table.currentState = TableState.ActiveService;
                    maxTables--;
                }
            }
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
            int traitCount = Enum.GetValues(typeof(AppealTrait)).Length;
            AppealTrait trait = (AppealTrait)UnityEngine.Random.Range(0, traitCount);

            int fans = progression != null ? progression.totalFans : 100;
            float roll = UnityEngine.Random.value;

            CustomerTier tier = CustomerTier.Poor;
            if (fans >= 800 && roll > 0.85f)       tier = CustomerTier.MegaRich;
            else if (fans >= 250 && roll > 0.55f)  tier = CustomerTier.Wealthy;
            else if (roll > 0.45f)                 tier = CustomerTier.Average;

            // Pick from all 20 authentic Yakuza 0 customer archetypes matching wealth tier
            CustomerArchetype arch = tier switch
            {
                CustomerTier.MegaRich => (CustomerArchetype)(new[] { 11, 12, 13, 15 }[UnityEngine.Random.Range(0, 4)]),
                CustomerTier.Wealthy  => (CustomerArchetype)(new[] { 7, 9, 14, 16, 17 }[UnityEngine.Random.Range(0, 5)]),
                CustomerTier.Average  => (CustomerArchetype)(new[] { 0, 2, 3, 5, 6, 8, 10, 19 }[UnityEngine.Random.Range(0, 8)]),
                _                     => (CustomerArchetype)(new[] { 1, 4, 18 }[UnityEngine.Random.Range(0, 3)])
            };
            string archName = arch switch
            {
                CustomerArchetype.YoungSalaryman     => "Young Salaryman",
                CustomerArchetype.OverworkedClerk    => "Overworked Clerk",
                CustomerArchetype.CheerfulSalesRep   => "Cheerful Sales Rep",
                CustomerArchetype.QuietAccountant    => "Quiet Accountant",
                CustomerArchetype.TiredOfficeWorker  => "Tired Office Worker",
                CustomerArchetype.FriendlyParty      => "Friendly Party Guest",
                CustomerArchetype.Mid30sBusinessman  => "Section Chief",
                CustomerArchetype.RealEstateBroker   => "Real Estate Broker",
                CustomerArchetype.MediaProducer      => "Media Producer",
                CustomerArchetype.BankingManager     => "Banking Manager",
                CustomerArchetype.RegionalBuyer      => "Regional Buyer",
                CustomerArchetype.FlashySpender      => "Flashy Spender",
                CustomerArchetype.IvoryPlayboy       => "Nightlife Playboy",
                CustomerArchetype.SternHighRoller    => "Stern High-Roller",
                CustomerArchetype.NightclubInvestor  => "Club Investor",
                CustomerArchetype.OlderDistinguished => "Corporate Chairman",
                CustomerArchetype.ArtsPatron         => "Arts Patron",
                CustomerArchetype.RetiredPresident   => "Retired President",
                CustomerArchetype.DrunkRegular       => "Relaxed Regular",
                CustomerArchetype.HardboiledRegular  => "Hard-Boiled Regular",
                _                                    => "Guest"
            };
            int portIdx = arch switch
            {
                CustomerArchetype.YoungSalaryman or CustomerArchetype.CheerfulSalesRep or CustomerArchetype.QuietAccountant => 1,
                CustomerArchetype.Mid30sBusinessman or CustomerArchetype.RealEstateBroker or CustomerArchetype.MediaProducer or CustomerArchetype.BankingManager or CustomerArchetype.RegionalBuyer => 2,
                CustomerArchetype.FlashySpender or CustomerArchetype.IvoryPlayboy or CustomerArchetype.NightclubInvestor => 3,
                CustomerArchetype.OlderDistinguished or CustomerArchetype.ArtsPatron or CustomerArchetype.RetiredPresident => 4,
                CustomerArchetype.TiredOfficeWorker or CustomerArchetype.OverworkedClerk => 5,
                CustomerArchetype.FriendlyParty => 6,
                CustomerArchetype.SternHighRoller or CustomerArchetype.HardboiledRegular => 7,
                _ => 8
            };
            string portKey = $"cust_{portIdx:00}";

            int baseSpend = tier switch
            {
                CustomerTier.MegaRich => 9500,
                CustomerTier.Wealthy  => 4200,
                CustomerTier.Average  => 1800,
                _                     => 900
            };

            int svcCount = Enum.GetValues(typeof(ServiceStat)).Length;
            ServiceStat prefSvc = (ServiceStat)UnityEngine.Random.Range(0, svcCount);
            bool longSess = UnityEngine.Random.value > 0.55f;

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
                customerName = archName,
                archetype = arch,
                portraitKey = portKey,
                tier = tier,
                preferredTrait = trait,
                preferredService = prefSvc,
                isLongSession = longSess,
                requestedHostessId = reqId,
                requestedHostessName = reqName,
                patienceSeconds = tier == CustomerTier.MegaRich ? 16f : 20f,
                baseSpendPerMinute = longSess ? Mathf.RoundToInt(baseSpend * 1.4f) : baseSpend
            };
        }

        private void HandleHandSignalCorrect(TableController table)
        {
            if (!isFeverActive)
                feverGauge = Mathf.Min(300f, feverGauge + 36f); // +12% Fever bonus per correct hand signal
        }

        private void HandleTablePayout(TableController table, int amount)
        {
            totalShiftRevenue += amount;
            if (progression != null)
            {
                progression.clubCash += amount;
                progression.BumpChallenge("c5", amount);
            }
            if (amount > 0 && !isFeverActive)
            {
                int soundLvl = progression != null ? progression.GetUpgradeLevel("sound") : 0;
                feverGauge = Mathf.Min(300f, feverGauge + 25f * (1f + soundLvl * 0.2f));
            }
            OnRevenueChanged?.Invoke(totalShiftRevenue);
        }

        private void EndShift()
        {
            isShiftRunning = false;
            if (progression != null)
            {
                progression.shiftsCompleted++;
                progression.BumpChallenge("c2", 1);
                if (totalShiftRevenue > progression.bestShiftRecord)
                    progression.bestShiftRecord = totalShiftRevenue;
                if (activeRival != null && totalShiftRevenue >= activeRival.targetRevenue)
                {
                    activeRival.defeated = true;
                    progression.clubCash += activeRival.winBonus;
                }
                activeRival = null;
                progression.SaveGame();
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
                roster = wrapper.hostesses;
        }
    }
}
