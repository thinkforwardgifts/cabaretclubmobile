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
        public GameObject titleDecorRoot;
        public GameObject[] gameplayHudObjects;

        public TMP_Text officeStatsText;
        public Button openClubBtn;
        public Button barBtn;
        public Button upgradesBtn;
        public Button leaguesBtn;
        public Button dateBtn;
        public Button areaCycleBtn;
        public TMP_Text areaLabelText;

        private readonly string[] targetAreas = { "Minami Velvet Row", "Shinsekai Neon", "Riverside VIP", "Grand Canal", "Neon Center" };
        private int areaIdx = 0;

        private CabaretMenuController cabaretMenu;

        private void Start()
        {
            if (fullUI == null)
                fullUI = ClubSceneServices.Get<CabaretFullUIManager>(true);

            if (dateBtn != null)
                dateBtn.gameObject.SetActive(false);
            if (openClubBtn != null)
                openClubBtn.onClick.AddListener(EnterShift);
            if (areaCycleBtn != null)
                areaCycleBtn.onClick.AddListener(CycleTargetArea);

            BindOfficeButton("OfficeRecruitBtn", () => fullUI?.OpenRecruit());
            BindOfficeButton("OfficeLineupBtn", () => fullUI?.OpenLineup());

            if (gameManager != null)
                gameManager.OnShiftEnded += _ => ShowOfficeAfterSummary();

            RefreshOfficeUI();
            if (transform.root != null)
                CabaretUITheme.ApplyToHierarchy(transform.root);

            cabaretMenu = ClubSceneServices.Get<CabaretMenuController>(true);
            if (cabaretMenu == null)
                cabaretMenu = gameObject.AddComponent<CabaretMenuController>();
            cabaretMenu.officeScreen = this;
            cabaretMenu.gameManager = gameManager;
            cabaretMenu.progression = progression;
            cabaretMenu.fullUI = fullUI;

            if (officeRoot != null && officeRoot.activeSelf)
            {
                if (progression != null && progression.shiftsCompleted == 0 && !PlayerPrefs.HasKey("CabaretClub_TutorialDone"))
                {
                    if (officeRoot != null) officeRoot.SetActive(false);
                    cabaretMenu.HideAll();
                    StorylineCutscenePlayer.PlayChapterIfUnseen(1, EnterShift);
                }
                else
                {
                    cabaretMenu.OpenHub();
                }
            }
        }

        private void BindOfficeButton(string childName, UnityEngine.Events.UnityAction action)
        {
            Transform searchRoot = officeRoot != null ? officeRoot.transform : transform;
            foreach (var btn in searchRoot.GetComponentsInChildren<Button>(true))
            {
                if (btn != null && btn.name == childName)
                {
                    if (btn.onClick.GetPersistentEventCount() == 0)
                        btn.onClick.AddListener(action);
                    return;
                }
            }
        }

        public void CycleTargetArea()
        {
            areaIdx = (areaIdx + 1) % targetAreas.Length;
            RefreshOfficeUI();
        }

        public void EnterShift()
        {
            Time.timeScale = 1f;
            cabaretMenu?.HideAll();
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
            if (titleDecorRoot != null) titleDecorRoot.SetActive(false);
            SetGameplayHudVisible(true);
            var camCtrl = ClubSceneServices.Get<CabaretClub.Floor.Club3DCameraController>();
            if (camCtrl != null) camCtrl.cinematicShowcase = false;
            if (gameManager != null) gameManager.StartShift();
        }

        public void ShowOffice()
        {
            Time.timeScale = 1f;
            SetGameplayHudVisible(false);
            var camCtrl = ClubSceneServices.Get<CabaretClub.Floor.Club3DCameraController>();
            if (camCtrl != null) camCtrl.cinematicShowcase = true;
            RefreshOfficeUI();
            if (cabaretMenu != null)
                cabaretMenu.OpenHub();
            else if (officeRoot != null)
                officeRoot.SetActive(true);
        }

        private void ShowOfficeAfterSummary()
        {
            SetGameplayHudVisible(false);
            RefreshOfficeUI();
        }

        private void SetGameplayHudVisible(bool visible)
        {
            if (gameplayHudObjects == null) return;
            foreach (var g in gameplayHudObjects)
                if (g != null) g.SetActive(visible);
        }

        public void RefreshOfficeUI()
        {
            if (progression == null) return;
            if (officeStatsText != null)
                officeStatsText.text = $"Club Cash: ¥{progression.clubCash:N0}   ·   Fans: {progression.totalFans:N0}   ·   Shifts: {progression.shiftsCompleted}";

            if (barBtn != null)      barBtn.interactable      = progression.IsBarUnlocked;
            if (upgradesBtn != null) upgradesBtn.interactable = progression.IsUpgradesUnlocked;
            if (leaguesBtn != null)  leaguesBtn.interactable  = progression.IsLeaguesUnlocked;
            if (areaLabelText != null) areaLabelText.text = $"Area: {targetAreas[areaIdx]}";
        }
    }
}
