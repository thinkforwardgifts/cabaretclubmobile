using UnityEngine;
using UnityEngine.EventSystems;

namespace CabaretClub.UI
{
    /// <summary>Attached to each Standby Bench slot to preview hostess stats on hover and enable dragging into a booth.</summary>
    public class BenchSlotDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public HostessBenchUI benchUI;
        public int slotIndex;

        public void OnPointerEnter(PointerEventData eventData)
        {
            benchUI?.SetHoveredBenchSlot(slotIndex);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            benchUI?.ClearHoveredBenchSlot(slotIndex);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (HostessDragDropController.Instance == null || benchUI == null || benchUI.gameManager == null) return;
            if (slotIndex < 0 || slotIndex >= benchUI.gameManager.roster.Count) return;
            HostessDragDropController.Instance.BeginDragFromBench(benchUI.gameManager.roster[slotIndex], slotIndex, eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            HostessDragDropController.Instance?.UpdateDrag(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            HostessDragDropController.Instance?.EndDrag(eventData.position);
        }
    }
}
