using UnityEngine;
using UnityEngine.EventSystems;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>Attached to each Screen-Space Booth HUD bubble to allow clicking OR dragging a seated hostess back to Standby.</summary>
    public class BoothHudDragHandler : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public TableController table;
        public HostessBenchUI benchUI;
        public HandSignalPopupUI signalPopup;
        public CheckoutPopupUI checkoutPopup;
        private bool dragged;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (dragged) { dragged = false; return; }
            if (table == null) return;
            if (table.currentState == TableState.ReadyToCheckout && checkoutPopup != null)
                checkoutPopup.OpenForTable(table);
            else if (table.currentState == TableState.NeedsAttention && signalPopup != null)
                signalPopup.OpenForTable(table);
            else if (benchUI != null)
                benchUI.OnTableTapped(table);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (table == null || table.assignedHostess == null) return;
            dragged = true;
            HostessDragDropController.Instance?.BeginDragFromTable(table, eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!dragged) return;
            HostessDragDropController.Instance?.UpdateDrag(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!dragged) return;
            HostessDragDropController.Instance?.EndDrag(eventData.position);
            dragged = false;
        }
    }
}
