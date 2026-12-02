using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// Enables touch/mouse drag-and-drop from a hostess bench card directly onto a TableController.
    /// </summary>
    public class HostessDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public HostessData hostess;
        public HostessBenchUI benchUI;
        public RectTransform dragGhostIcon;

        private Canvas parentCanvas;

        private void Awake()
        {
            parentCanvas = GetComponentInParent<Canvas>();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (hostess == null || benchUI == null) return;
            benchUI.SelectHostess(hostess);

            if (dragGhostIcon != null)
            {
                dragGhostIcon.gameObject.SetActive(true);
                dragGhostIcon.position = eventData.position;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (dragGhostIcon != null)
                dragGhostIcon.position = eventData.position;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragGhostIcon != null)
                dragGhostIcon.gameObject.SetActive(false);

            if (benchUI == null) return;

            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, results);
            foreach (var hit in results)
            {
                var table = hit.gameObject.GetComponentInParent<TableController>();
                if (table != null)
                {
                    benchUI.OnTableTapped(table);
                    break;
                }
            }
        }
    }
}
