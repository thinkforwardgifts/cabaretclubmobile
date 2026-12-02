using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// Studio drag-and-drop controller for King of Cabaret:
    /// - Drag a hostess from the Left Standby Bench onto any Booth (3D collider or Screen-Space Booth HUD) to seat/swap her.
    /// - Drag a seated hostess OUT of a Booth HUD back to the Left Standby Bench (or release off-booth) to return her to Standby.
    /// </summary>
    public class HostessDragDropController : MonoBehaviour
    {
        public static HostessDragDropController Instance { get; private set; }

        public HostessBenchUI benchUI;
        public RectTransform standbyDropZone;
        public Canvas rootCanvas;

        private RectTransform dragGhostRect;
        private Image dragGhostImage;
        private HostessData draggingHostess;
        private TableController dragSourceTable;
        private BoothWorldHUD[] cachedBoothHuds;
        private BoothWorldHUD hoveredBoothHud;
        private static readonly Vector2 FingerOffset = new Vector2(0f, 48f); // Keep portrait clearly visible above thumb
        public bool IsDragging => draggingHostess != null;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (rootCanvas == null) rootCanvas = GetComponentInParent<Canvas>();
            if (benchUI == null) benchUI = FindAnyObjectByType<HostessBenchUI>();
            if (standbyDropZone == null && benchUI != null)
                standbyDropZone = benchUI.GetComponent<RectTransform>();

            cachedBoothHuds = FindObjectsByType<BoothWorldHUD>(FindObjectsSortMode.None);
            BuildDragGhost();
        }

        private void BuildDragGhost()
        {
            if (rootCanvas == null) return;
            var ghostObj = new GameObject("HostessDragGhost", typeof(RectTransform));
            ghostObj.transform.SetParent(rootCanvas.transform, false);
            dragGhostRect = ghostObj.GetComponent<RectTransform>();
            dragGhostRect.sizeDelta = new Vector2(88f, 88f);

            var frame = ghostObj.AddComponent<Image>();
            var frameSp = Resources.Load<Sprite>("UI/Studio_SelectedRow");
            if (frameSp != null) { frame.sprite = frameSp; frame.type = Image.Type.Sliced; }
            else frame.color = new Color(1f, 0.84f, 0.2f, 0.9f);
            frame.raycastTarget = false;

            var imgObj = new GameObject("Portrait", typeof(RectTransform));
            imgObj.transform.SetParent(ghostObj.transform, false);
            var irt = imgObj.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.08f, 0.08f);
            irt.anchorMax = new Vector2(0.92f, 0.92f);
            irt.offsetMin = Vector2.zero;
            irt.offsetMax = Vector2.zero;
            dragGhostImage = imgObj.AddComponent<Image>();
            dragGhostImage.preserveAspect = true;
            dragGhostImage.raycastTarget = false;

            ghostObj.SetActive(false);
        }

        public void BeginDragFromBench(HostessData hostess, int rosterIndex, Vector2 screenPos)
        {
            if (hostess == null || hostess.currentStamina <= 10f) return;
            if (benchUI != null && benchUI.IsHostessBusy(hostess)) return;

            draggingHostess = hostess;
            dragSourceTable = null;
            if (benchUI != null) benchUI.selectedHostess = hostess;

            ShowGhost(hostess, rosterIndex, screenPos);
        }

        public void BeginDragFromTable(TableController sourceTable, Vector2 screenPos)
        {
            if (sourceTable == null || sourceTable.assignedHostess == null) return;
            if (sourceTable.currentState != TableState.ActiveService && sourceTable.currentState != TableState.NeedsAttention) return;

            draggingHostess = sourceTable.assignedHostess;
            dragSourceTable = sourceTable;
            int idx = (benchUI != null && benchUI.gameManager != null)
                ? Mathf.Max(0, benchUI.gameManager.roster.IndexOf(draggingHostess))
                : 0;
            if (benchUI != null) benchUI.selectedHostess = draggingHostess;

            ShowGhost(draggingHostess, idx, screenPos);
        }

        public void UpdateDrag(Vector2 screenPos)
        {
            if (!IsDragging || dragGhostRect == null) return;
            dragGhostRect.position = screenPos + FingerOffset;

            // Live tactile hover lock-on: scale hovered booth HUD to 1.12x so player feels target lock before release
            BoothWorldHUD nextHover = FindBoothHudAtScreenPoint(screenPos);
            if (nextHover != hoveredBoothHud)
            {
                if (hoveredBoothHud != null && hoveredBoothHud.hudPanelRoot != null)
                    hoveredBoothHud.hudPanelRoot.transform.localScale = Vector3.one;
                hoveredBoothHud = nextHover;
                if (hoveredBoothHud != null && hoveredBoothHud.hudPanelRoot != null)
                    hoveredBoothHud.hudPanelRoot.transform.localScale = Vector3.one * 1.12f;
            }
        }

        public void EndDrag(Vector2 screenPos)
        {
            if (!IsDragging) return;
            if (hoveredBoothHud != null && hoveredBoothHud.hudPanelRoot != null)
                hoveredBoothHud.hudPanelRoot.transform.localScale = Vector3.one;
            hoveredBoothHud = null;

            HostessData h = draggingHostess;
            TableController src = dragSourceTable;
            draggingHostess = null;
            dragSourceTable = null;
            if (dragGhostRect != null) dragGhostRect.gameObject.SetActive(false);

            // 1. Dropped onto the Standby Bench -> return hostess to Standby!
            if (src != null && standbyDropZone != null &&
                RectTransformUtility.RectangleContainsScreenPoint(standbyDropZone, screenPos))
            {
                src.RemoveHostessToStandby();
                if (benchUI != null) { benchUI.selectedHostess = null; benchUI.selectedWaitingTable = null; }
                return;
            }

            // 2. Check if dropped onto any Booth (Screen-Space BoothWorldHUD rect OR 3D Booth collider)
            TableController targetTable = FindBoothAtScreenPoint(screenPos);
            if (targetTable != null && targetTable != src &&
                (targetTable.currentState == TableState.WaitingForHostess || targetTable.currentState == TableState.ActiveService))
            {
                if (src != null) src.RemoveHostessToStandby();
                int idx = (benchUI != null && benchUI.gameManager != null)
                    ? Mathf.Max(0, benchUI.gameManager.roster.IndexOf(h))
                    : 0;
                targetTable.AssignHostess(h, idx);
                if (benchUI != null) { benchUI.selectedHostess = null; benchUI.selectedWaitingTable = null; }
                return;
            }

            // 3. If dragged out of an active booth and released away from that booth, return her to Standby
            if (src != null && targetTable != src)
                src.RemoveHostessToStandby();

            if (benchUI != null) benchUI.selectedHostess = null;
        }

        private BoothWorldHUD FindBoothHudAtScreenPoint(Vector2 screenPos)
        {
            if (cachedBoothHuds == null) return null;
            for (int i = 0; i < cachedBoothHuds.Length; i++)
            {
                var h = cachedBoothHuds[i];
                if (h == null || h.table == null || h.hudPanelRoot == null || !h.hudPanelRoot.activeInHierarchy) continue;
                var rt = h.hudPanelRoot.GetComponent<RectTransform>();
                if (rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos))
                    return h;
            }
            return null;
        }

        private TableController FindBoothAtScreenPoint(Vector2 screenPos)
        {
            // Zero-GC check against cached Screen-Space BoothWorldHUD bubbles first
            var hud = FindBoothHudAtScreenPoint(screenPos);
            if (hud != null) return hud.table;

            // Fallback: 3D Physics Raycast onto Booth3DClickHandler colliders
            Camera cam = Camera.main;
            if (cam != null)
            {
                Ray ray = cam.ScreenPointToRay(screenPos);
                var hits = Physics.RaycastAll(ray, 50f);
                for (int i = 0; i < hits.Length; i++)
                {
                    var click = hits[i].collider.GetComponentInParent<Booth3DClickHandler>();
                    if (click != null && click.table != null)
                        return click.table;
                }
            }
            return null;
        }

        private void ShowGhost(HostessData hostess, int rosterIndex, Vector2 screenPos)
        {
            if (dragGhostRect == null || dragGhostImage == null) return;
            dragGhostImage.sprite = PortraitCache.Get(hostess.id, rosterIndex);
            dragGhostRect.SetAsLastSibling();
            dragGhostRect.position = screenPos + FingerOffset;
            dragGhostRect.gameObject.SetActive(true);
        }
    }

    /// <summary>Attached to each Standby Bench slot to enable dragging a hostess straight into a booth.</summary>
    public class BenchSlotDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public HostessBenchUI benchUI;
        public int slotIndex;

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
