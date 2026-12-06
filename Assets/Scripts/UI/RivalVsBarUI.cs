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
            // ShiftHudUI renders the unified single-row Top-Center Boss Battle HUD to the right of the timer pill.
            if (barRoot != null && barRoot.activeSelf)
                barRoot.SetActive(false);
        }
    }
}
