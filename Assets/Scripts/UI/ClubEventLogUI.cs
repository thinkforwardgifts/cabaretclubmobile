using System.Collections.Generic;
using UnityEngine;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// Classic Cabaret bottom-center 3-line rolling Activity Log during live shifts:
    /// "Guest has arrived.", "Guest seated at table No. 1.", "Help requested at table No. 2."
    /// </summary>
    public class ClubEventLogUI : MonoBehaviour
    {
        public ClubGameManager gameManager;
        public TMP_Text logText;

        private readonly Queue<string> lines = new Queue<string>();
        private readonly Dictionary<int, TableState> lastStates = new Dictionary<int, TableState>();
        private CanvasGroup logCanvasGroup;
        private Club3DCameraController cachedCamCtrl;
        private float fadeTimer = 0f;
        private const float FadeHoldSeconds = 3.5f;

        private void Start()
        {
            if (gameManager != null)
                gameManager.OnClubLogMessage += PushLine;
            logCanvasGroup = GetComponent<CanvasGroup>();
            if (logCanvasGroup == null) logCanvasGroup = gameObject.AddComponent<CanvasGroup>();
            cachedCamCtrl = ClubSceneServices.Get<Club3DCameraController>();
            if (TryGetComponent<RectTransform>(out var rt))
            {
                rt.anchorMin = new Vector2(0.380f, 0.02f);
                rt.anchorMax = new Vector2(0.655f, 0.116f);
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            }
            if (logText != null)
            {
                var trt = logText.rectTransform;
                trt.anchorMin = new Vector2(0.025f, 0.04f);
                trt.anchorMax = new Vector2(0.975f, 0.96f);
                trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
                logText.fontSize = 20f;
                logText.enableAutoSizing = true;
                logText.fontSizeMin = 15f;
                logText.fontSizeMax = 21f;
                logText.lineSpacing = 2f;
                logText.margin = new Vector4(4f, 1f, 4f, 1f);
            }
        }

        private void OnDestroy()
        {
            if (gameManager != null)
                gameManager.OnClubLogMessage -= PushLine;
        }

        public void PushLine(string msg)
        {
            lines.Enqueue(msg);
            while (lines.Count > 3) lines.Dequeue();
            if (logText != null)
                logText.text = string.Join("\n", lines);
            fadeTimer = FadeHoldSeconds;
        }

        private void Update()
        {
            if (cachedCamCtrl == null) cachedCamCtrl = ClubSceneServices.Get<Club3DCameraController>();
            if (fadeTimer > 0f) fadeTimer -= Time.unscaledDeltaTime;
            if (logCanvasGroup != null)
            {
                bool showLog = (cachedCamCtrl == null || !cachedCamCtrl.IsZoomedIntoBooth) && lines.Count > 0;
                float targetAlpha = !showLog ? 0f : (fadeTimer > 0.8f ? 1f : Mathf.Clamp01(fadeTimer / 0.8f));
                logCanvasGroup.alpha = Mathf.Lerp(logCanvasGroup.alpha, targetAlpha, Time.unscaledDeltaTime * 10f);
                logCanvasGroup.blocksRaycasts = false;
                logCanvasGroup.interactable = false;
            }

            if (gameManager == null || !gameManager.isShiftRunning) return;

            foreach (var t in gameManager.tables)
            {
                if (t == null) continue;
                if (!lastStates.TryGetValue(t.tableNumber, out var prev))
                    prev = TableState.Empty;

                TableState effectiveState = t.isGuestWalkingIn ? TableState.Empty : t.currentState;
                if (effectiveState != prev)
                {
                    if (effectiveState == TableState.WaitingForHostess)
                    {
                        string guestLabel = (t.currentCustomer != null && !string.IsNullOrEmpty(t.currentCustomer.customerName))
                            ? t.currentCustomer.customerName : "Guest";
                        PushLine($"{guestLabel} seated at table No. {t.tableNumber}.");
                    }
                    else if (effectiveState == TableState.ActiveService && prev == TableState.WaitingForHostess)
                        PushLine($"Hostess seated at table No. {t.tableNumber}.");
                    else if (effectiveState == TableState.NeedsAttention)
                        PushLine(t.isRowdyEvent
                            ? $"<color=#FF3344>Trouble at table No. {t.tableNumber}!</color>"
                            : $"<color=#FFD700>Help requested at table No. {t.tableNumber}!</color>");
                    else if (effectiveState == TableState.ReadyToCheckout)
                        PushLine($"<color=#FFD700>Check requested for table No. {t.tableNumber}.</color>");
                    lastStates[t.tableNumber] = effectiveState;
                }
            }
        }
    }
}
