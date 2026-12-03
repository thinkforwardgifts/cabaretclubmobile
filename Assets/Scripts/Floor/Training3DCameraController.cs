using UnityEngine;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Smoothly transitions the 3D Camera between the Overhead Club Floor
    /// and a Close-Up 3D Two-Shot for Special Training conversations.
    /// </summary>
    public class Training3DCameraController : MonoBehaviour
    {
        public Club3DCameraController floorCamera;
        public Vector3 dateCamPos = new Vector3(-11f, 2.2f, 0.2f);
        public Vector3 dateCamEuler = new Vector3(12f, 15f, 0f);
        public float transitionSpeed = 5f;

        private bool inDateMode = false;
        private Quaternion floorRot = Quaternion.Euler(42f, 0f, 0f);

        public void EnterDateView()
        {
            inDateMode = true;
            if (floorCamera != null) floorCamera.enabled = false;
        }

        public void ExitDateView()
        {
            inDateMode = false;
            if (floorCamera != null) floorCamera.enabled = true;
        }

        private void LateUpdate()
        {
            // NEVER fight Club3DCameraController, CinematicIntroDirector, or DressUp3DCameraController when not in Date mode!
            if (!inDateMode) return;

            float smooth = 1f - Mathf.Exp(-transitionSpeed * Mathf.Min(Time.deltaTime, 0.05f));
            transform.position = Vector3.Lerp(transform.position, dateCamPos, smooth);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(dateCamEuler), smooth);
        }
    }
}
