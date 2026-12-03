using UnityEngine;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Pure-Unity procedural Humanoid pose & animation driver for VRoid (.vrm) characters.
    /// Zero Blender or external FBX baking required: drop any .vrm into Unity and this driver
    /// smoothly animates standing showcase, walking, seated cabaret booth poses, talking,
    /// fever cheering, rowdy gestures, and all 6 hostess hand signals using standard VRM bones.
    /// </summary>
    public class CabaretVrmPoseDriver : MonoBehaviour
    {
        public bool isHostess = false;
        public bool isStandingShowcase = false;
        public float seatedHipDrop = 0.56f;
        public float vrmFacingOffsetYaw = 180f;

        private Animator _anim;
        private bool _initialized;

        private Transform _hips, _spine, _chest, _neck, _head;
        private Transform _lUpperArm, _lLowerArm, _rUpperArm, _rLowerArm;
        private Transform _lUpperLeg, _lLowerLeg, _rUpperLeg, _rLowerLeg;

        private Vector3 _hipsRestPos;
        private Quaternion _hipsRestRot, _spineRest, _chestRest, _neckRest, _headRest;
        private Quaternion _lUpperArmRest, _lLowerArmRest, _rUpperArmRest, _rLowerArmRest;
        private Quaternion _lUpperLegRest, _lLowerLegRest, _rUpperLegRest, _rLowerLegRest;

        private float _phaseOffset;

        private void Start()
        {
            _phaseOffset = Random.Range(0f, 6.283f);
            CacheBones();
        }

        private void CacheBones()
        {
            if (_initialized) return;
            _anim = GetComponent<Animator>();

            _hips      = FindBone(HumanBodyBones.Hips, "J_Bip_C_Hips", "Hips");
            _spine     = FindBone(HumanBodyBones.Spine, "J_Bip_C_Spine", "Spine");
            _chest     = FindBone(HumanBodyBones.Chest, "J_Bip_C_Chest", "Chest");
            _neck      = FindBone(HumanBodyBones.Neck, "J_Bip_C_Neck", "Neck");
            _head      = FindBone(HumanBodyBones.Head, "J_Bip_C_Head", "Head");

            _lUpperArm = FindBone(HumanBodyBones.LeftUpperArm, "J_Bip_L_UpperArm", "LeftUpperArm");
            _lLowerArm = FindBone(HumanBodyBones.LeftLowerArm, "J_Bip_L_LowerArm", "LeftLowerArm");
            _rUpperArm = FindBone(HumanBodyBones.RightUpperArm, "J_Bip_R_UpperArm", "RightUpperArm");
            _rLowerArm = FindBone(HumanBodyBones.RightLowerArm, "J_Bip_R_LowerArm", "RightLowerArm");

            _lUpperLeg = FindBone(HumanBodyBones.LeftUpperLeg, "J_Bip_L_UpperLeg", "LeftUpperLeg");
            _lLowerLeg = FindBone(HumanBodyBones.LeftLowerLeg, "J_Bip_L_LowerLeg", "LeftLowerLeg");
            _rUpperLeg = FindBone(HumanBodyBones.RightUpperLeg, "J_Bip_R_UpperLeg", "RightUpperLeg");
            _rLowerLeg = FindBone(HumanBodyBones.RightLowerLeg, "J_Bip_R_LowerLeg", "RightLowerLeg");

            if (_hips != null)
            {
                _hipsRestPos = _hips.localPosition;
                // VRM 0.0 models imported via glTFast face -Z; rotate hips 180 deg around Y so face & legs point +Z forward!
                _hipsRestRot = Quaternion.Euler(0f, vrmFacingOffsetYaw, 0f) * _hips.localRotation;
            }
            if (_spine != null)     _spineRest     = _spine.localRotation;
            if (_chest != null)     _chestRest     = _chest.localRotation;
            if (_neck != null)      _neckRest      = _neck.localRotation;
            if (_head != null)      _headRest      = _head.localRotation;
            if (_lUpperArm != null) _lUpperArmRest = _lUpperArm.localRotation;
            if (_lLowerArm != null) _lLowerArmRest = _lLowerArm.localRotation;
            if (_rUpperArm != null) _rUpperArmRest = _rUpperArm.localRotation;
            if (_rLowerArm != null) _rLowerArmRest = _rLowerArm.localRotation;
            if (_lUpperLeg != null) _lUpperLegRest = _lUpperLeg.localRotation;
            if (_lLowerLeg != null) _lLowerLegRest = _lLowerLeg.localRotation;
            if (_rUpperLeg != null) _rUpperLegRest = _rUpperLeg.localRotation;
            if (_rLowerLeg != null) _rLowerLegRest = _rLowerLeg.localRotation;

            _initialized = true;
        }

        private Transform FindBone(HumanBodyBones hbb, params string[] fallbackNames)
        {
            if (_anim != null && _anim.isHuman)
            {
                var t = _anim.GetBoneTransform(hbb);
                if (t != null) return t;
            }
            foreach (var tr in GetComponentsInChildren<Transform>(true))
            {
                foreach (var n in fallbackNames)
                {
                    if (tr.name == n) return tr;
                }
            }
            return null;
        }

        private bool GetAnimBool(string param, bool fallback)
        {
            if (_anim == null || _anim.runtimeAnimatorController == null) return fallback;
            foreach (var p in _anim.parameters)
                if (p.name == param && p.type == AnimatorControllerParameterType.Bool)
                    return _anim.GetBool(param);
            return fallback;
        }

        private float GetAnimFloat(string param, float fallback)
        {
            if (_anim == null || _anim.runtimeAnimatorController == null) return fallback;
            foreach (var p in _anim.parameters)
                if (p.name == param && p.type == AnimatorControllerParameterType.Float)
                    return _anim.GetFloat(param);
            return fallback;
        }

        private int GetAnimInt(string param, int fallback)
        {
            if (_anim == null || _anim.runtimeAnimatorController == null) return fallback;
            foreach (var p in _anim.parameters)
                if (p.name == param && p.type == AnimatorControllerParameterType.Int)
                    return _anim.GetInteger(param);
            return fallback;
        }

        private void LateUpdate()
        {
            if (!_initialized) CacheBones();
            if (_hips == null) return;

            float t = Time.time + _phaseOffset;
            float lerp = Mathf.Clamp01(Time.deltaTime * 9f);

            float speed = GetAnimFloat("Speed", 0f);
            bool isSitting = !isStandingShowcase && (isHostess || GetAnimBool("IsSitting", true));
            bool isTalking = GetAnimBool("IsTalking", isHostess);
            bool isFever   = GetAnimBool("IsFever", false);
            bool isRowdy   = GetAnimBool("IsRowdy", false);
            int sigIdx     = isHostess ? GetAnimInt("HandSignalIdx", -1) : -1;

            if (isStandingShowcase)
            {
                ApplyStandingShowcase(t, lerp);
            }
            else if (speed > 0.1f)
            {
                ApplyWalking(t, lerp);
            }
            else if (isSitting)
            {
                ApplySeated(t, lerp, isTalking, isFever, isRowdy, sigIdx);
            }
            else
            {
                ApplyStandingShowcase(t, lerp);
            }
        }

        private void BlendBone(Transform bone, Quaternion rest, Vector3 localEulerDelta, float lerp)
        {
            if (bone == null) return;
            // In Unity VRM Humanoid T-pose:
            //   +X = Left, -X = Right, +Y = Up, +Z = Forward
            //   LeftArm points +X: Z rotation (-70 deg) lowers Left arm down toward -Y!
            //   RightArm points -X: Z rotation (+70 deg) lowers Right arm down toward -Y!
            //   Thighs point -Y: X rotation (-86 deg) swings legs forward toward +Z!
            //   Calves point -Y: X rotation (+86 deg) bends knees back/down!
            Quaternion target = rest * Quaternion.Euler(localEulerDelta);
            bone.localRotation = Quaternion.Slerp(bone.localRotation, target, lerp);
        }

        private void ApplyStandingShowcase(float t, float lerp)
        {
            float breath = Mathf.Sin(t * 1.8f);
            float sway   = Mathf.Sin(t * 0.9f);

            _hips.localPosition = Vector3.Lerp(_hips.localPosition, _hipsRestPos, lerp);
            BlendBone(_hips,  _hipsRestRot, new Vector3(0f, sway * 2f, 0f), lerp);
            BlendBone(_spine, _spineRest,   new Vector3(breath * 1.5f, 0f, sway * 1.2f), lerp);
            BlendBone(_chest, _chestRest,   new Vector3(breath * 1.5f, 0f, 0f), lerp);
            BlendBone(_head,  _headRest,    new Vector3(breath * 1.5f, sway * 5f, sway * 2f), lerp);

            // Graceful relaxed arms down at sides
            BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(4f, 6f, -68f), lerp);
            BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(4f, -6f, 68f), lerp);
            BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f, 14f, -8f), lerp);
            BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -14f, 8f), lerp);

            BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3(0f, 0f, -2f), lerp);
            BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3(0f, 0f, 2f), lerp);
            BlendBone(_lLowerLeg, _lLowerLegRest, Vector3.zero, lerp);
            BlendBone(_rLowerLeg, _rLowerLegRest, Vector3.zero, lerp);
        }

        private void ApplyWalking(float t, float lerp)
        {
            float p = t * 6.0f;
            float s = Mathf.Sin(p);
            float c = Mathf.Cos(p);

            Vector3 hipTarget = _hipsRestPos + new Vector3(0f, Mathf.Abs(s) * 0.03f, 0f);
            _hips.localPosition = Vector3.Lerp(_hips.localPosition, hipTarget, lerp);
            BlendBone(_hips,  _hipsRestRot, new Vector3(0f, s * 4f, 0f), lerp);
            BlendBone(_spine, _spineRest,   new Vector3(4f, -s * 4f, 0f), lerp);
            BlendBone(_head,  _headRest,    new Vector3(-2f, s * 2f, 0f), lerp);

            // Legs swing forward (-X) and back (+X)
            BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3(-s * 24f, 0f, 0f), lerp);
            BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3( s * 24f, 0f, 0f), lerp);
            BlendBone(_lLowerLeg, _lLowerLegRest, new Vector3(Mathf.Max(0f, c) * 34f + 4f, 0f, 0f), lerp);
            BlendBone(_rLowerLeg, _rLowerLegRest, new Vector3(Mathf.Max(0f, -c) * 34f + 4f, 0f, 0f), lerp);

            // Opposite relaxed arm swing
            BlendBone(_lUpperArm, _lUpperArmRest, new Vector3( s * 16f, 0f, -72f), lerp);
            BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(-s * 16f, 0f,  72f), lerp);
            BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  12f, 0f), lerp);
            BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -12f, 0f), lerp);
        }

        private void ApplySeated(float t, float lerp, bool isTalking, bool isFever, bool isRowdy, int sigIdx)
        {
            float s1 = Mathf.Sin(t * 2.1f);
            float s2 = Mathf.Sin(t * 4.2f);

            // Lower hips neatly onto the velvet sofa cushion (ignore stale serialized inspector values)
            Vector3 hipTarget = _hipsRestPos + new Vector3(0f, -0.44f, 0f);
            _hips.localPosition = Vector3.Lerp(_hips.localPosition, hipTarget, lerp);
            BlendBone(_hips, _hipsRestRot, Vector3.zero, lerp);

            // VRM 0.0 local front is -Z (before our 180 deg Y flip on hips):
            //   +84 deg X swings thighs FORWARD toward the table; -84 deg X bends knees DOWNWARD to floor!
            float spread = isHostess ? 4f : 9f;
            BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3( 84f, 0f, -spread), lerp);
            BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3( 84f, 0f,  spread), lerp);
            BlendBone(_lLowerLeg, _lLowerLegRest, new Vector3(-84f, 0f, 0f), lerp);
            BlendBone(_rLowerLeg, _rLowerLegRest, new Vector3(-84f, 0f, 0f), lerp);

            // Torso & head conversational motion (-X leans forward toward table)
            float leanFwd = isRowdy ? -10f : (isTalking ? -5f - s1 * 2f : -2f - s1 * 1.2f);
            float headYaw = isRowdy ? s2 * 10f : (isTalking ? s1 * 9f : s1 * 4f);
            float headPitch = isTalking ? -s2 * 4f : -s1 * 1.5f;
            BlendBone(_spine, _spineRest, new Vector3(leanFwd, 0f, 0f), lerp);
            BlendBone(_chest, _chestRest, new Vector3(-s1 * 1.5f, 0f, 0f), lerp);
            BlendBone(_head,  _headRest,  new Vector3(headPitch, headYaw, isHostess ? s1 * 3f : 0f), lerp);

            // Arms: Fever cheer > Hand signal > Rowdy > Relaxed seated conversation
            if (isFever)
            {
                float pump = s2 * 10f;
                BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(30f, -20f, -15f + pump), lerp);
                BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(30f,  20f,  15f - pump), lerp);
                BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f, -35f, 0f), lerp);
                BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f,  35f, 0f), lerp);
            }
            else if (sigIdx >= 0)
            {
                bool twoHand = sigIdx >= 2;
                BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(28f,  35f,  35f), lerp);
                BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f,  55f + s2 * 8f, 0f), lerp);
                if (twoHand)
                {
                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(24f, -35f, -38f), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f, -50f - s2 * 8f, 0f), lerp);
                }
                else
                {
                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(-14f, -22f, -64f), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f, -45f, 0f), lerp);
                }
            }
            else if (isRowdy)
            {
                BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(18f,  30f,  42f), lerp);
                BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f,  50f + s2 * 14f, 0f), lerp);
                BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(-12f, -20f, -60f), lerp);
                BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f, -42f, 0f), lerp);
            }
            else
            {
                // Relaxed natural cabaret booth posture (arms lowered comfortably & forearms bent forward over lap)
                float talkGest = isTalking ? s1 * 7f : 0f;
                if (isHostess)
                {
                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(-14f, -20f, -66f), lerp);
                    BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(-14f,  24f,  64f), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f, -46f, 0f), lerp);
                    BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f,  50f + talkGest, 0f), lerp);
                }
                else
                {
                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(-12f, -16f, -64f), lerp);
                    BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(-12f,  18f,  64f), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f, -42f, 0f), lerp);
                    BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f,  44f + talkGest, 0f), lerp);
                }
            }
        }
    }
}
