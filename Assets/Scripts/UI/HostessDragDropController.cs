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
        private bool dragStartedFromTable;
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
            if (benchUI == null) benchUI = ClubSceneServices.Get<HostessBenchUI>();
            if (standbyDropZone == null && benchUI != null)
                standbyDropZone = benchUI.GetComponent<RectTransform>();

            cachedBoothHuds = ClubSceneServices.GetAll<BoothWorldHUD>(true);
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
            if (benchUI != null && !benchUI.CanSwapHostess(hostess)) return;

            draggingHostess = hostess;
            dragSourceTable = benchUI != null ? benchUI.FindAssignedTable(hostess) : null;
            dragStartedFromTable = false;
            if (benchUI != null) benchUI.selectedHostess = hostess;

            ShowGhost(hostess, rosterIndex, screenPos);
        }

        public void BeginDragFromTable(TableController sourceTable, Vector2 screenPos)
        {
            if (sourceTable == null || sourceTable.assignedHostess == null) return;
            // Never yank a hostess out of a booth that is actively requesting Help/Trouble/Checkout — clicking it opens the menu!
            if (sourceTable.currentState != TableState.ActiveService) return;

            draggingHostess = sourceTable.assignedHostess;
            dragSourceTable = sourceTable;
            dragStartedFromTable = true;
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

            // Live tactile hover lock-on ONLY when customer has physically sat down and booth can accept a hostess!
            BoothWorldHUD candidate = FindBoothHudAtScreenPoint(screenPos);
            BoothWorldHUD nextHover = (candidate != null && candidate.table != null && candidate.table.CanAcceptHostess) ? candidate : null;
            if (nextHover != hoveredBoothHud)
            {
                if (hoveredBoothHud != null && hoveredBoothHud.hudPanelRoot != null)
                    hoveredBoothHud.hudPanelRoot.transform.localScale = Vector3.one;
                hoveredBoothHud = nextHover;
                if (hoveredBoothHud != null && hoveredBoothHud.hudPanelRoot != null)
                {
                    hoveredBoothHud.hudPanelRoot.transform.localScale = Vector3.one * 1.14f;
                    CabaretHaptics.LightTap();
                }
            }
        }

        public float LastDragEndUnscaledTime { get; private set; } = -10f;

        public void EndDrag(Vector2 screenPos)
        {
            if (!IsDragging) return;
            LastDragEndUnscaledTime = Time.unscaledTime;
            if (hoveredBoothHud != null && hoveredBoothHud.hudPanelRoot != null)
                hoveredBoothHud.hudPanelRoot.transform.localScale = Vector3.one;
            hoveredBoothHud = null;

            HostessData h = draggingHostess;
            TableController src = dragSourceTable;
            bool fromTable = dragStartedFromTable;
            draggingHostess = null;
            dragSourceTable = null;
            dragStartedFromTable = false;
            if (dragGhostRect != null) dragGhostRect.gameObject.SetActive(false);

            // 1. Dropped onto the Standby Bench (only when dragged from a 3D table) -> return hostess to Standby!
            if (fromTable && src != null && standbyDropZone != null &&
                RectTransformUtility.RectangleContainsScreenPoint(standbyDropZone, screenPos))
            {
                src.RemoveHostessToStandby();
                if (benchUI != null) { benchUI.selectedHostess = null; benchUI.selectedWaitingTable = null; }
                return;
            }

            // 2. Check if dropped onto any Booth where the customer has ALREADY sat down (CanAcceptHostess)!
            TableController targetTable = FindBoothAtScreenPoint(screenPos);
            if (targetTable != null && targetTable != src && targetTable.CanAcceptHostess)
            {
                if (benchUI != null)
                {
                    benchUI.AssignOrSwapHostess(h, targetTable);
                    benchUI.selectedHostess = null;
                    benchUI.selectedWaitingTable = null;
                }
                else
                {
                    if (src != null) src.RemoveHostessToStandby();
                    targetTable.AssignHostess(h, 0);
                }
                return;
            }

            // 3. If dragged out of an active booth and released away from that booth, return her to Standby
            if (fromTable && src != null && targetTable != src)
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
                if (rt == null) continue;
                // Add generous 18px mobile thumb padding around booth bubbles
                if (RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos)
                    || RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos + new Vector2(18f, 0f))
                    || RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos - new Vector2(18f, 0f))
                    || RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos + new Vector2(0f, 18f))
                    || RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos - new Vector2(0f, 18f)))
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

                // Fallback 2: Drop directly on the 3D table or hostess seat in screen space
                var gm = benchUI != null ? benchUI.gameManager : null;
                if (gm != null && gm.tables != null)
                {
                    float maxDist = Mathf.Max(115f, Screen.height * 0.15f);
                    float bestDist = maxDist;
                    TableController bestTable = null;
                    for (int i = 0; i < gm.tables.Count; i++)
                    {
                        var t = gm.tables[i];
                        if (t == null || !t.gameObject.activeInHierarchy) continue;
                        Vector3 tablePos = t.transform.position + new Vector3(0f, 0.45f, 0f);
                        Vector3 seatPos = t.transform.position + new Vector3(0.55f, 0.45f, 0f);
                        foreach (var wp in new[] { tablePos, seatPos })
                        {
                            Vector3 sp = cam.WorldToScreenPoint(wp);
                            if (sp.z <= 0f) continue;
                            float d = Vector2.Distance(screenPos, new Vector2(sp.x, sp.y));
                            if (d < bestDist)
                            {
                                bestDist = d;
                                bestTable = t;
                            }
                        }
                    }
                    if (bestTable != null) return bestTable;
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
}
