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
            float baseMatch  = (0.50f * svcScore) + (0.50f * looksScore);

            float reqBonus = (!string.IsNullOrEmpty(customer.requestedHostessId) && customer.requestedHostessId == hostess.id) ? 35f : 0f;
            float hpRatio  = hostess.maxStamina > 0f ? hostess.currentStamina / hostess.maxStamina : 1f;
            float hpFactor = hpRatio >= 0.50f ? 1.0f : hpRatio >= 0.25f ? 0.85f : 0.65f;

            float finalScore = Mathf.Clamp((baseMatch + reqBonus) * hpFactor, 0f, 100f);

            // Enforce the 1-Good / 2-Mediocre / 1-Bad specialization rule (unless personally requested):
            // Hitting a hostess's Bad stat (< 38) visibly hurts compatibility unless fixed by Outfits or Leveling!
            if (reqBonus <= 0f)
            {
                bool badLook = looksScore < 38f;
                bool badSvc  = svcScore < 38f;
                if (badLook && badSvc)
                {
                    finalScore = Mathf.Min(finalScore, 28f); // Double weakness -> severe Cross ✕
                }
                else if (badLook || badSvc)
                {
                    float strongerHalf = Mathf.Max(looksScore, svcScore);
                    // Mediocre + Bad (< 74 on the stronger half) -> Cross ✕; Good + Bad -> capped at Triangle △
                    finalScore = Mathf.Min(finalScore, strongerHalf >= 74f ? 56f : 39f);
                }
            }
            return finalScore;
        }

        public void SeatCustomer(CustomerData customer)
        {
            currentCustomer = customer;
            assignedHostess = null;
            activeSignal = null;
            isRowdyEvent = false;
            customerMood = 68f;
            troubleMeter = 0f;
            patienceRemaining = customer.patienceSeconds > 0f ? customer.patienceSeconds : 20f;
            sessionTimer = 0f;
            // Uniform session duration across all guests ("the moon running down")
            sessionDuration = UniformSessionDuration;
            // Exactly 1 Help hand signal per base session, firing at a variable time within the session!
            signalsRemainingInSegment = 1;
            requestCooldown = UnityEngine.Random.Range(10f, 30f);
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
            if (choiceIndex == 0) // Scold girl (calms guest, drains hostess HP)
            {
                customerMood = Mathf.Min(100f, customerMood + 22f);
                if (assignedHostess != null)
                    assignedHostess.currentStamina = Mathf.Max(5f, assignedHostess.currentStamina - 14f);
                currentState = TableState.ActiveService;
            }
            else if (choiceIndex == 1) // Give apology gift (calms guest strongly, protects hostess HP)
            {
                customerMood = Mathf.Min(100f, customerMood + 30f);
                currentState = TableState.ActiveService;
            }
            else if (choiceIndex == 2) // Protect girl (boosts hostess morale/HP, guest leaves)
            {
                if (assignedHostess != null)
                    assignedHostess.currentStamina = Mathf.Min(assignedHostess.maxStamina, assignedHostess.currentStamina + 18f);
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
                customerMood = Mathf.Min(100f, customerMood + 24f);
                GetGameManager()?.RecordFoodBevWholesaleCost(activeDrinkOrder.unitCost);
                OnTablePayout?.Invoke(this, activeDrinkOrder.sellPrice);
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
                if (assignedHostess != null)
                    assignedHostess.currentStamina = Mathf.Min(assignedHostess.maxStamina, assignedHostess.currentStamina + 2f);
                // Authentic Classic Cabaret "Got a bonus order!" cash payout scaled by customer tier & league economy
                float ecoScale = GetGameManager()?.GetEconomyScale() ?? 0.068f;
                int bonusOrder = GetBonusOrderPayout(currentCustomer, ecoScale);
                OnTablePayout?.Invoke(this, bonusOrder);
                OnHandSignalCorrect?.Invoke(this);
            }
            else
            {
                // Wrong hand signal hurts hostess stamina (-10 HP), builds Trouble scaled by occupation risk, and triggers Red X feedback!
                float risk = currentCustomer != null ? currentCustomer.troubleMultiplier : 1.0f;
                troubleMeter = Mathf.Min(100f, troubleMeter + 18f * risk);
                if (assignedHostess != null)
                    assignedHostess.currentStamina = Mathf.Max(0f, assignedHostess.currentStamina - 10f);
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
                patienceRemaining -= deltaTime * decayMult;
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
                        float matchDrain = currentMatchScore >= 82f ? 0.55f : currentMatchScore >= 62f ? 0.85f : currentMatchScore >= 40f ? 1.25f : 1.85f;
                        float tierDrain = currentCustomer != null && currentCustomer.tier == CustomerTier.VIP ? 1.35f
                            : (currentCustomer != null && currentCustomer.tier == CustomerTier.MegaRich) ? 1.25f : 1.0f;
                        assignedHostess.currentStamina = Mathf.Max(0f, assignedHostess.currentStamina - deltaTime * matchDrain * tierDrain * stamMult);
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
                                moodRate = -0.85f * decayMult;

                            customerMood = Mathf.Clamp(customerMood + deltaTime * moodRate, 0f, 100f);
                        }
                    }

                    // Track active working time for time-based XP
                    if (assignedHostess != null)
                        GetGameManager()?.RecordHostessWorkTime(assignedHostess.id, deltaTime);

                    // Help Hand Signal: ONLY once per base session (and 1 if extended), varying on time!
                    if (signalsRemainingInSegment > 0 && sessionTimer <= (sessionDuration - 7f))
                    {
                        requestCooldown -= deltaTime;
                        if (requestCooldown <= 0f)
                        {
                            TriggerRandomHandSignal();
                        }
                    }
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
                                float risk = currentCustomer != null ? currentCustomer.troubleMultiplier : 1.0f;
                                activeSignal = null;
                                customerMood = Mathf.Max(0f, customerMood - 15f);
                                troubleMeter += 34f * risk;
                                if (assignedHostess != null)
                                    assignedHostess.currentStamina = Mathf.Max(0f, assignedHostess.currentStamina - 8f);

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
            float ecoScale = GetGameManager()?.GetEconomyScale() ?? 0.068f;
            return Mathf.Max(500, Mathf.RoundToInt(currentCustomer.baseSpendPerMinute * moodMultiplier * svcMult * lookMult * pendingFeverMult * pendingDecorMult * nomMult * perkMult * ecoScale));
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
                cachedGameManager = FindAnyObjectByType<ClubGameManager>();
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
            GetGameManager()?.RecordCheckoutBreakdown(grossBill, flatFeeDeduction, deductionCategory);
            OnTablePayout?.Invoke(this, payout);
            ClearTable();
        }

        private void TriggerRandomHandSignal()
        {
            if (signalsRemainingInSegment <= 0) return;
            signalsRemainingInSegment--;
            int count = Enum.GetValues(typeof(HandSignalType)).Length;
            activeSignal = (HandSignalType)UnityEngine.Random.Range(0, count);
            signalTimeRemaining = HelpSignalWindowSeconds;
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
            signalTimeRemaining = 0f;
            signalsRemainingInSegment = 0;
            troubleMeter = 0f;
            isRowdyEvent = false;
            isPopupOpen = false;
            isInFever = false;
            currentState = TableState.Empty;
            lastClearedTime = Time.time;
            OnTableNeedsAttentionChanged?.Invoke(this);
        }
    }
}
