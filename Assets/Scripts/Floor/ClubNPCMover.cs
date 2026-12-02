using UnityEngine;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Smoothly walks a 3D Customer or Hostess from the Club Entrance / Bar
    /// to their 3D Booth seat, sits them down, and drives Animator parameters.
    /// </summary>
    public class ClubNPCMover : MonoBehaviour
    {
        public bool isCustomer = false;
        public Vector3 entrancePos = new Vector3(7.85f, 0f, 0.55f); // Grand Entrance doorway on East/Right foyer
        public Vector3 seatLocalPos = Vector3.zero;
        public float walkSpeed = 5.4f;

        private Animator anim;
        private readonly System.Collections.Generic.Queue<Vector3> waypoints = new System.Collections.Generic.Queue<Vector3>();
        private Vector3 targetWorldPos;
        private float seatTargetY = 0f;
        private bool isSeated = false;
        private bool isWalkingOut = false;
        private System.Action onSeatedCallback;

        private void Awake()
        {
            anim = GetComponentInChildren<Animator>();
            // Slight natural speed variation (0.92..1.08) so no two guests animate in robotic lockstep
            if (anim != null) anim.speed = Random.Range(0.92f, 1.08f);
        }

        public void WalkToSeat(Transform boothTransform, Vector3 localSeat, System.Action onArrived = null)
        {
            seatLocalPos = localSeat;
            seatTargetY = boothTransform.position.y;
            onSeatedCallback = onArrived;
            waypoints.Clear();
            gameObject.SetActive(true);

            Vector3 seatWorld = boothTransform.TransformPoint(new Vector3(localSeat.x, 0f, localSeat.z));
            seatWorld.y = seatTargetY;

            if (!isCustomer)
            {
                // Hostess seats cleanly and immediately when dragged/dropped into a booth
                isSeated = true;
                isWalkingOut = false;
                transform.position = seatWorld;
                transform.rotation = Quaternion.LookRotation(Vector3.back);
                SetAnim(0f, true);
                onSeatedCallback?.Invoke();
                onSeatedCallback = null;
                return;
            }

            // Customers walk visibly through the Grand Entrance doorway along the clear center cross-aisle (z = 0.55) into their booth!
            isSeated = false;
            isWalkingOut = false;
            float aisleZ = 0.55f;
            transform.position = new Vector3(entrancePos.x, 0f, aisleZ);
            transform.rotation = Quaternion.LookRotation(Vector3.left);
            waypoints.Enqueue(new Vector3(entrancePos.x - 1.4f, 0f, aisleZ));
            waypoints.Enqueue(new Vector3(seatWorld.x, seatTargetY, aisleZ));
            waypoints.Enqueue(seatWorld);
            targetWorldPos = waypoints.Dequeue();
            SetAnim(1f, false);
        }

        public void WalkOut()
        {
            isSeated = false;
            isWalkingOut = false;
            waypoints.Clear();
            SetAnim(0f, false);
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (isSeated) return;

            Vector3 dir = targetWorldPos - transform.position;
            dir.y = 0f;
            float dist = dir.magnitude;

            if (dist <= 0.14f)
            {
                transform.position = targetWorldPos;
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
                    onSeatedCallback?.Invoke();
                    onSeatedCallback = null;
                }
                return;
            }

            Vector3 move = dir.normalized * (walkSpeed * Time.deltaTime);
            if (move.magnitude > dist) move = dir;
            float nextY = Mathf.Lerp(transform.position.y, targetWorldPos.y, Time.deltaTime * 8f);
            transform.position = new Vector3(transform.position.x + move.x, nextY, transform.position.z + move.z);
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z)), Time.deltaTime * 12f);
        }

        private void SetAnim(float speed, bool sitting)
        {
            if (anim == null) return;
            anim.SetFloat("Speed", speed);
            anim.SetBool("IsSitting", sitting);
        }

        public void SetAnimStates(bool talking, bool rowdy, bool fever)
        {
            if (anim == null) return;
            anim.SetBool("IsTalking", talking);
            anim.SetBool("IsRowdy", rowdy);
            anim.SetBool("IsFever", fever);
        }

        public void TriggerReaction(string triggerName)
        {
            if (anim == null || string.IsNullOrEmpty(triggerName)) return;
            anim.SetTrigger(triggerName);
        }

        private MaterialPropertyBlock suitMpb;
        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");

        /// <summary>Zero-GC per-archetype 3D suit color tinting via MaterialPropertyBlock.</summary>
        public void ApplySuitColor(Color suitColor)
        {
            if (suitMpb == null) suitMpb = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.name.ToLower();
                if (rn.Contains("hair") || rn.Contains("head") || rn.Contains("face") || rn.Contains("eye")) continue;
                r.GetPropertyBlock(suitMpb);
                suitMpb.SetColor(BaseColorPropId, suitColor);
                r.SetPropertyBlock(suitMpb);
            }
        }
    }
}
