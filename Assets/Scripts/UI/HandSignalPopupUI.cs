using UnityEngine;
using UnityEngine.UI;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// 6-button quick-response popup for resolving a table's hand-signal request
    /// (Guest Glass, Lady's Glass, Ice, Ashtray, Menu, Towel).
    /// </summary>
    public class HandSignalPopupUI : MonoBehaviour
    {
        public GameObject panelRoot;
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
            if (serveDrinkBtn != null) serveDrinkBtn.gameObject.SetActive(table.activeDrinkOrder != null);
            if (scoldRowdyBtn != null) scoldRowdyBtn.gameObject.SetActive(table.isRowdyEvent);
            if (securityBtn != null)   securityBtn.gameObject.SetActive(table.isRowdyEvent);
            if (panelRoot != null)
                panelRoot.SetActive(true);
            var bench = FindAnyObjectByType<HostessBenchUI>();
            if (bench != null) bench.gameObject.SetActive(false);
            Time.timeScale = 0f;
            var camCtrl = FindAnyObjectByType<Club3DCameraController>();
            if (camCtrl != null) camCtrl.ZoomToBooth(table.transform);
        }

        public void Close()
        {
            Time.timeScale = 1f;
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
