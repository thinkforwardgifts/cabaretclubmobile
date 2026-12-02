using UnityEngine;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Smoothly walks a 3D Customer or Hostess from the Club Entrance / Bar
    /// to their 3D Booth seat, sits them down, and drives Animator parameters.
    /// </summary>
    public class ClubNPCMover : MonoBehaviour
    {
        public Vector3 entrancePos = new Vector3(0f, 0f, -5.2f);
        public Vector3 seatLocalPos = Vector3.zero;
        public float walkSpeed = 4.8f;

        private Animator anim;
        private readonly System.Collections.Generic.Queue<Vector3> waypoints = new System.Collections.Generic.Queue<Vector3>();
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
            waypoints.Clear();

            Vector3 seatWorld = boothTransform.TransformPoint(new Vector3(localSeat.x, 0f, localSeat.z));
            // Walk along the aisle at y=0 (never floating, never cutting diagonally through booths)
            float aisleZ = boothTransform.position.z - 1.55f;
            Vector3 startPos = new Vector3(boothTransform.position.x, 0f, aisleZ - 1.1f);
            transform.position = startPos;
            waypoints.Enqueue(new Vector3(seatWorld.x, 0f, aisleZ));
            waypoints.Enqueue(seatWorld);
            targetWorldPos = waypoints.Dequeue();
            SetAnim(1f, false);
        }

        public void WalkOut()
        {
            isSeated = false;
            isWalkingOut = true;
            waypoints.Clear();
            Vector3 stepOut = new Vector3(transform.position.x, 0f, transform.position.z - 1.6f);
            waypoints.Enqueue(stepOut);
            waypoints.Enqueue(new Vector3(stepOut.x, 0f, stepOut.z - 1.8f));
            targetWorldPos = waypoints.Dequeue();
            SetAnim(1f, false);
        }

        private void Update()
        {
            if (isSeated) return;

            Vector3 dir = targetWorldPos - transform.position;
            dir.y = 0f;
            float dist = dir.magnitude;

            if (dist <= 0.12f)
            {
                transform.position = new Vector3(targetWorldPos.x, 0f, targetWorldPos.z);
                if (waypoints.Count > 0)
                {
                    targetWorldPos = waypoints.Dequeue();
                    return;
                }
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
            transform.position = new Vector3(transform.position.x + move.x, 0f, transform.position.z + move.z);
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
