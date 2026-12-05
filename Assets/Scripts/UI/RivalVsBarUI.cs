using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;

namespace CabaretClub.UI
{
    /// <summary>
    /// Live cabaret-style two-sided Tug-of-War VS Bar during Rival League Battles.
    /// </summary>
    public class RivalVsBarUI : MonoBehaviour
    {
        public ClubGameManager gameManager;
        public GameObject barRoot;
        public Slider vsSlider;
        public TMP_Text vsLabel;

        private void Update()
        {
            if (gameManager == null || barRoot == null) return;

            bool hasValidRival = ClubGameManager.IsValidRival(gameManager.activeRival);
            bool show = gameManager.isShiftRunning && !gameManager.isClosingShift && hasValidRival;
            if (barRoot.activeSelf != show) barRoot.SetActive(show);
            if (!show) return;

            int target = Mathf.Max(1, gameManager.activeRival.targetRevenue);
            int yours = gameManager.totalShiftRevenue;

            if (vsSlider != null)
                vsSlider.value = Mathf.Clamp01((float)yours / (yours + target));

            if (vsLabel != null)
                vsLabel.text = $"YOU ¥{yours:N0}  VS  {gameManager.activeRival.clubName} ¥{target:N0}";
        }
    }
}
