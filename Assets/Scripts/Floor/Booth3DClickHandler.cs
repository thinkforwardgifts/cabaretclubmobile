using UnityEngine;
using UnityEngine.EventSystems;
using CabaretClub.UI;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Allows clicking/tapping directly on a 3D Booth in the 3D world
    /// to assign a selected hostess, open Hand-Signal Popup, or open Checkout Popup.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Booth3DClickHandler : MonoBehaviour
    {
        public TableController table;
        public HostessBenchUI benchUI;
        public HandSignalPopupUI signalPopup;
        public CheckoutPopupUI checkoutPopup;

        private void OnMouseDown()
        {
            if (table == null) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            if (table.currentState == TableState.ReadyToCheckout && checkoutPopup != null)
            {
                checkoutPopup.OpenForTable(table);
            }
            else if (table.currentState == TableState.NeedsAttention && signalPopup != null)
            {
                signalPopup.OpenForTable(table);
            }
            else if (benchUI != null)
            {
                benchUI.OnTableTapped(table);
            }
        }
    }
}
