using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CabaretClub.UI
{
    /// <summary>
    /// First-time multi-page Classic Cabaret Cabaret Club tutorial overlay (no story dialogue—pure gameplay rules).
    /// Auto-opens once on first visit to the Management Hub; can be reopened via the Help button.
    /// </summary>
    public class GameplayTutorialUI : MonoBehaviour
    {
        public GameObject panelRoot;
        public TMP_Text titleText;
        public TMP_Text bodyText;
        public TMP_Text pageText;
        public Button prevBtn;
        public Button nextBtn;
        public Button closeBtn;

        private const string PrefKey = "Cabaret_GameplayTutSeen_v1";
        private int page = 0;

        private readonly (string title, string body)[] pages =
        {
            ("1. Hub Menu & Club Prep",
             "<b>• FLOOR LINEUP:</b> Assign up to 8 hostesses, drag to reorder, inspect stats, or spend Diamonds for <b>Spa Refresh (5 ◆)</b> & Headliner <b>Lv+1</b>.\n" +
             "<b>• TOKYO REGIONS:</b> Invest in <b>Partner Businesses</b> to grow Fans and unlock the region's Boss Battle at Rank #2.\n" +
             "<b>• BAR & UPGRADES:</b> Stock Liquor & Cigars for high-spending guests, and buy <b>Centerpieces (¥)</b> or <b>Themes (◆)</b>."),

            ("2. Floor Matching & Camera",
             "<b>• SEAT HOSTESSES:</b> Drag a hostess from the left <b>Standby</b> list onto any booth (or tap her, then tap a booth). Dragging back to Standby cancels or rests her.\n" +
             "<b>• LOOK & SERVICE MATCH:</b> Check each guest's preferred Look (<b>Bold / Elegant / Sweet / Playful</b>) and Service trait (<b>Banter / Energy / Romance / Service</b>) — match rings preview compatibility before you drop!\n" +
             "<b>• CAMERA:</b> Pinch or scroll to zoom, drag empty floor to pan, and double-tap to reset."),

            ("3. Hand Signals & Showtime",
             "<b>• HAND SIGNALS:</b> When a booth flashes <b>Help please!</b>, tap it before the timer expires and pick the right item (<b>Guest Glass / Lady's Glass / Ice / Ashtray / Menu / Towel</b>) to boost mood and Showtime charge.\n" +
             "<b>• SHOWTIME (TOP-RIGHT):</b> Once the gauge hits <b>Lv.1 (33%)</b> or higher, tap <b>SHOWTIME!</b> to boost table spending, pause stamina drain, heal tables (Lv.2+), and shield booths from Boss attacks!"),

            ("4. Fatigue, Leveling & Dates",
             "<b>• 2-SHIFT FATIGUE:</b> Working drains stamina at a steady rate—every girl can work <b>2 full 3-minute shifts</b> before needing a shift off on the bench (or a quick <b>Spa Refresh</b>).\n" +
             "<b>• LEVELING (LV. 1–30):</b> Working shifts & earning sales grants XP to raise Max HP and <b>Service Stats</b>.\n" +
             "<b>• SPECIAL TRAINING DATES:</b> Headliners unlock Dates at <b>Lv.1, Lv.10, and Lv.15</b>. Your 4 dialogue choices train their <b>Look Stats</b> + XP (and can be replayed with ◆)!"),

            ("5. Boss Battles & Diamonds",
             "<b>• BOSS BATTLES:</b> Reach Rank #2 in a Tokyo Region to challenge its Rival Club! Out-earn them before time runs out to win Yen bonuses, <b>+25 ◆</b>, Storyline Cutscenes, and expand your club (4 → 6 → 8 booths).\n" +
             "<b>• DIAMONDS (◆):</b> Earn Diamonds from Boss Victories & Dates—or grab packs in the Store—for <b>Club Themes</b>, <b>Spa Refresh</b>, <b>Date Replay</b>, and progressive Headliner <b>Lv+1</b> boosts.")
        };

        private void Awake()
        {
            if (prevBtn != null) prevBtn.onClick.AddListener(() => SetPage(page - 1));
            if (nextBtn != null) nextBtn.onClick.AddListener(() =>
            {
                if (page >= pages.Length - 1) CloseTutorial();
                else SetPage(page + 1);
            });
            if (closeBtn != null) closeBtn.onClick.AddListener(CloseTutorial);
        }

        public void ShowIfFirstTime()
        {
            if (PlayerPrefs.GetInt(PrefKey, 0) == 0)
                OpenTutorial();
        }

        public void OpenTutorial()
        {
            page = 0;
            if (panelRoot != null) panelRoot.SetActive(true);
            Refresh();
        }

        public void CloseTutorial()
        {
            PlayerPrefs.SetInt(PrefKey, 1);
            PlayerPrefs.Save();
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void SetPage(int idx)
        {
            page = Mathf.Clamp(idx, 0, pages.Length - 1);
            Refresh();
        }

        private void Refresh()
        {
            if (titleText != null) titleText.text = pages[page].title;
            if (bodyText != null) bodyText.text = pages[page].body;
            if (pageText != null) pageText.text = $"{page + 1} / {pages.Length}";
            if (prevBtn != null) prevBtn.interactable = page > 0;
            if (nextBtn != null)
            {
                var lbl = nextBtn.GetComponentInChildren<TMP_Text>();
                if (lbl != null) lbl.text = page >= pages.Length - 1 ? "GOT IT!" : "NEXT >";
            }
        }
    }
}
