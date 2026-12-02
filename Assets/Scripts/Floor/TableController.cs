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
        public float sessionTimer = 0f;
        public float sessionDuration = 35f;
        public float requestCooldown = 0f;

        public event Action<TableController, int> OnTablePayout;
        public event Action<TableController> OnTableNeedsAttentionChanged;

        public bool HasUrgentIssue =>
            currentState == TableState.WaitingForHostess ||
            currentState == TableState.NeedsAttention ||
            (currentState == TableState.ActiveService && customerMood < 35f);

        public void SeatCustomer(CustomerData customer)
        {
            currentCustomer = customer;
            assignedHostess = null;
            activeSignal = null;
            customerMood = 65f;
            sessionTimer = 0f;
            sessionDuration = customer.isLongSession ? 50f : 32f;
            requestCooldown = 6f;
            currentState = TableState.WaitingForHostess;
            OnTableNeedsAttentionChanged?.Invoke(this);
        }

        public bool AssignHostess(HostessData hostess)
        {
            if ((currentState != TableState.WaitingForHostess && currentState != TableState.ActiveService) || hostess == null)
                return false;

            assignedHostess = hostess;
            currentState = TableState.ActiveService;

            int looksScore = hostess.stats.GetAppeal(currentCustomer.preferredTrait);
            int svcScore = currentCustomer.preferredService switch
            {
                ServiceStat.Party => hostess.stats.party,
                ServiceStat.Love  => hostess.stats.love,
                ServiceStat.Skill => hostess.stats.skill,
                _                 => hostess.stats.talk
            };
            float combined = (looksScore * 0.6f) + (svcScore * 0.4f);
            // Match Yakuza 0 reactions: ◎ -> Purple Happy (90+), ○ -> Happy (75), △ -> Neutral (56), × -> Sad/Angry (32)
            float moodDelta = combined >= 82f ? +28f : combined >= 66f ? +12f : combined >= 50f ? -6f : -32f;
            customerMood = Mathf.Clamp(customerMood + moodDelta, 10f, 100f);

            OnTableNeedsAttentionChanged?.Invoke(this);
            return true;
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
                customerMood -= deltaTime * 3.5f * decayMult;
                if (customerMood <= 0f)
                {
                    LeaveUnhappy();
                }
                return;
            }

            if (currentState == TableState.ActiveService || currentState == TableState.NeedsAttention)
            {
                sessionTimer += deltaTime;

                // Fever pauses hostess stamina drain!
                if (assignedHostess != null && !isFeverActive)
                {
                    assignedHostess.currentStamina = Mathf.Max(0f, assignedHostess.currentStamina - deltaTime * 1.4f * stamMult);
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
            OnTableNeedsAttentionChanged?.Invoke(this);
        }
    }
}
