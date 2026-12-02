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

        public void PanLeft()  => viewingRightWing = false;

        public void PanRight()
        {
            if (tierConfig != null && tierConfig.CanScrollSecondWing)
                viewingRightWing = true;
        }

        private void Update()
        {
            Vector3 target = viewingRightWing ? rightWingCamPos : leftWingCamPos;
            transform.position = Vector3.Lerp(transform.position, target, Time.deltaTime * panSpeed);
        }
    }
}
