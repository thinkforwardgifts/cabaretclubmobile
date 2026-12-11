using System.Collections.Generic;
using UnityEngine;
using CabaretClub.Core;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CabaretClub.UI;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Allows clicking/tapping directly on a 3D Booth in the 3D world
    /// to assign a selected hostess, open Hand-Signal / Trouble Popup, or open Checkout Popup
    /// automatically on a single click without legacy OnMouseDown or invisible-UI raycast blocks.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Booth3DClickHandler : MonoBehaviour
    {
        public TableController table;
        public HostessBenchUI benchUI;
        public HandSignalPopupUI signalPopup;
        public CheckoutPopupUI checkoutPopup;

        private static int s_lastProcessedFrame = -1;
        private static Vector2 s_pressStartPos;
        private static bool s_pressTracking = false;
        private static Booth3DClickHandler s_lastHovered3D;
        private static readonly List<RaycastResult> s_uiHits = new List<RaycastResult>(16);

        private void Update()
        {
            // Run centralized 3D floor tap & hover dispatch once per frame across all Booth3DClickHandlers
            if (Time.frameCount == s_lastProcessedFrame) return;
            s_lastProcessedFrame = Time.frameCount;

            bool down = Input.GetMouseButtonDown(0);
            bool up   = Input.GetMouseButtonUp(0);
            Vector2 pos = Input.mousePosition;

            if (Input.touchCount == 1)
            {
                Touch t = Input.GetTouch(0);
                pos = t.position;
                down = t.phase == TouchPhase.Began;
                up   = t.phase == TouchPhase.Ended;
            }
            else if (Input.touchCount > 1)
            {
                s_pressTracking = false;
                return;
            }

            if (down)
            {
                if (IsPointerOverInteractiveUI(pos))
                {
                    s_pressTracking = false;
                    return;
                }
                s_pressStartPos = pos;
                s_pressTracking = true;
            }
            else if (up && s_pressTracking)
            {
                s_pressTracking = false;
                if (Vector2.Distance(pos, s_pressStartPos) > 22f) return; // Ignore camera pan drags
                if (IsPointerOverInteractiveUI(pos)) return;
                Dispatch3DBoothTap(pos);
            }
            else if (Input.touchCount == 0 && !s_pressTracking)
            {
                Update3DBoothHover(pos);
            }
        }

        private static void Update3DBoothHover(Vector2 screenPos)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            var camCtrl = cam.GetComponent<Club3DCameraController>();
            if (camCtrl != null && (camCtrl.cinematicShowcase || camCtrl.IsZoomedIntoBooth)) return;

            if (IsPointerOverInteractiveUI(screenPos))
            {
                if (s_lastHovered3D != null)
                {
                    s_lastHovered3D.benchUI?.ClearHoveredTable(s_lastHovered3D.table);
                    s_lastHovered3D = null;
                }
                return;
            }

            Ray ray = cam.ScreenPointToRay(screenPos);
            RaycastHit[] hits = Physics.RaycastAll(ray, 60f);
            Booth3DClickHandler closest = null;
            float bestDist = float.MaxValue;
            if (hits != null)
            {
                for (int i = 0; i < hits.Length; i++)
                {
                    var h = hits[i].collider != null ? hits[i].collider.GetComponentInParent<Booth3DClickHandler>() : null;
                    if (h == null || h.table == null || !h.table.gameObject.activeInHierarchy) continue;
                    if (hits[i].distance < bestDist)
                    {
                        bestDist = hits[i].distance;
                        closest = h;
                    }
                }
            }

            if (closest != s_lastHovered3D)
            {
                if (s_lastHovered3D != null)
                    s_lastHovered3D.benchUI?.ClearHoveredTable(s_lastHovered3D.table);
                s_lastHovered3D = closest;
            }
            if (closest != null && closest.benchUI != null)
                closest.benchUI.SetHoveredTable(closest.table);
        }

        private static bool IsPointerOverInteractiveUI(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;
            var ped = new PointerEventData(EventSystem.current) { position = screenPos };
            s_uiHits.Clear();
            EventSystem.current.RaycastAll(ped, s_uiHits);
            for (int i = 0; i < s_uiHits.Count; i++)
            {
                var go = s_uiHits[i].gameObject;
                if (go == null || !go.activeInHierarchy) continue;

                // Ignore non-interactive informational overlays (e.g. ClubEventLog, FloorGuestPreview, hidden CanvasGroups)
                bool hiddenByGroup = false;
                foreach (var cg in go.GetComponentsInParent<CanvasGroup>())
                {
                    if (cg.alpha <= 0.05f || !cg.blocksRaycasts) { hiddenByGroup = true; break; }
                }
                if (hiddenByGroup) continue;

                var g = go.GetComponent<Graphic>();
                if (g != null && (!g.raycastTarget || g.color.a <= 0.02f)) continue;

                // Only block 3D booth clicks when clicking an actual interactive UI control (Bench, Booth Bubble, Popup Menu, Top Button)
                if (go.GetComponentInParent<Button>() != null ||
                    go.GetComponentInParent<Slider>() != null ||
                    go.GetComponentInParent<ScrollRect>() != null ||
                    go.GetComponentInParent<BoothHudDragHandler>() != null ||
                    go.GetComponentInParent<BoothWorldHUD>() != null ||
                    go.GetComponentInParent<HandSignalPopupUI>() != null ||
                    go.GetComponentInParent<CheckoutPopupUI>() != null ||
                    go.GetComponentInParent<HostessBenchUI>() != null ||
                    go.GetComponentInParent<ClubOfficeScreen>() != null)
                {
                    return true;
                }
            }
            return false;
        }

        private static void Dispatch3DBoothTap(Vector2 screenPos)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            var camCtrl = cam.GetComponent<Club3DCameraController>();
            if (camCtrl != null && (camCtrl.cinematicShowcase || camCtrl.IsZoomedIntoBooth)) return;

            Ray ray = cam.ScreenPointToRay(screenPos);
            RaycastHit[] hits = Physics.RaycastAll(ray, 60f);
            if (hits == null || hits.Length == 0) return;

            Booth3DClickHandler bestUrgent = null;
            float bestUrgentDist = float.MaxValue;
            Booth3DClickHandler bestAny = null;
            float bestAnyDist = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i].collider != null ? hits[i].collider.GetComponentInParent<Booth3DClickHandler>() : null;
                if (h == null || h.table == null || !h.table.gameObject.activeInHierarchy) continue;

                bool isUrgentPopup = h.table.currentState == TableState.NeedsAttention ||
                                     h.table.currentState == TableState.ReadyToCheckout;
                if (isUrgentPopup && hits[i].distance < bestUrgentDist)
                {
                    bestUrgentDist = hits[i].distance;
                    bestUrgent = h;
                }
                if (hits[i].distance < bestAnyDist)
                {
                    bestAnyDist = hits[i].distance;
                    bestAny = h;
                }
            }

            Booth3DClickHandler chosen = bestUrgent != null ? bestUrgent : bestAny;
            if (chosen != null)
                chosen.HandleBoothClicked();
        }

        public void HandleBoothClicked()
        {
            if (table == null) return;
            var gm = ClubSceneServices.Get<CabaretClub.Core.ClubGameManager>();
            if (gm != null && (!gm.isShiftRunning || gm.isClosingShift)) return;
            if (!CabaretClub.UI.TutorialShiftDirector.AllowsTableTap(table)) return;

            if (table.currentState == TableState.ReadyToCheckout)
            {
                var chk = checkoutPopup != null ? checkoutPopup : ClubSceneServices.Get<CheckoutPopupUI>(true);
                if (chk != null) chk.OpenForTable(table);
            }
            else if (table.currentState == TableState.NeedsAttention)
            {
                var sig = signalPopup != null ? signalPopup : ClubSceneServices.Get<HandSignalPopupUI>(true);
                if (sig != null) sig.OpenForTable(table);
            }
            else if (benchUI != null)
            {
                benchUI.OnTableTapped(table);
            }
        }
    }
}
