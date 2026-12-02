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
        public Vector3 leftWingCamPos = new Vector3(-0.85f, 5.15f, -6.75f);
        public Vector3 rightWingCamPos = new Vector3(13.65f, 5.15f, -6.75f);
        public Quaternion gameplayRot = Quaternion.Euler(28f, 0f, 0f);
        public bool cinematicShowcase = true;
        public bool titleEntranceHold = false;
        public float panSpeed = 6f;

        private Transform zoomTargetBooth;
        public bool IsZoomedIntoBooth => zoomTargetBooth != null;
        public void ZoomToBooth(Transform booth) => zoomTargetBooth = booth;
        public void ClearBoothZoom() => zoomTargetBooth = null;

        private bool viewingRightWing = false;
        private Vector2 swipeStart;
        private bool isSwiping = false;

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

                float ot = Time.time * 0.22f;
                Vector3 oFocus = new Vector3(1.5f + Mathf.Sin(ot * 0.7f) * 3.5f, 1.4f, 1.5f);
                Vector3 oPos   = new Vector3(1.5f + Mathf.Sin(ot) * 7.5f, 3.6f + Mathf.Sin(ot * 0.5f) * 0.6f, -7.8f + Mathf.Cos(ot) * 1.6f);
                transform.position = Vector3.Lerp(transform.position, oPos, Time.deltaTime * 2.5f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(oFocus - transform.position), Time.deltaTime * 2.5f);
                return;
            }

            // Mobile touch / mouse horizontal swipe to pan between Left & Right Wings
            if (Input.GetMouseButtonDown(0))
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

            Vector3 target = viewingRightWing ? rightWingCamPos : leftWingCamPos;
            transform.position = Vector3.Lerp(transform.position, target, Time.deltaTime * panSpeed);
            transform.rotation = Quaternion.Slerp(transform.rotation, gameplayRot, Time.deltaTime * panSpeed);
        }
    }
}
