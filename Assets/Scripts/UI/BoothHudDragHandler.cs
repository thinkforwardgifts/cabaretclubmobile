using UnityEngine;
using UnityEngine.EventSystems;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>Attached to each Screen-Space Booth HUD bubble to allow 1-click popup entry, hover guest preview, OR dragging an active hostess back to Standby.</summary>
    public class BoothHudDragHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public TableController table;
        public HostessBenchUI benchUI;
        public HandSignalPopupUI signalPopup;
        public CheckoutPopupUI checkoutPopup;
        private bool dragged;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (table == null) return;
            var b = benchUI != null ? benchUI : FindAnyObjectByType<HostessBenchUI>();
            if (b != null) b.SetHoveredTable(table);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (table == null) return;
            var b = benchUI != null ? benchUI : FindAnyObjectByType<HostessBenchUI>();
            if (b != null) b.ClearHoveredTable(table);
        }

        private static bool IsShiftActiveAndOpen()
        {
            var gm = FindAnyObjectByType<CabaretClub.Core.ClubGameManager>();
            return gm == null || (gm.isShiftRunning && !gm.isClosingShift);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (table == null || !IsShiftActiveAndOpen()) return;
            // Instant 1-touch automatic menu popup on Help / Trouble / Checkout (never blocked by micro-drag movement!)
            if (table.currentState == TableState.ReadyToCheckout)
            {
                var chk = checkoutPopup != null ? checkoutPopup : FindAnyObjectByType<CheckoutPopupUI>(FindObjectsInactive.Include);
                if (chk != null) chk.OpenForTable(table);
            }
            else if (table.currentState == TableState.NeedsAttention)
            {
                var sig = signalPopup != null ? signalPopup : FindAnyObjectByType<HandSignalPopupUI>(FindObjectsInactive.Include);
                if (sig != null) sig.OpenForTable(table);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (dragged) { dragged = false; return; }
            if (table == null || !IsShiftActiveAndOpen()) return;
            if (table.currentState == TableState.ReadyToCheckout)
            {
                var chk = checkoutPopup != null ? checkoutPopup : FindAnyObjectByType<CheckoutPopupUI>(FindObjectsInactive.Include);
                if (chk != null) chk.OpenForTable(table);
            }
            else if (table.currentState == TableState.NeedsAttention)
            {
                var sig = signalPopup != null ? signalPopup : FindAnyObjectByType<HandSignalPopupUI>(FindObjectsInactive.Include);
                if (sig != null) sig.OpenForTable(table);
            }
            else if (benchUI != null)
            {
                benchUI.OnTableTapped(table);
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (table == null || table.assignedHostess == null || !IsShiftActiveAndOpen()) return;
            // Never start a drag when the booth needs Help / Trouble / Checkout — pressing opens the menu automatically!
            if (table.currentState != TableState.ActiveService) return;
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
