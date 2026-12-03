using UnityEngine;

namespace CabaretClub.Floor
{
    public enum CabaretAnimStateName
    {
        Idle_Stand,
        Idle_Seated,
        Walk_Approach,
        Conversation_Talk,
        Conversation_Listen,
        Customer_Drink,
        Customer_Happy_Turn,
        Customer_Unhappy_TurnAway,
        Customer_Troublemaker_Agitated,
        Customer_Troublemaker_TableSlam,
        Hostess_Signal_GuestGlass,
        Hostess_Signal_LadysGlass,
        Hostess_Signal_Ice,
        Hostess_Signal_Ashtray,
        Hostess_Signal_Menu,
        Hostess_Signal_Towel,
        Fever_Cheer
    }

    /// <summary>
    /// Studio-grade pure-Unity procedural Humanoid animation driver for all VRoid (.glb/.vrm) characters.
    /// Automatically retargets to every future hostess and customer built from the uniform VRoid bases.
    ///
    /// Critical Rule: During conversation and reactions, Hostess (right side of booth) and Customer
    /// (left side of booth) turn their spine, chest, neck, and head TOWARD EACH OTHER rather than
    /// facing the camera, alternating naturally between Talking, Listening, Drinking, and Emotional States.
    /// </summary>
    public class CabaretVrmPoseDriver : MonoBehaviour
    {
        [Header("Role & Booth Context")]
        public bool isHostess = false;
        public bool isStandingShowcase = false;
        public float seatedHipDrop = 0.50f;
        public float vrmFacingOffsetYaw = 180f;

        [Header("Live Booth State (Driven by Booth3DVisuals)")]
        [Range(0f, 100f)] public float currentMood = 65f;
        public bool hasPartnerAtTable = false;
        public bool isPartnerRowdy = false;
        public int tableSeed = 0;

        [Header("Debug / Active State")]
        public CabaretAnimStateName activeState = CabaretAnimStateName.Idle_Seated;

        private Animator _anim;
        private bool _initialized;
        private bool _hasSnappedInitialPose;

        private Transform _hips, _spine, _chest, _neck, _head;
        private Transform _lUpperArm, _lLowerArm, _rUpperArm, _rLowerArm;
        private Transform _lUpperLeg, _lLowerLeg, _lFoot, _rUpperLeg, _rLowerLeg, _rFoot;

        private Vector3 _hipsRestPos;
        private Quaternion _hipsRestRot, _spineRest, _chestRest, _neckRest, _headRest;
        private Quaternion _lUpperArmRest, _lLowerArmRest, _rUpperArmRest, _rLowerArmRest;
        private Quaternion _lUpperLegRest, _lLowerLegRest, _lFootRest, _rUpperLegRest, _rLowerLegRest, _rFootRest;

        private float _phaseOffset;
        private float _drinkCooldown = 7f;
        private float _drinkTimer = -1f; // >= 0 during 2.4s drink cycle
        private int _drinkVariant = 0;

        // Yakuza 0 authentic 2-play Hand Signal state (once + 1 repeat = 3.4s, then stops!)
        private int _lastSignalIdx = -1;
        private float _signalElapsed = 0f;
        private const float SignalPlayDuration = 1.55f;
        private const float SignalPauseDuration = 0.30f;
        private const float SignalTotalTwoPassDuration = SignalPlayDuration * 2f + SignalPauseDuration; // 3.40s

        /// <summary>Starts the 2-pass (once + 1 repeat) hand signal playback when the manager zooms into the booth.</summary>
        public void TriggerHandSignalTwoPass()
        {
            _signalElapsed = 0f;
        }

        private void Start()
        {
            _phaseOffset = Random.Range(0f, 6.283f);
            _drinkCooldown = Random.Range(6.5f, 12.0f);
            CacheBones();
        }

        private void OnEnable()
        {
            _hasSnappedInitialPose = false;
            _drinkTimer = -1f;
            _drinkCooldown = Random.Range(6.0f, 11.5f);
        }

        private void CacheBones()
        {
            if (_initialized) return;
            _anim = GetComponent<Animator>();

            _hips      = FindBone(HumanBodyBones.Hips, "J_Bip_C_Hips", "Hips");
            _spine     = FindBone(HumanBodyBones.Spine, "J_Bip_C_Spine", "Spine");
            _chest     = FindBone(HumanBodyBones.Chest, "J_Bip_C_Chest", "J_Bip_C_UpperChest", "Chest");
            _neck      = FindBone(HumanBodyBones.Neck, "J_Bip_C_Neck", "Neck");
            _head      = FindBone(HumanBodyBones.Head, "J_Bip_C_Head", "Head");

            _lUpperArm = FindBone(HumanBodyBones.LeftUpperArm, "J_Bip_L_UpperArm", "LeftUpperArm");
            _lLowerArm = FindBone(HumanBodyBones.LeftLowerArm, "J_Bip_L_LowerArm", "LeftLowerArm");
            _rUpperArm = FindBone(HumanBodyBones.RightUpperArm, "J_Bip_R_UpperArm", "RightUpperArm");
            _rLowerArm = FindBone(HumanBodyBones.RightLowerArm, "J_Bip_R_LowerArm", "RightLowerArm");

            _lUpperLeg = FindBone(HumanBodyBones.LeftUpperLeg, "J_Bip_L_UpperLeg", "LeftUpperLeg");
            _lLowerLeg = FindBone(HumanBodyBones.LeftLowerLeg, "J_Bip_L_LowerLeg", "LeftLowerLeg");
            _lFoot     = FindBone(HumanBodyBones.LeftFoot,     "J_Bip_L_Foot",     "LeftFoot");
            _rUpperLeg = FindBone(HumanBodyBones.RightUpperLeg, "J_Bip_R_UpperLeg", "RightUpperLeg");
            _rLowerLeg = FindBone(HumanBodyBones.RightLowerLeg, "J_Bip_R_LowerLeg", "RightLowerLeg");
            _rFoot     = FindBone(HumanBodyBones.RightFoot,     "J_Bip_R_Foot",     "RightFoot");

            if (_hips != null)
            {
                _hipsRestPos = _hips.localPosition;
                // VRM 0.0 models imported via glTFast face -Z; flip hips 180 deg around Y so character faces +Z forward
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
            if (_lFoot != null)     _lFootRest     = _lFoot.localRotation;
            if (_rUpperLeg != null) _rUpperLegRest = _rUpperLeg.localRotation;
            if (_rLowerLeg != null) _rLowerLegRest = _rLowerLeg.localRotation;
            if (_rFoot != null)     _rFootRest     = _rFoot.localRotation;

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
                    if (tr.name == n) return tr;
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

            int sigIdx     = isHostess ? GetAnimInt("HandSignalIdx", -1) : -1;
            // Hand Signal & Checkout popups set Time.timeScale = 0 to pause the shift timer —
            // use unscaledTime/unscaledDeltaTime during active hand signals or booth popups so characters NEVER freeze like statues!
            bool animateWhileTimePaused = (Time.timeScale < 0.01f) && !CabaretClub.UI.PauseMenuUI.IsPaused;
            float clock = animateWhileTimePaused ? Time.unscaledTime : Time.time;
            float rawDt = animateWhileTimePaused ? Time.unscaledDeltaTime : Time.deltaTime;

            float t = clock + _phaseOffset;
            float dt = Mathf.Min(rawDt, 0.05f);
            float lerp = _hasSnappedInitialPose ? (1f - Mathf.Exp(-8.5f * dt)) : 1f;
            _hasSnappedInitialPose = true;

            float speed    = GetAnimFloat("Speed", 0f);
            bool isSitting = !isStandingShowcase && (isHostess || GetAnimBool("IsSitting", true));
            bool isTalking = GetAnimBool("IsTalking", isHostess && hasPartnerAtTable);
            bool isFever   = GetAnimBool("IsFever", false);
            bool isRowdy   = GetAnimBool("IsRowdy", false);

            if (isStandingShowcase)
            {
                activeState = CabaretAnimStateName.Idle_Stand;
                ApplyStandingShowcase(t, lerp);
            }
            else if (speed > 0.1f)
            {
                activeState = CabaretAnimStateName.Walk_Approach;
                ApplyWalking(t, speed, lerp);
            }
            else if (isSitting)
            {
                ApplySeatedWithSocialFacing(t, dt, lerp, isTalking || hasPartnerAtTable, isFever, isRowdy, sigIdx);
            }
            else
            {
                activeState = CabaretAnimStateName.Idle_Stand;
                ApplyStandingShowcase(t, lerp);
            }
        }

        private void BlendBone(Transform bone, Quaternion rest, Vector3 localEulerDelta, float lerp)
        {
            if (bone == null) return;
            // VRM 0.0 local space (before our 180 deg Y hip flip):
            //   Front = -Z, Left = +X, Right = -X, Up = +Y
            //   +Y yaw turns face toward Character RIGHT (-X) -> Hostess turns +Y toward Customer!
            //   -Y yaw turns face toward Character LEFT  (+X) -> Customer turns -Y toward Hostess!
            //   Z drops arms (-74 L / +74 R); +X swings upper arm & thighs FORWARD; -X bends knees BACKWARD;
            //   +Y (L) / -Y (R) bends elbows FORWARD over the lap/table.
            Quaternion target = rest * Quaternion.Euler(localEulerDelta);
            bone.localRotation = Quaternion.Slerp(bone.localRotation, target, lerp);
        }

        private void ApplyStandingShowcase(float t, float lerp)
        {
            float breath = Mathf.Sin(t * 1.6f);
            float sway   = Mathf.Sin(t * 0.75f);

            _hips.localPosition = Vector3.Lerp(_hips.localPosition, _hipsRestPos, lerp);
            BlendBone(_hips,  _hipsRestRot, new Vector3(0f, sway * 1.8f, 0f), lerp);
            BlendBone(_spine, _spineRest,   new Vector3(-breath * 1.2f, 0f, sway * 1.0f), lerp);
            BlendBone(_chest, _chestRest,   new Vector3(-breath * 1.2f, 0f, 0f), lerp);
            BlendBone(_neck,  _neckRest,    Vector3.zero, lerp);
            BlendBone(_head,  _headRest,    new Vector3(-breath * 1.2f, sway * 4.5f, sway * 1.8f), lerp);

            BlendBone(_lUpperArm, _lUpperArmRest, new Vector3( 6f,  4f, -74f), lerp);
            BlendBone(_rUpperArm, _rUpperArmRest, new Vector3( 6f, -4f,  74f), lerp);
            BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  16f, 0f), lerp);
            BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -16f, 0f), lerp);

            BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3(0f, 0f, -2f), lerp);
            BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3(0f, 0f,  2f), lerp);
            BlendBone(_lLowerLeg, _lLowerLegRest, Vector3.zero, lerp);
            BlendBone(_rLowerLeg, _rLowerLegRest, Vector3.zero, lerp);
            BlendBone(_lFoot,     _lFootRest,     Vector3.zero, lerp);
            BlendBone(_rFoot,     _rFootRest,     Vector3.zero, lerp);
        }

        private void ApplyWalking(float t, float speed, float lerp)
        {
            // Natural weighted human stride scaled smoothly by actual walking speed (0..1)
            float amp = Mathf.Clamp01(speed);
            float p = t * 5.6f;
            float s = Mathf.Sin(p);
            float c = Mathf.Cos(p);
            float dbl = Mathf.Sin(p * 2f - 0.6f); // Double-frequency vertical bob (lowest at contact, highest at passing)

            // Lateral hip weight shift over planted foot + natural vertical bounce + subtle pelvic drop/twist
            Vector3 hipTarget = _hipsRestPos + new Vector3(s * 0.024f * amp, dbl * 0.028f * amp, 0f);
            _hips.localPosition = Vector3.Lerp(_hips.localPosition, hipTarget, lerp);
            BlendBone(_hips,  _hipsRestRot, new Vector3(2f * amp, s * 6.5f * amp, -s * 3.0f * amp), lerp);

            // Upper torso counter-rotates & counter-tilts against pelvis for fluid organic walk
            BlendBone(_spine, _spineRest,   new Vector3( 3.5f * amp, -s * 4.5f * amp,  s * 2.0f * amp), lerp);
            BlendBone(_chest, _chestRest,   new Vector3( 1.5f * amp, -s * 4.0f * amp,  s * 1.2f * amp), lerp);
            BlendBone(_neck,  _neckRest,    new Vector3(-1.5f * amp,  s * 1.5f * amp, 0f), lerp);
            BlendBone(_head,  _headRest,    new Vector3(-2.0f * amp,  s * 2.5f * amp, -s * 1.2f * amp), lerp);

            // Asymmetric leg stride with natural passing knee lift & heel-strike / toe-off ankle roll
            float lThigh = Mathf.Sin(p) * 24f * amp;
            float rThigh = Mathf.Sin(p + Mathf.PI) * 24f * amp;
            float lKnee  = -(Mathf.Pow(Mathf.Max(0f, Mathf.Sin(p - 0.95f)), 1.3f) * 44f + 4f) * amp;
            float rKnee  = -(Mathf.Pow(Mathf.Max(0f, Mathf.Sin(p + Mathf.PI - 0.95f)), 1.3f) * 44f + 4f) * amp;
            float lFoot  = Mathf.Sin(p - 0.4f) * 16f * amp; // Heel-strike up, toe-off push down
            float rFoot  = Mathf.Sin(p + Mathf.PI - 0.4f) * 16f * amp;

            BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3(lThigh, 0f, -1.5f), lerp);
            BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3(rThigh, 0f,  1.5f), lerp);
            BlendBone(_lLowerLeg, _lLowerLegRest, new Vector3(lKnee, 0f, 0f), lerp);
            BlendBone(_rLowerLeg, _rLowerLegRest, new Vector3(rKnee, 0f, 0f), lerp);
            BlendBone(_lFoot,     _lFootRest,     new Vector3(lFoot, 0f, 0f), lerp);
            BlendBone(_rFoot,     _rFootRest,     new Vector3(rFoot, 0f, 0f), lerp);

            // Opposite relaxed arm swing with delayed forearm follow-through (no stiff pendulum arms!)
            float lArmSwing = -Mathf.Sin(p - 0.15f) * 19f * amp;
            float rArmSwing =  Mathf.Sin(p - 0.15f) * 19f * amp;
            float lElbow    = (14f + Mathf.Max(0f, -Mathf.Sin(p - 0.55f)) * 20f) * amp + 6f;
            float rElbow    = (14f + Mathf.Max(0f,  Mathf.Sin(p - 0.55f)) * 20f) * amp + 6f;

            BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(lArmSwing,  4f, -76f), lerp);
            BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(rArmSwing, -4f,  76f), lerp);
            BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  lElbow, 0f), lerp);
            BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -rElbow, 0f), lerp);
        }

        private void ApplySeatedWithSocialFacing(float t, float dt, float lerp, bool inConversation, bool isFever, bool isRowdy, int sigIdx)
        {
            float s1 = Mathf.Sin(t * 2.0f);
            float s2 = Mathf.Sin(t * 4.0f);
            float slow = Mathf.Sin(t * 0.75f);

            // 1. Grounded seated lower body (hostess sits slightly higher so her shoulders & hand signals clear the tabletop cleanly!)
            float hipDrop = isHostess ? -0.38f : -0.48f;
            Vector3 hipTarget = _hipsRestPos + new Vector3(0f, hipDrop, 0f);
            _hips.localPosition = Vector3.Lerp(_hips.localPosition, hipTarget, lerp);
            BlendBone(_hips, _hipsRestRot, Vector3.zero, lerp);

            float spread = isHostess ? 4f : 8f;
            BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3( 82f, 0f, -spread), lerp);
            BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3( 82f, 0f,  spread), lerp);
            BlendBone(_lLowerLeg, _lLowerLegRest, new Vector3(-82f, 0f, 0f), lerp);
            BlendBone(_rLowerLeg, _rLowerLegRest, new Vector3(-82f, 0f, 0f), lerp);
            BlendBone(_lFoot,     _lFootRest,     Vector3.zero, lerp);
            BlendBone(_rFoot,     _rFootRest,     Vector3.zero, lerp);

            // 2. Social Orientation Sign:
            //    Hostess sits on booth Right -> turns +Y (her Right) toward Customer.
            //    Customer sits on booth Left -> turns -Y (his Left) toward Hostess.
            float partnerYawSign = isHostess ? 1f : -1f;

            // Synchronized turn-taking clock per booth (~4.5s per speaking turn, 3 gesture variations)
            float boothClock = (t - _phaseOffset) + tableSeed * 2.37f;
            int turnBlock = Mathf.FloorToInt(boothClock / 4.5f);
            bool hostessTurnToSpeak = (turnBlock % 2) == 0;
            bool isMyTurnToSpeak = inConversation && (isHostess == hostessTurnToSpeak);
            int talkVariation = turnBlock % 3;

            // 3. Priority 1: Fever Cheer
            if (isFever)
            {
                activeState = CabaretAnimStateName.Fever_Cheer;
                float pump = s2 * 12f;
                ApplyTorsoAndHead(lerp, leanFwd: 4f, yawTotal: partnerYawSign * 22f, headPitch: -5f + s2 * 4f, headTilt: partnerYawSign * 4f);
                BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(40f,  16f, -22f + pump), lerp);
                BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(40f, -16f,  22f - pump), lerp);
                BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  44f, 0f), lerp);
                BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -44f, 0f), lerp);
                return;
            }

            // 4. Priority 2: Authentic Yakuza 0 2-Pass Hand Signals (Once + 1 Repeat = 3.4s; if you miss it, she stops!)
            if (isHostess && sigIdx >= 0)
            {
                if (sigIdx != _lastSignalIdx)
                {
                    _lastSignalIdx = sigIdx;
                    _signalElapsed = 0f;
                }
                _signalElapsed += dt;

                if (_signalElapsed < SignalTotalTwoPassDuration)
                {
                    // Brief 0.30s neutral beat between Pass 1 and Pass 2 so both plays read distinctly!
                    bool inPauseBetweenPasses = _signalElapsed >= SignalPlayDuration && _signalElapsed < (SignalPlayDuration + SignalPauseDuration);
                    if (!inPauseBetweenPasses)
                    {
                        float passTime = _signalElapsed < SignalPlayDuration
                            ? _signalElapsed
                            : (_signalElapsed - SignalPlayDuration - SignalPauseDuration);
                        float passPhase = (passTime / SignalPlayDuration) * Mathf.PI * 2f;
                        ApplyHostessHandSignal(sigIdx, Mathf.Sin(passPhase), Mathf.Sin(passPhase * 2f), lerp);
                        return;
                    }
                    else
                    {
                        // Neutral waiting beat between Pass 1 and Pass 2
                        ApplyTorsoAndHead(lerp, leanFwd: 3f, yawTotal: -8f, headPitch: 0f, headTilt: 2f);
                        BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(18f,  12f, -74f), lerp);
                        BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(18f, -12f,  74f), lerp);
                        BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  50f, 0f), lerp);
                        BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -50f, 0f), lerp);
                        return;
                    }
                }
                // After 2 passes, fall through cleanly into attentive waiting pose (no infinite loop!)
            }
            else if (isHostess)
            {
                _lastSignalIdx = -1;
            }

            // 4b. Hostess Sharp Recoil & Flinch Animation on Troublemaker / Rowdy Events!
            if (isHostess && isPartnerRowdy)
            {
                activeState = CabaretAnimStateName.Customer_Troublemaker_Agitated;
                // Sync flinch spikes with the troublemaker's table-slam impact beat!
                float beat = Mathf.Repeat(t * 1.15f, 1f);
                float flinch = (beat >= 0.48f && beat <= 0.78f)
                    ? Mathf.Sin(((beat - 0.48f) / 0.30f) * Mathf.PI)
                    : 0f;

                // Physically recoil backward & shrink slightly into the sofa cushion on each slam
                Vector3 recoilHip = _hipsRestPos + new Vector3(0.05f + flinch * 0.04f, -0.40f - flinch * 0.03f, -0.05f - flinch * 0.04f);
                _hips.localPosition = Vector3.Lerp(_hips.localPosition, recoilHip, lerp);

                // Lean sharply back, turn head away from rowdy guest, hunch shoulders, raise both forearms defensively!
                float awayYaw = -22f - flinch * 14f + Mathf.Sin(t * 2.4f) * 8f;
                ApplyTorsoAndHead(lerp, leanFwd: -12f - flinch * 8f, yawTotal: awayYaw, headPitch: 4f + flinch * 6f, headTilt: -8f - flinch * 6f);
                BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(34f + flinch * 16f,  26f, -48f + flinch * 12f), lerp);
                BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(38f + flinch * 18f, -28f,  44f - flinch * 12f), lerp);
                BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  84f + flinch * 16f, 0f), lerp);
                BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -88f - flinch * 16f, 0f), lerp);
                return;
            }

            // 5. Priority 3: Customer Troublemaker / Rowdy States (2 distinct variants readable from elevated camera!)
            if (!isHostess && isRowdy)
            {
                bool tableSlamVariant = (tableSeed % 2) == 1;
                if (tableSlamVariant)
                {
                    // Variant B: Rowdy ON the table! Half-stands leaning aggressively over the marble table, slamming fists down!
                    activeState = CabaretAnimStateName.Customer_Troublemaker_TableSlam;
                    float slamCycle = Mathf.Repeat(t * 1.15f, 1f);
                    // Sharp raise (0..0.45), fast slam down onto table (0.45..0.62), tense hold (0.62..1.0)
                    float slamRaise = slamCycle < 0.45f
                        ? Mathf.SmoothStep(0f, 1f, slamCycle / 0.45f)
                        : (slamCycle < 0.62f ? Mathf.SmoothStep(1f, 0f, (slamCycle - 0.45f) / 0.17f) : 0f);

                    // Rise half-up out of the sofa and lunge forward toward the table
                    Vector3 rowdyHip = _hipsRestPos + new Vector3(0f, -0.22f + slamRaise * 0.06f, 0.10f);
                    _hips.localPosition = Vector3.Lerp(_hips.localPosition, rowdyHip, lerp);
                    BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3( 46f, 0f, -10f), lerp);
                    BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3( 46f, 0f,  10f), lerp);
                    BlendBone(_lLowerLeg, _lLowerLegRest, new Vector3(-46f, 0f, 0f), lerp);
                    BlendBone(_rLowerLeg, _rLowerLegRest, new Vector3(-46f, 0f, 0f), lerp);

                    float headShake = Mathf.Sin(t * 7.5f) * 14f;
                    ApplyTorsoAndHead(lerp, leanFwd: 24f - slamRaise * 8f, yawTotal: partnerYawSign * 18f + headShake, headPitch: -6f + slamRaise * 6f, headTilt: s2 * 5f);

                    // Both arms raise up and slam down squarely onto the table!
                    float armLift = 26f + slamRaise * 44f;
                    float armSpread = 56f - slamRaise * 22f;
                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(armLift,  12f, -armSpread), lerp);
                    BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(armLift, -12f,  armSpread), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  54f + slamRaise * 24f, 0f), lerp);
                    BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -54f - slamRaise * 24f, 0f), lerp);
                }
                else
                {
                    // Variant A: Seated agitated demanding gestures turning between hostess & floor staff
                    activeState = CabaretAnimStateName.Customer_Troublemaker_Agitated;
                    float demandYaw = Mathf.Sin(t * 2.6f) * 28f - 10f;
                    ApplyTorsoAndHead(lerp, leanFwd: 10f + s2 * 3f, yawTotal: demandYaw, headPitch: -4f + s1 * 5f, headTilt: s2 * 6f);
                    BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(44f + s2 * 10f, -18f,  36f), lerp);
                    BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -64f - s2 * 16f, 0f), lerp);
                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(26f,  14f, -58f), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  52f + s1 * 10f, 0f), lerp);
                }
                return;
            }

            // 6. Priority 4: Customer Unhappy / Displeased (Turns AWAY from Hostess, leans back, head shake)
            if (!isHostess && inConversation && currentMood < 40f)
            {
                activeState = CabaretAnimStateName.Customer_Unhappy_TurnAway;
                float awayYaw = -partnerYawSign * 26f + Mathf.Sin(t * 2.8f) * 7f; // Averted gaze + displeased shake
                ApplyTorsoAndHead(lerp, leanFwd: -6f, yawTotal: awayYaw, headPitch: 5f, headTilt: -3f);
                // Irritated pulled-back / crossed-style posture
                BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(12f,  22f, -72f), lerp);
                BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(12f, -22f,  72f), lerp);
                BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  68f, 0f), lerp);
                BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -68f, 0f), lerp);
                return;
            }

            // 7. Priority 5: Customer Periodic Drinking Cycle (No-problem state during active service)
            if (!isHostess && inConversation && currentMood >= 40f)
            {
                if (_drinkTimer < 0f)
                {
                    _drinkCooldown -= dt;
                    if (_drinkCooldown <= 0f)
                    {
                        _drinkTimer = 0f;
                        _drinkVariant = Random.Range(0, 2);
                        _drinkCooldown = Random.Range(8.5f, 14.0f);
                    }
                }
                else
                {
                    _drinkTimer += dt;
                    float sipK;
                    if (_drinkTimer < 0.70f)      sipK = Mathf.SmoothStep(0f, 1f, _drinkTimer / 0.70f);
                    else if (_drinkTimer < 1.55f) sipK = 1f;
                    else if (_drinkTimer < 2.35f) sipK = Mathf.SmoothStep(1f, 0f, (_drinkTimer - 1.55f) / 0.80f);
                    else { sipK = 0f; _drinkTimer = -1f; }

                    if (sipK > 0.01f)
                    {
                        activeState = CabaretAnimStateName.Customer_Drink;
                        float drinkYaw = partnerYawSign * (_drinkVariant == 0 ? 28f : 14f);
                        ApplyTorsoAndHead(lerp, leanFwd: 3f, yawTotal: drinkYaw, headPitch: -sipK * 11f, headTilt: 0f);
                        // Raise right hand with glass cleanly toward mouth while left hand rests comfortably
                        BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(16f + sipK * 38f, -10f - sipK * 12f, 74f - sipK * 28f), lerp);
                        BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -48f - sipK * 46f, 0f), lerp);
                        BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(16f,  10f, -74f), lerp);
                        BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  46f, 0f), lerp);
                        return;
                    }
                }
            }

            // 8. Priority 6: Seated Conversation (CRITICAL RULE: Turn & orient clearly TOWARD EACH OTHER!)
            if (inConversation)
            {
                bool isHappy = !isHostess && currentMood >= 72f;
                // Total ~48-54 deg turn across spine + chest + neck + head so eye lines meet cleanly!
                float socialYaw = partnerYawSign * (isHappy ? 52f : 48f) + slow * 4f;

                if (isMyTurnToSpeak)
                {
                    activeState = CabaretAnimStateName.Conversation_Talk;
                    float talkPitch = s2 * 3.8f + (isHostess ? -1.5f : 0f);
                    float talkLean  = (isHostess ? 6.5f : 5.0f) + s1 * 2.0f;
                    ApplyTorsoAndHead(lerp, leanFwd: talkLean, yawTotal: socialYaw, headPitch: talkPitch, headTilt: partnerYawSign * (2.5f + s1 * 2.5f));

                    // 3 distinct light conversational hand gesture variations
                    float g1 = s1 * 11f;
                    float g2 = s2 * 7f;
                    if (talkVariation == 0)
                    {
                        BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(26f + g2 * 0.5f, -14f,  66f), lerp);
                        BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -64f - g1, 0f), lerp);
                        BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(18f,  12f, -74f), lerp);
                        BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  50f, 0f), lerp);
                    }
                    else if (talkVariation == 1)
                    {
                        BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(26f + g2 * 0.5f,  14f, -66f), lerp);
                        BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  64f + g1, 0f), lerp);
                        BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(18f, -12f,  74f), lerp);
                        BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -50f, 0f), lerp);
                    }
                    else
                    {
                        // Expressive two-hand open gesture
                        BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(24f,  14f, -68f), lerp);
                        BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(24f, -14f,  68f), lerp);
                        BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  58f + g1 * 0.8f, 0f), lerp);
                        BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -58f - g1 * 0.8f, 0f), lerp);
                    }
                }
                else
                {
                    // Attentive Listening (oriented toward partner with warm agreement nods!)
                    activeState = isHappy ? CabaretAnimStateName.Customer_Happy_Turn : CabaretAnimStateName.Conversation_Listen;
                    float nodCycle = Mathf.Max(0f, Mathf.Sin(t * 2.2f)) * (isHappy ? 7.5f : 5.0f);
                    float listenLean = (isHostess ? 5.5f : (isHappy ? 5.0f : 3.0f)) + slow * 1.2f;
                    ApplyTorsoAndHead(lerp, leanFwd: listenLean, yawTotal: socialYaw, headPitch: nodCycle, headTilt: partnerYawSign * (isHostess ? 4.5f : 2.0f));

                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(18f,  12f, -74f), lerp);
                    BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(18f, -12f,  74f), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  52f, 0f), lerp);
                    BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -52f, 0f), lerp);
                }
                return;
            }

            // 9. Ambient Seated Idle (Waiting alone — gentle breathing, posture shift, scanning room)
            activeState = CabaretAnimStateName.Idle_Seated;
            float scanYaw = Mathf.Sin(t * 0.65f) * 18f;
            ApplyTorsoAndHead(lerp, leanFwd: 1.5f + slow * 1.2f, yawTotal: scanYaw, headPitch: s1 * 1.5f, headTilt: slow * 1.8f);
            BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(16f,  10f, -74f), lerp);
            BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(16f, -10f,  74f), lerp);
            BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  48f, 0f), lerp);
            BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -48f, 0f), lerp);
        }

        /// <summary>
        /// Distributes yaw & lean smoothly across Spine (28%), Chest (24%), Neck (16%), and Head (32%)
        /// so conversational turns look natural and anatomical instead of stiff neck-only twisting.
        /// </summary>
        private void ApplyTorsoAndHead(float lerp, float leanFwd, float yawTotal, float headPitch, float headTilt)
        {
            BlendBone(_spine, _spineRest, new Vector3(leanFwd * 0.55f, yawTotal * 0.28f, 0f), lerp);
            BlendBone(_chest, _chestRest, new Vector3(leanFwd * 0.45f, yawTotal * 0.24f, 0f), lerp);
            BlendBone(_neck,  _neckRest,  new Vector3(headPitch * 0.30f, yawTotal * 0.16f, 0f), lerp);
            BlendBone(_head,  _headRest,  new Vector3(headPitch * 0.70f, yawTotal * 0.32f, headTilt), lerp);
        }

        /// <summary>
        /// All 6 Yakuza 0 Cabaret Club Czar Hostess Hand Signals — distinct, lively silhouettes matched to prompt cues!
        /// </summary>
        private void ApplyHostessHandSignal(int sigIdx, float s1, float s2, float lerp)
        {
            // Attentive slight glance toward manager while gesturing cleanly above the tabletop
            ApplyTorsoAndHead(lerp, leanFwd: 6f, yawTotal: -10f + s1 * 4f, headPitch: -3f + s1 * 2.5f, headTilt: 3.5f);

            switch (sigIdx)
            {
                case 0: // Guest Glass Refill: Holding an empty glass UP high with right hand, pulsing clearly
                    activeState = CabaretAnimStateName.Hostess_Signal_GuestGlass;
                    BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(56f + s2 * 6f, -14f,  28f), lerp);
                    BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -78f - s2 * 12f, 0f), lerp);
                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(18f,  12f, -74f), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  52f, 0f), lerp);
                    break;

                case 1: // Ladies' Glass: Pointing down-forward toward her own glass on the table with rhythmic tap
                    activeState = CabaretAnimStateName.Hostess_Signal_LadysGlass;
                    BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(32f + s2 * 8f, -18f,  54f), lerp);
                    BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -44f - s2 * 14f, 0f), lerp);
                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(22f,  18f, -68f), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  60f, 0f), lerp);
                    break;

                case 2: // Ice: Forming a clear C-shape / ice-bucket hold up at chest height
                    activeState = CabaretAnimStateName.Hostess_Signal_Ice;
                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(48f,  24f, -38f), lerp);
                    BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(48f, -24f,  38f), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  80f + s2 * 10f, 0f), lerp);
                    BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -80f - s2 * 10f, 0f), lerp);
                    break;

                case 3: // Ashtray: Rhythmic two-hand finger-tapping motion in front of chest
                    activeState = CabaretAnimStateName.Hostess_Signal_Ashtray;
                    float tap = Mathf.Abs(s2) * 16f;
                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(38f,  16f, -50f), lerp);
                    BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(38f, -16f,  50f), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  66f + tap, 0f), lerp);
                    BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -66f - tap, 0f), lerp);
                    break;

                case 4: // Menu: Opening both palms wide like a book (rhythmic open-close reveal!)
                    activeState = CabaretAnimStateName.Hostess_Signal_Menu;
                    float openK = (s1 * 0.5f + 0.5f);
                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(44f,   4f + openK * 14f, -44f - openK * 8f), lerp);
                    BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(44f,  -4f - openK * 14f,  44f + openK * 8f), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3(0f,  72f - openK * 24f, 0f), lerp);
                    BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(0f, -72f + openK * 24f, 0f), lerp);
                    break;

                default: // 5 = Towel (Oshibori): Unmistakable two-hand wringing / folding twist at chest height
                    activeState = CabaretAnimStateName.Hostess_Signal_Towel;
                    BlendBone(_lUpperArm, _lUpperArmRest, new Vector3(48f,  20f, -44f), lerp);
                    BlendBone(_rUpperArm, _rUpperArmRest, new Vector3(48f, -20f,  44f), lerp);
                    BlendBone(_lLowerArm, _lLowerArmRest, new Vector3( s2 * 22f,  76f, 0f), lerp);
                    BlendBone(_rLowerArm, _rLowerArmRest, new Vector3(-s2 * 22f, -76f, 0f), lerp);
                    break;
            }
        }
    }
}
