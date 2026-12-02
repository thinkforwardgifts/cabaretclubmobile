using UnityEngine;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Procedural natural idle breathing, welcoming posture, and gentle sway
    /// for glTFast-imported VRoid 3D hostesses on stage and in the VIP lounge.
    /// </summary>
    public class StageHostessIdle : MonoBehaviour
    {
        public bool welcomingStagePose = true;
        public float phaseOffset = 0f;

        private Transform hips;
        private Transform chest;
        private Transform head;
        private Transform leftArm;
        private Transform rightArm;
        private Transform leftForearm;
        private Transform rightForearm;

        private Quaternion hipsBase, chestBase, headBase, leftArmBase, rightArmBase, leftForeBase, rightForeBase;
        private bool initialized = false;

        private void Start()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "J_Bip_C_Hips": hips = t; hipsBase = t.localRotation; break;
                    case "J_Bip_C_Chest":
                    case "J_Bip_C_UpperChest":
                        if (chest == null) { chest = t; chestBase = t.localRotation; }
                        break;
                    case "J_Bip_C_Head": head = t; headBase = t.localRotation; break;
                    case "J_Bip_L_UpperArm": leftArm = t; leftArmBase = t.localRotation; break;
                    case "J_Bip_R_UpperArm": rightArm = t; rightArmBase = t.localRotation; break;
                    case "J_Bip_L_LowerArm": leftForearm = t; leftForeBase = t.localRotation; break;
                    case "J_Bip_R_LowerArm": rightForearm = t; rightForeBase = t.localRotation; break;
                }
            }
            initialized = true;
        }

        private void LateUpdate()
        {
            if (!initialized) return;
            float t = Time.time + phaseOffset;

            // Gentle weight shift & breathing
            if (hips != null)
                hips.localRotation = hipsBase * Quaternion.Euler(0f, Mathf.Sin(t * 0.7f) * 3.5f, Mathf.Sin(t * 0.65f) * 1.8f);

            if (chest != null)
                chest.localRotation = chestBase * Quaternion.Euler(Mathf.Sin(t * 1.4f) * 2.2f, Mathf.Sin(t * 0.5f) * 2.5f, 0f);

            if (head != null)
                head.localRotation = headBase * Quaternion.Euler(Mathf.Sin(t * 0.9f) * 2.8f, Mathf.Sin(t * 0.45f) * 6.5f, Mathf.Sin(t * 0.6f) * 2.5f);

            // Graceful welcoming arms (not stiff T-pose)
            float armDown = welcomingStagePose ? 54f : 66f;
            float armSway = Mathf.Sin(t * 1.1f) * 3.5f;
            if (leftArm != null)
                leftArm.localRotation = leftArmBase * Quaternion.Euler(6f, welcomingStagePose ? -10f : 0f, armDown + armSway);
            if (rightArm != null)
                rightArm.localRotation = rightArmBase * Quaternion.Euler(6f, welcomingStagePose ? 10f : 0f, -(armDown + armSway));
            if (leftForearm != null)
                leftForearm.localRotation = leftForeBase * Quaternion.Euler(0f, welcomingStagePose ? -18f : -8f, 0f);
            if (rightForearm != null)
                rightForearm.localRotation = rightForeBase * Quaternion.Euler(0f, welcomingStagePose ? 18f : 8f, 0f);
        }
    }
}
