using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using CabaretClub.Core;

namespace CabaretClub.UI
{
    /// <summary>
    /// Launch Title Screen & 3-Card Story Intro for "King of Cabaret".
    /// Supports Continue (if save exists), New Game, and Skip Intro into Club Office.
    /// </summary>
    public class TitleScreenUI : MonoBehaviour
    {
        public GameObject titleRoot;
        public GameObject titleWorldRoot;
        public GameObject introRoot;
        public ClubOfficeScreen clubOffice;
        public ClubProgressionManager progression;
        public CinematicIntroDirector introDirector;
        public GameObject[] gameplayHudObjects;
        public string gameplaySceneName = "";

        public Button continueBtn;
        public Button newGameBtn;
        public WorldButton3D continuePlaque3D;
        public WorldButton3D newGamePlaque3D;
        public Button nextIntroBtn;
        public Button skipIntroBtn;
        public TMP_Text introBodyText;

        private int introStep = 0;
        private readonly string[] introSlides =
        {
            "<b>A City of Neon & Ambition...</b>\n\nClub Velvet was once the crown jewel of the nightlife district—until rival syndicates drove it to the brink.",
            "<b>Your Mission as Manager:</b>\n\nScout 25 unique hostesses, customize your 6 Platinum aces, stock top-shelf Champagne & Cuban Cigars, and win over the city.",
            "<b>Claim the Crown!</b>\n\nConquer all 10 Cabaret Leagues—from Rookie Alley to the Grand Prix Final—and become the <b>KING OF CABARET</b>!"
        };

        private void Start()
        {
            if (titleRoot != null) titleRoot.SetActive(true);
            if (introRoot != null) introRoot.SetActive(false);
            if (gameplayHudObjects != null)
                foreach (var g in gameplayHudObjects)
                    if (g != null) g.SetActive(false);

            bool hasSave = PlayerPrefs.HasKey("CabaretClub_UnitySave_v1");
            if (continueBtn != null)
            {
                continueBtn.gameObject.SetActive(hasSave);
                continueBtn.onClick.AddListener(EnterOffice);
            }
            if (continuePlaque3D != null)
            {
                continuePlaque3D.gameObject.SetActive(hasSave);
                continuePlaque3D.onClick.AddListener(EnterOffice);
            }
            if (newGameBtn != null) newGameBtn.onClick.AddListener(StartNewGame);
            if (newGamePlaque3D != null) newGamePlaque3D.onClick.AddListener(StartNewGame);
            if (nextIntroBtn != null) nextIntroBtn.onClick.AddListener(AdvanceIntro);
            if (skipIntroBtn != null) skipIntroBtn.onClick.AddListener(EnterOffice);

            if (introDirector != null) introDirector.PlayIntro();
        }

        private void StartNewGame()
        {
            PlayerPrefs.DeleteKey("CabaretClub_UnitySave_v1");
            PlayerPrefs.Save();
            introStep = 0;
            if (titleRoot != null) titleRoot.SetActive(false);
            if (titleWorldRoot != null) titleWorldRoot.SetActive(false);
            if (introRoot != null) introRoot.SetActive(true);
            ShowIntroSlide();
        }

        private void AdvanceIntro()
        {
            introStep++;
            if (introStep >= introSlides.Length)
                EnterOffice();
            else
                ShowIntroSlide();
        }

        private void ShowIntroSlide()
        {
            if (introBodyText != null && introStep < introSlides.Length)
                introBodyText.text = introSlides[introStep];
        }

        private void EnterOffice()
        {
            if (!string.IsNullOrEmpty(gameplaySceneName))
            {
                SceneManager.LoadScene(gameplaySceneName);
                return;
            }
            if (titleRoot != null) titleRoot.SetActive(false);
            if (titleWorldRoot != null) titleWorldRoot.SetActive(false);
            if (introRoot != null) introRoot.SetActive(false);
            if (clubOffice != null) clubOffice.ShowOffice();
        }
    }
}
