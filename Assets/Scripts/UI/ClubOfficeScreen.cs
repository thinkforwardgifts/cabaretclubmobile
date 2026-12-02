using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;

namespace CabaretClub.UI
{
    /// <summary>
    /// Club Office / Management Start Screen in Unity.
    /// Players start here, manage Dress-Up/Bar/Upgrades/Leagues (with progressive unlocks),
    /// and click "OPEN FOR BUSINESS" to enter the 3D floor shift.
    /// </summary>
    public class ClubOfficeScreen : MonoBehaviour
    {
        public GameObject officeRoot;
        public ClubGameManager gameManager;
        public ClubProgressionManager progression;
        public CabaretFullUIManager fullUI;
        public OpeningShiftCutscene openingCutscene;
        public GameObject[] gameplayHudObjects;

        public TMP_Text officeStatsText;
        public Button openClubBtn;
        public Button barBtn;
        public Button upgradesBtn;
        public Button leaguesBtn;
        public Button dateBtn;

        private void Start()
        {
            if (openClubBtn != null)
                openClubBtn.onClick.AddListener(EnterShift);

            if (gameManager != null)
                gameManager.OnShiftEnded += _ => ShowOfficeAfterSummary();

            RefreshOfficeUI();
        }

        public void EnterShift()
        {
            if (officeRoot != null) officeRoot.SetActive(false);
            if (openingCutscene != null)
            {
                openingCutscene.PlayOpeningCutscene(BeginLiveShift);
                return;
            }
            BeginLiveShift();
        }

        private void BeginLiveShift()
        {
            if (gameplayHudObjects != null)
                foreach (var g in gameplayHudObjects)
                    if (g != null) g.SetActive(true);
            var camCtrl = FindAnyObjectByType<CabaretClub.Floor.Club3DCameraController>();
            if (camCtrl != null) camCtrl.cinematicShowcase = false;
            if (gameManager != null) gameManager.StartShift();
        }

        public void ShowOffice()
        {
            if (officeRoot != null) officeRoot.SetActive(true);
            if (gameplayHudObjects != null)
                foreach (var g in gameplayHudObjects)
                    if (g != null) g.SetActive(false);
            var camCtrl = FindAnyObjectByType<CabaretClub.Floor.Club3DCameraController>();
            if (camCtrl != null) camCtrl.cinematicShowcase = true;
            RefreshOfficeUI();
        }

        private void ShowOfficeAfterSummary()
        {
            RefreshOfficeUI();
        }

        public void RefreshOfficeUI()
        {
            if (progression == null) return;
            if (officeStatsText != null)
                officeStatsText.text = $"Club Cash: ¥{progression.clubCash:N0}   ·   Fans: {progression.totalFans:N0}   ·   Shifts: {progression.shiftsCompleted}";

            if (barBtn != null)      barBtn.interactable      = progression.IsBarUnlocked;
            if (upgradesBtn != null) upgradesBtn.interactable = progression.IsUpgradesUnlocked;
            if (leaguesBtn != null)  leaguesBtn.interactable  = progression.IsLeaguesUnlocked;
        }
    }
}
