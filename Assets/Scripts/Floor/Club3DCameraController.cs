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
        public Vector3 leftWingCamPos = new Vector3(-0.15f, 5.65f, -9.35f);
        public Vector3 rightWingCamPos = new Vector3(14.35f, 5.65f, -9.35f);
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
        public bool IsZoomedIntoBooth => zoomTargetBooth != null;
        public void ZoomToBooth(Transform booth) => zoomTargetBooth = booth;
        public void ClearBoothZoom() => zoomTargetBooth = null;
        public void ResetZoom() { zoomOffset = 0f; panOffsetX = 0f; }

        private bool viewingRightWing = false;
        private Vector2 swipeStart;
        private Vector2 lastDragPos;
        private bool isSwiping = false;
        private bool wasPinching = false;
        private float lastEmptyTapTime = -10f;

        public bool IsViewingRightWing => viewingRightWing;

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
                // Yakuza 0 close-up booth view (frames full booth, Tiffany orb lamp, hostess & guest cleanly)
                Vector3 targetPos = zoomTargetBooth.position + new Vector3(0.15f, 1.72f, -2.65f);
                Vector3 lookAtPos = zoomTargetBooth.position + new Vector3(0f, 0.82f, 0.55f);
                float dt = Time.unscaledDeltaTime * 7f;
                transform.position = Vector3.Lerp(transform.position, targetPos, dt);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookAtPos - transform.position), dt);
                return;
            }

            if (cinematicShowcase)
            {
                if (titleEntranceHold)
                {
                    // Full 3-layer Title composition: 3D carpet plaques foreground, full-body stage hostess midground, 3D gold marquee upper-center
                    float t = Time.time;
                    Vector3 camPos = new Vector3(Mathf.Sin(t * 0.35f) * 0.28f, 2.35f + Mathf.Sin(t * 0.5f) * 0.06f, -7.2f);
                    Vector3 focus  = new Vector3(0f, 2.25f, 3.8f);
                    transform.position = Vector3.Lerp(transform.position, camPos, Time.deltaTime * 2.5f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(focus - transform.position), Time.deltaTime * 2.5f);
                    return;
                }

                float ot = Time.time * 0.20f;
                // Keep Management Hub showcase framing the lit booths, Hero Bar, chandeliers & disco ball (never empty floor!)
                Vector3 oFocus = new Vector3(1.2f + Mathf.Sin(ot * 0.6f) * 1.4f, 1.9f, 2.4f);
                Vector3 oPos   = new Vector3(0.4f + Mathf.Sin(ot) * 2.4f, 3.85f + Mathf.Sin(ot * 0.5f) * 0.35f, -7.8f + Mathf.Cos(ot) * 0.8f);
                transform.position = Vector3.Lerp(transform.position, oPos, Time.deltaTime * 2.5f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(oFocus - transform.position), Time.deltaTime * 2.5f);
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
            transform.position = Vector3.Lerp(transform.position, target, Time.deltaTime * panSpeed);
            transform.rotation = Quaternion.Slerp(transform.rotation, gameplayRot, Time.deltaTime * panSpeed);

            // Smooth wide-angle FOV boost when zoomed out so full 6-booth floor stays visible without clipping walls
            if (cachedCam != null)
            {
                float zoomOutT = Mathf.InverseLerp(0f, maxZoomOffset, zoomOffset);
                float targetFov = Mathf.Lerp(baseFov, Mathf.Min(baseFov + 10f, 58f), zoomOutT);
                cachedCam.fieldOfView = Mathf.Lerp(cachedCam.fieldOfView, targetFov, Time.deltaTime * panSpeed);
            }
        }
    }
}
