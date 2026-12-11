using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Gently patrols the bartender left and right behind the bar counter,
    /// pausing briefly at drink stations so the bar feels alive during shifts.
    /// </summary>
    public class BartenderPatrol : MonoBehaviour
    {
        public float minX = 0.55f;
        public float maxX = 4.25f;
        public float walkSpeed = 0.55f;
        public float pauseDuration = 1.8f;

        private float targetX;
        private float pauseTimer;
        private float pourTimer;
        private bool movingRight = true;
        private CabaretVrmPoseDriver poseDriver;

        public void TriggerPourAtStation(string itemId)
        {
            pourTimer = 1.25f;
        }

        private void Awake()
        {
            poseDriver = GetComponent<CabaretVrmPoseDriver>();
            targetX = maxX;
        }

        private void Update()
        {
            if (pourTimer > 0f)
            {
                pourTimer -= Time.deltaTime;
                transform.localRotation = Quaternion.Slerp(
                    transform.localRotation,
                    Quaternion.Euler(0f, 180f, 0f),
                    Time.deltaTime * 8f
                );
                if (poseDriver != null)
                {
                    poseDriver.isStandingShowcase = true;
                    poseDriver.activeState = CabaretAnimStateName.Hostess_Attend_Pour;
                }
                return;
            }

            if (pauseTimer > 0f)
            {
                pauseTimer -= Time.deltaTime;
                // Face forward toward guests/bar while working at station
                transform.localRotation = Quaternion.Slerp(
                    transform.localRotation,
                    Quaternion.Euler(0f, 180f, 0f),
                    Time.deltaTime * 5f
                );
                if (poseDriver != null)
                {
                    poseDriver.isStandingShowcase = true;
                    poseDriver.activeState = CabaretAnimStateName.Idle_Stand;
                }
                return;
            }

            Vector3 pos = transform.localPosition;
            float dir = movingRight ? 1f : -1f;
            float nextX = pos.x + dir * walkSpeed * Time.deltaTime;

            if ((movingRight && nextX >= targetX) || (!movingRight && nextX <= targetX))
            {
                pos.x = targetX;
                transform.localPosition = pos;
                movingRight = !movingRight;
                targetX = movingRight ? maxX : minX;
                pauseTimer = pauseDuration;
                return;
            }

            pos.x = nextX;
            transform.localPosition = pos;

            float walkYaw = movingRight ? 90f : -90f;
            transform.localRotation = Quaternion.Slerp(
                transform.localRotation,
                Quaternion.Euler(0f, walkYaw, 0f),
                Time.deltaTime * 6f
            );

            if (poseDriver != null)
            {
                poseDriver.isStandingShowcase = false;
                poseDriver.activeState = CabaretAnimStateName.Walk_Approach;
            }
        }
    }
}
