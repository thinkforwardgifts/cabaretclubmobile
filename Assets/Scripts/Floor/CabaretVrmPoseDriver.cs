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
        private bool _hasSnappedInitialPose;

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

        private void OnEnable()
        {
            _hasSnappedInitialPose = false;
        }

        private void LateUpdate()
        {
            if (!_initialized) CacheBones();
            if (_hips == null) return;

            float t = Time.time + _phaseOffset;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            // Snap cleanly on frame 0 (no T-pose pop-in!), then use frame-rate independent exponential smoothing
            float lerp = _hasSnappedInitialPose ? (1f - Mathf.Exp(-10f * dt)) : 1f;
            _hasSnappedInitialPose = true;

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
            BlendBone(_spine, _spineRest,   new Vector3(-breath * 1.5f, 0f, sway * 1.2f), lerp);
            BlendBone(_chest, _chestRest,   new Vector3(-breath * 1.5f, 0f, 0f), lerp);
            BlendBone(_head,  _headRest,    new Vector3(-breath * 1.5f, sway * 5f, sway * 2f), lerp);

            // Graceful relaxed arms hanging at sides (Z lowers arm to -Y; +X swings forward; +Y/-Y bends elbow forward)
            BlendBone(_lUpperArm, _lUpperArmRest, new Vector3( 6f,  4f, -74f), lerp);
            BlendBone(_rUpperArm, _rUpperArmRest, new Vector3( 6f, -4f,  74f), lerp);
            BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  16f, 0f), lerp);
            BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -16f, 0f), lerp);

            BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3(0f, 0f, -2f), lerp);
            BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3(0f, 0f,  2f), lerp);
            BlendBone(_lLowerLeg, _lLowerLegRest, Vector3.zero, lerp);
            BlendBone(_rLowerLeg, _rLowerLegRest, Vector3.zero, lerp);
        }

        private void ApplyWalking(float t, float lerp)
        {
            float p = t * 6.0f;
            float s = Mathf.Sin(p);
            float c = Mathf.Cos(p);

            Vector3 hipTarget = _hipsRestPos + new Vector3(0f, Mathf.Abs(s) * 0.025f, 0f);
            _hips.localPosition = Vector3.Lerp(_hips.localPosition, hipTarget, lerp);
            BlendBone(_hips,  _hipsRestRot, new Vector3(0f, s * 3.5f, 0f), lerp);
            BlendBone(_spine, _spineRest,   new Vector3(-3f, -s * 4f, 0f), lerp);
            BlendBone(_head,  _headRest,    new Vector3( 2f,  s * 2f, 0f), lerp);

            // VRM local front is -Z: +X swings thigh FORWARD, -X bends knee BACKWARD cleanly!
            BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3( s * 22f, 0f, 0f), lerp);
            BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3(-s * 22f, 0f, 0f), lerp);
            BlendBone(_lLowerLeg, _lLowerLegRest, new Vector3(-Mathf.Max(0f,  c) * 34f - 4f, 0f, 0f), lerp);
            BlendBone(_rLowerLeg, _rLowerLegRest, new Vector3(-Mathf.Max(0f, -c) * 34f - 4f, 0f, 0f), lerp);

            // Opposite relaxed arm swing (Z = ±76 drops arms naturally to sides; X swings forward/back)
            BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(-s * 16f, 0f, -76f), lerp);
            BlendBone(_rUpperArm, _rUpperArmRest, new Vector3( s * 16f, 0f,  76f), lerp);
            BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  14f, 0f), lerp);
            BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -14f, 0f), lerp);
        }

        private void ApplySeated(float t, float lerp, bool isTalking, bool isFever, bool isRowdy, int sigIdx)
        {
            float s1 = Mathf.Sin(t * 2.1f);
            float s2 = Mathf.Sin(t * 4.2f);

            // Lower hips snugly onto the velvet sofa cushion
            Vector3 hipTarget = _hipsRestPos + new Vector3(0f, -0.50f, 0f);
            _hips.localPosition = Vector3.Lerp(_hips.localPosition, hipTarget, lerp);
            BlendBone(_hips, _hipsRestRot, Vector3.zero, lerp);

            // VRM local front is -Z: +82 deg X swings thighs FORWARD toward table; -82 deg X bends knees DOWNWARD
            float spread = isHostess ? 4f : 8f;
            BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3( 82f, 0f, -spread), lerp);
            BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3( 82f, 0f,  spread), lerp);
            BlendBone(_lLowerLeg, _lLowerLegRest, new Vector3(-82f, 0f, 0f), lerp);
            BlendBone(_rLowerLeg, _rLowerLegRest, new Vector3(-82f, 0f, 0f), lerp);

            // Torso & head conversational motion (+X leans slightly forward toward table in VRM -Z space)
            float leanFwd = isRowdy ? 9f : (isTalking ? 4f + s1 * 1.8f : 1.5f + s1 * 1.0f);
            float headYaw = isRowdy ? s2 * 10f : (isTalking ? s1 * 8f : s1 * 4f);
            float headPitch = isTalking ? s2 * 3.5f : s1 * 1.2f;
            BlendBone(_spine, _spineRest, new Vector3(leanFwd, 0f, 0f), lerp);
            BlendBone(_chest, _chestRest, new Vector3(s1 * 1.2f, 0f, 0f), lerp);
            BlendBone(_head,  _headRest,  new Vector3(headPitch, headYaw, isHostess ? s1 * 3f : 0f), lerp);

            // Arms: Z drops arm to side (-72 L / +72 R); +X swings upper arm FORWARD; +Y (L) / -Y (R) bends elbow FORWARD!
            if (isFever)
            {
                float pump = s2 * 10f;
                BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(38f,  15f, -25f + pump), lerp);
                BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(38f, -15f,  25f - pump), lerp);
                BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  42f, 0f), lerp);
                BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -42f, 0f), lerp);
            }
            else if (sigIdx >= 0)
            {
                bool twoHand = sigIdx >= 2;
                BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(42f, -20f,  35f), lerp);
                BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -65f - s2 * 8f, 0f), lerp);
                if (twoHand)
                {
                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(38f,  20f, -38f), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  60f + s2 * 8f, 0f), lerp);
                }
                else
                {
                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(18f,  10f, -72f), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  48f, 0f), lerp);
                }
            }
            else if (isRowdy)
            {
                BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(34f, -15f,  48f), lerp);
                BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -58f - s2 * 14f, 0f), lerp);
                BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(16f,  10f, -70f), lerp);
                BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  45f, 0f), lerp);
            }
            else
            {
                // Relaxed natural cabaret booth posture (elbows tucked comfortably at sides, forearms resting forward over lap)
                float talkGest = isTalking ? s1 * 8f : 0f;
                if (isHostess)
                {
                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(18f,  12f, -74f), lerp);
                    BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(20f, -12f,  72f), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  52f, 0f), lerp);
                    BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -56f - talkGest, 0f), lerp);
                }
                else
                {
                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(16f,  10f, -74f), lerp);
                    BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(16f, -10f,  74f), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  48f, 0f), lerp);
                    BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -50f - talkGest, 0f), lerp);
                }
            }
        }
    }
}
