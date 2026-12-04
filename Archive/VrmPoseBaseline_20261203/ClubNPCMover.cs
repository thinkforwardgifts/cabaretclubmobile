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
        public float walkSpeed = 1.85f; // Relaxed, natural cabaret walk speed (never rushed/jogging!)

        private Animator anim;
        private CabaretVrmPoseDriver poseDriver;
        private readonly System.Collections.Generic.Queue<Vector3> waypoints = new System.Collections.Generic.Queue<Vector3>();
        private Vector3 targetWorldPos;
        private float seatTargetY = 0f;
        private bool isSeated = false;
        private bool isSettlingInSeat = false;
        private bool isWalkingOut = false;
        private bool isBowingBeforeExit = false;
        private float bowTimer = 0f;
        private float currentAnimSpeed = 0f;
        private float footstepTimer = 0.25f;
        private System.Action onSeatedCallback;

        // Seated booth root rotation: Customer (left) angles -28 deg inward toward Hostess; Hostess (right) angles +28 deg inward toward Customer!
        private Quaternion SeatedPartnerFacingRot => Quaternion.Euler(0f, isCustomer ? (180f - 28f) : (180f + 28f), 0f);

        private void Awake()
        {
            anim = GetComponentInChildren<Animator>();
            poseDriver = GetComponent<CabaretVrmPoseDriver>();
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
            float seatedY = seatTargetY; // Feet grounded on booth floor; CabaretVrmPoseDriver lowers hips onto velvet cushion
            seatWorld.y = seatedY;

            if (!isCustomer)
            {
                // Hostess briskly steps in from the right aisle pocket (~0.55s) and settles smoothly onto the sofa (no jarring pop-in!)
                isSeated = false;
                isSettlingInSeat = false;
                isWalkingOut = false;
                isBowingBeforeExit = false;
                if (poseDriver != null) { poseDriver.isBowingStepBack = false; poseDriver.overrideWalkSpeed = 1f; }

                Vector3 entryPocket = boothTransform.TransformPoint(new Vector3(localSeat.x + 0.34f, 0f, localSeat.z - 0.90f));
                entryPocket.y = seatTargetY;
                walkSpeed = 3.15f;
                transform.position = entryPocket;
                Vector3 toSeat = seatWorld - entryPocket;
                toSeat.y = 0f;
                if (toSeat.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(toSeat.normalized);
                waypoints.Enqueue(seatWorld);
                targetWorldPos = waypoints.Dequeue();
                currentAnimSpeed = 1f;
                SetAnim(1f, false);
                return;
            }

            // Customers walk visibly through the Grand Entrance doorway along clear staggered lanes (never overlapping!)
            isSeated = false;
            isWalkingOut = false;
            bool isFrontRow = boothTransform.position.z < 0.0f;
            int laneSlot = Mathf.Abs(boothTransform.GetSiblingIndex()) % 3;
            float laneZOffset = (laneSlot - 1) * 0.26f;
            float staggerX = laneSlot * 0.72f;
            float aisleZ = (isFrontRow ? -3.75f : 0.55f) + laneZOffset;
            float entryX = boothTransform.position.x - 0.96f; // Clean gap between left ottoman and sofa curve
            float entryZ = boothTransform.position.z - 0.25f;

            walkSpeed = 2.15f + (laneSlot * 0.18f);
            transform.position = new Vector3(entrancePos.x + staggerX, 0f, aisleZ);
            transform.rotation = Quaternion.LookRotation(Vector3.left);
            waypoints.Enqueue(new Vector3(entrancePos.x - 1.2f + staggerX * 0.35f, 0f, aisleZ));
            waypoints.Enqueue(new Vector3(entryX, seatTargetY, aisleZ));
            waypoints.Enqueue(new Vector3(entryX, seatTargetY, entryZ));
            waypoints.Enqueue(seatWorld);
            targetWorldPos = waypoints.Dequeue();
            SetAnim(1f, false);
        }

        public void WalkOut()
        {
            isSeated = false;
            isSettlingInSeat = false;
            waypoints.Clear();

            if (!gameObject.activeInHierarchy)
            {
                isWalkingOut = false;
                isBowingBeforeExit = false;
                if (poseDriver != null) { poseDriver.isBowingStepBack = false; poseDriver.overrideWalkSpeed = -1f; }
                SetAnim(0f, false);
                gameObject.SetActive(false);
                return;
            }

            if (!isCustomer)
            {
                // Hostess stands, gives a crisp 0.40s hospitality bow, then steps wide to the right aisle lane so an incoming rotation passes cleanly!
                isWalkingOut = true;
                isBowingBeforeExit = true;
                bowTimer = 0.40f;
                walkSpeed = 2.95f;
                if (poseDriver != null) { poseDriver.isBowingStepBack = true; poseDriver.overrideWalkSpeed = 0f; }
                Vector3 exitPocket = transform.position + new Vector3(0.88f, 0f, -0.95f);
                waypoints.Enqueue(exitPocket);
                targetWorldPos = waypoints.Dequeue();
                SetAnim(0f, false);
                return;
            }

            // Smooth stand-up & walk-out AROUND the table back to the clear aisle and out the Grand Entrance!
            isWalkingOut = true;
            bool isFrontRow = transform.position.z < 0.0f;
            float aisleZ = isFrontRow ? -3.75f : 0.55f;
            float exitX = transform.position.x - 0.72f;
            waypoints.Enqueue(new Vector3(exitX, seatTargetY, transform.position.z - 0.85f));
            waypoints.Enqueue(new Vector3(exitX, seatTargetY, aisleZ));
            waypoints.Enqueue(new Vector3(entrancePos.x, 0f, aisleZ));
            targetWorldPos = waypoints.Dequeue();
            SetAnim(0.85f, false);
        }

        private void Update()
        {
            if (isBowingBeforeExit)
            {
                bowTimer -= Mathf.Min(Time.deltaTime, 0.05f);
                if (bowTimer <= 0f)
                {
                    isBowingBeforeExit = false;
                    if (poseDriver != null) { poseDriver.isBowingStepBack = false; poseDriver.overrideWalkSpeed = 0.9f; }
                    currentAnimSpeed = 0.9f;
                    SetAnim(0.9f, false);
                }
                return;
            }

            if (isSettlingInSeat)
            {
                // Smoothly pivot into inward partner-facing seated orientation while decelerating walk blend
                Quaternion seatRot = SeatedPartnerFacingRot;
                transform.rotation = Quaternion.Slerp(transform.rotation, seatRot, 1f - Mathf.Exp(-10f * Mathf.Min(Time.deltaTime, 0.05f)));
                currentAnimSpeed = Mathf.MoveTowards(currentAnimSpeed, 0f, Mathf.Min(Time.deltaTime, 0.05f) * 3.8f);
                if (poseDriver != null) poseDriver.overrideWalkSpeed = currentAnimSpeed;
                SetAnim(currentAnimSpeed, true);
                if (Quaternion.Angle(transform.rotation, seatRot) < 3f && currentAnimSpeed <= 0.02f)
                {
                    transform.rotation = seatRot;
                    isSettlingInSeat = false;
                    isSeated = true;
                    if (poseDriver != null) poseDriver.overrideWalkSpeed = -1f;
                    SetAnim(0f, true);
                    if (CabaretClub.Audio.ClubAudioEvents.Instance != null)
                        CabaretClub.Audio.ClubAudioEvents.Instance.PlaySeatSettle();
                    onSeatedCallback?.Invoke();
                    onSeatedCallback = null;
                }
                return;
            }

            if (isSeated) return;

            Vector3 dir = targetWorldPos - transform.position;
            dir.y = 0f;
            float dist = dir.magnitude;

            if (dist <= 0.22f)
            {
                if (waypoints.Count > 0)
                {
                    targetWorldPos = waypoints.Dequeue();
                    return;
                }
                transform.position = Vector3.Lerp(transform.position, targetWorldPos, 1f - Mathf.Exp(-14f * Time.deltaTime));
                if (isWalkingOut)
                {
                    gameObject.SetActive(false);
                    isWalkingOut = false;
                    if (poseDriver != null) { poseDriver.isBowingStepBack = false; poseDriver.overrideWalkSpeed = -1f; }
                    SetAnim(0f, false);
                }
                else
                {
                    isSettlingInSeat = true;
                    SetAnim(0.25f, true);
                }
                return;
            }

            // Smooth stride deceleration as guest approaches their final booth seat
            float targetSpeed = (waypoints.Count == 0 && dist < 0.9f && !isWalkingOut) ? Mathf.Lerp(0.35f, 1.0f, dist / 0.9f) : 1.0f;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            currentAnimSpeed = Mathf.MoveTowards(currentAnimSpeed, targetSpeed, dt * 4f);
            if (!isCustomer && poseDriver != null) poseDriver.overrideWalkSpeed = currentAnimSpeed;
            SetAnim(currentAnimSpeed, false);

            // Subtle carpet footstep foley synced to natural walking cadence
            if (isCustomer && currentAnimSpeed > 0.25f)
            {
                footstepTimer -= dt;
                if (footstepTimer <= 0f)
                {
                    footstepTimer = 0.52f;
                    if (CabaretClub.Audio.ClubAudioEvents.Instance != null)
                        CabaretClub.Audio.ClubAudioEvents.Instance.PlayFootstep();
                }
            }

            Vector3 move = dir.normalized * (walkSpeed * currentAnimSpeed * dt);
            if (move.magnitude > dist) move = dir;
            float smoothY = 1f - Mathf.Exp(-8f * dt);
            float smoothRot = 1f - Mathf.Exp(-10f * dt);
            float nextY = Mathf.Lerp(transform.position.y, targetWorldPos.y, smoothY);
            transform.position = new Vector3(transform.position.x + move.x, nextY, transform.position.z + move.z);
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z)), smoothRot);
        }

        private void SetAnim(float speed, bool sitting)
        {
            if (anim == null || !isCustomer) return;
            anim.SetFloat("Speed", speed);
            anim.SetBool("IsSitting", sitting);
        }

        public void SetAnimStates(bool talking, bool rowdy, bool fever)
        {
            if (anim == null || !isCustomer) return;
            anim.SetBool("IsTalking", talking);
            anim.SetBool("IsRowdy", rowdy);
            anim.SetBool("IsFever", fever);
        }

        public void SetHostess3DAnim(bool talking, bool fever, int handSignalIdx)
        {
            if (anim == null || isCustomer) return;
            anim.SetBool("IsTalking", talking);
            anim.SetBool("IsFever", fever);
            anim.SetInteger("HandSignalIdx", handSignalIdx);
        }

        public void TriggerReaction(string triggerName)
        {
            if (string.IsNullOrEmpty(triggerName)) return;
            if (anim != null) anim.SetTrigger(triggerName);
            if (poseDriver == null) poseDriver = GetComponent<CabaretVrmPoseDriver>();
            if (poseDriver != null) poseDriver.TriggerOneShotReaction(triggerName);
        }

        private MaterialPropertyBlock suitMpb;
        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");

        /// <summary>
        /// Zero-GC per-material suit & hair tinting via MaterialPropertyBlock (works on VRoid .glb sub-materials).
        /// Eliminates identical silver-haired customer clones while preserving skin, face, and eyes.
        /// </summary>
        public void ApplySuitColor(Color suitColor, Color? hairColor = null)
        {
            if (suitMpb == null) suitMpb = new MaterialPropertyBlock();
            Color gentleTint = Color.Lerp(Color.white, suitColor, 0.40f);
            Color? hairTint = hairColor.HasValue ? Color.Lerp(Color.white, hairColor.Value, 0.62f) : (Color?)null;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.name.ToLower();
                var mats = r.sharedMaterials;
                for (int mi = 0; mi < mats.Length; mi++)
                {
                    if (mats[mi] == null) continue;
                    string mn = mats[mi].name.ToLower();
                    if (mn.Contains("skin") || mn.Contains("face") || mn.Contains("eye") || mn.Contains("lash"))
                        continue;

                    if (hairTint.HasValue && (rn.Contains("hair") || mn.Contains("hair") || mn.Contains("brow")))
                    {
                        r.GetPropertyBlock(suitMpb, mi);
                        suitMpb.SetColor(BaseColorPropId, hairTint.Value);
                        r.SetPropertyBlock(suitMpb, mi);
                        continue;
                    }
                    if (mn.Contains("hair") || mn.Contains("brow"))
                        continue;

                    bool isSuitMat = rn.Contains("suit") || mn.Contains("suit") || mn.Contains("tops") || mn.Contains("bottoms") || mn.Contains("cloth") || mn.Contains("coat") || mn.Contains("jacket");
                    if (!isSuitMat) continue;

                    r.GetPropertyBlock(suitMpb, mi);
                    suitMpb.SetColor(BaseColorPropId, gentleTint);
                    r.SetPropertyBlock(suitMpb, mi);
                }
            }
        }

        /// <summary>
        /// Applies per-hostess signature 3D dress & hair color via MaterialPropertyBlock (works on VRoid .glb sub-materials).
        /// </summary>
        public void ApplyHostessLook(Color dressColor, Color hairColor)
        {
            if (suitMpb == null) suitMpb = new MaterialPropertyBlock();
            Color dressTint = Color.Lerp(Color.white, dressColor, 0.65f);
            Color hairTint  = Color.Lerp(Color.white, hairColor, 0.42f);
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.name.ToLower();
                var mats = r.sharedMaterials;
                for (int mi = 0; mi < mats.Length; mi++)
                {
                    if (mats[mi] == null) continue;
                    string mn = mats[mi].name.ToLower();
                    if (mn.Contains("skin") || mn.Contains("face") || mn.Contains("eye") || mn.Contains("lash"))
                        continue;

                    if (rn.Contains("dress") || mn.Contains("onepiece") || mn.Contains("dress") || mn.Contains("tops") || mn.Contains("skirt") || mn.Contains("cloth"))
                    {
                        r.GetPropertyBlock(suitMpb, mi);
                        suitMpb.SetColor(BaseColorPropId, dressTint);
                        r.SetPropertyBlock(suitMpb, mi);
                    }
                    else if (rn.Contains("hair") || mn.Contains("hair") || mn.Contains("brow"))
                    {
                        r.GetPropertyBlock(suitMpb, mi);
                        suitMpb.SetColor(BaseColorPropId, hairTint);
                        r.SetPropertyBlock(suitMpb, mi);
                    }
                }
            }
        }
    }
}
