using UnityEngine;
using UnityEngine.Rendering;

namespace CabaretClub.Floor
{
    public enum HostessPoseStyle { WelcomingStage, ElegantStand, LoungePoise, SeatedBooth }

    /// <summary>
    /// Procedural natural posture, seated booth pose, breathing, head look, and shadow setup
    /// for glTFast-imported VRoid 3D hostesses.
    /// </summary>
    public class StageHostessIdle : MonoBehaviour
    {
        public HostessPoseStyle poseStyle = HostessPoseStyle.WelcomingStage;
        public bool welcomingStagePose = true; // legacy flag
        public float phaseOffset = 0f;

        private Transform hips, chest, head;
        private Transform lUpperArm, rUpperArm, lLowerArm, rLowerArm;
        private Transform lUpperLeg, rUpperLeg, lLowerLeg, rLowerLeg;

        private Quaternion hipsBase, chestBase, headBase;
        private Quaternion lArmBase, rArmBase, lForeBase, rForeBase;
        private Quaternion lLegBase, rLegBase, lKneeBase, rKneeBase;
        private float lArmDownSign = -1f;
        private float rArmDownSign = 1f;
        private bool initialized = false;

        private void Start()
        {
            if (!welcomingStagePose && poseStyle == HostessPoseStyle.WelcomingStage)
                poseStyle = HostessPoseStyle.SeatedBooth;

            // Ensure every hostess mesh casts & receives soft club shadows
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }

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
                    case "J_Bip_L_UpperArm": lUpperArm = t; lArmBase = t.localRotation; break;
                    case "J_Bip_R_UpperArm": rUpperArm = t; rArmBase = t.localRotation; break;
                    case "J_Bip_L_LowerArm": lLowerArm = t; lForeBase = t.localRotation; break;
                    case "J_Bip_R_LowerArm": rLowerArm = t; rForeBase = t.localRotation; break;
                    case "J_Bip_L_UpperLeg": lUpperLeg = t; lLegBase = t.localRotation; break;
                    case "J_Bip_R_UpperLeg": rUpperLeg = t; rLegBase = t.localRotation; break;
                    case "J_Bip_L_LowerLeg": lLowerLeg = t; lKneeBase = t.localRotation; break;
                    case "J_Bip_R_LowerLeg": rLowerLeg = t; rKneeBase = t.localRotation; break;
                }
            }

            // Auto-detect which Z rotation sign lowers each VRoid hostess's arm (prevents arms-up bug across different VRoid rigs)
            lArmDownSign = DetectArmDownSign(lUpperArm, lLowerArm, lArmBase, -1f);
            rArmDownSign = DetectArmDownSign(rUpperArm, rLowerArm, rArmBase, 1f);
            initialized = true;
        }

        private float DetectArmDownSign(Transform upper, Transform lower, Quaternion baseRot, float fallback)
        {
            if (upper == null || lower == null) return fallback;
            upper.localRotation = baseRot * Quaternion.Euler(0f, 0f, 60f);
            float yPos = lower.position.y;
            upper.localRotation = baseRot * Quaternion.Euler(0f, 0f, -60f);
            float yNeg = lower.position.y;
            upper.localRotation = baseRot;
            return yNeg < yPos ? -1f : 1f;
        }

        private void LateUpdate()
        {
            if (!initialized) return;
            float t = Time.time + phaseOffset;

            if (hips != null)
                hips.localRotation = hipsBase * Quaternion.Euler(0f, Mathf.Sin(t * 0.65f) * 3.5f, Mathf.Sin(t * 0.6f) * 1.5f);

            if (chest != null)
                chest.localRotation = chestBase * Quaternion.Euler(Mathf.Sin(t * 1.35f) * 2.2f, Mathf.Sin(t * 0.5f) * 2.5f, 0f);

            if (head != null)
                head.localRotation = headBase * Quaternion.Euler(Mathf.Sin(t * 0.85f) * 2.8f, Mathf.Sin(t * 0.45f) * 7f, Mathf.Sin(t * 0.55f) * 2.5f);

            float sway = Mathf.Sin(t * 1.05f) * 3f;

            if (poseStyle == HostessPoseStyle.SeatedBooth)
            {
                // Interactive booth performance: turn warmly toward guest (-X), nod, and perform periodic drink-pour/toast gestures!
                float pourCycle = Mathf.PingPong(t * 0.22f, 1f);
                float pourK = pourCycle > 0.78f ? Mathf.SmoothStep(0f, 1f, (pourCycle - 0.78f) / 0.22f) : 0f;

                if (chest != null)
                    chest.localRotation = chestBase * Quaternion.Euler(4f + pourK * 7f + Mathf.Sin(t * 1.35f) * 2f, -14f + Mathf.Sin(t * 0.6f) * 4f, 0f);
                if (head != null)
                    head.localRotation = headBase * Quaternion.Euler(Mathf.Sin(t * 2.1f) * 4.5f, -18f + Mathf.Sin(t * 0.75f) * 6f, Mathf.Sin(t * 0.6f) * 3f);

                if (lUpperLeg != null) lUpperLeg.localRotation = lLegBase * Quaternion.Euler(70f, 4f, 0f);
                if (rUpperLeg != null) rUpperLeg.localRotation = rLegBase * Quaternion.Euler(70f, -4f, 0f);
                if (lLowerLeg != null) lLowerLeg.localRotation = lKneeBase * Quaternion.Euler(-70f, 0f, 0f);
                if (rLowerLeg != null) rLowerLeg.localRotation = rKneeBase * Quaternion.Euler(-70f, 0f, 0f);
                if (lUpperArm != null) lUpperArm.localRotation = lArmBase * Quaternion.Euler(14f + pourK * 22f, pourK * 14f, lArmDownSign * (62f - pourK * 18f + sway));
                if (rUpperArm != null) rUpperArm.localRotation = rArmBase * Quaternion.Euler(14f, 0f, rArmDownSign * (64f + sway));
                if (lLowerArm != null) lLowerArm.localRotation = lForeBase * Quaternion.Euler(0f, 22f + pourK * 28f, 0f);
                if (rLowerArm != null) rLowerArm.localRotation = rForeBase * Quaternion.Euler(0f, -22f, 0f);
            }
            else if (poseStyle == HostessPoseStyle.WelcomingStage)
            {
                if (lUpperArm != null) lUpperArm.localRotation = lArmBase * Quaternion.Euler(6f, 10f, lArmDownSign * (54f + sway));
                if (rUpperArm != null) rUpperArm.localRotation = rArmBase * Quaternion.Euler(6f, -10f, rArmDownSign * (54f + sway));
                if (lLowerArm != null) lLowerArm.localRotation = lForeBase * Quaternion.Euler(0f, 18f, 0f);
                if (rLowerArm != null) rLowerArm.localRotation = rForeBase * Quaternion.Euler(0f, -18f, 0f);
            }
            else if (poseStyle == HostessPoseStyle.LoungePoise)
            {
                if (lUpperArm != null) lUpperArm.localRotation = lArmBase * Quaternion.Euler(4f, 0f, lArmDownSign * (66f + sway));
                if (rUpperArm != null) rUpperArm.localRotation = rArmBase * Quaternion.Euler(8f, -14f, rArmDownSign * (52f + sway));
                if (lLowerArm != null) lLowerArm.localRotation = lForeBase * Quaternion.Euler(0f, 10f, 0f);
                if (rLowerArm != null) rLowerArm.localRotation = rForeBase * Quaternion.Euler(0f, -32f, 0f);
            }
            else
            {
                if (lUpperArm != null) lUpperArm.localRotation = lArmBase * Quaternion.Euler(6f, 0f, lArmDownSign * (66f + sway));
                if (rUpperArm != null) rUpperArm.localRotation = rArmBase * Quaternion.Euler(6f, 0f, rArmDownSign * (66f + sway));
                if (lLowerArm != null) lLowerArm.localRotation = lForeBase * Quaternion.Euler(0f, 12f, 0f);
                if (rLowerArm != null) rLowerArm.localRotation = rForeBase * Quaternion.Euler(0f, -12f, 0f);
            }
        }
    }
}
