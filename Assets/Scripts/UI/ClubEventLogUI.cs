using System.Collections.Generic;
using UnityEngine;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// Yakuza 0 bottom-center 3-line rolling Activity Log during live shifts:
    /// "Guest has arrived.", "Guest seated at table No. 1.", "Help requested at table No. 2."
    /// </summary>
    public class ClubEventLogUI : MonoBehaviour
    {
        public ClubGameManager gameManager;
        public TMP_Text logText;

        private readonly Queue<string> lines = new Queue<string>();
        private readonly Dictionary<int, TableState> lastStates = new Dictionary<int, TableState>();
        private int lastMilestone = 0;

        public void PushLine(string msg)
        {
            lines.Enqueue(msg);
            while (lines.Count > 3) lines.Dequeue();
            if (logText != null)
                logText.text = string.Join("\n", lines);
        }

        private void Update()
        {
            if (gameManager == null || !gameManager.isShiftRunning) return;

            foreach (var t in gameManager.tables)
            {
                if (t == null) continue;
                if (!lastStates.TryGetValue(t.tableNumber, out var prev))
                    prev = TableState.Empty;

                if (t.currentState != prev)
                {
                    if (t.currentState == TableState.WaitingForHostess)
                    {
                        string guestLabel = (t.currentCustomer != null && !string.IsNullOrEmpty(t.currentCustomer.customerName))
                            ? t.currentCustomer.customerName : "Guest";
                        PushLine($"{guestLabel} arrived at table No. {t.tableNumber}.");
                    }
                    else if (t.currentState == TableState.ActiveService && prev == TableState.WaitingForHostess)
                        PushLine($"Hostess seated at table No. {t.tableNumber}.");
                    else if (t.currentState == TableState.NeedsAttention)
                        PushLine(t.isRowdyEvent
                            ? $"<color=#FF3344>Trouble at table No. {t.tableNumber}!</color>"
                            : $"<color=#FFD700>Help requested at table No. {t.tableNumber}!</color>");
                    else if (t.currentState == TableState.ReadyToCheckout)
                        PushLine($"<color=#FFD700>Check requested for table No. {t.tableNumber}.</color>");
                    lastStates[t.tableNumber] = t.currentState;
                }
            }

            int milestone = (gameManager.totalShiftRevenue / 50000) * 50000;
            if (milestone > lastMilestone && milestone > 0)
            {
                lastMilestone = milestone;
                PushLine($"<color=#38B6FF>Club sales reached ¥{milestone:N0}!</color>");
            }
        }
    }
}
