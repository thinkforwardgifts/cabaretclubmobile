using UnityEngine;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Smoothly walks a 3D Customer or Hostess from the Club Entrance / Bar
    /// to their 3D Booth seat, sits them down, and drives Animator parameters.
    /// </summary>
    public class ClubNPCMover : MonoBehaviour
    {
        public Vector3 entrancePos = new Vector3(-2f, 0.9f, -7.5f);
        public Vector3 seatLocalPos = Vector3.zero;
        public float walkSpeed = 4.5f;

        private Animator anim;
        private Vector3 targetWorldPos;
        private bool isSeated = false;
        private bool isWalkingOut = false;

        private void Awake()
        {
            anim = GetComponentInChildren<Animator>();
        }

        public void WalkToSeat(Transform boothTransform, Vector3 localSeat)
        {
            seatLocalPos = localSeat;
            isSeated = false;
            isWalkingOut = false;
            gameObject.SetActive(true);
            transform.position = entrancePos;
            targetWorldPos = boothTransform.TransformPoint(localSeat);
            SetAnim(1f, false);
        }

        public void WalkOut()
        {
            isSeated = false;
            isWalkingOut = true;
            targetWorldPos = entrancePos;
            SetAnim(1f, false);
        }

        private void Update()
        {
            if (isSeated) return;

            Vector3 dir = targetWorldPos - transform.position;
            float dist = dir.magnitude;

            if (dist <= 0.12f)
            {
                transform.position = targetWorldPos;
                if (isWalkingOut)
                {
                    gameObject.SetActive(false);
                    isWalkingOut = false;
                }
                else
                {
                    isSeated = true;
                    transform.rotation = Quaternion.LookRotation(Vector3.back);
                    SetAnim(0f, true);
                }
                return;
            }

            Vector3 move = dir.normalized * (walkSpeed * Time.deltaTime);
            if (move.magnitude > dist) move = dir;
            transform.position += move;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z)), Time.deltaTime * 10f);
        }

        private void SetAnim(float speed, bool sitting)
        {
            if (anim == null) return;
            anim.SetFloat("Speed", speed);
            anim.SetBool("IsSitting", sitting);
        }
    }
}
