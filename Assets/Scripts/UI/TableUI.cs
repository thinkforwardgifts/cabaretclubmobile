using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// Visualizes a single table: mood bar, session progress bar, hostess label,
    /// urgent (!) badge, and floating "+¥..." cash popup on checkout.
    /// </summary>
    [RequireComponent(typeof(TableController))]
    public class TableUI : MonoBehaviour
    {
        [Header("UI Elements")]
        public Slider moodBar;
        public Image moodFillImage;
        public Slider sessionProgressBar;
        public TMP_Text statusLabel;
        public GameObject urgentBadge;

        [Header("Floating Cash Popup")]
        public TMP_Text floatingCashText;
        public float popupFloatDistance = 55f;
        public float popupDuration = 1.1f;

        private TableController table;
        private Vector3 cashOriginPos;
        private Coroutine cashRoutine;

        private void Awake()
        {
            table = GetComponent<TableController>();
            if (floatingCashText != null)
            {
                cashOriginPos = floatingCashText.rectTransform.anchoredPosition;
                floatingCashText.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            table.OnTablePayout += ShowFloatingCash;
        }

        private void OnDisable()
        {
            table.OnTablePayout -= ShowFloatingCash;
        }

        private void Update()
        {
            bool hasGuest = table.currentState != TableState.Empty;

            if (moodBar != null)
            {
                moodBar.gameObject.SetActive(hasGuest);
                moodBar.value = table.customerMood / 100f;

                if (moodFillImage != null)
                {
                    moodFillImage.color = table.customerMood > 60f ? Color.green :
                                          table.customerMood > 30f ? Color.yellow : Color.red;
                }
            }

            if (sessionProgressBar != null)
            {
                bool active = table.currentState == TableState.ActiveService ||
                              table.currentState == TableState.NeedsAttention;
                sessionProgressBar.gameObject.SetActive(active);
                sessionProgressBar.value = table.sessionDuration > 0f
                    ? table.sessionTimer / table.sessionDuration
                    : 0f;
            }

            if (urgentBadge != null)
                urgentBadge.SetActive(table.HasUrgentIssue);

            if (statusLabel != null)
            {
                statusLabel.text = table.currentState switch
                {
                    TableState.Empty => $"Table {table.tableNumber}\n(Empty)",
                    TableState.WaitingForHostess => $"Table {table.tableNumber}\nNeeds Hostess!",
                    TableState.NeedsAttention => $"{table.assignedHostess?.displayName}\nRequest: {table.activeSignal}",
                    TableState.ActiveService => $"{table.assignedHostess?.displayName}\nServing...",
                    _ => $"Table {table.tableNumber}"
                };
            }
        }

        private void ShowFloatingCash(TableController _, int amount)
        {
            if (floatingCashText == null)
                return;

            if (cashRoutine != null)
                StopCoroutine(cashRoutine);

            cashRoutine = StartCoroutine(AnimateCashPopup(amount));
        }

        private IEnumerator AnimateCashPopup(int amount)
        {
            floatingCashText.gameObject.SetActive(true);
            floatingCashText.text = amount > 0 ? $"+¥{amount:N0}" : "Left!";
            floatingCashText.color = amount > 0 ? new Color(1f, 0.85f, 0.2f, 1f) : Color.red;

            RectTransform rect = floatingCashText.rectTransform;
            rect.anchoredPosition = cashOriginPos;

            float elapsed = 0f;
            while (elapsed < popupDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / popupDuration;
                rect.anchoredPosition = cashOriginPos + Vector3.up * (popupFloatDistance * t);

                Color c = floatingCashText.color;
                c.a = 1f - t;
                floatingCashText.color = c;
                yield return null;
            }

            floatingCashText.gameObject.SetActive(false);
        }
    }
}
