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
        public bool usesBespokeModel = false;
        public Vector3 entrancePos = new Vector3(7.85f, 0f, 0.55f); // Grand Entrance doorway on East/Right foyer
        public Vector3 seatLocalPos = Vector3.zero;
        public float walkSpeed = 1.85f; // Relaxed, natural cabaret walk speed (never rushed/jogging!)

        private Animator anim;
        private CabaretVrmPoseDriver poseDriver;
        private readonly System.Collections.Generic.Queue<Vector3> waypoints = new System.Collections.Generic.Queue<Vector3>();
        private Vector3 targetWorldPos;
        private Vector3 finalSeatWorldPos;
        private float seatTargetY = 0f;
        private bool isSeated = false;
        public bool IsSeated => isSeated;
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
            finalSeatWorldPos = seatWorld;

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

            // Customers walk visibly ONLY from the East foyer behind the right-hand mahogany/gold bannister (z = 0.72f),
            // where legs/feet are hidden by the bannister, then cleanly appear seated at their assigned booth!
            isSeated = false;
            isSettlingInSeat = false;
            isWalkingOut = false;
            isBowingBeforeExit = false;
            if (poseDriver != null) { poseDriver.isBowingStepBack = false; poseDriver.overrideWalkSpeed = 1f; }

            int laneSlot = Mathf.Abs(boothTransform.GetSiblingIndex()) % 3;
            float bannisterZ = 0.74f + (laneSlot - 1) * 0.08f; // Directly behind RowDividerWood (z=0.40, top=0.92m -> hides feet!)
            bool isRightWingBooth = boothTransform.position.x > 8.0f;
            bool hasBlenderRoom = GameObject.Find("ClubRoom_BlenderV2") != null;
            float startX = isRightWingBooth ? (boothTransform.position.x + 2.95f) : (hasBlenderRoom ? (5.65f + laneSlot * 0.15f) : (7.85f + laneSlot * 0.40f));
            float stopX  = isRightWingBooth ? (boothTransform.position.x + 0.85f) : (hasBlenderRoom ? (4.65f + laneSlot * 0.15f) : (5.55f + laneSlot * 0.22f));

            walkSpeed = 2.45f + (laneSlot * 0.15f);
            transform.position = new Vector3(startX, 0f, bannisterZ);
            transform.rotation = Quaternion.LookRotation(Vector3.left);
            waypoints.Enqueue(new Vector3(stopX, 0f, bannisterZ));
            targetWorldPos = waypoints.Dequeue();
            currentAnimSpeed = 1f;
            SetAnim(1f, false);
        }

        /// <summary>
        /// Shift closing dismissal: both hostesses and seated guests stand, perform a polite closing bow,
        /// and step out cleanly as the club closes.
        /// </summary>
        public void BowAndLeaveClosing(float bowSeconds = 0.85f)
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

            if (poseDriver == null) poseDriver = GetComponent<CabaretVrmPoseDriver>();
            isWalkingOut = true;
            isBowingBeforeExit = true;
            bowTimer = Mathf.Max(0.45f, bowSeconds);
            walkSpeed = 2.6f;
            if (poseDriver != null)
            {
                poseDriver.isBowingStepBack = true;
                poseDriver.overrideWalkSpeed = 0f;
            }
            Vector3 exitStep = transform.position + (isCustomer ? new Vector3(0.65f, 0f, -1.10f) : new Vector3(0.88f, 0f, -0.95f));
            waypoints.Enqueue(exitStep);
            targetWorldPos = waypoints.Dequeue();
            SetAnim(0f, false);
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

            // Guests disappear cleanly from the booth on checkout (never walking down open floor aisles)
            isWalkingOut = false;
            isBowingBeforeExit = false;
            if (poseDriver != null) { poseDriver.isBowingStepBack = false; poseDriver.overrideWalkSpeed = -1f; }
            SetAnim(0f, false);
            gameObject.SetActive(false);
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
                else if (isCustomer)
                {
                    // Reached the hidden bannister point -> immediately appear cleanly seated inside the booth!
                    transform.position = finalSeatWorldPos;
                    transform.rotation = SeatedPartnerFacingRot;
                    isSettlingInSeat = false;
                    isSeated = true;
                    currentAnimSpeed = 0f;
                    if (poseDriver != null)
                    {
                        poseDriver.overrideWalkSpeed = -1f;
                        poseDriver.SnapPoseNextFrame();
                    }
                    SetAnim(0f, true);
                    if (CabaretClub.Audio.ClubAudioEvents.Instance != null)
                        CabaretClub.Audio.ClubAudioEvents.Instance.PlaySeatSettle();
                    onSeatedCallback?.Invoke();
                    onSeatedCallback = null;
                }
                else
                {
                    isSettlingInSeat = true;
                    SetAnim(0.25f, true);
                }
                return;
            }

            // Smooth stride deceleration as hostess approaches her final booth seat
            float targetSpeed = (!isCustomer && waypoints.Count == 0 && dist < 0.9f && !isWalkingOut) ? Mathf.Lerp(0.35f, 1.0f, dist / 0.9f) : 1.0f;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            currentAnimSpeed = Mathf.MoveTowards(currentAnimSpeed, targetSpeed, dt * 4f);
            if (poseDriver != null) poseDriver.overrideWalkSpeed = currentAnimSpeed;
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

        public void ApplyCustomerLook(CabaretClub.Core.CustomerData customer)
        {
            if (customer == null || usesBespokeModel) return;

            Transform headBone = null, chestBone = null;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "J_Bip_C_Head" || t.name == "head") headBone = t;
                else if (t.name == "J_Bip_C_UpperChest" || t.name == "J_Bip_C_Chest") chestBone = t;
            }

            // Tuck hair cleanly underneath full-coverage headwear (HardHat / Cap / Beanie) so crown geometry never pokes through
            var effectiveHair = (customer.headProp == CabaretClub.Core.CustomerHeadProp.HardHat ||
                                 customer.headProp == CabaretClub.Core.CustomerHeadProp.Cap ||
                                 customer.headProp == CabaretClub.Core.CustomerHeadProp.Beanie)
                ? CabaretClub.Core.CustomerHairStyle.CrewBuzz
                : customer.hairStyle;

            // Toggle built-in default hair cleanly when using a custom Blender hairstyle
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.name.ToLower();
                if (rn.Contains("hair001") || rn == "hair")
                    r.enabled = (effectiveHair == CabaretClub.Core.CustomerHairStyle.DefaultShort);
            }

            Quaternion accRot = Quaternion.Euler(0f, 180f, 0f);
            if (headBone != null)
            {
                string hairRes = effectiveHair switch
                {
                    CabaretClub.Core.CustomerHairStyle.Pompadour => "Props3D/Customers/Prop_Hair_Pompadour",
                    CabaretClub.Core.CustomerHairStyle.Spiky     => "Props3D/Customers/Prop_Hair_Spiky",
                    CabaretClub.Core.CustomerHairStyle.SlickBack => "Props3D/Customers/Prop_Hair_SlickBack",
                    CabaretClub.Core.CustomerHairStyle.MessyPart => "Props3D/Customers/Prop_Hair_MessyPart",
                    CabaretClub.Core.CustomerHairStyle.CrewBuzz  => "Props3D/Customers/Prop_Hair_CrewBuzz",
                    _                                            => null
                };
                MountCustomerPropSlot(headBone, "Slot3D_CustHair", hairRes, Vector3.zero, accRot);

                string headRes = customer.headProp switch
                {
                    CabaretClub.Core.CustomerHeadProp.HardHat => "Props3D/Customers/Prop_Cust_HardHat",
                    CabaretClub.Core.CustomerHeadProp.Cap     => "Props3D/Customers/Prop_Cust_Cap",
                    CabaretClub.Core.CustomerHeadProp.Beanie  => "Props3D/Customers/Prop_Cust_Beanie",
                    CabaretClub.Core.CustomerHeadProp.Bandana => "Props3D/Customers/Prop_Cust_Bandana",
                    _                                         => null
                };
                Vector3 headOffset = customer.headProp == CabaretClub.Core.CustomerHeadProp.Bandana
                    ? new Vector3(0f, 0.095f, 0f)
                    : new Vector3(0f, 0.112f, 0f);
                MountCustomerPropSlot(headBone, "Slot3D_CustHeadProp", headRes, headOffset, accRot, 1.07f);

                string eyeRes = customer.eyeProp switch
                {
                    CabaretClub.Core.CustomerEyeProp.SquareGlasses => "Props3D/Prop_Glasses_Classic",
                    CabaretClub.Core.CustomerEyeProp.RoundGlasses  => "Props3D/Prop_Glasses_Round",
                    CabaretClub.Core.CustomerEyeProp.DarkShades    => "Props3D/Prop_Glasses_VIPShades",
                    _                                              => null
                };
                MountCustomerPropSlot(headBone, "Slot3D_CustEyeProp", eyeRes, new Vector3(0f, 0.062f, -0.095f), accRot);
            }

            if (chestBone != null)
            {
                string chestRes = customer.chestProp switch
                {
                    CabaretClub.Core.CustomerChestProp.GoldPin   => "Props3D/Customers/Prop_Cust_GoldPin",
                    CabaretClub.Core.CustomerChestProp.SilkScarf => "Props3D/Customers/Prop_Cust_SilkScarf",
                    CabaretClub.Core.CustomerChestProp.NeckTowel => "Props3D/Customers/Prop_Cust_NeckTowel",
                    _                                            => null
                };
                Vector3 chestOffset = customer.chestProp == CabaretClub.Core.CustomerChestProp.GoldPin
                    ? new Vector3(-0.082f, 0.148f, -0.118f)
                    : new Vector3(0f, 0.205f, 0f);
                MountCustomerPropSlot(chestBone, "Slot3D_CustChestProp", chestRes, chestOffset, accRot);
            }

            ApplySuitColor(customer.SuitColor, customer.HairColor);
        }

        private static void MountCustomerPropSlot(Transform parent, string slotName, string resourcePath, Vector3 localPos, Quaternion localRot, float scale = 1.0f)
        {
            var existing = parent.Find(slotName);
            if (existing != null) Destroy(existing.gameObject);
            if (string.IsNullOrEmpty(resourcePath)) return;

            var prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null) return;
            var inst = Instantiate(prefab, parent, false);
            inst.name = slotName;
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            inst.transform.localScale = Vector3.one * scale;
            foreach (var col in inst.GetComponentsInChildren<Collider>(true)) Destroy(col);
        }

        /// <summary>
        /// Zero-GC per-material suit & hair tinting via MaterialPropertyBlock (works on VRoid .glb sub-materials).
        /// Eliminates identical silver-haired customer clones while preserving skin, face, and eyes.
        /// </summary>
        public void ApplySuitColor(Color suitColor, Color? hairColor = null)
        {
            if (suitMpb == null) suitMpb = new MaterialPropertyBlock();
            Color gentleTint = Color.Lerp(Color.white, suitColor, 0.55f);
            Color? hairTint = hairColor.HasValue ? Color.Lerp(Color.white, hairColor.Value, 0.72f) : (Color?)null;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.name.ToLower();
                if (rn.Contains("glasses") || rn.Contains("hardhat") || rn.Contains("goldpin") || rn.Contains("lapelpin") || rn.Contains("towel"))
                    continue;
                var mats = r.sharedMaterials;
                for (int mi = 0; mi < mats.Length; mi++)
                {
                    if (mats[mi] == null) continue;
                    string mn = mats[mi].name.ToLower();
                    if (mn.Contains("skin") || mn.Contains("face") || mn.Contains("eye") || mn.Contains("lash") || mn.Contains("gold") || mn.Contains("rim") || mn.Contains("lens"))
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

                    bool isSuitMat = rn.Contains("suit") || rn.Contains("overlay") || rn.Contains("hoodie") || rn.Contains("biker") ||
                                     mn.Contains("suit") || mn.Contains("tops") || mn.Contains("bottoms") || mn.Contains("cloth") ||
                                     mn.Contains("coat") || mn.Contains("jacket") || mn.Contains("vest") || mn.Contains("hoodie");
                    if (!isSuitMat) continue;

                    r.GetPropertyBlock(suitMpb, mi);
                    suitMpb.SetColor(BaseColorPropId, gentleTint);
                    r.SetPropertyBlock(suitMpb, mi);
                }
            }
        }

        /// <summary>
        /// Applies per-hostess signature 3D dress, hair & uniform skin color via MaterialPropertyBlock (works on VRoid .glb sub-materials).
        /// </summary>
        public void ApplyHostessLook(Color dressColor, Color hairColor, Color? skinColor = null)
        {
            if (suitMpb == null) suitMpb = new MaterialPropertyBlock();
            Color dressTint = Color.Lerp(Color.white, dressColor, usesBespokeModel ? 0.92f : 0.65f);
            Color accentTint = Color.Lerp(Color.black, dressColor, 0.72f);
            Color hairTint  = Color.Lerp(Color.white, hairColor, usesBespokeModel ? 0.85f : 0.42f);
            bool hasSkinTint = skinColor.HasValue && skinColor.Value != Color.white;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.name.ToLower();
                var mats = r.sharedMaterials;
                for (int mi = 0; mi < mats.Length; mi++)
                {
                    if (mats[mi] == null) continue;
                    string mn = mats[mi].name.ToLower();

                    bool isSkinMat = mn.Contains("bodyskin") || mn.Contains("face_00_skin");
                    if (isSkinMat)
                    {
                        if (hasSkinTint)
                        {
                            r.GetPropertyBlock(suitMpb, mi);
                            suitMpb.SetColor(BaseColorPropId, skinColor.Value);
                            r.SetPropertyBlock(suitMpb, mi);
                        }
                        continue;
                    }

                    if (mn.Contains("skin") || mn.Contains("face") || mn.Contains("eye") || mn.Contains("lash")
                        || mn.Contains("pearl") || mn.Contains("silver") || mn.Contains("gold") || mn.Contains("ruby")
                        || mn.Contains("glasses") || mn.Contains("juban") || mn.Contains("shoemat") || mn.Contains("buckle"))
                        continue;

                    bool isAccent = mn.Contains("sash") || mn.Contains("obi") || mn.Contains("belt") || mn.Contains("tie") || mn.Contains("bolero");
                    bool isDress = isAccent || rn.Contains("dress") || mn.Contains("onepiece") || mn.Contains("dress")
                                || mn.Contains("tops") || mn.Contains("skirt") || mn.Contains("cloth")
                                || mn.Contains("wrap") || mn.Contains("satin") || mn.Contains("sheath")
                                || mn.Contains("kimono") || mn.Contains("dustyrose") || mn.Contains("powderblue")
                                || mn.Contains("midnightnavy") || mn.Contains("magenta") || mn.Contains("burgundy");
                    if (isDress)
                    {
                        r.GetPropertyBlock(suitMpb, mi);
                        suitMpb.SetColor(BaseColorPropId, isAccent ? accentTint : dressTint);
                        r.SetPropertyBlock(suitMpb, mi);
                    }
                    else if (rn.Contains("hair") || mn.Contains("hair") || mn.Contains("brow")
                          || mn.Contains("plattoon") || mn.Contains("blacktoon"))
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
