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
            ("Cabaret Club: Management Hub",
             "<b>1. PRE-SHIFT:</b> Inspect your hostesses' <b>HP</b>, <b>Banter / Energy / Romance / Service</b> bars, and <b>Looks</b> ratings, and rest tired girls.\n\n" +
             "<b>2. TARGET AREA & OPEN:</b> Pick a target district to grow your Fanbase, then click <b>OPEN FOR BUSINESS</b> to launch a 3-minute shift.\n\n" +
             "<b>3. STYLING SUITE & RIVAL BATTLES:</b> Customize Headliner hostesses in 3D Dress-Up and challenge all 10 Rival Leagues!"),

            ("Cabaret Club: Matching, Drag & Zoom",
             "<b>DRAG OR TAP TO SEAT:</b> Drag any hostess from the left <b>Standby</b> column directly onto a booth (or tap her, then tap a booth). Drag a seated hostess back to Standby anytime to let her rest!\n\n" +
             "<b>MATCH PREVIEW & CAMERA:</b> Preview match rings (<b>Gold Double Ring / Emerald Ring / Amber Dashed Ring / Coral Broken Ring</b>) before dropping. Pinch or scroll to zoom, drag empty floor to pan, and double-tap to reset!"),

            ("Cabaret Club: Hand Signals & Help",
             "<b>HELP PLEASE!:</b> When a booth flashes <b>Help please!</b> with a countdown, tap the booth immediately to answer her hand signal:\n\n" +
             "• <b>Guest Glass / Lady's Glass / Ice / Ashtray / Menu / Towel</b>\n" +
             "• Correct service boosts guest mood, extends spending, and recovers the hostess's HP!\n" +
             "• Serve Champagne & Cigars from your Bar to maximize Mega-Rich tips."),

            ("Cabaret Club: Champagne Time & Rivals",
             "<b>CHAMPAGNE GAUGE (Lv.1 / Lv.2 / Lv.3):</b> Happy guests fill your gold Champagne Time Gauge at the bottom-right.\n\n" +
             "<b>CHAMPAGNE TIME:</b> Tap <b>CHAMPAGNE!</b> to uncork VIP bottles, boost spending, restore hostess HP, and shield tables from Boss kick-out attacks! Higher levels affect more tables.\n\n" +
             "<b>RIVAL BATTLES:</b> Out-earn rival clubs before time runs out to conquer their district and unlock new Headliner hostesses!")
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
