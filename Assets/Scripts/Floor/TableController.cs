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

        [Range(0f, 100f)]
        public float customerMood = 70f;
        public float patienceRemaining = 20f;
        public float sessionTimer = 0f;
        public float sessionDuration = 45f;
        public float requestCooldown = 0f;
        public float lastClearedTime = -100f;
        public float currentMatchScore = 65f;
        public bool isGuestWalkingIn = false;

        public event Action<TableController, int> OnTablePayout;
        public event Action<TableController> OnTableNeedsAttentionChanged;
        public event Action<TableController> OnHandSignalCorrect;

        public bool HasUrgentIssue =>
            currentState == TableState.WaitingForHostess ||
            currentState == TableState.NeedsAttention ||
            (currentState == TableState.ActiveService && customerMood < 35f);

        /// <summary>
        /// Exact Yakuza 0 faithful match evaluation (55% Service / 45% Looks + Request + Rank + HP Fatigue).
        /// Returns 0..100 (>=82 DoubleCircle, 62..81 Circle, 40..61 Triangle, <40 Cross).
        /// </summary>
        public static float EvaluateMatchScore(HostessData hostess, CustomerData customer, int rosterIndex = 0)
        {
            if (hostess == null || customer == null || hostess.stats == null) return 0f;

            float looksScore = Mathf.Clamp(hostess.stats.GetAppeal(customer.preferredTrait), 0f, 100f);
            float rawSvc = customer.preferredService switch
            {
                ServiceStat.Party => hostess.stats.party,
                ServiceStat.Love  => hostess.stats.love,
                ServiceStat.Skill => hostess.stats.skill,
                _                 => hostess.stats.talk
            };
            float svcScore = Mathf.Clamp((rawSvc / 90f) * 100f, 0f, 120f);
            float baseMatch = (0.55f * svcScore) + (0.45f * looksScore);

            float rankBonus = rosterIndex < 5 ? 14f : rosterIndex < 10 ? 8f : rosterIndex < 16 ? 4f : 0f;
            float reqBonus = (!string.IsNullOrEmpty(customer.requestedHostessId) && customer.requestedHostessId == hostess.id) ? 35f : 0f;
            float hpRatio = hostess.maxStamina > 0f ? hostess.currentStamina / hostess.maxStamina : 1f;
            float hpFactor = hpRatio >= 0.50f ? 1.0f : hpRatio >= 0.25f ? 0.85f : 0.65f;

            float finalScore = Mathf.Clamp((baseMatch + rankBonus + reqBonus) * hpFactor, 0f, 100f);
            // Extreme Looks mismatch cap unless specifically requested
            if (reqBonus <= 0f && looksScore < 30f)
                finalScore = Mathf.Min(finalScore, 58f);
            return finalScore;
        }

        public void SeatCustomer(CustomerData customer)
        {
            currentCustomer = customer;
            assignedHostess = null;
            activeSignal = null;
            customerMood = 68f;
            patienceRemaining = customer.patienceSeconds > 0f ? customer.patienceSeconds : 20f;
            sessionTimer = 0f;
            sessionDuration = customer.isLongSession ? 65f : 45f;
            requestCooldown = 8f;
            currentMatchScore = 65f;
            isGuestWalkingIn = true;
            currentState = TableState.WaitingForHostess;
            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        public void OnGuestFinishedWalkIn()
        {
            isGuestWalkingIn = false;
        }

        public bool AssignHostess(HostessData hostess, int rosterIndex = 0)
        {
            if ((currentState != TableState.WaitingForHostess && currentState != TableState.ActiveService) || hostess == null)
                return false;

            bool wasWaiting = currentState == TableState.WaitingForHostess;
            assignedHostess = hostess;
            currentState = TableState.ActiveService;

            currentMatchScore = EvaluateMatchScore(hostess, currentCustomer, rosterIndex);
            // Yakuza 0 reaction thresholds: >=82 Purple Ecstatic, 62..81 Green/Pink Happy, 40..61 Orange Neutral, <40 Red Angry
            float moodDelta = currentMatchScore >= 82f ? +28f : currentMatchScore >= 62f ? +12f : currentMatchScore >= 40f ? -8f : -32f;
            if (wasWaiting && patienceRemaining < 10f) moodDelta -= 8f; // Late-response patience penalty
            customerMood = Mathf.Clamp(customerMood + moodDelta, 10f, 100f);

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
            if (currentState != TableState.ActiveService) return;
            customerMood = Mathf.Max(10f, customerMood - 28f);
            isRowdyEvent = true;
            currentState = TableState.NeedsAttention;
            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        public void ResolveRowdy(int choiceIndex)
        {
            if (!isRowdyEvent) return;
            isRowdyEvent = false;
            if (choiceIndex == 0) // Praise
            {
                customerMood = Mathf.Min(100f, customerMood + 12f);
                currentState = TableState.ActiveService;
            }
            else if (choiceIndex == 1) // Scold
            {
                customerMood = Mathf.Min(100f, customerMood + 25f);
                currentState = TableState.ActiveService;
            }
            else // Security
            {
                ClearTable();
            }
            requestCooldown = 7f;
            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        public void ResolveDrinkOrder(bool served)
        {
            if (activeDrinkOrder == null) return;
            if (served && activeDrinkOrder.stock > 0)
            {
                activeDrinkOrder.stock--;
                customerMood = Mathf.Min(100f, customerMood + 24f);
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

        public void ResolveHandSignal(HandSignalType chosenSignal)
        {
            if (currentState != TableState.NeedsAttention || !activeSignal.HasValue)
                return;

            bool isCorrect = chosenSignal == activeSignal.Value;
            customerMood = Mathf.Clamp(customerMood + (isCorrect ? 18f : -15f), 0f, 100f);
            if (isCorrect)
            {
                if (assignedHostess != null)
                    assignedHostess.currentStamina = Mathf.Min(assignedHostess.maxStamina, assignedHostess.currentStamina + 10f);
                OnHandSignalCorrect?.Invoke(this);
            }
            activeSignal = null;
            currentState = TableState.ActiveService;
            requestCooldown = UnityEngine.Random.Range(7f, 12f);

            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        public void Tick(float deltaTime, bool isFeverActive, float feverMult = 1.5f, float decorMult = 1f, float decayMult = 1f, float stamMult = 1f)
        {
            if (currentState == TableState.Empty)
                return;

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

                // Fever pauses hostess stamina drain; otherwise drain scales with Match Quality (1.1 / 1.6 / 2.4 / 3.4 per sec)
                if (assignedHostess != null && !isFeverActive)
                {
                    float matchDrain = currentMatchScore >= 82f ? 1.1f : currentMatchScore >= 62f ? 1.6f : currentMatchScore >= 40f ? 2.4f : 3.4f;
                    assignedHostess.currentStamina = Mathf.Max(0f, assignedHostess.currentStamina - deltaTime * matchDrain * stamMult);
                }

                // Talk & Love Service Stats passively build mood
                if (currentState == TableState.ActiveService)
                {
                    if (assignedHostess != null)
                    {
                        float svcBoost = (assignedHostess.stats.talk + assignedHostess.stats.love) / 95f;
                        customerMood = Mathf.Min(100f, customerMood + deltaTime * svcBoost);
                    }

                    requestCooldown -= deltaTime;
                    if (requestCooldown <= 0f)
                    {
                        TriggerRandomHandSignal();
                    }
                }
                else if (currentState == TableState.NeedsAttention)
                {
                    float perkCalm = (assignedHostess != null && assignedHostess.id == "hos_01") ? 0.65f : 1f;
                    customerMood -= deltaTime * 4.0f * decayMult * perkCalm;
                }

                if (customerMood <= 0f)
                {
                    LeaveUnhappy();
                    return;
                }

                if (sessionTimer >= sessionDuration)
                {
                    pendingFeverMult = isFeverActive ? feverMult : 1.0f;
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
            float moodMultiplier = Mathf.Lerp(0.5f, 1.8f, customerMood / 100f);
            float svcMult = assignedHostess != null ? 1f + (assignedHostess.stats.party + assignedHostess.stats.skill) / 450f : 1f;
            float nomMult = (assignedHostess != null && currentCustomer.requestedHostessId == assignedHostess.id) ? 2.0f : 1f;
            float perkMult = (assignedHostess != null && (assignedHostess.id == "hos_02" || assignedHostess.id == "hos_04")) ? 1.20f : 1f;
            return Mathf.RoundToInt(currentCustomer.baseSpendPerMinute * moodMultiplier * pendingFeverMult * pendingDecorMult * svcMult * nomMult * perkMult);
        }

        public void ExtendSession()
        {
            sessionDuration += 25f;
            pendingDecorMult *= 1.35f;
            currentState = TableState.ActiveService;
            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        public void FinalizeCheckout(float bonusMult = 1.0f)
        {
            int payout = Mathf.RoundToInt(EstimateCurrentBill() * bonusMult);
            OnTablePayout?.Invoke(this, payout);
            ClearTable();
        }

        private void TriggerRandomHandSignal()
        {
            int count = Enum.GetValues(typeof(HandSignalType)).Length;
            activeSignal = (HandSignalType)UnityEngine.Random.Range(0, count);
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
            OnTablePayout?.Invoke(this, 0);
            ClearTable();
        }

        public void ClearTable()
        {
            currentCustomer = null;
            assignedHostess = null;
            activeSignal = null;
            currentState = TableState.Empty;
            lastClearedTime = Time.time;
            OnTableNeedsAttentionChanged?.Invoke(this);
        }
    }
}
