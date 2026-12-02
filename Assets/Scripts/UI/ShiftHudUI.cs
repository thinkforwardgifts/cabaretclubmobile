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

        [Header("Shift Timer & Standby")]
        public Slider shiftTimerBar;
        public TMP_Text shiftTimerText;
        public TMP_Text standbyCountText;

        [Header("Fever Gauge")]
        public Slider feverBar;
        public Button feverButton;
        public TMP_Text feverLevelText;
        public GameObject feverActiveBanner;
        public GameObject feverSlashBanner;
        private bool wasFeverActive = false;
        private float slashTimer = 0f;
        private int lastShownYen = -1;
        private int lastShownSec = -1;
        private int lastShownStandby = -1;
        private int lastShownFeverLv = -1;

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

            int roundedYen = Mathf.RoundToInt(displayedMoney);
            if (moneyText != null && roundedYen != lastShownYen)
            {
                lastShownYen = roundedYen;
                moneyText.text = $"¥<mspace=0.60em>{roundedYen:N0}</mspace>";
            }

            // Shift timer bar & MM:SS text (dirty-checked tabular numerals — zero jitter & zero GC)
            if (shiftTimerBar != null && gameManager.shiftDurationSeconds > 0f)
                shiftTimerBar.value = gameManager.shiftTimeRemaining / gameManager.shiftDurationSeconds;

            if (shiftTimerText != null)
            {
                int totalSec = Mathf.Max(0, Mathf.CeilToInt(gameManager.shiftTimeRemaining));
                if (totalSec != lastShownSec)
                {
                    lastShownSec = totalSec;
                    shiftTimerText.text = $"Time Left  <mspace=0.60em>{totalSec / 60:00}:{totalSec % 60:00}</mspace>";
                }
            }

            if (standbyCountText != null)
            {
                int total = Mathf.Min(8, gameManager.roster.Count);
                int busy = 0;
                foreach (var t in gameManager.tables)
                    if (t != null && t.currentState != CabaretClub.Floor.TableState.Empty && t.assignedHostess != null)
                        busy++;
                int avail = Mathf.Max(0, total - busy);
                if (avail != lastShownStandby)
                {
                    lastShownStandby = avail;
                    standbyCountText.text = $"Standby  <mspace=0.60em>{avail} / {total}</mspace>";
                }
            }

            // 3-Level Fever progress bar (0..300) & Lv.0-Lv.3 badge
            if (feverBar != null)
            {
                feverBar.value = gameManager.isFeverActive
                    ? Mathf.Clamp01(gameManager.feverTimeRemaining / 15f)
                    : Mathf.Clamp01(gameManager.feverGauge / 300f);
            }
            if (feverLevelText != null)
            {
                int lv = gameManager.isFeverActive ? 99 : (gameManager.feverGauge >= 300f ? 3 : gameManager.feverGauge >= 200f ? 2 : gameManager.feverGauge >= 100f ? 1 : 0);
                if (lv != lastShownFeverLv)
                {
                    lastShownFeverLv = lv;
                    feverLevelText.text = lv == 99 ? "FEVER!" : $"Lv.{lv}";
                }
            }

            if (feverButton != null)
            {
                bool ready = !gameManager.isFeverActive && gameManager.feverGauge >= 100f;
                feverButton.interactable = ready;
                // Subtle golden ready pulse when Fever Lv.1+ is charged
                float pulse = ready ? 1f + Mathf.Sin(Time.time * 5.5f) * 0.035f : 1f;
                feverButton.transform.localScale = Vector3.one * pulse;
            }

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
