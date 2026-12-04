using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Layered procedural secondary animation on top of the character Animator:
    /// - Social head/neck eye contact toward the seated hostess (or scanning the club when waiting alone)
    /// - Periodic realistic whisky-drinking cycle (lift glass -> tilt head & sip -> set down)
    /// - Mood-driven spine lean (engaged forward lean on Happy, stiff pull-back on Angry, relaxed sway on Drunk)
    /// - Archetype height scaling (1.72m - 1.84m) & optional glasses accessory mounting on Head bone.
    /// </summary>
    public class CustomerCharacterAnimator : MonoBehaviour
    {
        public TableController table;
        public GameObject glassesPrefab;
        private Animator anim;
        private Transform spine, chest, neck, head, rUpperArm, rLowerArm;
        private float drinkCooldown = 6f;
        private float drinkPhase = -1f; // -1 = not drinking, 0..2.0s = active drink cycle
        private float phaseOffset;
        private float baseScaleY = 1f;
        private GameObject glassesInstance;

        private void Awake()
        {
            anim = GetComponentInChildren<Animator>();
            phaseOffset = Random.Range(0f, 6.28f);
            CacheBones();
            if (glassesPrefab != null)
                AttachGlassesPrefab(glassesPrefab);
        }

        private void CacheBones()
        {
            if (anim != null && anim.isHuman)
            {
                spine     = anim.GetBoneTransform(HumanBodyBones.Spine);
                chest     = anim.GetBoneTransform(HumanBodyBones.Chest);
                neck      = anim.GetBoneTransform(HumanBodyBones.Neck);
                head      = anim.GetBoneTransform(HumanBodyBones.Head);
                rUpperArm = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                rLowerArm = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
            }
            else
            {
                // Supports both VRM/VRoid (J_Bip_*) and legacy generic rigs
                foreach (var t in GetComponentsInChildren<Transform>(true))
                {
                    switch (t.name)
                    {
                        case "J_Bip_C_Spine":     case "spine_01":   spine = t; break;
                        case "J_Bip_C_Chest":     case "spine_03":   chest = t; break;
                        case "J_Bip_C_Neck":      case "neck_01":    neck = t; break;
                        case "J_Bip_C_Head":      case "head":       head = t; break;
                        case "J_Bip_R_UpperArm":  case "upperarm_r": rUpperArm = t; break;
                        case "J_Bip_R_LowerArm":  case "lowerarm_r": rLowerArm = t; break;
                    }
                }
            }
        }

        public void ConfigureForCustomer(CustomerData customer)
        {
            if (customer == null) return;
            drinkCooldown = Random.Range(5.5f, 10.5f);
            drinkPhase = -1f;

            // Uniform adult anime height variation (Hero_Customer_Businessman raw = 1.76m -> 1.02x = 1.80m, ~10cm taller than 1.70m hostess)
            baseScaleY = Mathf.Clamp(customer.HeightScale, 0.95f, 1.05f);
            transform.localScale = Vector3.one * (1.02f * baseScaleY);

            // Toggle glasses prop on Head bone if archetype wears glasses
            if (glassesInstance != null)
                glassesInstance.SetActive(customer.WearsGlasses);
        }

        public void AttachGlassesPrefab(GameObject glassesPrefab)
        {
            if (glassesPrefab == null || head == null || glassesInstance != null) return;
            glassesInstance = Instantiate(glassesPrefab, head);
            glassesInstance.name = "ArchetypeGlasses";
            bool isVrm = head.name.StartsWith("J_Bip_");
            glassesInstance.transform.localPosition = isVrm ? new Vector3(0f, 0.085f, -0.095f) : new Vector3(0f, 0.08f, 0.11f);
            glassesInstance.transform.localRotation = isVrm ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            glassesInstance.transform.localScale = Vector3.one * 0.85f;
            glassesInstance.SetActive(false);
        }

        private void LateUpdate()
        {
            // When CabaretVrmPoseDriver owns the VRM skeleton, avoid fighting over bone rotations
            if (GetComponent<CabaretVrmPoseDriver>() != null) return;
            if (table == null || table.currentCustomer == null || table.isGuestWalkingIn) return;
            if (table.currentState == TableState.Empty) return;

            float dt = Time.deltaTime;
            float t = Time.time + phaseOffset;
            bool hasHostess = table.assignedHostess != null;
            float mood = table.customerMood;
            bool isDrunk = table.currentCustomer.archetype == CustomerArchetype.OffDutyBartender ||
                           table.currentCustomer.archetype == CustomerArchetype.HighStakesGambler ||
                           table.currentCustomer.archetype == CustomerArchetype.NightclubPromoter;
            bool isTired = table.currentCustomer.archetype == CustomerArchetype.ConvenienceClerk ||
                           table.currentCustomer.archetype == CustomerArchetype.NightJanitor ||
                           table.currentCustomer.archetype == CustomerArchetype.FactoryWorker;

            // 1. Mood & Archetype Spine Posture (additive on top of Animator clip)
            if (spine != null)
            {
                float leanX = mood >= 75f ? 5.5f : mood < 40f ? -7.5f : (isTired ? 7.0f : 0f);
                float swayZ = isDrunk ? Mathf.Sin(t * 1.15f) * 5.5f : Mathf.Sin(t * 0.7f) * 1.2f;
                spine.localRotation *= Quaternion.Euler(leanX, 0f, swayZ);
            }

            // 2. Social Head Eye Contact (turn toward hostess on +X side when talking; scan floor when waiting)
            if (head != null)
            {
                float targetYaw;
                float targetPitch;
                if (hasHostess)
                {
                    // Hostess sits on local +X (customer's left when facing -Z, so +yaw turns cleanly toward her)
                    float glance = Mathf.Sin(t * 0.65f) > 0.78f ? -10f : 0f; // occasional glance down at glass
                    targetYaw = (mood < 40f ? -14f : 20f) + Mathf.Sin(t * 0.9f) * 5f + glance;
                    targetPitch = (mood >= 70f ? Mathf.Sin(t * 2.4f) * 3.5f : 0f) + (glance < 0f ? 10f : -2f);
                }
                else
                {
                    // Waiting alone: scan club floor looking for a hostess
                    targetYaw = Mathf.Sin(t * 0.85f) * 18f;
                    targetPitch = Mathf.Sin(t * 0.55f) * 3.5f;
                }

                // 3. Periodic Drinking Cycle during active service (lift -> sip -> set down)
                if (hasHostess && table.currentState == TableState.ActiveService)
                {
                    if (drinkPhase < 0f)
                    {
                        drinkCooldown -= dt;
                        if (drinkCooldown <= 0f)
                        {
                            drinkPhase = 0f;
                            drinkCooldown = Random.Range(7.5f, 12.5f);
                        }
                    }
                    else
                    {
                        drinkPhase += dt;
                        float liftK;
                        if (drinkPhase < 0.75f) liftK = Mathf.SmoothStep(0f, 1f, drinkPhase / 0.75f);
                        else if (drinkPhase < 1.25f) liftK = 1f; // sipping hold
                        else if (drinkPhase < 1.95f) liftK = Mathf.SmoothStep(1f, 0f, (drinkPhase - 1.25f) / 0.70f);
                        else { liftK = 0f; drinkPhase = -1f; }

                        if (liftK > 0.01f)
                        {
                            targetPitch -= liftK * 9f; // slight head tilt back during sip
                            if (rUpperArm != null) rUpperArm.localRotation *= Quaternion.Euler(-liftK * 42f, -liftK * 14f, liftK * 12f);
                            if (rLowerArm != null) rLowerArm.localRotation *= Quaternion.Euler(-liftK * 55f, 0f, 0f);
                        }
                    }
                }

                head.localRotation *= Quaternion.Euler(targetPitch, targetYaw, 0f);
            }
        }
    }
}
