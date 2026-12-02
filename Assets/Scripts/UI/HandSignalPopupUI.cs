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

        private TableController targetTable;

        private void Awake()
        {
            Bind(guestGlassBtn, HandSignalType.GuestGlass);
            Bind(ladysGlassBtn, HandSignalType.LadysGlass);
            Bind(iceBtn, HandSignalType.Ice);
            Bind(ashtrayBtn, HandSignalType.Ashtray);
            Bind(menuBtn, HandSignalType.Menu);
            Bind(towelBtn, HandSignalType.Towel);

            if (panelRoot != null)
                panelRoot.SetActive(false);
        }

        public void OpenForTable(TableController table)
        {
            if (table == null || table.currentState != TableState.NeedsAttention)
                return;

            targetTable = table;
            if (panelRoot != null)
                panelRoot.SetActive(true);
        }

        public void Close()
        {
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
