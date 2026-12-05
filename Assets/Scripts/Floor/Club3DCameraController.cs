using UnityEngine;
using UnityEngine.EventSystems;
using CabaretClub.Floor;
using CabaretClub.Monetization;
using CabaretClub.UI;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Smoothly pans the 3D overhead camera between the Left Wing (3D Booths 1-6)
    /// and Right Wing (3D Booths 7-12) in the 3D club scene.
    /// </summary>
    public class Club3DCameraController : MonoBehaviour
    {
        public ClubTierConfig tierConfig;
        public Vector3 leftWingCamPos = new Vector3(-0.15f, 6.20f, -11.50f);
        public Vector3 rightWingCamPos = new Vector3(15.45f, 5.55f, -9.65f);
        public Quaternion gameplayRot = Quaternion.Euler(23.5f, 0f, 0f);
        public bool cinematicShowcase = true;
        public bool titleEntranceHold = false;
        public float panSpeed = 6f;

        [Header("Pinch, Pan & Double-Tap")]
        public float zoomOffset = 0f;
        public float minZoomOffset = -2.4f; // Zoomed in closer
        public float maxZoomOffset = 0.95f; // Safely inside club ceiling & south wall (never clips blank!)
        public float scrollZoomSpeed = 2.4f;
        public float pinchZoomSpeed = 0.012f;
        public float panOffsetX = 0f;
        public float minPanX = -2.2f;
        public float maxPanX = 2.0f;

        private Camera cachedCam;
        private float baseFov = 46f;

        private void Awake()
        {
            cachedCam = GetComponent<Camera>();
            if (cachedCam != null) baseFov = cachedCam.fieldOfView;
        }

        private Transform zoomTargetBooth;
        private bool zoomForHandSignal = false;
        private System.Action onBoothZoomArrived;
        private float boothZoomElapsed = 0f;
        private bool hasFiredArrival = false;

        public bool IsZoomedIntoBooth => zoomTargetBooth != null;
        public Transform ZoomTargetBooth => zoomTargetBooth;

        public void ZoomToBooth(Transform booth, bool isHandSignal = false, System.Action onArrived = null)
        {
            zoomTargetBooth = booth;
            zoomForHandSignal = isHandSignal;
            onBoothZoomArrived = onArrived;
            boothZoomElapsed = 0f;
            hasFiredArrival = false;
        }

        public void ClearBoothZoom()
        {
            zoomTargetBooth = null;
            zoomForHandSignal = false;
            onBoothZoomArrived = null;
            boothZoomElapsed = 0f;
            hasFiredArrival = false;
        }
        public void ResetZoom() { zoomOffset = 0f; panOffsetX = 0f; }

        private bool viewingRightWing = false;
        private Vector2 swipeStart;
        private Vector2 lastDragPos;
        private bool isSwiping = false;
        private bool wasPinching = false;
        private float lastEmptyTapTime = -10f;

        private Vector3? menuPreviewFocusPos;

        public bool IsViewingRightWing => viewingRightWing;

        public void SetMenuPreviewFocus(Vector3? worldPos) => menuPreviewFocusPos = worldPos;

        public void PanLeft()  => viewingRightWing = false;

        public void PanRight()
        {
            if (tierConfig != null && tierConfig.CanScrollSecondWing)
                viewingRightWing = true;
        }

        private void Update()
        {
            if (zoomTargetBooth != null)
            {
                // Hand Signal: close-up hostess-biased framing so wrists & fingers read cleanly on mobile!
                // Rowdy / Checkout: full booth two-shot framing both hostess, guest, and tabletop.
                Vector3 targetPos = zoomForHandSignal
                    ? zoomTargetBooth.position + new Vector3(0.42f, 1.56f, -1.92f)
                    : zoomTargetBooth.position + new Vector3(0.15f, 1.72f, -2.65f);
                Vector3 lookAtPos = zoomForHandSignal
                    ? zoomTargetBooth.position + new Vector3(0.46f, 1.02f, 0.62f)
                    : zoomTargetBooth.position + new Vector3(0f, 0.82f, 0.55f);

                float dtZoom = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                boothZoomElapsed += dtZoom;
                float smooth = 1f - Mathf.Exp(-9f * dtZoom);
                transform.position = Vector3.Lerp(transform.position, targetPos, smooth);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookAtPos - transform.position), smooth);

                if (!hasFiredArrival && (Vector3.Distance(transform.position, targetPos) <= 0.16f || boothZoomElapsed >= 0.52f))
                {
                    hasFiredArrival = true;
                    var cb = onBoothZoomArrived;
                    onBoothZoomArrived = null;
                    cb?.Invoke();
                }
                return;
            }

            if (cinematicShowcase)
            {
                float smooth = 1f - Mathf.Exp(-3.5f * Mathf.Min(Time.deltaTime, 0.05f));
                if (titleEntranceHold)
                {
                    // Rock-steady Title Screen framing: clickable 3D START GAME plaques in foreground + full anime Hostess & Bar in midground!
                    Vector3 camPos = new Vector3(0f, 2.55f, -7.8f);
                    Vector3 focus  = new Vector3(0f, 1.30f, 1.2f);
                    transform.position = Vector3.Lerp(transform.position, camPos, smooth);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(focus - transform.position), smooth);
                    return;
                }

                // Static wide overview of the club floor, or framed on the currently selected Club Upgrade / Centerpiece
                Vector3 oFocus = menuPreviewFocusPos.HasValue ? menuPreviewFocusPos.Value : new Vector3(0f, 1.60f, 2.0f);
                Vector3 oPos   = menuPreviewFocusPos.HasValue
                    ? new Vector3(oFocus.x * 0.65f, Mathf.Clamp(oFocus.y + 2.15f, 2.2f, 5.2f), oFocus.z - 4.4f)
                    : new Vector3(0f, 4.10f, -8.2f);
                transform.position = Vector3.Lerp(transform.position, oPos, smooth);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(oFocus - transform.position), smooth);
                return;
            }

            // Mobile 2-finger pinch-to-zoom
            if (Input.touchCount == 2)
            {
                isSwiping = false;
                wasPinching = true;
                Touch t0 = Input.GetTouch(0);
                Touch t1 = Input.GetTouch(1);
                Vector2 prev0 = t0.position - t0.deltaPosition;
                Vector2 prev1 = t1.position - t1.deltaPosition;
                float prevDist = Vector2.Distance(prev0, prev1);
                float currDist = Vector2.Distance(t0.position, t1.position);
                float delta = currDist - prevDist;
                // Spreading fingers apart zooms in (decreases zoomOffset); pinching together zooms out
                zoomOffset = Mathf.Clamp(zoomOffset - delta * pinchZoomSpeed, minZoomOffset, maxZoomOffset);
            }
            else
            {
                // Desktop / Editor mouse scroll wheel zoom
                float scroll = Input.mouseScrollDelta.y;
                if (Mathf.Abs(scroll) > 0.01f)
                    zoomOffset = Mathf.Clamp(zoomOffset - scroll * scrollZoomSpeed * 0.35f, minZoomOffset, maxZoomOffset);

                // Suppress all camera pan/swipe while dragging a hostess or interacting with UI
                bool draggingHostess = HostessDragDropController.Instance != null && HostessDragDropController.Instance.IsDragging;
                bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

                if (draggingHostess)
                {
                    isSwiping = false;
                }
                else
                {
                    if (Input.touchCount == 0 && wasPinching)
                        wasPinching = false;

                    if (!wasPinching && !overUI && Input.GetMouseButtonDown(0))
                    {
                        swipeStart = Input.mousePosition;
                        lastDragPos = Input.mousePosition;
                        isSwiping = true;
                    }
                    else if (isSwiping && Input.GetMouseButton(0))
                    {
                        Vector2 cur = Input.mousePosition;
                        float deltaX = cur.x - lastDragPos.x;
                        lastDragPos = cur;
                        if (Mathf.Abs(deltaX) > 0.5f)
                            panOffsetX = Mathf.Clamp(panOffsetX - deltaX * 0.0085f, minPanX, maxPanX);
                    }
                    else if (Input.GetMouseButtonUp(0) && isSwiping)
                    {
                        isSwiping = false;
                        float totalMove = Vector2.Distance((Vector2)Input.mousePosition, swipeStart);
                        float dx = Input.mousePosition.x - swipeStart.x;
                        if (totalMove < 18f)
                        {
                            // Double-tap empty floor to smoothly reset zoom & pan
                            if (Time.unscaledTime - lastEmptyTapTime < 0.32f)
                            {
                                ResetZoom();
                                lastEmptyTapTime = -10f;
                            }
                            else
                            {
                                lastEmptyTapTime = Time.unscaledTime;
                            }
                        }
                        else if (tierConfig != null && tierConfig.CanScrollSecondWing)
                        {
                            if (dx < -140f) { PanRight(); panOffsetX = 0f; }
                            else if (dx > 140f) { PanLeft(); panOffsetX = 0f; }
                        }
                    }
                }
            }

            Vector3 baseTarget = (viewingRightWing ? rightWingCamPos : leftWingCamPos) + new Vector3(panOffsetX, 0f, 0f);
            Vector3 forwardDir = gameplayRot * Vector3.forward;
            Vector3 target = baseTarget - forwardDir * zoomOffset;
            // Hard interior safety clamp: never clip above the coffered ceiling (y=5.65) or behind the South wall (z=-10.2)
            target.y = Mathf.Clamp(target.y, 2.8f, 5.25f);
            target.z = Mathf.Clamp(target.z, -9.85f, -3.2f);
            float panSmooth = 1f - Mathf.Exp(-panSpeed * Mathf.Min(Time.deltaTime, 0.05f));
            transform.position = Vector3.Lerp(transform.position, target, panSmooth);
            transform.rotation = Quaternion.Slerp(transform.rotation, gameplayRot, panSmooth);

            // Smooth wide-angle FOV boost when zoomed out so full 6-booth floor stays visible without clipping walls
            if (cachedCam != null)
            {
                float zoomOutT = Mathf.InverseLerp(0f, maxZoomOffset, zoomOffset);
                float targetFov = Mathf.Lerp(baseFov, Mathf.Min(baseFov + 10f, 58f), zoomOutT);
                cachedCam.fieldOfView = Mathf.Lerp(cachedCam.fieldOfView, targetFov, panSmooth);
            }
        }
    }
}
