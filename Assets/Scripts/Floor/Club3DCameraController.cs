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
        public Vector3 leftWingCamPos = new Vector3(-6f, 11f, -10f);
        public Vector3 rightWingCamPos = new Vector3(12f, 11f, -10f);
        public float panSpeed = 6f;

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
        }
    }
}
