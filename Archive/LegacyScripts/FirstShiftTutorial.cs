using UnityEngine;
using TMPro;

namespace CabaretClub.UI
{
    /// <summary>
    /// 3-step guided tutorial for a player's very first shift.
    /// Automatically hides permanently once completed.
    /// </summary>
    public class FirstShiftTutorial : MonoBehaviour
    {
        private const string TutorialDoneKey = "CabaretClub_TutorialDone";

        public GameObject tutorialBanner;
        public TMP_Text instructionText;

        private int step = 0;
        private bool isCompleted = false;

        private void Start()
        {
            isCompleted = PlayerPrefs.GetInt(TutorialDoneKey, 0) == 1;
            if (isCompleted)
            {
                if (tutorialBanner != null) tutorialBanner.SetActive(false);
                return;
            }
            ShowStep(0);
        }

        public void AdvanceStep(int expectedCurrentStep)
        {
            if (isCompleted || step != expectedCurrentStep) return;
            step++;

            if (step >= 3)
            {
                isCompleted = true;
                PlayerPrefs.SetInt(TutorialDoneKey, 1);
                PlayerPrefs.Save();
                if (tutorialBanner != null) tutorialBanner.SetActive(false);
            }
            else
            {
                ShowStep(step);
            }
        }

        private void ShowStep(int s)
        {
            if (tutorialBanner != null) tutorialBanner.SetActive(true);
            if (instructionText == null) return;

            instructionText.text = s switch
            {
                0 => "Step 1: Tap or drag a Hostess from the bottom bench!",
                1 => "Step 2: Tap a waiting Table to seat her with the guest!",
                2 => "Step 3: Tap a flashing (!) Table to serve their request!",
                _ => string.Empty
            };
        }
    }
}
