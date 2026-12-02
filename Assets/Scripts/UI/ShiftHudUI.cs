using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;

namespace CabaretClub.UI
{
    /// <summary>
    /// Top HUD for the landscape shift: animated rolling money counter,
    /// shift timer progress bar, and Fever Time gauge + trigger button.
    /// </summary>
    public class ShiftHudUI : MonoBehaviour
    {
        [Header("References")]
        public ClubGameManager gameManager;

        [Header("Money Counter")]
        public TMP_Text moneyText;
        public float moneyRollSpeed = 25000f;
        private float displayedMoney = 0f;

        [Header("Shift Timer")]
        public Slider shiftTimerBar;
        public TMP_Text shiftTimerText;

        [Header("Fever Gauge")]
        public Slider feverBar;
        public Button feverButton;
        public GameObject feverActiveBanner;
        public GameObject feverSlashBanner;
        private bool wasFeverActive = false;
        private float slashTimer = 0f;

        private void Start()
        {
            if (feverButton != null && gameManager != null)
                feverButton.onClick.AddListener(gameManager.ActivateFever);
        }

        private void Update()
        {
            if (gameManager == null)
                return;

            // Smoothly roll the money counter up toward the actual revenue
            displayedMoney = Mathf.MoveTowards(
                displayedMoney,
                gameManager.totalShiftRevenue,
                Mathf.Max(moneyRollSpeed, Mathf.Abs(gameManager.totalShiftRevenue - displayedMoney) * 5f) * Time.deltaTime
            );

            if (moneyText != null)
                moneyText.text = $"¥{Mathf.RoundToInt(displayedMoney):N0}";

            // Shift timer bar & MM:SS text
            if (shiftTimerBar != null && gameManager.shiftDurationSeconds > 0f)
                shiftTimerBar.value = gameManager.shiftTimeRemaining / gameManager.shiftDurationSeconds;

            if (shiftTimerText != null)
            {
                int totalSec = Mathf.Max(0, Mathf.CeilToInt(gameManager.shiftTimeRemaining));
                shiftTimerText.text = $"{totalSec / 60:00}:{totalSec % 60:00}";
            }

            // Fever progress bar & button interactability
            if (feverBar != null)
            {
                feverBar.value = gameManager.isFeverActive
                    ? (gameManager.feverTimeRemaining / 15f)
                    : (gameManager.feverGauge / 100f);
            }

            if (feverButton != null)
                feverButton.interactable = !gameManager.isFeverActive && gameManager.feverGauge >= 100f;

            if (feverActiveBanner != null)
                feverActiveBanner.SetActive(gameManager.isFeverActive);

            if (gameManager.isFeverActive && !wasFeverActive && feverSlashBanner != null)
            {
                feverSlashBanner.SetActive(true);
                slashTimer = 1.8f;
            }
            wasFeverActive = gameManager.isFeverActive;

            if (slashTimer > 0f && feverSlashBanner != null)
            {
                slashTimer -= Time.deltaTime;
                if (slashTimer <= 0f) feverSlashBanner.SetActive(false);
            }
        }
    }
}
