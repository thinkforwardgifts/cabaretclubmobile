using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// 6-button quick-response popup for resolving a table's hand-signal request
    /// (Guest Glass, Lady's Glass, Ice, Ashtray, Menu, Towel) or Rowdy Trouble event.
    /// </summary>
    public class HandSignalPopupUI : MonoBehaviour
    {
        public GameObject panelRoot;
        public TMP_Text headerText;
        public Button guestGlassBtn;
        public Button ladysGlassBtn;
        public Button iceBtn;
        public Button ashtrayBtn;
        public Button menuBtn;
        public Button towelBtn;
        public Button serveDrinkBtn;
        public Button scoldRowdyBtn;
        public Button securityBtn;

        public CabaretClub.Core.ClubProgressionManager progression;
        private TableController targetTable;

        private void Awake()
        {
            Bind(guestGlassBtn, HandSignalType.GuestGlass);
            Bind(ladysGlassBtn, HandSignalType.LadysGlass);
            Bind(iceBtn, HandSignalType.Ice);
            Bind(ashtrayBtn, HandSignalType.Ashtray);
            Bind(menuBtn, HandSignalType.Menu);
            Bind(towelBtn, HandSignalType.Towel);

            if (serveDrinkBtn != null)
                serveDrinkBtn.onClick.AddListener(() => { targetTable?.ResolveDrinkOrder(true); Close(); });
            if (scoldRowdyBtn != null)
                scoldRowdyBtn.onClick.AddListener(() => { targetTable?.ResolveRowdy(1); Close(); });
            if (securityBtn != null)
                securityBtn.onClick.AddListener(() => { targetTable?.ResolveRowdy(2); Close(); });

            if (panelRoot != null)
                panelRoot.SetActive(false);
        }

        public void OpenForTable(TableController table)
        {
            if (table == null || table.currentState != TableState.NeedsAttention)
                return;

            targetTable = table;
            bool isRowdy = table.isRowdyEvent;
            bool showSignals = !isRowdy && table.activeSignal.HasValue;
            if (guestGlassBtn != null) guestGlassBtn.gameObject.SetActive(showSignals);
            if (ladysGlassBtn != null) ladysGlassBtn.gameObject.SetActive(showSignals);
            if (iceBtn != null)        iceBtn.gameObject.SetActive(showSignals);
            if (ashtrayBtn != null)    ashtrayBtn.gameObject.SetActive(showSignals);
            if (menuBtn != null)       menuBtn.gameObject.SetActive(showSignals);
            if (towelBtn != null)      towelBtn.gameObject.SetActive(showSignals);
            if (serveDrinkBtn != null) serveDrinkBtn.gameObject.SetActive(!isRowdy && table.activeDrinkOrder != null);
            if (scoldRowdyBtn != null) scoldRowdyBtn.gameObject.SetActive(isRowdy);
            if (securityBtn != null)   securityBtn.gameObject.SetActive(isRowdy);

            if (headerText != null)
            {
                if (isRowdy)
                    headerText.text = "<color=#FF4455>Trouble!</color> Guest is getting rowdy.";
                else if (table.activeSignal.HasValue)
                {
                    headerText.text = table.activeSignal.Value switch
                    {
                        HandSignalType.GuestGlass => "Signal: Holding an empty glass up...",
                        HandSignalType.LadysGlass => "Signal: Pointing to her own glass...",
                        HandSignalType.Ice        => "Signal: Forming a C-shape with hand...",
                        HandSignalType.Ashtray    => "Signal: Tapping two fingers together...",
                        HandSignalType.Menu       => "Signal: Opening both palms like a book...",
                        HandSignalType.Towel      => "Signal: Folding hands like a warm towel...",
                        _                         => "She's giving a hand signal."
                    };
                }
                else
                {
                    headerText.text = "She's giving a signal.";
                }
            }
            if (panelRoot != null)
                panelRoot.SetActive(true);
            var bench = FindAnyObjectByType<HostessBenchUI>();
            if (bench != null) bench.gameObject.SetActive(false);
            // Authentic Yakuza 0 Cabaret Club Czar: keep the 3-minute shift clock, animations & tabletop physics running LIVE!
            // Start the hostess's 2-pass hand signal playback (once + 1 repeat; if you miss it, you miss it!)
            if (showSignals)
            {
                var vis = table.GetComponent<Booth3DVisuals>();
                if (vis != null && vis.hostessMover != null)
                {
                    var hPose = vis.hostessMover.GetComponent<CabaretVrmPoseDriver>();
                    if (hPose != null) hPose.TriggerHandSignalTwoPass();
                }
            }
            var camCtrl = FindAnyObjectByType<Club3DCameraController>();
            if (camCtrl != null) camCtrl.ZoomToBooth(table.transform);
        }

        private void Update()
        {
            if (targetTable == null || panelRoot == null || !panelRoot.activeSelf) return;
            // Auto-close cleanly if the shift ends or the table request expires while zoomed in
            if (targetTable.currentState != TableState.NeedsAttention)
                Close();
        }

        public void Close()
        {
            var camCtrl = FindAnyObjectByType<Club3DCameraController>();
            if (camCtrl != null) camCtrl.ClearBoothZoom();
            var bench = FindAnyObjectByType<HostessBenchUI>(FindObjectsInactive.Include);
            if (bench != null) bench.gameObject.SetActive(true);
            targetTable = null;
            if (panelRoot != null)
                panelRoot.SetActive(false);
        }

        private void Bind(Button btn, HandSignalType signal)
        {
            if (btn == null) return;
            btn.onClick.AddListener(() =>
            {
                if (targetTable != null)
                    targetTable.ResolveHandSignal(signal);
                Close();
            });
        }
    }
}
