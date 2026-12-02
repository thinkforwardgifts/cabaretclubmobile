using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CabaretClub.Monetization;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Handles landscape horizontal scrolling between Left Wing (Tables 1-6) and Right Wing (Tables 7-12).
    /// Displays an offscreen thought-bubble (!) notification when a table on the opposite wing needs attention.
    /// </summary>
    public class FloorScrollController : MonoBehaviour
    {
        [Header("Config")]
        public ClubTierConfig tierConfig;

        [Header("Scroll References")]
        public ScrollRect floorScrollRect;
        public RectTransform leftWingAlertBubble;   // Thought bubble (!) on the left edge
        public RectTransform rightWingAlertBubble;  // Thought bubble (!) on the right edge
        public Button scrollLeftButton;
        public Button scrollRightButton;

        [Header("Scroll Tuning")]
        public float snapSpeed = 10f;
        private float targetNormalizedX = 0f;
        private ClubWing activeWing = ClubWing.Left;

        private readonly List<TableController> allTables = new List<TableController>();

        private void Start()
        {
            if (scrollLeftButton != null)
                scrollLeftButton.onClick.AddListener(ScrollToLeftWing);

            if (scrollRightButton != null)
                scrollRightButton.onClick.AddListener(ScrollToRightWing);

            RefreshWingLockState();
        }

        public void RegisterTables(IEnumerable<TableController> tables)
        {
            allTables.Clear();
            foreach (var table in tables)
            {
                allTables.Add(table);
                table.OnTableNeedsAttentionChanged += _ => UpdateOffscreenAlerts();
            }
            UpdateOffscreenAlerts();
        }

        public void RefreshWingLockState()
        {
            bool canExpand = tierConfig != null && tierConfig.CanScrollSecondWing;

            if (floorScrollRect != null)
                floorScrollRect.horizontal = canExpand;

            if (scrollRightButton != null)
                scrollRightButton.gameObject.SetActive(canExpand);

            if (scrollLeftButton != null)
                scrollLeftButton.gameObject.SetActive(canExpand);

            if (!canExpand)
            {
                activeWing = ClubWing.Left;
                targetNormalizedX = 0f;
                if (floorScrollRect != null)
                    floorScrollRect.horizontalNormalizedPosition = 0f;
            }

            UpdateOffscreenAlerts();
        }

        public void ScrollToLeftWing()
        {
            activeWing = ClubWing.Left;
            targetNormalizedX = 0f;
            UpdateOffscreenAlerts();
        }

        public void ScrollToRightWing()
        {
            if (tierConfig == null || !tierConfig.CanScrollSecondWing)
                return;

            activeWing = ClubWing.Right;
            targetNormalizedX = 1f;
            UpdateOffscreenAlerts();
        }

        private void Update()
        {
            if (floorScrollRect != null && tierConfig != null && tierConfig.CanScrollSecondWing)
            {
                floorScrollRect.horizontalNormalizedPosition = Mathf.Lerp(
                    floorScrollRect.horizontalNormalizedPosition,
                    targetNormalizedX,
                    Time.deltaTime * snapSpeed
                );
            }
        }

        /// <summary>
        /// Checks if any table on the non-visible wing has an urgent issue and toggles the (!) thought bubble.
        /// </summary>
        public void UpdateOffscreenAlerts()
        {
            bool alertsEnabled = tierConfig != null && tierConfig.EnableOffscreenAlerts;
            if (!alertsEnabled)
            {
                SetBubbleActive(leftWingAlertBubble, false);
                SetBubbleActive(rightWingAlertBubble, false);
                return;
            }

            bool leftWingHasIssue = false;
            bool rightWingHasIssue = false;

            foreach (var table in allTables)
            {
                if (!table.gameObject.activeInHierarchy || !table.HasUrgentIssue)
                    continue;

                if (table.wing == ClubWing.Left)
                    leftWingHasIssue = true;
                else if (table.wing == ClubWing.Right)
                    rightWingHasIssue = true;
            }

            // Show the thought bubble (!) only for the wing the player is NOT currently viewing
            SetBubbleActive(leftWingAlertBubble, activeWing == ClubWing.Right && leftWingHasIssue);
            SetBubbleActive(rightWingAlertBubble, activeWing == ClubWing.Left && rightWingHasIssue);
        }

        private static void SetBubbleActive(RectTransform bubble, bool isActive)
        {
            if (bubble != null && bubble.gameObject.activeSelf != isActive)
                bubble.gameObject.SetActive(isActive);
        }
    }
}
