using UnityEngine;
using UnityEngine.UI;
using CabaretClub.Core;
using CabaretClub.Audio;

namespace CabaretClub.UI
{
    /// <summary>
    /// In-shift Pause Menu for Unity: freezes Time.timeScale, adjusts volume,
    /// switches music tracks, restarts, or quits the shift.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        public GameObject panelRoot;
        public ClubGameManager gameManager;
        public MusicManager musicManager;

        public Button resumeButton;
        public Button nextTrackButton;
        public Button restartButton;
        public Button quitShiftButton;
        public Slider volumeSlider;

        public static bool IsPaused { get; private set; }
        private bool isPaused = false;

        private void Awake()
        {
            if (panelRoot != null)
                panelRoot.SetActive(false);

            if (resumeButton != null)
                resumeButton.onClick.AddListener(TogglePause);

            if (nextTrackButton != null && musicManager != null)
                nextTrackButton.onClick.AddListener(musicManager.NextTrack);

            if (restartButton != null && gameManager != null)
                restartButton.onClick.AddListener(() => { TogglePause(); gameManager.StartShift(); });

            if (quitShiftButton != null && gameManager != null)
                quitShiftButton.onClick.AddListener(() =>
                {
                    if (isPaused) TogglePause();
                    gameManager.isShiftRunning = false;
                });

            if (volumeSlider != null && musicManager != null)
            {
                volumeSlider.value = musicManager.volume;
                volumeSlider.onValueChanged.AddListener(v =>
                {
                    musicManager.volume = v;
                    var src = musicManager.GetComponent<AudioSource>();
                    if (src != null) src.volume = v;
                });
            }
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
            IsPaused = isPaused;
            Time.timeScale = isPaused ? 0f : 1f;
            if (panelRoot != null)
                panelRoot.SetActive(isPaused);
        }
    }
}
