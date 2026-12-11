using System;
using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.Floor
{
    public enum TableState
    {
        Empty,
        WaitingForHostess,
        ActiveService,
        NeedsAttention, // Hand signal or trouble
        ReadyToCheckout
    }

    public enum ClubWing
    {
        Left = 0,  // Tables 1-6 (Free + Paid)
        Right = 1  // Tables 7-12 (Paid Expansion)
    }

    public enum DrinkOrderState
    {
        None,
        Requested,
        Served,
        Expired
    }

    public enum DrinkServeOutcome
    {
        PerfectMatch,
        WrongItem,
        OutOfStock,
        Expired,
        NoOrder
    }

    public struct DrinkServeResult
    {
        public DrinkServeOutcome outcome;
        public string requestedId;
        public string attemptedId;
        public int payoutAmount;
        public int bonusTip;
        public float moodDelta;
        public float feverDelta;
        public int newStreak;
    }

    /// <summary>
    /// Represents a single table on the club floor.
    /// Tracks customer patience, assigned hostess, hand-signal requests, and alert state.
    /// </summary>
    public class TableController : MonoBehaviour
    {
        [Header("Table Identity")]
        public int tableNumber = 1;
        public ClubWing wing = ClubWing.Left;

        [Header("Runtime State")]
        public TableState currentState = TableState.Empty;
        public CustomerData currentCustomer;
        public HostessData assignedHostess;
        [NonSerialized] public HandSignalType? activeSignal;
        [NonSerialized] public InventoryItem activeDrinkOrder;
        [NonSerialized] public string servedBarItemId;
        [NonSerialized] public DrinkOrderState drinkOrderState = DrinkOrderState.None;
        [NonSerialized] public float drinkOrderTimeRemaining = 0f;
        [NonSerialized] public float drinkOrderDuration = 14f;
        [NonSerialized] public float drinkOrderCooldown = 0f;
        public bool isRowdyEvent = false;

        public const float UniformSessionDuration = 45f;
        public const float HelpSignalWindowSeconds = 10f;

        [Range(0f, 100f)]
        public float customerMood = 70f;
        [Range(0f, 100f)]
        public float troubleMeter = 0f;
        public float patienceRemaining = 20f;
        public float sessionTimer = 0f;
        public float sessionDuration = UniformSessionDuration;
        public float requestCooldown = 0f;
        public int signalsRemainingInSegment = 1;
        public float signalTimeRemaining = 0f;
        public bool isInFever = false;
        public float lastClearedTime = -100f;
        public float currentMatchScore = 65f;
        public bool isGuestWalkingIn = false;
        public bool isPopupOpen = false;
        public int extensionsUsed = 0;

        public event Action<TableController, int> OnTablePayout;
        public event Action<TableController> OnTableNeedsAttentionChanged;
        public event Action<TableController> OnHandSignalCorrect;
        public event Action<TableController> OnHandSignalWrong;
        public event Action<TableController> OnHandSignalMissed;
        public event Action<TableController> OnHostessSwapped;
        public event Action<TableController> OnRowdyEventStarted;
        public event Action<TableController> OnRowdyEventResolved;
        public event Action<TableController> OnGuestWalkedOutUnhappy;
        public event Action<TableController> OnDrinkOrderChanged;
        public event Action<TableController, DrinkServeResult> OnDrinkServed;

        /// <summary>True ONLY once the customer has physically reached the booth and sat down.</summary>
        public bool CanAcceptHostess =>
            !isGuestWalkingIn &&
            currentCustomer != null &&
            (currentState == TableState.WaitingForHostess || currentState == TableState.ActiveService);

        public bool HasUrgentIssue =>
            (!isGuestWalkingIn && currentState == TableState.WaitingForHostess) ||
            currentState == TableState.NeedsAttention ||
            (currentState == TableState.ActiveService && customerMood < 35f);

        /// <summary>
        /// Unified 8-Stat Hostess Compatibility Formula:
        /// - 50% Effective Service Skill (Talk / Party / Love / Skill — upgraded via Level-Up placeholder)
        /// - 50% Effective Look Appeal (Sexy / Beauty / Cute / Funny — default 1-Good/2-Mediocre/1-Bad + Outfit/Dressing-Room placeholder)
        /// - Enforces strict weakness caps when a hostess hits her 1 Bad stat (&lt;38) unless nominated!
        /// Returns 0..100 (&gt;=76 DoubleCircle ◎, 60..75 Circle ○, 42..59 Triangle △, &lt;42 Cross ✕).
        /// </summary>
        public static float EvaluateMatchScore(HostessData hostess, CustomerData customer, int rosterIndex = 0)
        {
            if (hostess == null || customer == null || hostess.stats == null) return 0f;

            float looksScore = hostess.GetEffectiveLookAppeal(customer.preferredTrait);
            float svcScore   = hostess.GetEffectiveServiceStat(customer.preferredService);
            // Scale Lv.1..30 service stats (14..44 at Lv.1, up to 100 at Lv.30) onto 0..100 compatibility scale
            float scaledSvc  = Mathf.Min(100f, svcScore * 1.45f + 16f);
            float baseMatch  = (0.50f * scaledSvc) + (0.50f * looksScore);

            float reqBonus = (!string.IsNullOrEmpty(customer.requestedHostessId) && customer.requestedHostessId == hostess.id) ? 35f : 0f;
            float hpRatio  = hostess.maxStamina > 0f ? hostess.currentStamina / hostess.maxStamina : 1f;
            float hpFactor = hpRatio >= 0.50f ? 1.0f : hpRatio >= 0.25f ? 0.85f : 0.65f;

            float finalScore = Mathf.Clamp((baseMatch + reqBonus) * hpFactor, 0f, 100f);

            // Enforce specialization rule (unless personally requested):
            // Bad look (<38) or bad service (<20 at Lv.1 scale) caps compatibility unless compensated by stronger half!
            if (reqBonus <= 0f)
            {
                bool badLook = looksScore < 38f;
                bool badSvc  = svcScore < 20f;
                if (badLook && badSvc)
                {
                    finalScore = Mathf.Min(finalScore, 28f); // Double weakness -> severe Cross ✕
                }
                else if (badLook || badSvc)
                {
                    float strongerHalf = Mathf.Max(looksScore, scaledSvc);
                    finalScore = Mathf.Min(finalScore, strongerHalf >= 65f ? 58f : 40f);
                }
            }
            return finalScore;
        }

        public void SeatCustomer(CustomerData customer)
        {
            currentCustomer = customer;
            assignedHostess = null;
            activeSignal = null;
            activeDrinkOrder = null;
            servedBarItemId = null;
            drinkOrderState = DrinkOrderState.None;
            drinkOrderTimeRemaining = 0f;
            drinkOrderCooldown = UnityEngine.Random.Range(4f, 8f);
            isRowdyEvent = false;
            customerMood = 68f;
            troubleMeter = 0f;
            patienceRemaining = customer.patienceSeconds > 0f ? customer.patienceSeconds : 20f;
            sessionTimer = 0f;
            // Uniform session duration across all guests ("the moon running down")
            sessionDuration = UniformSessionDuration;
            // Base 1 Help hand signal per session; Lv.6+ VIP/MegaRich guests can trigger Double-Signal Rush (2 signals)!
            var gmSeat = GetGameManager();
            int regIdx = gmSeat != null ? gmSeat.GetActiveRegionIndex() : 0;
            bool isVipGuest = customer != null && (customer.tier == CustomerTier.VIP || customer.tier == CustomerTier.MegaRich);
            bool bossDouble = gmSeat != null && gmSeat.activeRivalGimmick != null && (gmSeat.activeRivalGimmick.leagueId == "r4" || gmSeat.activeRivalGimmick.leagueId == "r8");
            float doubleChance = bossDouble ? 1.0f : (regIdx >= 7 ? 0.55f : regIdx >= 5 ? 0.35f : 0f);
            bool doubleRush = isVipGuest && doubleChance > 0f && UnityEngine.Random.value < doubleChance;
            signalsRemainingInSegment = doubleRush ? 2 : 1;
            requestCooldown = doubleRush ? UnityEngine.Random.Range(7f, 15f) : UnityEngine.Random.Range(10f, 30f);
            currentMatchScore = 65f;
            extensionsUsed = 0;
            isGuestWalkingIn = true;
            isPopupOpen = false;
            currentState = TableState.WaitingForHostess;
            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        public void OnGuestFinishedWalkIn()
        {
            isGuestWalkingIn = false;
            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        public bool AssignHostess(HostessData hostess, int rosterIndex = 0)
        {
            if (!CanAcceptHostess || hostess == null || assignedHostess == hostess)
                return false;

            bool wasWaiting = currentState == TableState.WaitingForHostess;
            bool isSwap = !wasWaiting && assignedHostess != null;
            assignedHostess = hostess;
            currentState = TableState.ActiveService;

            currentMatchScore = EvaluateMatchScore(hostess, currentCustomer, rosterIndex);
            // Unified 4-Tier Compatibility -> Seating Mood Reaction:
            // >=76 DoubleCircle ◎ (+24), 60..75 Circle ○ (+10), 42..59 Triangle △ (-6), <42 Cross ✕ (-24)
            float moodDelta = currentMatchScore >= 76f ? +24f : currentMatchScore >= 60f ? +10f : currentMatchScore >= 42f ? -6f : -24f;
            if (wasWaiting && patienceRemaining < 10f) moodDelta -= 8f; // Late-response patience penalty
            customerMood = Mathf.Clamp(customerMood + moodDelta, 10f, 100f);

            // Weak matches create gentle tension without immediately spiralling into Trouble; a great match calms it!
            if (currentMatchScore < 42f)
                troubleMeter = Mathf.Clamp(troubleMeter + 10f, 0f, 95f);
            else if (currentMatchScore >= 76f)
                troubleMeter = Mathf.Max(0f, troubleMeter - 25f);

            if (isSwap)
                OnHostessSwapped?.Invoke(this);
            else if (wasWaiting)
                GetGameManager()?.RecordGuestCoverCharge(currentCustomer);

            // Phase 4A: Non-blocking Great Match Headliner 1-liner
            if (currentMatchScore >= 76f)
            {
                var gm = GetGameManager();
                gm?.TriggerHostessOneLiner(hostess, MidGameHooksCatalog.GetGreatMatchLine(hostess.id), true);
            }

            OnTableNeedsAttentionChanged?.Invoke(this);
            return true;
        }

        /// <summary>
        /// Pulls the seated hostess off this table back to Standby so she can rest or be reassigned.
        /// </summary>
        public void RemoveHostessToStandby()
        {
            if (assignedHostess == null) return;
            assignedHostess = null;
            activeSignal = null;
            activeDrinkOrder = null;
            servedBarItemId = null;
            drinkOrderState = DrinkOrderState.None;
            drinkOrderTimeRemaining = 0f;
            drinkOrderCooldown = UnityEngine.Random.Range(4f, 8f);
            isRowdyEvent = false;
            if (currentCustomer != null)
            {
                currentState = TableState.WaitingForHostess;
                patienceRemaining = Mathf.Max(patienceRemaining, 12f);
            }
            else
            {
                currentState = TableState.Empty;
            }
            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        public void TriggerSabotage()
        {
            if (currentState != TableState.ActiveService || isRowdyEvent) return;
            customerMood = Mathf.Max(10f, customerMood - 28f);
            isRowdyEvent = true;
            currentState = TableState.NeedsAttention;
            OnRowdyEventStarted?.Invoke(this);
            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        public void ResolveRowdy(int choiceIndex)
        {
            if (!isRowdyEvent) return;
            isPopupOpen = false;
            isRowdyEvent = false;
            troubleMeter = 0f;
            if (choiceIndex == 0) // Scold girl (calms guest)
            {
                customerMood = Mathf.Min(100f, customerMood + 22f);
                currentState = TableState.ActiveService;
            }
            else if (choiceIndex == 1) // Give apology gift (calms guest strongly, protects hostess HP)
            {
                customerMood = Mathf.Min(100f, customerMood + 30f);
                currentState = TableState.ActiveService;
            }
            else if (choiceIndex == 2) // Protect girl (boosts hostess morale/HP, guest leaves)
            {
                // Protect Girl shields the hostess from taking HP damage (no free heal, matching Yakuza)
                ClearTable();
            }
            else // 3 = Send guest home (clean security escort)
            {
                ClearTable();
            }
            requestCooldown = UnityEngine.Random.Range(10f, 18f);
            OnRowdyEventResolved?.Invoke(this);
            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        public void ResolveDrinkOrder(bool served)
        {
            if (activeDrinkOrder == null) return;
            if (served && activeDrinkOrder.stock > 0)
            {
                activeDrinkOrder.stock--;
                servedBarItemId = activeDrinkOrder.id;
                float moodGain = activeDrinkOrder.id == "cuban" ? 28f : (activeDrinkOrder.id == "clove" || activeDrinkOrder.id == "wine") ? 26f : 24f;
                customerMood = Mathf.Min(100f, customerMood + moodGain);
                if (activeDrinkOrder.id == "cuban" || activeDrinkOrder.id == "clove")
                    patienceRemaining += activeDrinkOrder.id == "cuban" ? 6f : 5f;
                int bonusTip = activeDrinkOrder.id == "wine" ? 3000 : activeDrinkOrder.id == "sake" ? 2000 : 0;
                GetGameManager()?.RecordFoodBevWholesaleCost(activeDrinkOrder.unitCost);
                OnTablePayout?.Invoke(this, activeDrinkOrder.sellPrice + bonusTip);
            }
            else
            {
                customerMood = Mathf.Max(0f, customerMood - 18f);
            }
            activeDrinkOrder = null;
            currentState = TableState.ActiveService;
            requestCooldown = UnityEngine.Random.Range(7f, 12f);
            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        public static int GetBonusOrderPayout(CustomerData customer, float economyScale = 0.068f)
        {
            int raw = customer != null ? customer.tier switch
            {
                CustomerTier.VIP      => 120000,
                CustomerTier.MegaRich => 75000,
                CustomerTier.Wealthy  => 40000,
                CustomerTier.Average  => 20000,
                _                     => 10000
            } : 10000;
            return Mathf.Max(400, Mathf.RoundToInt(raw * economyScale));
        }

        public int GetApologyGiftCost() =>
            currentCustomer != null && (currentCustomer.tier == CustomerTier.VIP || currentCustomer.tier == CustomerTier.MegaRich || currentCustomer.tier == CustomerTier.Wealthy)
                ? (currentCustomer.tier == CustomerTier.VIP ? 30000 : 20000) : 10000;

        public int GetCheckoutGiftCost(bool expensive)
        {
            CustomerTier tier = currentCustomer != null ? currentCustomer.tier : CustomerTier.Average;
            if (!expensive)
            {
                return tier switch
                {
                    CustomerTier.VIP      => 75000,
                    CustomerTier.MegaRich => 50000,
                    CustomerTier.Wealthy  => 35000,
                    CustomerTier.Average  => 20000,
                    _                     => 10000
                };
            }
            return tier switch
            {
                CustomerTier.VIP      => 120000,
                CustomerTier.MegaRich => 80000,
                CustomerTier.Wealthy  => 55000,
                CustomerTier.Average  => 35000,
                _                     => 25000
            };
        }

        public int GetCheckoutGiftFanGain(bool expensive)
        {
            CustomerTier tier = currentCustomer != null ? currentCustomer.tier : CustomerTier.Average;
            if (!expensive)
            {
                return tier switch
                {
                    CustomerTier.VIP      => 70,
                    CustomerTier.MegaRich => 45,
                    CustomerTier.Wealthy  => 32,
                    CustomerTier.Average  => 22,
                    _                     => 15
                };
            }
            return tier switch
            {
                CustomerTier.VIP      => 140,
                CustomerTier.MegaRich => 90,
                CustomerTier.Wealthy  => 65,
                CustomerTier.Average  => 45,
                _                     => 35
            };
        }

        public int GetGirlRewardCost() =>
            currentCustomer != null && (currentCustomer.tier == CustomerTier.VIP || currentCustomer.tier == CustomerTier.MegaRich || currentCustomer.tier == CustomerTier.Wealthy)
                ? (currentCustomer.tier == CustomerTier.VIP ? 25000 : 15000) : 10000;

        public void ResolveHandSignal(HandSignalType chosenSignal)
        {
            if (currentState != TableState.NeedsAttention || !activeSignal.HasValue)
                return;

            bool isCorrect = chosenSignal == activeSignal.Value;
            customerMood = Mathf.Clamp(customerMood + (isCorrect ? 20f : -16f), 0f, 100f);
            if (isCorrect)
            {
                troubleMeter = Mathf.Max(0f, troubleMeter - 30f);
                // Authentic Classic Cabaret "Got a bonus order!" cash payout scaled by customer tier & league economy
                float ecoScale = GetGameManager()?.GetEconomyScale() ?? 0.068f;
                int bonusOrder = GetBonusOrderPayout(currentCustomer, ecoScale);
                OnTablePayout?.Invoke(this, bonusOrder);
                OnHandSignalCorrect?.Invoke(this);
            }
            else
            {
                // Wrong hand signal builds Trouble scaled by occupation risk and triggers Red X feedback!
                float risk = currentCustomer != null ? currentCustomer.troubleMultiplier : 1.0f;
                troubleMeter = Mathf.Min(100f, troubleMeter + 18f * risk);
                GetGameManager()?.ResetHandSignalStreak();
                OnHandSignalWrong?.Invoke(this);
            }
            isPopupOpen = false;
            activeSignal = null;
            signalTimeRemaining = 0f;
            currentState = TableState.ActiveService;
            requestCooldown = UnityEngine.Random.Range(10f, 17f);

            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        public void Tick(float deltaTime, bool isFeverActive, float feverMult = 1.5f, float decorMult = 1f, float decayMult = 1f, float stamMult = 1f, int feverLevel = 0, bool canFloorAllowRowdy = true)
        {
            if (currentState == TableState.Empty)
                return;

            if (!isFeverActive)
                isInFever = false;

            if (currentState == TableState.WaitingForHostess)
            {
                // Do not penalize patience while guest is still walking in from the Grand Entrance doorway!
                if (isGuestWalkingIn) return;
                var gmPat = GetGameManager();
                float patMult = (gmPat != null && gmPat.activeRivalGimmick != null) ? gmPat.activeRivalGimmick.patienceDrainMult : 1f;
                patienceRemaining -= deltaTime * decayMult * patMult;
                if (patienceRemaining <= 10f)
                    customerMood = Mathf.Max(20f, customerMood - deltaTime * 2.2f);
                if (patienceRemaining <= 0f)
                {
                    patienceRemaining = 0f;
                    LeaveUnhappy();
                }
                return;
            }

            if (currentState == TableState.ActiveService || currentState == TableState.NeedsAttention)
            {
                sessionTimer += deltaTime;
                bool tableFever = isFeverActive && isInFever;

                // Champagne Time pauses HP drain for all working hostesses; targeted tables also heal & reset Trouble.
                if (assignedHostess != null)
                {
                    if (isFeverActive)
                    {
                        if (tableFever)
                        {
                            float healRate = feverLevel >= 3 ? 4.0f : feverLevel == 2 ? 2.0f : 0f;
                            if (healRate > 0f)
                                assignedHostess.currentStamina = Mathf.Min(assignedHostess.maxStamina, assignedHostess.currentStamina + deltaTime * healRate);
                            customerMood = Mathf.Min(100f, customerMood + deltaTime * 6f);
                            troubleMeter = 0f;
                        }
                    }
                    else
                    {
                        // Flat working drain (~0.18 HP/s) regardless of match or customer tier:
                        // Yakuza-paced stamina drain: ~45 HP over a full 3-min shift (~55% left), 2 shifts -> Tired, 3+ -> Exhausted.
                        float bondStam = MidGameHooksCatalog.GetHostessBondStaminaMult(assignedHostess);
                        assignedHostess.currentStamina = Mathf.Max(0f, assignedHostess.currentStamina - deltaTime * 0.25f * stamMult * bondStam);
                    }
                }

                // Trouble / Rowdy Meter (0..100): dialed-down baseline scaled by occupation troubleMultiplier so Trouble paces naturally across a shift!
                if (!tableFever && !isRowdyEvent && !isPopupOpen)
                {
                    float risk = currentCustomer != null ? currentCustomer.troubleMultiplier : 1.0f;
                    // 1. Lack of Compatibility with Hostess
                    if (assignedHostess != null)
                    {
                        if (currentMatchScore < 40f)
                        {
                            troubleMeter += deltaTime * 0.55f * risk * decayMult;
                        }
                        else if (currentMatchScore < 55f && customerMood < 50f)
                        {
                            troubleMeter += deltaTime * 0.22f * risk * decayMult;
                        }
                        else if (currentMatchScore >= 60f && customerMood >= 55f)
                        {
                            // Compatible hostess + pleasant mood steadily calms Trouble tension!
                            troubleMeter = Mathf.Max(0f, troubleMeter - deltaTime * 3.0f);
                        }
                    }

                    // 2. Severe Mood Down (< 32 builds Trouble; keeps weak initial matches from double-dipping)
                    if (customerMood < 32f)
                    {
                        float moodSeverity = Mathf.Clamp01((32f - customerMood) / 32f);
                        troubleMeter += deltaTime * Mathf.Lerp(0.40f, 1.35f, moodSeverity) * risk * decayMult;
                    }
                }

                // Compatibility & Effective Service Stats drive ongoing Customer Mood (unless 0% HP Burnout tanks it!)
                if (currentState == TableState.ActiveService)
                {
                    if (assignedHostess != null)
                    {
                        if (assignedHostess.currentStamina <= 0.1f && !tableFever)
                        {
                            // 0% HP Burnout Penalty: exhausted hostess can no longer sustain service!
                            customerMood = Mathf.Max(0f, customerMood - deltaTime * 5.5f * decayMult);
                        }
                        else
                        {
                            float hpEff = assignedHostess.maxStamina > 0f && (assignedHostess.currentStamina / assignedHostess.maxStamina) < 0.25f ? 0.55f : 1.0f;
                            int effTalk = assignedHostess.GetEffectiveServiceStat(ServiceStat.Talk);
                            int effLove = assignedHostess.GetEffectiveServiceStat(ServiceStat.Love);
                            int effPref = currentCustomer != null ? assignedHostess.GetEffectiveServiceStat(currentCustomer.preferredService) : effTalk;
                            float warmthFactor = (effPref * 0.50f + (effTalk + effLove) * 0.25f) / 100f; // ~0.25..0.90

                            // ◎ (>=76): climbs fast to Ecstatic; ○ (60..75): climbs steadily; △ (42..59): flat/slow; ✕ (<42): loses mood over time!
                            float moodRate;
                            if (currentMatchScore >= 76f)
                                moodRate = (1.35f + warmthFactor * 1.10f) * hpEff;
                            else if (currentMatchScore >= 60f)
                                moodRate = (0.65f + warmthFactor * 0.75f) * hpEff;
                            else if (currentMatchScore >= 42f)
                                moodRate = 0.12f * hpEff;
                            else
                            {
                                float criticMismatch = (currentCustomer != null && currentCustomer.isGoldenCritic) ? 1.45f : 1f;
                                moodRate = -0.85f * decayMult * criticMismatch;
                            }

                            customerMood = Mathf.Clamp(customerMood + deltaTime * moodRate, 0f, 100f);
                        }
                    }

                    // Track active working time for time-based XP
                    if (assignedHostess != null)
                        GetGameManager()?.RecordHostessWorkTime(assignedHostess.id, deltaTime);

                    // Help Hand Signal: ONLY once per base session (and 1 if extended), varying on time!
                    var gmTick = GetGameManager();
                    if (!(gmTick != null && gmTick.tutorialSuppressAutoEvents) && signalsRemainingInSegment > 0 && sessionTimer <= (sessionDuration - 7f))
                    {
                        float freqScale = (gmTick != null && gmTick.activeRivalGimmick != null && gmTick.activeRivalGimmick.requestFreqMult > 0f)
                            ? (1f / gmTick.activeRivalGimmick.requestFreqMult) : 1f;
                        requestCooldown -= deltaTime * freqScale;
                        if (requestCooldown <= 0f)
                        {
                            TriggerRandomHandSignal();
                        }
                    }

                    TickDrinkOrderLifecycle(deltaTime);
                }
                else if (currentState == TableState.NeedsAttention)
                {
                    // Pause mood drain and signal timeout while the player has this table's popup open!
                    if (!isPopupOpen)
                    {
                        bool isCalmAce = assignedHostess != null && (assignedHostess.id == "h1" || assignedHostess.id == "hos_01");
                        float perkCalm = isCalmAce ? 0.65f : 1f;
                        float drainRate = isRowdyEvent ? 2.6f : 1.15f;
                        customerMood -= deltaTime * drainRate * decayMult * perkCalm;

                        // 3. Missed Hand Signal (10s Classic Cabaret arcade window): flashes missed feedback, drops mood, and spikes Trouble!
                        if (!isRowdyEvent && activeSignal.HasValue)
                        {
                            signalTimeRemaining -= deltaTime;
                            if (signalTimeRemaining <= 0f)
                            {
                                var gmRisk = GetGameManager();
                                float risk = (currentCustomer != null ? currentCustomer.troubleMultiplier : 1.0f)
                                    * (gmRisk != null && gmRisk.activeRivalGimmick != null ? gmRisk.activeRivalGimmick.troubleRateMult : 1.0f);
                                activeSignal = null;
                                customerMood = Mathf.Max(0f, customerMood - 15f);
                                troubleMeter += 34f * risk;

                                OnHandSignalMissed?.Invoke(this);

                                if (troubleMeter >= 100f && canFloorAllowRowdy)
                                {
                                    troubleMeter = 0f;
                                    isRowdyEvent = true;
                                    OnRowdyEventStarted?.Invoke(this);
                                }
                                else
                                {
                                    if (troubleMeter >= 100f) troubleMeter = 95f; // Hold while another table is already Rowdy or shift cap reached!
                                    currentState = TableState.ActiveService;
                                    requestCooldown = UnityEngine.Random.Range(10f, 17f);
                                }
                                OnTableNeedsAttentionChanged?.Invoke(this);
                            }
                        }
                    }
                }

                // Check Trouble Meter threshold (strictly capped by floor cooldown, 1-active lock, & per-shift Trouble cap!)
                if (!isRowdyEvent && !isPopupOpen && !tableFever && troubleMeter >= 100f)
                {
                    if (canFloorAllowRowdy)
                    {
                        troubleMeter = 0f;
                        activeSignal = null;
                        signalTimeRemaining = 0f;
                        isRowdyEvent = true;
                        currentState = TableState.NeedsAttention;
                        OnRowdyEventStarted?.Invoke(this);
                        OnTableNeedsAttentionChanged?.Invoke(this);
                    }
                    else
                    {
                        // Hold right below threshold until the active Rowdy table on the floor is resolved
                        troubleMeter = 95f;
                    }
                }

                if (!isPopupOpen && customerMood <= 0f)
                {
                    LeaveUnhappy();
                    return;
                }

                // Never overwrite an active Help / Trouble popup mid-interaction!
                if (!isPopupOpen && currentState == TableState.ActiveService && sessionTimer >= sessionDuration)
                {
                    pendingFeverMult = tableFever ? feverMult : 1.0f;
                    pendingDecorMult = decorMult;
                    ClearActiveDrinkOrder(notify: true);
                    currentState = TableState.ReadyToCheckout;
                    OnTableNeedsAttentionChanged?.Invoke(this);
                }
            }
        }

        private float pendingFeverMult = 1.0f;
        private float pendingDecorMult = 1.0f;

        public int EstimateCurrentBill()
        {
            if (currentCustomer == null) return 0;
            // 1. Customer Mood Multiplier (0.55x unhappy -> 1.85x ecstatic)
            float moodMultiplier = Mathf.Lerp(0.55f, 1.85f, customerMood / 100f);

            // 2. Hostess Effective Service Skill & Look Appeal Multipliers (rewards both Leveling Up & Dressing Room Outfits!)
            float svcMult  = 1f;
            float lookMult = 1f;
            if (assignedHostess != null)
            {
                float matchedSvc  = assignedHostess.GetEffectiveServiceStat(currentCustomer.preferredService);
                float upsellStats = (assignedHostess.GetEffectiveServiceStat(ServiceStat.Party) + assignedHostess.GetEffectiveServiceStat(ServiceStat.Skill)) * 0.5f;
                svcMult = Mathf.Lerp(0.82f, 1.38f, Mathf.Clamp01((matchedSvc * 0.65f + upsellStats * 0.35f) / 95f));

                float matchedLook = assignedHostess.GetEffectiveLookAppeal(currentCustomer.preferredTrait);
                lookMult = Mathf.Lerp(0.88f, 1.26f, Mathf.Clamp01(matchedLook / 92f));
            }

            float nomMult = (assignedHostess != null && currentCustomer.requestedHostessId == assignedHostess.id) ? 2.0f : 1f;
            bool isRevenueAce = assignedHostess != null && (assignedHostess.id == "h2" || assignedHostess.id == "h4" || assignedHostess.id == "hos_02" || assignedHostess.id == "hos_04");
            float perkMult = isRevenueAce ? 1.15f : 1f;
            var gm = GetGameManager();
            var prog = gm != null ? gm.progression : null;
            bool isHighRoller = currentCustomer.tier == CustomerTier.Wealthy || currentCustomer.tier == CustomerTier.MegaRich || currentCustomer.tier == CustomerTier.VIP;
            float vipThemeMult = isHighRoller ? ClubDecorCatalog.GetVipTipMult(prog) : 1f;
            float bondMult = MidGameHooksCatalog.GetHostessBondSpendMult(assignedHostess)
                           * (isHighRoller ? MidGameHooksCatalog.GetHostessBondVipTipMult(assignedHostess) : 1f);
            float rivalMatchMult = 1f;
            if (gm != null && gm.activeRivalGimmick != null)
            {
                if (currentMatchScore >= 72f) rivalMatchMult = gm.activeRivalGimmick.greatMatchSpendMult;
                else if (currentMatchScore < 45f) rivalMatchMult = gm.activeRivalGimmick.mismatchSpendMult;
            }
            float criticMult = (currentCustomer.isGoldenCritic && currentMatchScore >= 72f) ? 2.5f : 1f;
            float ecoScale = gm?.GetEconomyScale() ?? 0.068f;
            return Mathf.Max(500, Mathf.RoundToInt(currentCustomer.baseSpendPerMinute * moodMultiplier * svcMult * lookMult * pendingFeverMult * pendingDecorMult * nomMult * perkMult * vipThemeMult * bondMult * rivalMatchMult * criticMult * ecoScale));
        }

        /// <summary>
        /// Attempts a Classic Cabaret session extension (max 2 per guest) driven by Customer Mood + Hostess Compatibility!
        /// </summary>
        public bool TryExtendSession()
        {
            // Strict: max 1 extension per guest (no 2nd extension), and even Mood 90+ declines 55% of the time!
            if (extensionsUsed >= 1) return false;
            float compatMod = Mathf.Clamp((currentMatchScore - 60f) * 0.002f, -0.08f, 0.05f);
            float baseChance = customerMood >= 90f ? 0.45f
                             : customerMood >= 75f ? 0.25f
                             : customerMood >= 60f ? 0.10f
                             : 0.00f;
            float acceptChance = baseChance <= 0f ? 0f : Mathf.Clamp(baseChance + compatMod, 0f, 0.45f);
            if (UnityEngine.Random.value > acceptChance) return false;
            ExtendSession();
            return true;
        }

        public void ExtendSession()
        {
            extensionsUsed++;
            // Reset the moon timer cleanly to the uniform session duration so the moon runs down smoothly again!
            sessionTimer = 0f;
            sessionDuration = UniformSessionDuration;
            pendingDecorMult *= 1.30f;

            // Extended sessions use the exact same 1-signal rule as non-extended base sessions
            signalsRemainingInSegment = 1;
            requestCooldown = UnityEngine.Random.Range(10f, 30f);

            currentState = TableState.ActiveService;
            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        private ClubGameManager cachedGameManager;

        private ClubGameManager GetGameManager()
        {
            if (cachedGameManager == null)
                cachedGameManager = ClubSceneServices.Get<ClubGameManager>();
            return cachedGameManager;
        }

        public void FinalizeCheckout(
            float bonusMult = 1.0f,
            int flatFeeDeduction = 0,
            ClubGameManager.ShiftExpenseCategory deductionCategory = ClubGameManager.ShiftExpenseCategory.GuestGift)
        {
            // Allow net negative if gift cost exceeds this table's bill so gifts always deduct full Yen cost
            int grossBill = Mathf.RoundToInt(EstimateCurrentBill() * bonusMult);
            int payout = grossBill - flatFeeDeduction;
            var gm = GetGameManager();
            if (currentCustomer != null && currentCustomer.isGoldenCritic && gm != null)
            {
                if (currentMatchScore >= 72f)
                {
                    gm.AddCheckoutFans(250);
                    gm.lastShiftGoldenCriticHeadline = "★ GOLDEN CRITIC RAVE REVIEW! +250 Club Fans & 2.5x Tip!";
                    gm.LogClubEvent("<color=#FFD766><b>★ GOLDEN CRITIC RAVE REVIEW!</b> \"Exquisite pairing—true Ginza excellence!\" (+250 Fans, 2.5× Tip)</color>");
                    gm.PlayHookVoiceClip("Audio/Voices/VIP_GoldenCritic_Praise");
                    CabaretClub.UI.MidGameHooksOverlayUI.Instance?.ShowGoldenCriticBanner(
                        "★ GOLDEN CRITIC RAVE REVIEW · +250 FANS & 2.5× TIP ★",
                        "Exquisite pairing—true Ginza excellence! You've earned my highest praise.",
                        4.2f);
                }
                else
                {
                    gm.lastShiftGoldenCriticHeadline = "★ Golden Critic visited (Mixed review — match his preferred style for 2.5x!)";
                    gm.LogClubEvent("<color=#FFAA66><b>Golden Critic:</b> \"Passable... though I expected sharper matching for Ginza.\"</color>");
                }
            }
            gm?.RecordCheckoutBreakdown(grossBill, flatFeeDeduction, deductionCategory);
            OnTablePayout?.Invoke(this, payout);
            ClearTable();
        }

        public void ForceReadyForCheckout()
        {
            if (currentState != TableState.ActiveService) return;
            sessionTimer = sessionDuration;
            pendingFeverMult = isInFever ? 1.5f : 1.0f;
            pendingDecorMult = 1.0f;
            currentState = TableState.ReadyToCheckout;
            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        public void TriggerPresetHandSignal(HandSignalType signal)
        {
            activeSignal = signal;
            signalTimeRemaining = 90f;
            currentState = TableState.NeedsAttention;
            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        private void TriggerRandomHandSignal()
        {
            if (signalsRemainingInSegment <= 0) return;
            signalsRemainingInSegment--;
            int count = Enum.GetValues(typeof(HandSignalType)).Length;
            activeSignal = (HandSignalType)UnityEngine.Random.Range(0, count);

            // Tighter response window in Platinum/Diamond/Legend districts (Lv.7-10)
            var gmSig = GetGameManager();
            int regIdx = gmSig != null ? gmSig.GetActiveRegionIndex() : 0;
            float winSec = regIdx >= 8 ? 7.5f : regIdx >= 6 ? 8.5f : HelpSignalWindowSeconds;
            if (gmSig != null && gmSig.activeRivalGimmick != null && gmSig.activeRivalGimmick.leagueId == "r8")
                winSec = Mathf.Max(6.5f, winSec - 1.0f);
            signalTimeRemaining = winSec;

            currentState = TableState.NeedsAttention;
            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        private void CompleteSession(bool isFeverActive, float feverMult, float decorMult)
        {
            float moodMultiplier = Mathf.Lerp(0.5f, 1.8f, customerMood / 100f);
            float activeFeverMult = isFeverActive ? feverMult : 1.0f;
            float svcMult = assignedHostess != null ? 1f + (assignedHostess.stats.party + assignedHostess.stats.skill) / 450f : 1f;
            float nomMult = (assignedHostess != null && currentCustomer.requestedHostessId == assignedHostess.id) ? 2.0f : 1f;
            float perkMult = (assignedHostess != null && (assignedHostess.id == "hos_02" || assignedHostess.id == "hos_04")) ? 1.20f : 1f;
            int payout = Mathf.RoundToInt(currentCustomer.baseSpendPerMinute * moodMultiplier * activeFeverMult * decorMult * svcMult * nomMult * perkMult);

            OnTablePayout?.Invoke(this, payout);
            ClearTable();
        }

        private void LeaveUnhappy()
        {
            if (currentCustomer != null && currentCustomer.isGoldenCritic)
            {
                var gm = GetGameManager();
                if (gm != null)
                {
                    gm.lastShiftGoldenCriticHeadline = "★ Golden Critic walked out unimpressed!";
                    gm.LogClubEvent("<color=#FF6677><b>Golden Critic:</b> \"Disappointing. Not quite Ginza standard...\"</color>");
                    gm.PlayHookVoiceClip("Audio/Voices/VIP_GoldenCritic_Leave");
                    CabaretClub.UI.MidGameHooksOverlayUI.Instance?.ShowGoldenCriticBanner(
                        "★ THE GOLDEN CRITIC WALKED OUT ★",
                        "Disappointing. Not quite Ginza standard... I expected sharper pairing.",
                        3.8f);
                }
            }
            OnGuestWalkedOutUnhappy?.Invoke(this);
            OnTablePayout?.Invoke(this, 0);
            ClearTable();
        }

        public void ForceBossKickOut()
        {
            if (isInFever || currentState == TableState.Empty) return;
            OnTablePayout?.Invoke(this, 0);
            ClearTable();
        }

        public void ClearTable()
        {
            currentCustomer = null;
            assignedHostess = null;
            activeSignal = null;
            activeDrinkOrder = null;
            servedBarItemId = null;
            drinkOrderState = DrinkOrderState.None;
            drinkOrderTimeRemaining = 0f;
            drinkOrderCooldown = 0f;
            signalTimeRemaining = 0f;
            signalsRemainingInSegment = 0;
            troubleMeter = 0f;
            isRowdyEvent = false;
            isPopupOpen = false;
            isInFever = false;
            currentState = TableState.Empty;
            lastClearedTime = Time.time;
            OnDrinkOrderChanged?.Invoke(this);
            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        private void ClearActiveDrinkOrder(bool notify)
        {
            bool hadOrder = activeDrinkOrder != null || drinkOrderState != DrinkOrderState.None;
            activeDrinkOrder = null;
            drinkOrderState = DrinkOrderState.None;
            drinkOrderTimeRemaining = 0f;
            if (notify && hadOrder)
                OnDrinkOrderChanged?.Invoke(this);
        }

        private static bool IsDrinkOrderTimerPaused(TableController t)
        {
            if (t == null || t.isPopupOpen || t.currentState != TableState.ActiveService) return true;
            if (CabaretClub.UI.MidShiftRestockPopupUI.IsOpen) return true;
            if (CabaretClub.UI.SpecialTrainingCinemaPlayer.IsPlaying) return true;
            return false;
        }

        private void TickDrinkOrderLifecycle(float deltaTime)
        {
            var gm = GetGameManager();
            if (gm == null || isRowdyEvent || isGuestWalkingIn) return;

            if (drinkOrderState == DrinkOrderState.Requested)
            {
                if (IsDrinkOrderTimerPaused(this)) return;
                drinkOrderTimeRemaining -= deltaTime;
                if (drinkOrderTimeRemaining <= 0f)
                {
                    string reqId = activeDrinkOrder != null ? activeDrinkOrder.id : "";
                    activeDrinkOrder = null;
                    drinkOrderState = DrinkOrderState.Expired;
                    drinkOrderTimeRemaining = 0f;
                    drinkOrderCooldown = UnityEngine.Random.Range(9f, 14f);
                    customerMood = Mathf.Max(5f, customerMood - 10f);
                    gm.ResetDrinkServeStreak();

                    var res = new DrinkServeResult
                    {
                        outcome = DrinkServeOutcome.Expired,
                        requestedId = reqId,
                        attemptedId = "",
                        moodDelta = -10f,
                        newStreak = 0
                    };
                    drinkOrderState = DrinkOrderState.None;
                    OnDrinkServed?.Invoke(this, res);
                    OnDrinkOrderChanged?.Invoke(this);
                }
                return;
            }

            if (drinkOrderState == DrinkOrderState.None)
            {
                if (sessionTimer >= sessionDuration - 5f) return;
                if (drinkOrderCooldown > 0f)
                {
                    drinkOrderCooldown -= deltaTime;
                    return;
                }
                if (!gm.CanTableSpawnDrinkOrder(this)) return;

                var picked = gm.PickInStockBarItem(currentCustomer);
                if (picked == null) return;

                bool isVip = currentCustomer != null && (currentCustomer.tier == CustomerTier.VIP || currentCustomer.tier == CustomerTier.MegaRich);
                activeDrinkOrder = picked;
                drinkOrderDuration = isVip ? 10f : 14f;
                drinkOrderTimeRemaining = drinkOrderDuration;
                drinkOrderState = DrinkOrderState.Requested;
                gm.NotifyDrinkOrderSpawned();
                OnDrinkOrderChanged?.Invoke(this);
            }
        }

        /// <summary>
        /// Serves a bar item dragged or tapped from BarDrinkTrayUI onto this booth.
        /// Consumes 1 stock for any seated pour (PerfectMatch, WrongItem, or complimentary NoOrder).
        /// </summary>
        public DrinkServeResult TryServeBarItem(string itemId)
        {
            var gm = GetGameManager();
            if (string.IsNullOrEmpty(itemId) || gm == null ||
                currentState == TableState.Empty || isGuestWalkingIn ||
                currentState == TableState.ReadyToCheckout || isRowdyEvent)
            {
                return new DrinkServeResult { outcome = DrinkServeOutcome.NoOrder, attemptedId = itemId };
            }

            var barItem = gm.FindBarItem(itemId);
            if (barItem == null || barItem.stock <= 0)
            {
                return new DrinkServeResult
                {
                    outcome = DrinkServeOutcome.OutOfStock,
                    requestedId = activeDrinkOrder != null ? activeDrinkOrder.id : "",
                    attemptedId = itemId
                };
            }

            // Seated guest with active drink request
            if (drinkOrderState == DrinkOrderState.Requested && activeDrinkOrder != null)
            {
                string reqId = activeDrinkOrder.id;
                if (itemId == reqId)
                {
                    barItem.stock--;
                    servedBarItemId = barItem.id;
                    gm.IncrementDrinkServeStreak();
                    int streak = gm.GetDrinkServeStreak();
                    float mult = gm.GetDrinkStreakMultiplier();

                    float moodGain = barItem.id == "cuban" ? 18f : (barItem.id == "wine" || barItem.id == "champagne") ? 16f : 12f;
                    customerMood = Mathf.Min(100f, customerMood + moodGain);
                    patienceRemaining += 5f;

                    int baseBonus = barItem.id == "champagne" ? 4000 : barItem.id == "wine" ? 3000 : barItem.id == "sake" ? 2000 : 1200;
                    int tip = Mathf.RoundToInt(baseBonus * mult);
                    int payout = barItem.sellPrice + tip;

                    gm.RecordFoodBevWholesaleCost(barItem.unitCost);
                    gm.GrantDrinkFeverBonus(15f);
                    OnTablePayout?.Invoke(this, payout);

                    activeDrinkOrder = null;
                    drinkOrderState = DrinkOrderState.None;
                    drinkOrderTimeRemaining = 0f;
                    drinkOrderCooldown = UnityEngine.Random.Range(8f, 13f);

                    var res = new DrinkServeResult
                    {
                        outcome = DrinkServeOutcome.PerfectMatch,
                        requestedId = reqId,
                        attemptedId = itemId,
                        payoutAmount = payout,
                        bonusTip = tip,
                        moodDelta = moodGain,
                        feverDelta = 15f,
                        newStreak = streak
                    };
                    OnDrinkServed?.Invoke(this, res);
                    OnDrinkOrderChanged?.Invoke(this);
                    return res;
                }
                else
                {
                    // Wrong drink poured: -1 stock consumed, -8 mood, streak reset; order stays open for retry
                    barItem.stock--;
                    gm.RecordFoodBevWholesaleCost(barItem.unitCost);
                    gm.ResetDrinkServeStreak();
                    customerMood = Mathf.Max(5f, customerMood - 8f);

                    var res = new DrinkServeResult
                    {
                        outcome = DrinkServeOutcome.WrongItem,
                        requestedId = reqId,
                        attemptedId = itemId,
                        moodDelta = -8f,
                        newStreak = 0
                    };
                    OnDrinkServed?.Invoke(this, res);
                    return res;
                }
            }

            // Seated guest with no active order: complimentary pour (-1 stock, +4 mood, 0 tip)
            if (currentState == TableState.ActiveService)
            {
                barItem.stock--;
                servedBarItemId = barItem.id;
                gm.RecordFoodBevWholesaleCost(barItem.unitCost);
                customerMood = Mathf.Min(100f, customerMood + 4f);

                var res = new DrinkServeResult
                {
                    outcome = DrinkServeOutcome.NoOrder,
                    requestedId = "",
                    attemptedId = itemId,
                    moodDelta = 4f,
                    newStreak = gm.GetDrinkServeStreak()
                };
                OnDrinkServed?.Invoke(this, res);
                return res;
            }

            return new DrinkServeResult { outcome = DrinkServeOutcome.NoOrder, attemptedId = itemId };
        }
    }
}
