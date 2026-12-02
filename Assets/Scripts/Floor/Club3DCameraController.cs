using UnityEngine;
using CabaretClub.Floor;
using CabaretClub.Monetization;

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

        [Header("Pinch & Scroll Zoom")]
        public float zoomOffset = 0f;
        public float minZoomOffset = -2.4f; // Zoomed in closer
        public float maxZoomOffset = 3.8f;  // Zoomed out wider
        public float scrollZoomSpeed = 3.2f;
        public float pinchZoomSpeed = 0.015f;

        private Transform zoomTargetBooth;
        public bool IsZoomedIntoBooth => zoomTargetBooth != null;
        public void ZoomToBooth(Transform booth) => zoomTargetBooth = booth;
        public void ClearBoothZoom() => zoomTargetBooth = null;
        public void ResetZoom() => zoomOffset = 0f;

        private bool viewingRightWing = false;
        private Vector2 swipeStart;
        private bool isSwiping = false;
        private bool wasPinching = false;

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

                // Mobile single-finger / mouse horizontal swipe to pan between Left & Right Wings
                if (Input.touchCount == 0 && wasPinching)
                    wasPinching = false;

                if (!wasPinching && Input.GetMouseButtonDown(0))
                {
                    swipeStart = Input.mousePosition;
                    isSwiping = true;
                }
                else if (Input.GetMouseButtonUp(0) && isSwiping)
                {
                    isSwiping = false;
                    float dx = Input.mousePosition.x - swipeStart.x;
                    if (dx < -90f) PanRight();
                    else if (dx > 90f) PanLeft();
                }
            }

            Vector3 baseTarget = viewingRightWing ? rightWingCamPos : leftWingCamPos;
            Vector3 forwardDir = gameplayRot * Vector3.forward;
            Vector3 target = baseTarget - forwardDir * zoomOffset;
            transform.position = Vector3.Lerp(transform.position, target, Time.deltaTime * panSpeed);
            transform.rotation = Quaternion.Slerp(transform.rotation, gameplayRot, Time.deltaTime * panSpeed);
        }
    }
}
