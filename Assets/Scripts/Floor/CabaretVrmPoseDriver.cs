using UnityEngine;

namespace CabaretClub.Floor
{
    public enum CabaretAnimStateName
    {
        Idle_Stand,
        Idle_Seated,
        Walk_Approach,
        Walk_Hostess,
        Conversation_Talk,
        Conversation_Listen,
        Customer_Drink,
        Hostess_Attend_Pour,
        Hostess_Attend_Toast,
        Customer_Happy_Turn,
        Customer_Unhappy_TurnAway,
        Customer_Troublemaker_Agitated,
        Customer_Troublemaker_TableSlam,
        Hostess_Recoil_Rowdy,
        Hostess_Signal_GuestGlass,
        Hostess_Signal_LadysGlass,
        Hostess_Signal_Ice,
        Hostess_Signal_Ashtray,
        Hostess_Signal_Menu,
        Hostess_Signal_Towel,
        Hostess_Signal_GeneralAssist,
        Hostess_Bow_StepBack,
        Hostess_Checkout_Polite,
        Hostess_Distressed_CoverFace,
        Hostess_Trouble_DefensiveStand,
        Customer_Trouble_ConfrontStand,
        Customer_Wait_Impatient,
        React_Positive,
        React_Negative,
        Customer_Wave_Attention,
        Fever_Cheer,
        Customer_Toast,
        Customer_Booth_Dance_Disco,
        Hostess_Fever_Dance_BlowKiss,
        Customer_HeartyLaugh,
        Conversation_WhisperFlirt,
        Conversation_AnimatedStory,
        Customer_CheckPhone,
        Customer_SwirlGlass,
        Customer_Drunk_Sway,
        Customer_LoosenTie_Relax,
        Hostess_LighterSpark,
        Customer_Sheepish_Apology,
        Walk_Stagger_EscortOut,
        Customer_Booth_Dance_Hype,
        Hostess_Champagne_Pop,
        Bartender_ShakeCocktail,
        Bartender_PolishGlass,
        FrontDesk_ClipboardGreet,
        VIP_CriticalAppraisal,
        Customer_SmokeCigar
    }

    public enum StaffAnimRole
    {
        None,
        Bartender,
        FrontDesk,
        VIPCritic
    }

    public enum HeldPropType
    {
        None,
        WhiskyGlass,
        ChampagneBottle,
        ChampagneFlute,
        CubanCigar
    }

    /// <summary>
    /// Studio-grade pure-Unity procedural Humanoid animation & facial expression driver for all VRoid (.glb/.vrm) characters.
    /// Automatically retargets to every future hostess and customer built from the uniform VRoid bases.
    ///
    /// Features:
    /// - Zero-GC cached Animator parameter hashes.
    /// - Full upper-body chain including Clavicles (Shoulders), Wrists (Hands), and Finger-Pose Presets.
    /// - Live VRM Face blendshape controller (natural auto-blink, Joy/Fun/Angry/Sorrow/Surprised, talking lip-flap).
    /// - Conversational Social Facing (~48-54 deg partner-facing across Spine/Chest/Neck/Head).
    /// - 6 unmistakable Classic Cabaret Hand Signals (2-pass playback triggered on booth arrival).
    /// - Live one-shot reactions (ReactPos, ReactNeg, Wave) & gender-distinct walk cycles.
    /// </summary>
    public class CabaretVrmPoseDriver : MonoBehaviour
    {
        private enum FingerPose
        {
            Relaxed,
            Fist,
            OpenFlat,
            CupGrip,
            PinchC,
            FluteDelicate,
            TwoFingerTap
        }

        [Header("Role & Booth Context")]
        public bool isHostess = false;
        public bool isStandingShowcase = false;
        public StaffAnimRole staffRole = StaffAnimRole.None;
        public bool isStaggerExit = false;
        public float seatedHipDrop = 0f; // <= 0 uses role default (-0.38 hostess / -0.48 customer)
        public float vrmFacingOffsetYaw = 180f;

        [Header("Live Booth State (Driven by Booth3DVisuals)")]
        [Range(0f, 100f)] public float currentMood = 65f;
        public bool hasPartnerAtTable = false;
        public bool isPartnerRowdy = false;
        public bool isGeneralAssist = false;
        public bool isBowingStepBack = false;
        public bool isReadyToCheckout = false;
        public bool isWaitingImpatient = false;
        public bool useDirectHandSignalIdx = false;
        public int activeHandSignalIdx = -1;
        public float overrideWalkSpeed = -1f; // >= 0 overrides Animator Speed (for hostess walk-in/walk-out)
        public int tableSeed = 0;
        public bool prefersCubanCigar = false;

        [Header("Debug / Active State")]
        public CabaretAnimStateName activeState = CabaretAnimStateName.Idle_Seated;
        public HeldPropType activeHeldProp = HeldPropType.None;

        [Header("Synchronized Hand Props")]
        public GameObject handWhiskyTemplate;
        public GameObject handBottleTemplate;
        public GameObject handFluteTemplate;
        public GameObject wristWatchTemplate;

        private Animator _anim;
        private ClubNPCMover _mover;
        private bool _initialized;
        private bool _hasSnappedInitialPose;

        // Cached Animator parameter hashes (Zero-GC in LateUpdate)
        private static readonly int HashSpeed         = Animator.StringToHash("Speed");
        private static readonly int HashIsSitting     = Animator.StringToHash("IsSitting");
        private static readonly int HashIsTalking     = Animator.StringToHash("IsTalking");
        private static readonly int HashIsFever       = Animator.StringToHash("IsFever");
        private static readonly int HashIsRowdy       = Animator.StringToHash("IsRowdy");
        private static readonly int HashHandSignalIdx = Animator.StringToHash("HandSignalIdx");

        private bool _hasSpeed, _hasIsSitting, _hasIsTalking, _hasIsFever, _hasIsRowdy, _hasHandSignalIdx;

        // Core skeleton bones
        private Transform _hips, _spine, _chest, _neck, _head;
        private Transform _lShoulder, _rShoulder;
        private Transform _lUpperArm, _lLowerArm, _lHand;
        private Transform _rUpperArm, _rLowerArm, _rHand;
        private Transform _lUpperLeg, _lLowerLeg, _lFoot;
        private Transform _rUpperLeg, _rLowerLeg, _rFoot;

        // Finger bones (Proximal + Intermediate per hand: Thumb, Index, Middle, Ring, Little)
        private readonly Transform[] _lFingers = new Transform[10];
        private readonly Transform[] _rFingers = new Transform[10];
        private readonly Quaternion[] _lFingersRest = new Quaternion[10];
        private readonly Quaternion[] _rFingersRest = new Quaternion[10];

        // Rest transforms
        private Vector3 _hipsRestPos;
        private Quaternion _hipsRestRot, _spineRest, _chestRest, _neckRest, _headRest;
        private Quaternion _lShoulderRest, _rShoulderRest;
        private Quaternion _lUpperArmRest, _lLowerArmRest, _lHandRest;
        private Quaternion _rUpperArmRest, _rLowerArmRest, _rHandRest;
        private Quaternion _lUpperLegRest, _lLowerLegRest, _lFootRest;
        private Quaternion _rUpperLegRest, _rLowerLegRest, _rFootRest;

        // VRM Facial Blendshape Controller
        private SkinnedMeshRenderer _faceSmr;
        private int _bsBlink = -1, _bsJoy = -1, _bsFun = -1, _bsAngry = -1, _bsSorrow = -1, _bsSurprised = -1;
        private int _bsMouthA = -1, _bsMouthI = -1, _bsMouthO = -1;
        private float _wBlink, _wJoy, _wFun, _wAngry, _wSorrow, _wSurprised, _wMouthA, _wMouthI, _wMouthO;
        private float _blinkTimer = 2.5f;
        private float _blinkPhase = -1f;

        // Timing & procedural state
        private float _phaseOffset;
        private float _walkCyclePhase = 0f; // Integrated by speed*dt so feet NEVER slide when slowing down!
        private CabaretAnimStateName _prevFoleyState = CabaretAnimStateName.Idle_Stand;
        private float _currentSlamCycle = 0f;
        private float _prevSlamCycle = 0f;
        private float _autoSeatedHipDrop = 0.36f; // Exact anatomical thigh-length drop computed from skeleton!
        private float _seatedThighPitch = 90f;
        private float _seatedKneeBend = -66f;
        private float _drinkCooldown = 7f;
        private float _drinkTimer = -1f;
        private int _drinkVariant = 0;
        private float _pourTiltWeight = 0f;
        private GameObject _handGlassProp;
        private GameObject _handBottleProp;
        private GameObject _handFluteProp;
        private GameObject _handCigarProp;
        private ParticleSystem _cigarSmokePs;
        private GameObject _wristWatchProp;

        // One-shot reaction overlay (ReactPos / ReactNeg / Wave)
        private string _activeReaction;
        private float _reactionTimer = 0f;
        private float _reactionDuration = 1.2f;

        // Classic Cabaret authentic 2-pass Hand Signal state (once + 1 repeat = 3.4s, triggered on booth zoom arrival!)
        private bool _signalTwoPassActive = false;
        private bool _signalTwoPassCompleted = false;
        private float _signalElapsed = 0f;
        private const float SignalPlayDuration = 1.55f;
        private const float SignalPauseDuration = 0.30f;
        private const float SignalTotalTwoPassDuration = SignalPlayDuration * 2f + SignalPauseDuration; // 3.40s

        /// <summary>Starts the 2-pass (once + 1 repeat) hand signal playback when the manager arrives at the booth.</summary>
        public void TriggerHandSignalTwoPass()
        {
            _signalTwoPassActive = true;
            _signalTwoPassCompleted = false;
            _signalElapsed = 0f;
        }

        /// <summary>Stops any active 2-pass hand signal cleanly.</summary>
        public void StopHandSignalTwoPass()
        {
            _signalTwoPassActive = false;
            _signalTwoPassCompleted = false;
            _signalElapsed = 0f;
        }

        /// <summary>Triggers a live one-shot reaction ("ReactPos", "ReactNeg", "Wave") cleanly without Animator loss.</summary>
        public void TriggerOneShotReaction(string reactionName)
        {
            if (string.IsNullOrEmpty(reactionName)) return;
            _activeReaction = reactionName;
            _reactionTimer = 0f;
            _reactionDuration = reactionName == "Wave" ? 1.8f : 1.25f;
        }

        /// <summary>Forces next LateUpdate to snap straight into target pose with no slerp blend (for instant seat appear).</summary>
        public void SnapPoseNextFrame() => _hasSnappedInitialPose = false;

        /// <summary>Registers booth-matched prop templates cloned from the actual tabletop glassware and champagne set.</summary>
        public void SetCustomHandPropTemplates(GameObject whiskyTemplate, GameObject bottleTemplate, GameObject fluteTemplate, GameObject watchTemplate)
        {
            if (whiskyTemplate != null && handWhiskyTemplate != whiskyTemplate)
            {
                handWhiskyTemplate = whiskyTemplate;
                if (_handGlassProp != null) { Destroy(_handGlassProp); _handGlassProp = null; }
            }
            if (bottleTemplate != null && handBottleTemplate != bottleTemplate)
            {
                handBottleTemplate = bottleTemplate;
                if (_handBottleProp != null) { Destroy(_handBottleProp); _handBottleProp = null; }
            }
            if (fluteTemplate != null && handFluteTemplate != fluteTemplate)
            {
                handFluteTemplate = fluteTemplate;
                if (_handFluteProp != null) { Destroy(_handFluteProp); _handFluteProp = null; }
            }
            if (watchTemplate != null && wristWatchTemplate != watchTemplate)
            {
                wristWatchTemplate = watchTemplate;
                if (_wristWatchProp != null) { Destroy(_wristWatchProp); _wristWatchProp = null; }
            }
        }

        private int _postureArchetype = 0;

        private void Start()
        {
            _phaseOffset = Random.Range(0f, 6.283f);
            _drinkCooldown = Random.Range(6.5f, 12.0f);
            _blinkTimer = Random.Range(1.8f, 4.5f);
            _postureArchetype = Random.Range(0, 3);
            CacheBones();
        }

        private void OnEnable()
        {
            _hasSnappedInitialPose = false;
            _drinkTimer = -1f;
            _drinkCooldown = Random.Range(6.0f, 11.5f);
            _signalTwoPassActive = false;
            _signalTwoPassCompleted = false;
            _signalElapsed = 0f;
            activeHandSignalIdx = -1;
            _activeReaction = null;
            _reactionTimer = 0f;
            _pourTiltWeight = 0f;
            _postureArchetype = Random.Range(0, 3);
            activeHeldProp = HeldPropType.None;
            isBowingStepBack = false;
            overrideWalkSpeed = -1f;
            if (_handGlassProp != null) _handGlassProp.SetActive(false);
            if (_handBottleProp != null) _handBottleProp.SetActive(false);
            if (_handFluteProp != null) _handFluteProp.SetActive(false);
            if (_handCigarProp != null) _handCigarProp.SetActive(false);
            if (_initialized) ComputeAutoSeatedHipDrop();
        }

        private void CacheBones()
        {
            if (_initialized) return;
            _anim = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
            _mover = GetComponent<ClubNPCMover>();
            if (_anim != null)
            {
                _anim.applyRootMotion = false;
                _anim.avatar = null;
            }
            CacheAnimatorParameters();

            _hips      = FindBone(HumanBodyBones.Hips, "J_Bip_C_Hips", "Hips");
            _spine     = FindBone(HumanBodyBones.Spine, "J_Bip_C_Spine", "Spine");
            _chest     = FindBone(HumanBodyBones.Chest, "J_Bip_C_Chest", "J_Bip_C_UpperChest", "Chest");
            _neck      = FindBone(HumanBodyBones.Neck, "J_Bip_C_Neck", "Neck");
            _head      = FindBone(HumanBodyBones.Head, "J_Bip_C_Head", "Head");

            _lShoulder = FindBone(HumanBodyBones.LeftShoulder,  "J_Bip_L_Shoulder", "LeftShoulder");
            _rShoulder = FindBone(HumanBodyBones.RightShoulder, "J_Bip_R_Shoulder", "RightShoulder");

            _lUpperArm = FindBone(HumanBodyBones.LeftUpperArm,  "J_Bip_L_UpperArm", "LeftUpperArm");
            _lLowerArm = FindBone(HumanBodyBones.LeftLowerArm,  "J_Bip_L_LowerArm", "LeftLowerArm");
            _lHand     = FindBone(HumanBodyBones.LeftHand,      "J_Bip_L_Hand",     "LeftHand");
            _rUpperArm = FindBone(HumanBodyBones.RightUpperArm, "J_Bip_R_UpperArm", "RightUpperArm");
            _rLowerArm = FindBone(HumanBodyBones.RightLowerArm, "J_Bip_R_LowerArm", "RightLowerArm");
            _rHand     = FindBone(HumanBodyBones.RightHand,     "J_Bip_R_Hand",     "RightHand");

            _lUpperLeg = FindBone(HumanBodyBones.LeftUpperLeg,  "J_Bip_L_UpperLeg", "LeftUpperLeg");
            _lLowerLeg = FindBone(HumanBodyBones.LeftLowerLeg,  "J_Bip_L_LowerLeg", "LeftLowerLeg");
            _lFoot     = FindBone(HumanBodyBones.LeftFoot,      "J_Bip_L_Foot",     "LeftFoot");
            _rUpperLeg = FindBone(HumanBodyBones.RightUpperLeg, "J_Bip_R_UpperLeg", "RightUpperLeg");
            _rLowerLeg = FindBone(HumanBodyBones.RightLowerLeg, "J_Bip_R_LowerLeg", "RightLowerLeg");
            _rFoot     = FindBone(HumanBodyBones.RightFoot,     "J_Bip_R_Foot",     "RightFoot");

            CacheFingerBones();
            CacheFaceBlendShapes();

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
            if (_lShoulder != null) _lShoulderRest = _lShoulder.localRotation;
            if (_rShoulder != null) _rShoulderRest = _rShoulder.localRotation;
            if (_lUpperArm != null) _lUpperArmRest = Quaternion.Angle(_lUpperArm.localRotation, Quaternion.identity) > 25f ? Quaternion.identity : _lUpperArm.localRotation;
            if (_lLowerArm != null) _lLowerArmRest = Quaternion.Angle(_lLowerArm.localRotation, Quaternion.identity) > 25f ? Quaternion.identity : _lLowerArm.localRotation;
            if (_lHand != null)     _lHandRest     = _lHand.localRotation;
            if (_rUpperArm != null) _rUpperArmRest = Quaternion.Angle(_rUpperArm.localRotation, Quaternion.identity) > 25f ? Quaternion.identity : _rUpperArm.localRotation;
            if (_rLowerArm != null) _rLowerArmRest = Quaternion.Angle(_rLowerArm.localRotation, Quaternion.identity) > 25f ? Quaternion.identity : _rLowerArm.localRotation;
            if (_rHand != null)     _rHandRest     = _rHand.localRotation;
            if (_lUpperLeg != null) _lUpperLegRest = _lUpperLeg.localRotation;
            if (_lLowerLeg != null) _lLowerLegRest = _lLowerLeg.localRotation;
            if (_lFoot != null)     _lFootRest     = _lFoot.localRotation;
            if (_rUpperLeg != null) _rUpperLegRest = _rUpperLeg.localRotation;
            if (_rLowerLeg != null) _rLowerLegRest = _rLowerLeg.localRotation;
            if (_rFoot != null)     _rFootRest     = _rFoot.localRotation;

            ComputeAutoSeatedHipDrop();

            _initialized = true;
        }

        private void ComputeAutoSeatedHipDrop()
        {
            const float targetSofaCushionY = 0.50f;
            const float targetPlinthFloorY = 0.11f;
            float rootScaleY = Mathf.Abs(transform.lossyScale.y);

            if (_hips != null)
            {
                float parentScaleY = _hips.parent != null ? Mathf.Abs(_hips.parent.lossyScale.y) : rootScaleY;
                float standingHipsHeightM = (_hips.parent != null ? _hips.parent.TransformPoint(_hipsRestPos).y : _hips.position.y) - transform.position.y;
                if (standingHipsHeightM > 0.50f && parentScaleY > 0.25f)
                {
                    _autoSeatedHipDrop = Mathf.Clamp((standingHipsHeightM - targetSofaCushionY) / parentScaleY, 0.28f, 0.72f);
                }
                else if (_lLowerLeg != null && Mathf.Abs(_lLowerLeg.localPosition.y) > 0.15f)
                {
                    _autoSeatedHipDrop = Mathf.Abs(_lLowerLeg.localPosition.y) * 1.18f;
                }
                else
                {
                    _autoSeatedHipDrop = isHostess ? 0.46f : 0.56f;
                }
            }

            // Solve knee bend per character so shoe soles land cleanly on the 0.09-0.115m booth plinth carpet
            float shinLenM = (_lFoot != null && _lLowerLeg != null)
                ? Vector3.Distance(_lLowerLeg.position, _lFoot.position)
                : (_lLowerLeg != null ? Mathf.Abs(_lLowerLeg.localPosition.y) * Mathf.Max(0.5f, rootScaleY) : 0.38f);
            float ankleToSoleM = 0.065f * Mathf.Clamp(rootScaleY, 0.8f, 1.2f);
            float shinPlusFootM = Mathf.Max(0.28f, shinLenM + ankleToSoleM);
            float availableDropM = targetSofaCushionY - targetPlinthFloorY;
            float cosAlpha = Mathf.Clamp(availableDropM / shinPlusFootM, 0.68f, 0.98f);
            float shinFromVertDeg = Mathf.Acos(cosAlpha) * Mathf.Rad2Deg;
            _seatedThighPitch = 90f;
            _seatedKneeBend = -(90f - shinFromVertDeg);
        }

        private void CacheAnimatorParameters()
        {
            _hasSpeed = _hasIsSitting = _hasIsTalking = _hasIsFever = _hasIsRowdy = _hasHandSignalIdx = false;
            if (_anim == null || _anim.runtimeAnimatorController == null) return;
            var parms = _anim.parameters;
            for (int i = 0; i < parms.Length; i++)
            {
                var p = parms[i];
                if (p.nameHash == HashSpeed && p.type == AnimatorControllerParameterType.Float) _hasSpeed = true;
                else if (p.nameHash == HashIsSitting && p.type == AnimatorControllerParameterType.Bool) _hasIsSitting = true;
                else if (p.nameHash == HashIsTalking && p.type == AnimatorControllerParameterType.Bool) _hasIsTalking = true;
                else if (p.nameHash == HashIsFever && p.type == AnimatorControllerParameterType.Bool) _hasIsFever = true;
                else if (p.nameHash == HashIsRowdy && p.type == AnimatorControllerParameterType.Bool) _hasIsRowdy = true;
                else if (p.nameHash == HashHandSignalIdx && p.type == AnimatorControllerParameterType.Int) _hasHandSignalIdx = true;
            }
        }

        private void CacheFingerBones()
        {
            string[] lNames = {
                "J_Bip_L_Thumb1", "J_Bip_L_Thumb2",
                "J_Bip_L_Index1", "J_Bip_L_Index2",
                "J_Bip_L_Middle1", "J_Bip_L_Middle2",
                "J_Bip_L_Ring1", "J_Bip_L_Ring2",
                "J_Bip_L_Little1", "J_Bip_L_Little2"
            };
            string[] rNames = {
                "J_Bip_R_Thumb1", "J_Bip_R_Thumb2",
                "J_Bip_R_Index1", "J_Bip_R_Index2",
                "J_Bip_R_Middle1", "J_Bip_R_Middle2",
                "J_Bip_R_Ring1", "J_Bip_R_Ring2",
                "J_Bip_R_Little1", "J_Bip_R_Little2"
            };
            HumanBodyBones[] lHbb = {
                HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftThumbIntermediate,
                HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate,
                HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate,
                HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate,
                HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate
            };
            HumanBodyBones[] rHbb = {
                HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbIntermediate,
                HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate,
                HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate,
                HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate,
                HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate
            };

            for (int i = 0; i < 10; i++)
            {
                _lFingers[i] = FindBone(lHbb[i], lNames[i]);
                if (_lFingers[i] != null) _lFingersRest[i] = _lFingers[i].localRotation;
                _rFingers[i] = FindBone(rHbb[i], rNames[i]);
                if (_rFingers[i] != null) _rFingersRest[i] = _rFingers[i].localRotation;
            }
        }

        private void CacheFaceBlendShapes()
        {
            _faceSmr = null;
            var smrs = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < smrs.Length; i++)
            {
                var smr = smrs[i];
                if (smr != null && smr.sharedMesh != null && smr.sharedMesh.blendShapeCount > 0)
                {
                    if (smr.name.ToLower().Contains("face") || _faceSmr == null)
                        _faceSmr = smr;
                }
            }
            if (_faceSmr == null) return;

            var mesh = _faceSmr.sharedMesh;
            int count = mesh.blendShapeCount;
            for (int i = 0; i < count; i++)
            {
                string n = mesh.GetBlendShapeName(i).ToLower();
                // VRoid glTFast names morph targets like "Face.M_F00_000_00_Fcl_ALL_Joy" -> match via EndsWith!
                if (_bsBlink < 0 && (n.EndsWith("fcl_eye_close") || n == "blink" || n.EndsWith(".blink"))) _bsBlink = i;
                else if (_bsJoy < 0 && (n.EndsWith("fcl_all_joy") || n == "joy" || n.EndsWith("fcl_eye_joy"))) _bsJoy = i;
                else if (_bsFun < 0 && (n.EndsWith("fcl_all_fun") || n == "fun" || n.EndsWith("fcl_mth_fun"))) _bsFun = i;
                else if (_bsAngry < 0 && (n.EndsWith("fcl_all_angry") || n == "angry")) _bsAngry = i;
                else if (_bsSorrow < 0 && (n.EndsWith("fcl_all_sorrow") || n == "sorrow")) _bsSorrow = i;
                else if (_bsSurprised < 0 && (n.EndsWith("fcl_all_surprised") || n == "surprised" || n.EndsWith("fcl_eye_surprised"))) _bsSurprised = i;
                else if (_bsMouthA < 0 && (n.EndsWith("fcl_mth_a") || n == "a")) _bsMouthA = i;
                else if (_bsMouthI < 0 && (n.EndsWith("fcl_mth_i") || n == "i")) _bsMouthI = i;
                else if (_bsMouthO < 0 && (n.EndsWith("fcl_mth_o") || n == "o")) _bsMouthO = i;
            }
        }

        private Transform FindBone(HumanBodyBones hbb, params string[] fallbackNames)
        {
            if (_anim != null && _anim.isHuman)
            {
                var t = _anim.GetBoneTransform(hbb);
                if (t != null) return t;
            }
            // Prefer joints actually bound to a SkinnedMeshRenderer so dual-armature GLBs never bind to an unskinned duplicate
            var smrs = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int s = 0; s < smrs.Length; s++)
            {
                var bones = smrs[s] != null ? smrs[s].bones : null;
                if (bones == null) continue;
                for (int b = 0; b < bones.Length; b++)
                {
                    var tr = bones[b];
                    if (tr == null) continue;
                    for (int j = 0; j < fallbackNames.Length; j++)
                        if (tr.name == fallbackNames[j]) return tr;
                }
            }
            var all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                var tr = all[i];
                for (int j = 0; j < fallbackNames.Length; j++)
                    if (tr.name == fallbackNames[j]) return tr;
            }
            return null;
        }

        private float GetSpeed()        => _hasSpeed         ? _anim.GetFloat(HashSpeed)          : 0f;
        private bool GetIsSitting()     => _hasIsSitting     ? _anim.GetBool(HashIsSitting)       : true;
        private bool GetIsTalking()     => _hasIsTalking     ? _anim.GetBool(HashIsTalking)       : (isHostess && hasPartnerAtTable);
        private bool GetIsFever()       => _hasIsFever       ? _anim.GetBool(HashIsFever)         : false;
        private bool GetIsRowdy()       => _hasIsRowdy       ? _anim.GetBool(HashIsRowdy)         : false;
        private int GetHandSignalIdx()  => _hasHandSignalIdx ? _anim.GetInteger(HashHandSignalIdx) : -1;

        private void LateUpdate()
        {
            if (!_initialized) CacheBones();
            if (_hips == null) return;

            int sigIdx = isHostess ? (useDirectHandSignalIdx ? activeHandSignalIdx : GetHandSignalIdx()) : -1;
            bool animateWhileTimePaused = (Time.timeScale < 0.01f) && !CabaretClub.UI.PauseMenuUI.IsPaused;
            float clock = animateWhileTimePaused ? Time.unscaledTime : Time.time;
            float rawDt = animateWhileTimePaused ? Time.unscaledDeltaTime : Time.deltaTime;

            float t = clock + _phaseOffset;
            float dt = Mathf.Min(rawDt, 0.05f);
            float lerp = _hasSnappedInitialPose ? (1f - Mathf.Exp(-9.5f * dt)) : 1f;
            float fastLerp = _hasSnappedInitialPose ? (1f - Mathf.Exp(-14f * dt)) : 1f;
            _hasSnappedInitialPose = true;

            float speed    = (_mover != null && _mover.IsSeated) ? 0f : (overrideWalkSpeed >= 0f ? overrideWalkSpeed : GetSpeed());
            bool isSitting = !isStandingShowcase && !isBowingStepBack && (isHostess || (_mover != null && _mover.IsSeated) || GetIsSitting());
            bool isTalking = GetIsTalking();
            bool isFever   = GetIsFever();
            bool isRowdy   = GetIsRowdy();

            activeHeldProp = HeldPropType.None;
            _pourTiltWeight = 0f;

            if (!string.IsNullOrEmpty(_activeReaction))
            {
                _reactionTimer += dt;
                if (_reactionTimer >= _reactionDuration)
                    _activeReaction = null;
            }

            if (isStandingShowcase)
            {
                activeState = CabaretAnimStateName.Idle_Stand;
                ApplyStandingShowcase(t, lerp);
            }
            else if (isBowingStepBack)
            {
                activeState = CabaretAnimStateName.Hostess_Bow_StepBack;
                ApplyHospitalityBow(t, fastLerp);
            }
            else if (staffRole == StaffAnimRole.Bartender || staffRole == StaffAnimRole.FrontDesk)
            {
                ApplyStaffAmbient(t, lerp, fastLerp);
            }
            else if (speed > 0.1f)
            {
                activeState = isStaggerExit
                    ? CabaretAnimStateName.Walk_Stagger_EscortOut
                    : (isHostess ? CabaretAnimStateName.Walk_Hostess : CabaretAnimStateName.Walk_Approach);
                ApplyWalking(dt, speed, lerp);
            }
            else if (isSitting)
            {
                ApplySeatedWithSocialFacing(t, dt, lerp, fastLerp, isTalking || hasPartnerAtTable, isFever, isRowdy, sigIdx);
            }
            else
            {
                activeState = CabaretAnimStateName.Idle_Stand;
                ApplyStandingShowcase(t, lerp);
            }

            SyncHeldProps();
            UpdateFacialExpressions(t, dt);
            SyncFoleyEvents();
        }

        private void SyncFoleyEvents()
        {
            var audio = CabaretClub.Audio.ClubAudioEvents.Instance;
            if (audio != null)
            {
                if (activeState != _prevFoleyState)
                {
                    if (activeState == CabaretAnimStateName.Hostess_LighterSpark || activeState == CabaretAnimStateName.Customer_SmokeCigar)
                        audio.PlayLighterSparkFlick();
                }

                if (activeState == CabaretAnimStateName.Customer_Troublemaker_TableSlam)
                {
                    if (_prevSlamCycle < 0.55f && _currentSlamCycle >= 0.55f)
                        audio.PlayTableSlamHeavy();
                }
            }
            _prevFoleyState = activeState;
            _prevSlamCycle = _currentSlamCycle;
        }

        private void BlendBone(Transform bone, Quaternion rest, Vector3 localEulerDelta, float lerp)
        {
            if (bone == null) return;
            Quaternion target = rest * Quaternion.Euler(localEulerDelta);
            bone.localRotation = Quaternion.Slerp(bone.localRotation, target, lerp);
        }

        /// <summary>Applies upper arm + automatic clavicle coupling so lifted arms never pinch stiffly.</summary>
        private void ApplyArm(bool isLeft, Vector3 upperEuler, Vector3 lowerEuler, Vector3 handEuler, FingerPose fingerPose, float lerp)
        {
            Transform shoulder = isLeft ? _lShoulder : _rShoulder;
            Quaternion shRest  = isLeft ? _lShoulderRest : _rShoulderRest;
            Transform upper    = isLeft ? _lUpperArm : _rUpperArm;
            Quaternion uRest   = isLeft ? _lUpperArmRest : _rUpperArmRest;
            Transform lower    = isLeft ? _lLowerArm : _rLowerArm;
            Quaternion lRest   = isLeft ? _lLowerArmRest : _rLowerArmRest;
            Transform hand     = isLeft ? _lHand : _rHand;
            Quaternion hRest   = isLeft ? _lHandRest : _rHandRest;

            // Clavicle lifts & rolls forward subtly whenever upper arm raises; wrist trails for 2026 overlap
            float liftAmt = Mathf.Clamp((upperEuler.x - 20f) * 0.18f, -3f, 10f);
            float zRoll = isLeft ? liftAmt : -liftAmt;
            BlendBone(shoulder, shRest, new Vector3(0f, isLeft ? liftAmt * 0.4f : -liftAmt * 0.4f, zRoll), lerp * 0.90f);
            BlendBone(upper, uRest, upperEuler, lerp);
            BlendBone(lower, lRest, lowerEuler, lerp * 0.88f);
            BlendBone(hand,  hRest, handEuler,  lerp * 0.74f);
            ApplyFingerPose(isLeft, fingerPose, lerp * 0.85f);
        }

        private void ApplyFingerPose(bool isLeft, FingerPose pose, float lerp)
        {
            Transform[] bones = isLeft ? _lFingers : _rFingers;
            Quaternion[] rests = isLeft ? _lFingersRest : _rFingersRest;
            // In Unity glTFast VRM space: Left fingers extend along +X, palm faces -Y -> -Z curls inward toward palm!
            // Right fingers extend along -X, palm faces -Y -> +Z curls inward toward palm!
            float sign = isLeft ? -1f : 1f;

            // Per-finger curl angles (Proximal, Intermediate) for Thumb, Index, Middle, Ring, Little
            float t1 = 10f, t2 = 12f, i1 = 18f, i2 = 18f, m1 = 22f, m2 = 22f, r1 = 26f, r2 = 26f, p1 = 30f, p2 = 28f;
            switch (pose)
            {
                case FingerPose.OpenFlat:
                    t1 = 4f; t2 = 4f; i1 = 3f; i2 = 3f; m1 = 3f; m2 = 3f; r1 = 4f; r2 = 4f; p1 = 5f; p2 = 5f;
                    break;
                case FingerPose.Fist:
                    t1 = 28f; t2 = 34f; i1 = 68f; i2 = 72f; m1 = 72f; m2 = 76f; r1 = 74f; r2 = 76f; p1 = 74f; p2 = 76f;
                    break;
                case FingerPose.CupGrip:
                    t1 = 22f; t2 = 24f; i1 = 42f; i2 = 40f; m1 = 46f; m2 = 44f; r1 = 48f; r2 = 46f; p1 = 50f; p2 = 48f;
                    break;
                case FingerPose.PinchC:
                    // Thumb & Index form a clear open "C" shape; other 3 fingers curled cleanly out of the way
                    t1 = 26f; t2 = 32f; i1 = 34f; i2 = 46f; m1 = 66f; m2 = 70f; r1 = 70f; r2 = 72f; p1 = 72f; p2 = 74f;
                    break;
                case FingerPose.FluteDelicate:
                    // Delicate stem hold: thumb & index gently pinched, pinky poised outward
                    t1 = 24f; t2 = 26f; i1 = 38f; i2 = 42f; m1 = 30f; m2 = 28f; r1 = 22f; r2 = 20f; p1 = 4f; p2 = 4f;
                    break;
                case FingerPose.TwoFingerTap:
                    // Index & Middle extended straight for ashtray tap; Ring & Little curled
                    t1 = 28f; t2 = 30f; i1 = 4f; i2 = 4f; m1 = 4f; m2 = 4f; r1 = 68f; r2 = 72f; p1 = 70f; p2 = 74f;
                    break;
            }

            // Thumb curls primarily around Y/Z; four fingers curl around Z
            BlendBone(bones[0], rests[0], new Vector3(0f, -sign * t1 * 0.7f, sign * t1 * 0.5f), lerp);
            BlendBone(bones[1], rests[1], new Vector3(0f, -sign * t2 * 0.6f, sign * t2 * 0.5f), lerp);
            BlendBone(bones[2], rests[2], new Vector3(0f, 0f, sign * i1), lerp);
            BlendBone(bones[3], rests[3], new Vector3(0f, 0f, sign * i2), lerp);
            BlendBone(bones[4], rests[4], new Vector3(0f, 0f, sign * m1), lerp);
            BlendBone(bones[5], rests[5], new Vector3(0f, 0f, sign * m2), lerp);
            BlendBone(bones[6], rests[6], new Vector3(0f, 0f, sign * r1), lerp);
            BlendBone(bones[7], rests[7], new Vector3(0f, 0f, sign * r2), lerp);
            BlendBone(bones[8], rests[8], new Vector3(0f, 0f, sign * p1), lerp);
            BlendBone(bones[9], rests[9], new Vector3(0f, 0f, sign * p2), lerp);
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

            ApplyArm(true,  new Vector3(6f,  4f, -74f), new Vector3(0f,  16f, 0f), new Vector3(0f, 0f,  6f), FingerPose.Relaxed, lerp);
            ApplyArm(false, new Vector3(6f, -4f,  74f), new Vector3(0f, -16f, 0f), new Vector3(0f, 0f, -6f), FingerPose.Relaxed, lerp);

            BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3(0f, 0f, -2f), lerp);
            BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3(0f, 0f,  2f), lerp);
            BlendBone(_lLowerLeg, _lLowerLegRest, Vector3.zero, lerp);
            BlendBone(_rLowerLeg, _rLowerLegRest, Vector3.zero, lerp);
            BlendBone(_lFoot,     _lFootRest,     Vector3.zero, lerp);
            BlendBone(_rFoot,     _rFootRest,     Vector3.zero, lerp);
        }

        private void ApplyWalking(float dt, float speed, float lerp)
        {
            float amp = Mathf.Clamp01(speed);
            float cadence = isHostess ? 6.2f : 5.6f;
            // Integrate walk phase by actual speed so footsteps NEVER slide/moonwalk when slowing down to sit!
            _walkCyclePhase += dt * cadence * Mathf.Lerp(0.45f, 1.0f, amp);
            float p = _walkCyclePhase + _phaseOffset;
            float s = Mathf.Sin(p);
            float dbl = Mathf.Sin(p * 2f - 0.6f);

            // Feminine hostess walk: narrower stance, gentler hip sway, poised elbows; Male customer: wider weighted stride
            float hipShiftX = isStaggerExit ? 0.065f : (isHostess ? 0.030f : 0.024f);
            float hipYaw    = isStaggerExit ? 13.0f : (isHostess ? 7.5f : 6.5f);
            float hipRoll   = isStaggerExit ? -8.5f : (isHostess ? -4.2f : -3.0f);
            float thighAmp  = isHostess ? 20f : 24f;
            float legSpread = isHostess ? 0.5f : 1.8f;

            Vector3 hipTarget = _hipsRestPos + new Vector3(s * hipShiftX * amp, dbl * 0.026f * amp, 0f);
            _hips.localPosition = Vector3.Lerp(_hips.localPosition, hipTarget, lerp);
            BlendBone(_hips,  _hipsRestRot, new Vector3(-2f * amp, s * hipYaw * amp, hipRoll * s * amp), lerp);

            // VRM +Y spine points UP, Front is -Z -> -X leans torso slightly FORWARD while walking!
            float walkLean = isStaggerExit ? (-6f + s * 6f) : (-3.0f * amp);
            BlendBone(_spine, _spineRest, new Vector3(walkLean, -s * 4.5f * amp, (isStaggerExit ? 5f : 2.0f) * s * amp), lerp);
            BlendBone(_chest, _chestRest,   new Vector3(-1.5f * amp, -s * 4.0f * amp,  s * 1.2f * amp), lerp);
            float walkScan = isStaggerExit ? Mathf.Sin(p * 0.45f) * 12f : Mathf.Sin(p * 0.25f) * 5.5f * amp;
            BlendBone(_neck,  _neckRest,    new Vector3( 1.5f * amp,  s * 1.5f * amp + walkScan * 0.45f, 0f), lerp);
            BlendBone(_head,  _headRest,    new Vector3( 2.0f * amp,  s * 2.5f * amp + walkScan * 0.55f, -s * 1.2f * amp), lerp);

            float lThigh = Mathf.Sin(p) * thighAmp * amp;
            float rThigh = Mathf.Sin(p + Mathf.PI) * thighAmp * amp;
            float lKnee  = -(Mathf.Pow(Mathf.Max(0f, Mathf.Sin(p - 0.95f)), 1.3f) * 42f + 4f) * amp;
            float rKnee  = -(Mathf.Pow(Mathf.Max(0f, Mathf.Sin(p + Mathf.PI - 0.95f)), 1.3f) * 42f + 4f) * amp;
            float lFoot  = Mathf.Sin(p - 0.4f) * 15f * amp;
            float rFoot  = Mathf.Sin(p + Mathf.PI - 0.4f) * 15f * amp;

            BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3(lThigh, 0f, -legSpread), lerp);
            BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3(rThigh, 0f,  legSpread), lerp);
            BlendBone(_lLowerLeg, _lLowerLegRest, new Vector3(lKnee, 0f, 0f), lerp);
            BlendBone(_rLowerLeg, _rLowerLegRest, new Vector3(rKnee, 0f, 0f), lerp);
            BlendBone(_lFoot,     _lFootRest,     new Vector3(lFoot, 0f, 0f), lerp);
            BlendBone(_rFoot,     _rFootRest,     new Vector3(rFoot, 0f, 0f), lerp);

            float armAmp = isHostess ? 13f : 19f;
            float lArmSwing = -Mathf.Sin(p - 0.15f) * armAmp * amp;
            float rArmSwing =  Mathf.Sin(p - 0.15f) * armAmp * amp;
            float baseElbow = isHostess ? 26f : 14f;
            float lElbow    = (baseElbow + Mathf.Max(0f, -Mathf.Sin(p - 0.55f)) * 18f) * amp + 6f;
            float rElbow    = (baseElbow + Mathf.Max(0f,  Mathf.Sin(p - 0.55f)) * 18f) * amp + 6f;
            Vector3 walkWristL = isHostess ? new Vector3(-s * 6f, 0f, 8f) : Vector3.zero;
            Vector3 walkWristR = isHostess ? new Vector3( s * 6f, 0f, -8f) : Vector3.zero;

            ApplyArm(true,  new Vector3(lArmSwing,  4f, -76f), new Vector3(0f,  lElbow, 0f), walkWristL, isHostess ? FingerPose.OpenFlat : FingerPose.Relaxed, lerp);
            ApplyArm(false, new Vector3(rArmSwing, -4f,  76f), new Vector3(0f, -rElbow, 0f), walkWristR, FingerPose.Relaxed, lerp);
        }

        private void ApplySeatedWithSocialFacing(float t, float dt, float lerp, float fastLerp, bool inConversation, bool isFever, bool isRowdy, int sigIdx)
        {
            float s1 = Mathf.Sin(t * 2.0f);
            float s2 = Mathf.Sin(t * 4.0f);
            float slow = Mathf.Sin(t * 0.75f);

            // 1. Grounded seated lower body + crossed-leg shift, impatient foot tap & relaxed knee spread
            float hipDrop = -(seatedHipDrop > 0.05f ? seatedHipDrop : _autoSeatedHipDrop);
            float legShift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Sin(t * 0.28f + tableSeed) + 0.25f) * 2.0f));
            Vector3 hipTarget = _hipsRestPos + new Vector3(legShift * 0.015f, hipDrop, 0f);
            _hips.localPosition = Vector3.Lerp(_hips.localPosition, hipTarget, lerp);
            BlendBone(_hips, _hipsRestRot, new Vector3(0f, legShift * 3.5f, 0f), lerp);

            float spread = isHostess ? 3.2f : (_postureArchetype == 1 ? 10.5f : 7.5f);
            float crossX = (isHostess && legShift > 0.35f) ? 6f * legShift : 0f;
            float footTap = (!isHostess && isWaitingImpatient) ? Mathf.Max(0f, Mathf.Sin(t * 11f)) * 11f : 0f;
            BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3(_seatedThighPitch + crossX, legShift * 4.5f, -spread), lerp);
            BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3(_seatedThighPitch - footTap * 0.18f, 0f,  spread), lerp);
            BlendBone(_lLowerLeg, _lLowerLegRest, new Vector3(_seatedKneeBend - crossX * 1.15f, 0f, 0f), lerp);
            BlendBone(_rLowerLeg, _rLowerLegRest, new Vector3(_seatedKneeBend + footTap * 0.12f, 0f, 0f), lerp);
            BlendBone(_lFoot,     _lFootRest,     new Vector3(crossX * 0.4f, 0f, 0f), lerp);
            BlendBone(_rFoot,     _rFootRest,     new Vector3(footTap, 0f, 0f), lerp);

            // 2. Social Orientation Sign: Hostess (Right) turns +Y; Customer (Left) turns -Y
            float partnerYawSign = isHostess ? 1f : -1f;

            float boothClock = (t - _phaseOffset) + tableSeed * 2.37f;
            int turnBlock = Mathf.FloorToInt(boothClock / 4.5f);
            bool hostessTurnToSpeak = (turnBlock % 2) == 0;
            bool isMyTurnToSpeak = inConversation && (isHostess == hostessTurnToSpeak);
            int talkVariation = turnBlock % 4;

            // 3. 2026 Fever Time Showtime Choreography (124 BPM beat-locked Booth Dance & Hostess Blow-Kiss!)
            if (isFever && !isRowdy && !isPartnerRowdy)
            {
                float bpmPhase = t * (124f / 60f) * Mathf.PI * 2f;
                float beatBounce = Mathf.Abs(Mathf.Sin(bpmPhase * 0.5f));
                float sway124 = Mathf.Sin(bpmPhase * 0.25f);
                if (!isHostess)
                {
                    bool hypeVariant = (tableSeed % 2) == 1 || Mathf.Repeat(t * 0.18f, 1f) > 0.65f;
                    activeState = hypeVariant ? CabaretAnimStateName.Customer_Booth_Dance_Hype : CabaretAnimStateName.Customer_Booth_Dance_Disco;
                    Vector3 danceHip = _hipsRestPos + new Vector3(sway124 * 0.05f, beatBounce * 0.08f, 0.04f);
                    _hips.localPosition = Vector3.Lerp(_hips.localPosition, danceHip, fastLerp);
                    BlendBone(_hips, _hipsRestRot, new Vector3(-4f, sway124 * 12f, sway124 * 5f), fastLerp);
                    BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3(12f * beatBounce, 0f, -6f), fastLerp);
                    BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3(12f * beatBounce, 0f,  6f), fastLerp);
                    BlendBone(_lLowerLeg, _lLowerLegRest, new Vector3(-18f * beatBounce, 0f, 0f), fastLerp);
                    BlendBone(_rLowerLeg, _rLowerLegRest, new Vector3(-18f * beatBounce, 0f, 0f), fastLerp);

                    ApplyTorsoAndHead(fastLerp, leanFwd: -6f + beatBounce * 6f, yawTotal: sway124 * 22f, headPitch: -6f + beatBounce * 8f, headTilt: sway124 * 7f);
                    if (hypeVariant)
                    {
                        float clap = Mathf.Abs(Mathf.Sin(bpmPhase)) * 18f;
                        ApplyArm(true,  new Vector3(84f,  26f - clap, -34f), new Vector3(0f,  86f, 0f), new Vector3(0f,  16f, 0f), FingerPose.OpenFlat, fastLerp);
                        ApplyArm(false, new Vector3(84f, -26f + clap,  34f), new Vector3(0f, -86f, 0f), new Vector3(0f, -16f, 0f), FingerPose.OpenFlat, fastLerp);
                    }
                    else if (Mathf.Repeat(t * 0.25f, 1f) < 0.55f)
                    {
                        float thrust = Mathf.Sin(bpmPhase * 0.5f) * 16f;
                        ApplyArm(false, new Vector3(115f + thrust, -14f, 18f), new Vector3(0f, -18f, 0f), new Vector3(0f, 0f, -10f), FingerPose.TwoFingerTap, fastLerp);
                        ApplyArm(true,  new Vector3(18f, 16f, -68f), new Vector3(0f, 68f, 0f), Vector3.zero, FingerPose.Fist, fastLerp);
                    }
                    else
                    {
                        float pump = Mathf.Sin(bpmPhase) * 20f;
                        ApplyArm(true,  new Vector3(62f + pump,  18f, -38f), new Vector3(0f,  74f - pump * 0.4f, 0f), Vector3.zero, FingerPose.Fist, fastLerp);
                        ApplyArm(false, new Vector3(62f - pump, -18f,  38f), new Vector3(0f, -74f + pump * 0.4f, 0f), Vector3.zero, FingerPose.Fist, fastLerp);
                    }
                }
                else
                {
                    bool popBeat = Mathf.Repeat(t * 0.22f, 1f) > 0.72f;
                    if (popBeat)
                    {
                        activeState = CabaretAnimStateName.Hostess_Champagne_Pop;
                        activeHeldProp = HeldPropType.ChampagneBottle;
                        float popK = ComputeBurstEnvelope(t, 4.5f, 0.55f, 0.30f);
                        ApplyTorsoAndHead(fastLerp, leanFwd: 8f - popK * 10f, yawTotal: partnerYawSign * 40f, headPitch: -8f * popK, headTilt: partnerYawSign * 6f);
                        ApplyArm(false, new Vector3(36f + popK * 38f, -20f, 52f - popK * 24f), new Vector3(0f, -72f, 0f), new Vector3(0f, 0f, -12f), FingerPose.CupGrip, fastLerp);
                        ApplyArm(true,  new Vector3(34f + popK * 24f,  22f, -54f + popK * 18f), new Vector3(0f,  76f, 0f), Vector3.zero, FingerPose.Fist, fastLerp);
                    }
                    else
                    {
                        activeState = CabaretAnimStateName.Hostess_Fever_Dance_BlowKiss;
                        activeHeldProp = HeldPropType.ChampagneFlute;
                        Vector3 fHip = _hipsRestPos + new Vector3(sway124 * 0.03f, hipDrop * 0.85f + beatBounce * 0.025f, 0f);
                        _hips.localPosition = Vector3.Lerp(_hips.localPosition, fHip, fastLerp);
                        float kissCycle = ComputeBurstEnvelope(t + 0.5f, 3.87f, 0.40f, 0.25f);
                        ApplyTorsoAndHead(fastLerp, leanFwd: 6f + kissCycle * 5f, yawTotal: partnerYawSign * 44f + sway124 * 10f, headPitch: -3f + beatBounce * 4f, headTilt: partnerYawSign * (5f + sway124 * 4f));
                        ApplyArm(false, new Vector3(54f + beatBounce * 16f, -18f, 44f - beatBounce * 12f), new Vector3(0f, -64f, 0f), new Vector3(0f, -10f, -12f), FingerPose.FluteDelicate, fastLerp);
                        ApplyArm(true,
                            Vector3.Lerp(new Vector3(24f, 14f, -64f), new Vector3(48f, 22f, -36f), kissCycle),
                            Vector3.Lerp(new Vector3(0f, 54f, 0f), new Vector3(0f, 96f, 0f), kissCycle),
                            Vector3.Lerp(Vector3.zero, new Vector3(-22f, 12f, 10f), kissCycle),
                            kissCycle > 0.3f ? FingerPose.OpenFlat : FingerPose.Relaxed, fastLerp);
                    }
                }
                return;
            }

            // 4. Priority 2a: Hostess Reaction on Troublemaker / Rowdy Events
            //    Odd booths: Sofa Recoil synced to Table Slam; Even booths: Standing Defensive Confrontation (Classic Cabaret frame_050!)
            if (isHostess && isPartnerRowdy)
            {
                bool tableSlamVariant = (tableSeed % 2) == 1;
                if (tableSlamVariant)
                {
                    activeState = CabaretAnimStateName.Hostess_Recoil_Rowdy;
                    float beat = Mathf.Repeat(t * 1.15f, 1f);
                    float flinch = (beat >= 0.48f && beat <= 0.78f)
                        ? Mathf.Sin(((beat - 0.48f) / 0.30f) * Mathf.PI)
                        : 0f;

                    Vector3 recoilHip = _hipsRestPos + new Vector3(-0.04f - flinch * 0.04f, hipDrop - 0.02f - flinch * 0.02f, -0.05f - flinch * 0.05f);
                    _hips.localPosition = Vector3.Lerp(_hips.localPosition, recoilHip, fastLerp);

                    float awayYaw = -24f - flinch * 14f + Mathf.Sin(t * 2.4f) * 7f;
                    ApplyTorsoAndHead(fastLerp, leanFwd: -12f - flinch * 8f, yawTotal: awayYaw, headPitch: 4f + flinch * 6f, headTilt: -8f - flinch * 6f);
                    ApplyArm(true,  new Vector3(36f + flinch * 16f,  26f, -46f + flinch * 12f), new Vector3(0f,  86f + flinch * 16f, 0f), new Vector3(-24f, 0f, 15f), FingerPose.OpenFlat, fastLerp);
                    ApplyArm(false, new Vector3(40f + flinch * 18f, -28f,  42f - flinch * 12f), new Vector3(0f, -90f - flinch * 16f, 0f), new Vector3(-24f, 0f, -15f), FingerPose.OpenFlat, fastLerp);
                }
                else
                {
                    // Standing Defensive Confrontation (hands on hips / open palms looking up at lecturing guest!)
                    activeState = CabaretAnimStateName.Hostess_Trouble_DefensiveStand;
                    _hips.localPosition = Vector3.Lerp(_hips.localPosition, _hipsRestPos, fastLerp);
                    BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3(0f, 0f, -2f), fastLerp);
                    BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3(0f, 0f,  2f), fastLerp);
                    BlendBone(_lLowerLeg, _lLowerLegRest, Vector3.zero, fastLerp);
                    BlendBone(_rLowerLeg, _rLowerLegRest, Vector3.zero, fastLerp);

                    ApplyTorsoAndHead(fastLerp, leanFwd: -6f, yawTotal: partnerYawSign * 44f, headPitch: -8f + s1 * 3f, headTilt: -6f);
                    ApplyArm(true,  new Vector3(14f,  18f, -48f), new Vector3(0f,  78f, 0f), new Vector3(-16f, 0f,  10f), FingerPose.OpenFlat, fastLerp);
                    ApplyArm(false, new Vector3(14f, -18f,  48f), new Vector3(0f, -78f, 0f), new Vector3(-16f, 0f, -10f), FingerPose.OpenFlat, fastLerp);
                }
                return;
            }

            // 4b. Priority 2b: Authentic Classic Cabaret 2-Pass Hand Signals (Starts cleanly when manager arrives at the booth!)
            if (isHostess && sigIdx >= 0)
            {
                if (_signalTwoPassActive)
                {
                    _signalElapsed += dt;
                    if (_signalElapsed < SignalTotalTwoPassDuration)
                    {
                        bool inPauseBetweenPasses = _signalElapsed >= SignalPlayDuration && _signalElapsed < (SignalPlayDuration + SignalPauseDuration);
                        if (!inPauseBetweenPasses)
                        {
                            float passTime = _signalElapsed < SignalPlayDuration
                                ? _signalElapsed
                                : (_signalElapsed - SignalPlayDuration - SignalPauseDuration);
                            float passNorm = Mathf.Clamp01(passTime / SignalPlayDuration);
                            float passPhase = passNorm * Mathf.PI * 2f;
                            ApplyHostessHandSignal(sigIdx, Mathf.Sin(passPhase), Mathf.Sin(passPhase * 2f), passNorm, fastLerp);
                            return;
                        }
                        else
                        {
                            // Crisp 0.30s neutral beat between Pass 1 and Pass 2
                            ApplyTorsoAndHead(fastLerp, leanFwd: 3f, yawTotal: -10f, headPitch: 0f, headTilt: 2f);
                            ApplyArm(true,  new Vector3(18f,  12f, -74f), new Vector3(0f,  50f, 0f), Vector3.zero, FingerPose.Relaxed, fastLerp);
                            ApplyArm(false, new Vector3(18f, -12f,  74f), new Vector3(0f, -50f, 0f), Vector3.zero, FingerPose.Relaxed, fastLerp);
                            return;
                        }
                    }
                    else
                    {
                        // 2 passes finished — stop cleanly and return to normal attentive posture!
                        _signalTwoPassActive = false;
                        _signalTwoPassCompleted = true;
                    }
                }
                if (!_signalTwoPassActive && !_signalTwoPassCompleted)
                {
                    // On the floor before zoom-in: hostess raises a natural bent-elbow hand calling the manager!
                    float callWave = Mathf.Sin(t * 4.2f) * 6f;
                    ApplyTorsoAndHead(fastLerp, leanFwd: 4f, yawTotal: -16f, headPitch: -3f, headTilt: 3f);
                    ApplyArm(false, new Vector3(46f, -22f, 34f + callWave * 0.35f), new Vector3(0f, -92f - callWave * 0.4f, 0f), new Vector3(-14f, -8f, -10f + callWave * 0.7f), FingerPose.OpenFlat, fastLerp);
                    ApplyArm(true,  new Vector3(12f,  8f, -74f),                   new Vector3(0f,  34f, 0f),                Vector3.zero,                                   FingerPose.Relaxed,  lerp);
                    return;
                }
                if (_signalTwoPassActive) return;
            }
            else if (isHostess && (_signalTwoPassActive || _signalTwoPassCompleted))
            {
                _signalTwoPassActive = false;
                _signalTwoPassCompleted = false;
                _signalElapsed = 0f;
            }

            // 4c. Priority 2c: Hostess General Assist (Drink Order / General Beckon)
            if (isHostess && isGeneralAssist)
            {
                activeState = CabaretAnimStateName.Hostess_Signal_GeneralAssist;
                float beckon = Mathf.Sin(t * 4.2f) * 14f;
                ApplyTorsoAndHead(fastLerp, leanFwd: 5f, yawTotal: -12f, headPitch: -2f, headTilt: 3f);
                ApplyArm(false, new Vector3(48f, -14f, 34f), new Vector3(0f, -72f - beckon, 0f), new Vector3(-16f + beckon * 0.6f, 0f, -10f), FingerPose.OpenFlat, fastLerp);
                ApplyArm(true,  new Vector3(18f,  12f, -74f), new Vector3(0f, 50f, 0f), Vector3.zero, FingerPose.Relaxed, fastLerp);
                return;
            }

            // 5. Priority 3: Customer Troublemaker / Rowdy States (3-stage Yakuza/2026 drama escalation!)
            if (!isHostess && isRowdy)
            {
                int troubleMode = tableSeed % 3;
                if (troubleMode == 1)
                {
                    activeState = CabaretAnimStateName.Customer_Troublemaker_TableSlam;
                    float slamCycle = Mathf.Repeat(t * 1.15f, 1f);
                    _currentSlamCycle = slamCycle;
                    float slamRaise = slamCycle < 0.44f
                        ? Mathf.SmoothStep(0f, 1f, slamCycle / 0.44f)
                        : (slamCycle < 0.56f ? Mathf.SmoothStep(1f, 0f, (slamCycle - 0.44f) / 0.12f) : 0f);
                    float slamRecoil = (slamCycle >= 0.56f && slamCycle < 0.78f)
                        ? Mathf.Sin(((slamCycle - 0.56f) / 0.22f) * Mathf.PI) * 5.5f
                        : 0f;

                    Vector3 rowdyHip = _hipsRestPos + new Vector3(0f, hipDrop * 0.48f + slamRaise * 0.06f, 0.10f);
                    _hips.localPosition = Vector3.Lerp(_hips.localPosition, rowdyHip, fastLerp);
                    BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3( 46f, 0f, -10f), fastLerp);
                    BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3( 46f, 0f,  10f), fastLerp);
                    BlendBone(_lLowerLeg, _lLowerLegRest, new Vector3(-46f, 0f, 0f), fastLerp);
                    BlendBone(_rLowerLeg, _rLowerLegRest, new Vector3(-46f, 0f, 0f), fastLerp);

                    float headShake = Mathf.Sin(t * 7.5f) * 14f;
                    ApplyTorsoAndHead(fastLerp, leanFwd: 24f - slamRaise * 8f + slamRecoil, yawTotal: partnerYawSign * 18f + headShake, headPitch: -6f + slamRaise * 6f + slamRecoil * 0.6f, headTilt: s2 * 5f);

                    float armLift = 26f + slamRaise * 44f;
                    float armSpread = 56f - slamRaise * 22f;
                    ApplyArm(true,  new Vector3(armLift,  12f, -armSpread), new Vector3(0f,  54f + slamRaise * 24f, 0f), new Vector3(0f, 0f, -10f), FingerPose.Fist, fastLerp);
                    ApplyArm(false, new Vector3(armLift, -12f,  armSpread), new Vector3(0f, -54f - slamRaise * 24f, 0f), new Vector3(0f, 0f,  10f), FingerPose.Fist, fastLerp);
                }
                else if (troubleMode == 2)
                {
                    // Drunken off-balance sway + slack head bob + slurred arm wave
                    activeState = CabaretAnimStateName.Customer_Drunk_Sway;
                    float swayRoll = Mathf.Sin(t * 1.45f) * 11f;
                    float slurredWave = Mathf.Sin(t * 2.6f) * 18f;
                    Vector3 drunkHip = _hipsRestPos + new Vector3(Mathf.Sin(t * 1.45f) * 0.04f, hipDrop * 0.92f, 0.02f);
                    _hips.localPosition = Vector3.Lerp(_hips.localPosition, drunkHip, lerp);
                    ApplyTorsoAndHead(lerp, leanFwd: -6f + s1 * 4f, yawTotal: partnerYawSign * 22f + swayRoll, headPitch: 10f + s2 * 5f, headTilt: swayRoll * 1.15f);
                    ApplyArm(false, new Vector3(34f, -16f, 44f + slurredWave * 0.5f), new Vector3(0f, -58f - slurredWave, 0f), new Vector3(0f, 0f, slurredWave * 0.6f), FingerPose.OpenFlat, lerp);
                    ApplyArm(true,  new Vector3(14f,  10f, -72f), new Vector3(0f, 36f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                }
                else
                {
                    // Variant A: Authentic Classic Cabaret Standing Trouble Confrontation (rises to standing, leans forward wagging index finger!)
                    activeState = CabaretAnimStateName.Customer_Trouble_ConfrontStand;
                    _hips.localPosition = Vector3.Lerp(_hips.localPosition, _hipsRestPos + new Vector3(0f, 0f, 0.05f), fastLerp);
                    BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3(0f, 0f, -4f), fastLerp);
                    BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3(0f, 0f,  4f), fastLerp);
                    BlendBone(_lLowerLeg, _lLowerLegRest, Vector3.zero, fastLerp);
                    BlendBone(_rLowerLeg, _rLowerLegRest, Vector3.zero, fastLerp);

                    float wag = Mathf.Sin(t * 7.5f) * 14f;
                    ApplyTorsoAndHead(fastLerp, leanFwd: 12f + s1 * 3f, yawTotal: partnerYawSign * 44f, headPitch: 6f + s2 * 4f, headTilt: s2 * 5f);
                    ApplyArm(false, new Vector3(54f, -14f, 34f), new Vector3(0f, -58f - wag, 0f), new Vector3(0f, 0f, wag * 0.6f), FingerPose.TwoFingerTap, fastLerp);
                    ApplyArm(true,  new Vector3(10f,  6f, -76f), new Vector3(0f,  20f, 0f),       Vector3.zero,                 FingerPose.Fist,         fastLerp);
                }
                return;
            }

            // 6. Priority 4: Live One-Shot Reactions (ReactPos / ReactNeg / Wave)
            if (!string.IsNullOrEmpty(_activeReaction))
            {
                float rNorm = Mathf.Clamp01(_reactionTimer / Mathf.Max(0.1f, _reactionDuration));
                float rPulse = Mathf.Sin(rNorm * Mathf.PI);

                if (_activeReaction == "Wave" && !isHostess)
                {
                    activeState = CabaretAnimStateName.Customer_Wave_Attention;
                    float wave = Mathf.Sin(_reactionTimer * 10f) * 18f * rPulse;
                    ApplyTorsoAndHead(fastLerp, leanFwd: 6f, yawTotal: -10f, headPitch: -4f, headTilt: 3f);
                    ApplyArm(false, new Vector3(42f, -10f, -12f + wave * 0.5f), new Vector3(0f, -54f, 0f), new Vector3(0f, 0f, wave), FingerPose.OpenFlat, fastLerp);
                    ApplyArm(true,  new Vector3(16f,  10f, -74f), new Vector3(0f, 48f, 0f), Vector3.zero, FingerPose.Relaxed, fastLerp);
                    return;
                }
                if (_activeReaction == "ReactPos")
                {
                    activeState = CabaretAnimStateName.React_Positive;
                    float nod = Mathf.Sin(_reactionTimer * 10f) * 8f * rPulse;
                    if (isHostess)
                    {
                        // Authentic Classic Cabaret Delighted Clasped-Hands Pose (frame_018, paired with floating Pink Hearts!)
                        ApplyTorsoAndHead(fastLerp, leanFwd: 7f * rPulse, yawTotal: partnerYawSign * 48f, headPitch: nod, headTilt: partnerYawSign * 7f);
                        ApplyArm(true,  new Vector3(42f,  28f, -52f), new Vector3(0f,  96f, 0f), new Vector3(0f,  16f,  10f), FingerPose.OpenFlat, fastLerp);
                        ApplyArm(false, new Vector3(42f, -28f,  52f), new Vector3(0f, -96f, 0f), new Vector3(0f, -16f, -10f), FingerPose.OpenFlat, fastLerp);
                    }
                    else
                    {
                        // Customer joyful clap / lean-back laugh!
                        float clap = Mathf.Abs(Mathf.Sin(_reactionTimer * 9f)) * 12f * rPulse;
                        ApplyTorsoAndHead(fastLerp, leanFwd: -4f * rPulse, yawTotal: partnerYawSign * 46f, headPitch: nod, headTilt: partnerYawSign * 4f);
                        ApplyArm(true,  new Vector3(32f,  20f - clap * 0.5f, -54f), new Vector3(0f,  74f, 0f), new Vector3(0f,  20f, 0f), FingerPose.OpenFlat, fastLerp);
                        ApplyArm(false, new Vector3(32f, -20f + clap * 0.5f,  54f), new Vector3(0f, -74f, 0f), new Vector3(0f, -20f, 0f), FingerPose.OpenFlat, fastLerp);
                    }
                    return;
                }
                if (_activeReaction == "Apology" && !isHostess)
                {
                    // Sheepish head-scratch after trouble is calmed
                    activeState = CabaretAnimStateName.Customer_Sheepish_Apology;
                    float scratch = Mathf.Sin(_reactionTimer * 8f) * 6f;
                    ApplyTorsoAndHead(fastLerp, leanFwd: 6f, yawTotal: -10f, headPitch: 10f, headTilt: -6f);
                    ApplyArm(false, new Vector3(52f, -24f, 38f), new Vector3(0f, -108f + scratch, 0f), new Vector3(-14f, 0f, -12f), FingerPose.OpenFlat, fastLerp);
                    ApplyArm(true,  new Vector3(12f,   8f, -74f), new Vector3(0f, 36f, 0f), Vector3.zero, FingerPose.Relaxed, fastLerp);
                    return;
                }
                if (_activeReaction == "ReactNeg" && !isHostess)
                {
                    activeState = CabaretAnimStateName.React_Negative;
                    float shake = Mathf.Sin(_reactionTimer * 13f) * 16f * rPulse;
                    ApplyTorsoAndHead(fastLerp, leanFwd: -8f * rPulse, yawTotal: -partnerYawSign * 22f + shake, headPitch: 5f, headTilt: -4f);
                    ApplyArm(true,  new Vector3(14f,  22f, -70f), new Vector3(0f,  70f, 0f), Vector3.zero, FingerPose.Fist, fastLerp);
                    ApplyArm(false, new Vector3(14f, -22f,  70f), new Vector3(0f, -70f, 0f), Vector3.zero, FingerPose.Fist, fastLerp);
                    return;
                }
            }

            // 7. Priority 5: Customer Unhappy / Displeased (True Arms-Crossed Slouch + Impatient Head-Shake turned AWAY!)
            if (!isHostess && inConversation && currentMood < 40f)
            {
                activeState = CabaretAnimStateName.Customer_Unhappy_TurnAway;
                float shakeBurst = ComputeBurstEnvelope(t, 4.2f, 0.35f, 0.25f);
                float awayYaw = -partnerYawSign * 34f + Mathf.Sin(t * 5.2f) * 8.5f * shakeBurst;
                ApplyTorsoAndHead(lerp, leanFwd: -9f, yawTotal: awayYaw, headPitch: 7f, headTilt: -5f);
                // Unmistakable arms-crossed-across-chest slouch
                ApplyArm(true,  new Vector3(22f,  34f, -64f), new Vector3(0f,  98f, 0f), Vector3.zero, FingerPose.Fist, lerp);
                ApplyArm(false, new Vector3(24f, -34f,  64f), new Vector3(0f, -98f, 0f), Vector3.zero, FingerPose.Fist, lerp);
                return;
            }

            // 7b. Hostess Distressed Face-Cover when guest mood drops very low (< 35)
            if (isHostess && inConversation && currentMood < 35f)
            {
                activeState = CabaretAnimStateName.Hostess_Distressed_CoverFace;
                ApplyTorsoAndHead(lerp, leanFwd: 10f, yawTotal: partnerYawSign * 36f, headPitch: 12f + s1 * 2f, headTilt: -5f);
                ApplyArm(true,  new Vector3(44f,  24f, -48f), new Vector3(0f,  104f, 0f), new Vector3(-16f, 0f,  12f), FingerPose.OpenFlat, lerp);
                ApplyArm(false, new Vector3(44f, -24f,  48f), new Vector3(0f, -104f, 0f), new Vector3(-16f, 0f, -12f), FingerPose.OpenFlat, lerp);
                return;
            }

            // 7c. Hostess Checkout Polite Clasped-Hands Pose + Two-Hand Goodbye Wave
            if (isHostess && isReadyToCheckout)
            {
                activeState = CabaretAnimStateName.Hostess_Checkout_Polite;
                float waveK = ComputeBurstEnvelope(t, 3.2f, 0.55f, 0.25f);
                float byeWave = Mathf.Sin(t * 8.5f) * 14f * waveK;
                ApplyTorsoAndHead(lerp, leanFwd: 6f - waveK * 3f, yawTotal: partnerYawSign * 44f, headPitch: 2f + s1 * 2f, headTilt: partnerYawSign * 4f);
                ApplyArm(true,  new Vector3(38f + waveK * 14f,  26f, -54f + waveK * 12f), new Vector3(0f,  92f, 0f), new Vector3(0f,  14f,  8f + byeWave), FingerPose.OpenFlat, lerp);
                ApplyArm(false, new Vector3(38f + waveK * 14f, -26f,  54f - waveK * 12f), new Vector3(0f, -92f, 0f), new Vector3(0f, -14f, -8f - byeWave), FingerPose.OpenFlat, lerp);
                return;
            }

            // 7d. VIP Golden Critic Critical Appraisal (Arms crossed + chin stroke -> slow clap or head shake)
            if (!isHostess && staffRole == StaffAnimRole.VIPCritic && inConversation)
            {
                activeState = CabaretAnimStateName.VIP_CriticalAppraisal;
                float evalWave = Mathf.Sin(t * 2.2f);
                if (currentMood >= 70f)
                {
                    float clap = Mathf.Abs(Mathf.Sin(t * 4.2f)) * 12f;
                    ApplyTorsoAndHead(lerp, leanFwd: -3f, yawTotal: partnerYawSign * 42f, headPitch: Mathf.Max(0f, evalWave) * 5f, headTilt: 3f);
                    ApplyArm(true,  new Vector3(32f,  24f - clap * 0.4f, -52f), new Vector3(0f,  78f, 0f), new Vector3(0f,  18f, 0f), FingerPose.OpenFlat, lerp);
                    ApplyArm(false, new Vector3(32f, -24f + clap * 0.4f,  52f), new Vector3(0f, -78f, 0f), new Vector3(0f, -18f, 0f), FingerPose.OpenFlat, lerp);
                }
                else
                {
                    ApplyTorsoAndHead(lerp, leanFwd: -6f, yawTotal: partnerYawSign * 36f + (currentMood < 45f ? evalWave * 8f : 0f), headPitch: 4f, headTilt: -4f);
                    ApplyArm(true,  new Vector3(22f,  32f, -64f), new Vector3(0f,  96f, 0f), Vector3.zero, FingerPose.Fist, lerp);
                    ApplyArm(false, new Vector3(44f, -22f,  46f), new Vector3(0f, -104f, 0f), new Vector3(-16f, 0f, -10f), FingerPose.PinchC, lerp);
                }
                return;
            }

            // 8. Priority 6: Customer Periodic Drinking Cycle (lifted cleanly from table coaster -> sips -> set back down)
            if (!isHostess && inConversation && currentMood >= 40f)
            {
                if (_drinkTimer < 0f)
                {
                    _drinkCooldown -= dt;
                    if (_drinkCooldown <= 0f)
                    {
                        _drinkTimer = 0f;
                        _drinkVariant = Random.Range(0, 2);
                        _drinkCooldown = Random.Range(6.5f, 11.0f);
                    }
                }
                else
                {
                    _drinkTimer += dt;
                    // 4-phase: Coaster reach (0..0.45) -> Lift & sip (0.45..1.85) -> Swallow tilt (1.85..2.30) -> Exhale & coaster return (2.30..3.15)
                    float reachK = _drinkTimer < 0.45f ? Mathf.SmoothStep(0f, 1f, _drinkTimer / 0.45f) : 1f;
                    float sipK = _drinkTimer < 0.45f ? 0f
                               : _drinkTimer < 1.00f ? Mathf.SmoothStep(0f, 1f, (_drinkTimer - 0.45f) / 0.55f)
                               : _drinkTimer < 2.25f ? 1f
                               : _drinkTimer < 3.15f ? Mathf.SmoothStep(1f, 0f, (_drinkTimer - 2.25f) / 0.90f)
                               : 0f;
                    float swallowK = (_drinkTimer >= 1.85f && _drinkTimer < 2.30f)
                        ? Mathf.Sin(((_drinkTimer - 1.85f) / 0.45f) * Mathf.PI)
                        : 0f;
                    if (_drinkTimer >= 3.15f) { sipK = 0f; reachK = 0f; _drinkTimer = -1f; }

                    if (reachK > 0.01f && _drinkTimer >= 0f)
                    {
                        activeState = CabaretAnimStateName.Customer_Drink;
                        if (_drinkTimer >= 0.35f) activeHeldProp = HeldPropType.WhiskyGlass;
                        float drinkYaw = partnerYawSign * (_drinkVariant == 0 ? 34f : 26f);
                        ApplyTorsoAndHead(lerp, leanFwd: 3f + (1f - sipK) * 4f * reachK - swallowK * 2f, yawTotal: drinkYaw, headPitch: -sipK * 11f - swallowK * 7f, headTilt: 0f);
                        ApplyArm(false, new Vector3(16f + sipK * 38f + (1f - sipK) * 14f * reachK, -10f - sipK * 12f, 74f - sipK * 28f), new Vector3(0f, -48f - sipK * 46f, 0f), new Vector3(sipK * 25f, 0f, -sipK * 18f), FingerPose.CupGrip, lerp);
                        ApplyArm(true,  new Vector3(10f, 6f, -76f), new Vector3(0f, 24f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                        return;
                    }
                }
            }

            // 8b. Priority 6b: Synchronized Drink Attendance (Hostess Pour Bottle / Toast Flute + Guest Kanpai Toast!)
            if (inConversation && currentMood >= 50f && (turnBlock % 4) == 3)
            {
                float blockLocal = boothClock - (turnBlock * 4.5f);
                if (blockLocal >= 0.35f && blockLocal <= 2.95f)
                {
                    float attNorm = (blockLocal - 0.35f) / 2.60f;
                    float attK = SmoothTrapezoid(attNorm, 0.28f, 0.28f);
                    bool isToastBeat = currentMood >= 72f;
                    float clinkImpulse = Mathf.Exp(-Mathf.Pow((attNorm - 0.50f) / 0.08f, 2f));

                    if (isHostess)
                    {
                        if (prefersCubanCigar && !isToastBeat && (turnBlock % 5 == 4))
                        {
                            // Classic Ginza Hostess_LighterSpark: leans forward cupping left wind-shield & sparking lighter twice
                            activeState = CabaretAnimStateName.Hostess_LighterSpark;
                            float sparkFlick = Mathf.Abs(Mathf.Sin(t * 10f)) * attK * 10f;
                            ApplyTorsoAndHead(lerp, leanFwd: 14f * attK, yawTotal: partnerYawSign * 44f, headPitch: 5f * attK, headTilt: partnerYawSign * 4f);
                            ApplyArm(true,  new Vector3(36f * attK + 12f,  20f, -52f), new Vector3(0f,  86f, 0f), new Vector3(0f, 16f, 14f), FingerPose.OpenFlat, lerp);
                            ApplyArm(false, new Vector3(38f * attK + 12f, -20f,  52f), new Vector3(0f, -88f - sparkFlick, 0f), new Vector3(-8f, -12f, -16f), FingerPose.TwoFingerTap, lerp);
                        }
                        else if (isToastBeat)
                        {
                            // Celebratory Kanpai Toast: hostess lifts her champagne flute + synchronized center glass-clink impulse!
                            activeState = CabaretAnimStateName.Hostess_Attend_Toast;
                            if (attK > 0.12f) activeHeldProp = HeldPropType.ChampagneFlute;
                            ApplyTorsoAndHead(lerp, leanFwd: 7f * attK + clinkImpulse * 3.5f, yawTotal: partnerYawSign * 42f, headPitch: -4f * attK + clinkImpulse * 4f, headTilt: partnerYawSign * 4f * attK);
                            ApplyArm(false, new Vector3(22f + attK * 30f + clinkImpulse * 8f, -14f, 66f - attK * 26f), new Vector3(0f, -52f - attK * 30f, 0f), new Vector3(clinkImpulse * 10f, -10f, -14f * attK), FingerPose.FluteDelicate, lerp);
                            ApplyArm(true,  new Vector3(12f, 8f, -74f), new Vector3(0f, 34f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                        }
                        else
                        {
                            // Graceful two-hand bottle pour + left-hand bottle-neck steady cradle + post-pour polite nod
                            activeState = CabaretAnimStateName.Hostess_Attend_Pour;
                            if (attK > 0.10f) activeHeldProp = HeldPropType.ChampagneBottle;
                            _pourTiltWeight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((attK - 0.35f) / 0.55f));
                            float postPourNod = (attNorm > 0.78f) ? Mathf.Sin((attNorm - 0.78f) / 0.22f * Mathf.PI) * 9f : 0f;
                            ApplyTorsoAndHead(lerp, leanFwd: 10f * attK, yawTotal: partnerYawSign * 38f, headPitch: 5f * attK + postPourNod, headTilt: partnerYawSign * 3f * attK);
                            ApplyArm(false, new Vector3(26f + attK * 22f, -18f, 58f - attK * 14f), new Vector3(0f, -60f - attK * 20f, 0f), new Vector3(attK * 24f, 0f, -attK * 20f), FingerPose.CupGrip, lerp);
                            ApplyArm(true,  new Vector3(26f + attK * 18f,  20f, -60f + attK * 12f), new Vector3(0f,  68f + attK * 14f, 0f), new Vector3(0f, 14f, 12f), FingerPose.PinchC, lerp);
                        }
                        return;
                    }
                    else if (isToastBeat && _drinkTimer < 0f)
                    {
                        // Synchronized Customer Kanpai Toast: lifts his whisky glass + center glass-clink peak impulse!
                        activeState = CabaretAnimStateName.Customer_Toast;
                        if (attK > 0.12f) activeHeldProp = HeldPropType.WhiskyGlass;
                        ApplyTorsoAndHead(lerp, leanFwd: 5f * attK + clinkImpulse * 3.5f, yawTotal: partnerYawSign * 44f, headPitch: -3f * attK + clinkImpulse * 4f, headTilt: partnerYawSign * 3f * attK);
                        ApplyArm(false, new Vector3(18f + attK * 32f + clinkImpulse * 8f, -12f - attK * 8f, 70f - attK * 24f), new Vector3(0f, -46f - attK * 32f, 0f), new Vector3(attK * 14f + clinkImpulse * 8f, 0f, -attK * 12f), FingerPose.CupGrip, lerp);
                        ApplyArm(true,  new Vector3(10f, 6f, -76f), new Vector3(0f, 24f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                        return;
                    }
                }
            }

            // 9. Priority 7: Seated Conversation with Natural Burst-and-Rest Timing (Calm 65% resting + Eased 35% expression)
            if (inConversation)
            {
                bool isHappy = !isHostess && currentMood >= 72f;
                float socialYaw = partnerYawSign * (isHappy ? 53f : 49f) + slow * 2.2f;
                float breath = Mathf.Sin(t * 1.55f) * 1.1f;

                if (isMyTurnToSpeak)
                {
                    activeState = CabaretAnimStateName.Conversation_Talk;
                    // Eased gesture bursts so hands rest naturally on lap between emphasized phrases
                    float talkBurst = ComputeBurstEnvelope(boothClock + tableSeed * 0.73f, 3.6f, 0.48f, 0.30f);
                    float microNod  = Mathf.Sin(t * 3.8f) * (2.6f * talkBurst + 0.8f);
                    float baseLean  = isHostess ? 6.0f : (_postureArchetype == 1 ? 3.5f : 4.5f);
                    float talkLean  = baseLean + talkBurst * 2.0f + breath;
                    ApplyTorsoAndHead(lerp, leanFwd: talkLean, yawTotal: socialYaw, headPitch: microNod + (isHostess ? -1.5f : 0f), headTilt: partnerYawSign * (2.2f + talkBurst * 2.4f));

                    float gWave = Mathf.Sin(t * 2.6f) * 5.5f * talkBurst;
                    if (isHostess && talkVariation == 0)
                    {
                        // Eased Hostess Giggle / Hand-Near-Mouth Laugh
                        float laughEnv = ComputeBurstEnvelope(boothClock + 0.3f, 4.1f, 0.44f, 0.28f);
                        float giggle = Mathf.Sin(t * 7.2f) * 3.0f * laughEnv;
                        ApplyTorsoAndHead(lerp, leanFwd: 5.5f + laughEnv * 1.5f, yawTotal: socialYaw, headPitch: laughEnv * 3f + giggle, headTilt: partnerYawSign * (4.5f + laughEnv * 3.5f));
                        ApplyArm(false,
                            Vector3.Lerp(new Vector3(10f, -8f, 76f), new Vector3(44f + giggle * 0.4f, -24f, 46f), laughEnv),
                            Vector3.Lerp(new Vector3(0f, -24f, 0f), new Vector3(0f, -104f, 0f), laughEnv),
                            Vector3.Lerp(Vector3.zero, new Vector3(-18f, 0f, -14f), laughEnv),
                            laughEnv > 0.35f ? FingerPose.OpenFlat : FingerPose.Relaxed, lerp);
                        ApplyArm(true, new Vector3(10f, 8f, -76f), new Vector3(0f, 26f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                    }
                    else if (!isHostess && talkVariation == 0 && isHappy)
                    {
                        // Customer Hearty Laugh (leans back with shoulder bounce)
                        activeState = CabaretAnimStateName.Customer_HeartyLaugh;
                        float laughEnv = ComputeBurstEnvelope(boothClock + 0.2f, 4.0f, 0.46f, 0.25f);
                        float chuckle = Mathf.Sin(t * 8.2f) * 4.0f * laughEnv;
                        ApplyTorsoAndHead(lerp, leanFwd: -8f * laughEnv, yawTotal: socialYaw, headPitch: -7f * laughEnv + chuckle, headTilt: partnerYawSign * 4f);
                        ApplyArm(false, new Vector3(16f + laughEnv * 16f, -12f, 70f), new Vector3(0f, -48f - laughEnv * 22f, 0f), Vector3.zero, FingerPose.OpenFlat, lerp);
                        ApplyArm(true,  new Vector3(10f, 8f, -76f), new Vector3(0f, 26f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                    }
                    else if (talkVariation == 1)
                    {
                        // Wide Two-Hand Animated Storytelling
                        activeState = CabaretAnimStateName.Conversation_AnimatedStory;
                        ApplyTorsoAndHead(lerp, leanFwd: talkLean + 2f, yawTotal: socialYaw, headPitch: microNod, headTilt: partnerYawSign * 3.2f);
                        ApplyArm(false, Vector3.Lerp(new Vector3(10f, -8f, 76f), new Vector3(30f + gWave * 0.5f, -18f, 60f), talkBurst),
                            Vector3.Lerp(new Vector3(0f, -24f, 0f), new Vector3(0f, -64f - gWave, 0f), talkBurst), Vector3.zero, FingerPose.OpenFlat, lerp);
                        ApplyArm(true, Vector3.Lerp(new Vector3(10f, 8f, -76f), new Vector3(26f - gWave * 0.4f, 16f, -62f), talkBurst),
                            Vector3.Lerp(new Vector3(0f, 24f, 0f), new Vector3(0f, 56f + gWave, 0f), talkBurst), Vector3.zero, FingerPose.OpenFlat, lerp);
                    }
                    else if (talkVariation == 2)
                    {
                        // Whisper Flirt (leans across table; hostess tucks hair behind ear)
                        activeState = CabaretAnimStateName.Conversation_WhisperFlirt;
                        float flirtK = ComputeBurstEnvelope(boothClock + 0.4f, 4.4f, 0.52f, 0.28f);
                        ApplyTorsoAndHead(lerp, leanFwd: 8f + flirtK * 5f, yawTotal: socialYaw, headPitch: 2f, headTilt: partnerYawSign * (5f + flirtK * 4f));
                        if (isHostess)
                        {
                            ApplyArm(false, Vector3.Lerp(new Vector3(10f, -8f, 76f), new Vector3(48f, -20f, 38f), flirtK),
                                Vector3.Lerp(new Vector3(0f, -24f, 0f), new Vector3(0f, -108f, 0f), flirtK),
                                Vector3.Lerp(Vector3.zero, new Vector3(-12f, 0f, -18f), flirtK), FingerPose.OpenFlat, lerp);
                            ApplyArm(true, new Vector3(10f, 8f, -76f), new Vector3(0f, 26f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                        }
                        else
                        {
                            ApplyArm(false, new Vector3(14f, -10f, 72f), new Vector3(0f, -38f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                            ApplyArm(true,  new Vector3(14f,  10f, -72f), new Vector3(0f,  38f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                        }
                    }
                    else
                    {
                        // Alternating left-hand phrase while right rests calmly on thigh
                        ApplyArm(true,
                            Vector3.Lerp(new Vector3(10f, 8f, -76f), new Vector3(22f + gWave * 0.4f, 14f, -68f), talkBurst),
                            Vector3.Lerp(new Vector3(0f, 24f, 0f), new Vector3(0f, 48f + gWave, 0f), talkBurst),
                            Vector3.Lerp(Vector3.zero, new Vector3(-10f, 0f, gWave * 0.4f), talkBurst),
                            talkBurst > 0.35f ? FingerPose.OpenFlat : FingerPose.Relaxed, lerp);
                        ApplyArm(false, new Vector3(10f, -6f, 76f), new Vector3(0f, -24f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                    }
                }
                else
                {
                    // Calm Attentive Listening: varied 1-nod / 2-nod cadence + micro eye-saccade head turns
                    activeState = isHappy ? CabaretAnimStateName.Customer_Happy_Turn : CabaretAnimStateName.Conversation_Listen;
                    float nodBurst = ComputeBurstEnvelope(t + 1.1f, 4.8f, 0.34f, 0.28f);
                    float nodFreq = (turnBlock % 2 == 0) ? 4.2f : 2.3f;
                    float nodCycle = Mathf.Max(0f, Mathf.Sin(t * nodFreq)) * (isHappy ? 7.5f : 5.0f) * nodBurst;
                    float saccade = Mathf.Sin(t * 2.1f + tableSeed) * 2.4f;
                    float laughBackBurst = isHappy && _postureArchetype == 2
                        ? ComputeBurstEnvelope(t + 0.4f, 6.4f, 0.28f, 0.30f)
                        : 0f;
                    float baseListenLean = isHostess ? 5.2f : (isHappy ? 4.2f : (_postureArchetype == 1 ? 1.8f : 2.8f));
                    float listenLean = baseListenLean + breath * 0.8f - laughBackBurst * 6.5f;
                    ApplyTorsoAndHead(lerp, leanFwd: listenLean, yawTotal: socialYaw + saccade, headPitch: nodCycle - laughBackBurst * 5.0f, headTilt: partnerYawSign * (isHostess ? 4.2f : 2.0f));

                    if (!isHostess && (_postureArchetype == 0 || (tableSeed % 3) == 1) && !isHappy)
                    {
                        // Casual VIP lounge: Left arm draped comfortably toward velvet sofa backrest, Right hand resting on thigh
                        ApplyArm(true,  new Vector3(-8f, -22f, -38f), new Vector3(0f,  28f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                        ApplyArm(false, new Vector3(10f,  -8f,  76f), new Vector3(0f, -24f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                    }
                    else
                    {
                        ApplyArm(true,  new Vector3(10f,  8f, -76f), new Vector3(0f,  24f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                        ApplyArm(false, new Vector3(10f, -8f,  76f), new Vector3(0f, -24f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                    }
                }
                return;
            }

            // 10. Ambient Solo Seated Idle (Readable wide-view life: Watch check, Smartphone scroll, Whisky swirl, Cigar puff, Club scan)
            int soloBehavior = (Mathf.FloorToInt(t / 7.5f) + tableSeed) % 5;
            if (!isHostess && (isWaitingImpatient || soloBehavior == 0))
            {
                activeState = CabaretAnimStateName.Customer_Wait_Impatient;
                float watchK = ComputeBurstEnvelope(t, 4.8f, 0.38f, 0.25f);
                ApplyTorsoAndHead(lerp, leanFwd: 9f - watchK * 1.5f, yawTotal: Mathf.Lerp(10f + slow * 5f, -18f, watchK), headPitch: Mathf.Lerp(8f, 16f, watchK), headTilt: -3f * watchK);
                ApplyArm(true,
                    Vector3.Lerp(new Vector3(14f, 8f, -74f), new Vector3(36f, 20f, -58f), watchK),
                    Vector3.Lerp(new Vector3(0f, 32f, 0f), new Vector3(0f, 82f, 0f), watchK),
                    Vector3.zero, FingerPose.Relaxed, lerp);
                ApplyArm(false, new Vector3(14f, -8f, 74f), new Vector3(0f, -32f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                return;
            }
            if (!isHostess && soloBehavior == 1)
            {
                activeState = CabaretAnimStateName.Customer_CheckPhone;
                float thumbTap = Mathf.Sin(t * 5.5f) * 3f;
                ApplyTorsoAndHead(lerp, leanFwd: 8f, yawTotal: -4f + slow * 4f, headPitch: 18f, headTilt: 2f);
                ApplyArm(false, new Vector3(30f, -18f, 58f), new Vector3(0f, -86f, 0f), new Vector3(-10f + thumbTap, 12f, -12f), FingerPose.CupGrip, lerp);
                ApplyArm(true,  new Vector3(14f,   8f, -74f), new Vector3(0f, 32f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                return;
            }
            if (!isHostess && soloBehavior == 2)
            {
                activeState = CabaretAnimStateName.Customer_SwirlGlass;
                activeHeldProp = HeldPropType.WhiskyGlass;
                float swirl = Mathf.Sin(t * 4.0f) * 9f;
                ApplyTorsoAndHead(lerp, leanFwd: -2f, yawTotal: partnerYawSign * 16f + slow * 5f, headPitch: 2f, headTilt: -2f);
                ApplyArm(false, new Vector3(24f, -14f, 64f), new Vector3(0f, -68f, 0f), new Vector3(swirl * 0.4f, 0f, swirl), FingerPose.CupGrip, lerp);
                ApplyArm(true,  new Vector3(-6f, -18f, -42f), new Vector3(0f, 26f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                return;
            }
            if (!isHostess && soloBehavior == 3 && prefersCubanCigar)
            {
                activeState = CabaretAnimStateName.Customer_SmokeCigar;
                activeHeldProp = HeldPropType.CubanCigar;
                // Smooth puff cycle: raise cigar to mouth (0..0.38), draw (0.38..0.55), lower & tilt head back to exhale (0.55..1.0)
                float cyc = Mathf.Repeat(t, 6.0f) / 6.0f;
                float raiseK = cyc < 0.25f ? Mathf.SmoothStep(0f, 1f, cyc / 0.25f)
                             : cyc < 0.50f ? 1f
                             : cyc < 0.72f ? Mathf.SmoothStep(1f, 0f, (cyc - 0.50f) / 0.22f)
                             : 0f;
                float exhaleK = (cyc >= 0.55f && cyc < 0.92f)
                    ? SmoothTrapezoid((cyc - 0.55f) / 0.37f, 0.30f, 0.40f)
                    : 0f;
                ApplyTorsoAndHead(lerp,
                    leanFwd: -3f - exhaleK * 4f,
                    yawTotal: partnerYawSign * 14f + slow * 4f,
                    headPitch: -4f * raiseK - 14f * exhaleK,
                    headTilt: slow * 2f);
                ApplyArm(false,
                    Vector3.Lerp(new Vector3(18f, -12f, 66f), new Vector3(54f, -22f, 38f), raiseK),
                    Vector3.Lerp(new Vector3(0f, -54f, 0f), new Vector3(0f, -108f, 0f), raiseK),
                    new Vector3(14f * raiseK, 0f, -22f * raiseK),
                    FingerPose.TwoFingerTap, lerp);
                ApplyArm(true, new Vector3(-6f, -18f, -42f), new Vector3(0f, 26f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                return;
            }
            if (!isHostess && soloBehavior == 4)
            {
                activeState = CabaretAnimStateName.Customer_LoosenTie_Relax;
                float tug = ComputeBurstEnvelope(t, 5.4f, 0.45f, 0.25f);
                ApplyTorsoAndHead(lerp, leanFwd: -4f, yawTotal: partnerYawSign * 8f + slow * 6f, headPitch: -4f * tug, headTilt: slow * 2f);
                ApplyArm(false, Vector3.Lerp(new Vector3(12f, -8f, 74f), new Vector3(42f, -22f, 44f), tug),
                    Vector3.Lerp(new Vector3(0f, -28f, 0f), new Vector3(0f, -96f, 0f), tug), Vector3.zero, FingerPose.PinchC, lerp);
                ApplyArm(true,  new Vector3(-6f, -18f, -42f), new Vector3(0f, 26f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
                return;
            }
            float glanceEnv = ComputeBurstEnvelope(t, 6.2f, 0.36f, 0.28f);
            float scanYaw = partnerYawSign * 12f + Mathf.Sin(t * 0.45f) * 14f * glanceEnv;
            ApplyTorsoAndHead(lerp, leanFwd: 2.0f + Mathf.Sin(t * 1.4f) * 1.0f, yawTotal: scanYaw, headPitch: glanceEnv * 2.0f, headTilt: slow * 1.4f);
            ApplyArm(true,  new Vector3(10f,  6f, -76f), new Vector3(0f,  24f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
            ApplyArm(false, new Vector3(10f, -6f,  76f), new Vector3(0f, -24f, 0f), Vector3.zero, FingerPose.Relaxed, lerp);
        }

        private static float SmoothTrapezoid(float norm01, float riseFrac, float fallFrac)
        {
            norm01 = Mathf.Clamp01(norm01);
            if (norm01 < riseFrac) return Mathf.SmoothStep(0f, 1f, norm01 / Mathf.Max(0.01f, riseFrac));
            if (norm01 > 1f - fallFrac) return Mathf.SmoothStep(0f, 1f, (1f - norm01) / Mathf.Max(0.01f, fallFrac));
            return 1f;
        }

        private static float ComputeBurstEnvelope(float clock, float period, float activeDuty, float rampFrac)
        {
            float cycle = Mathf.Repeat(clock / Mathf.Max(0.5f, period), 1f);
            if (cycle >= activeDuty) return 0f;
            return SmoothTrapezoid(cycle / Mathf.Max(0.05f, activeDuty), rampFrac, rampFrac);
        }

        private void ApplyTorsoAndHead(float lerp, float leanFwd, float yawTotal, float headPitch, float headTilt)
        {
            // VRM 0.0 local space: Spine leads, Chest follows, Neck & Head trail with 2026 organic overlap lag
            BlendBone(_spine, _spineRest, new Vector3(-leanFwd * 0.55f, yawTotal * 0.28f, 0f), lerp);
            BlendBone(_chest, _chestRest, new Vector3(-leanFwd * 0.45f, yawTotal * 0.24f, 0f), lerp * 0.88f);
            BlendBone(_neck,  _neckRest,  new Vector3(-headPitch * 0.30f, yawTotal * 0.16f, 0f), lerp * 0.72f);
            BlendBone(_head,  _headRest,  new Vector3(-headPitch * 0.70f, yawTotal * 0.32f, headTilt), lerp * 0.62f);
        }

        /// <summary>
        /// All 6 Classic Cabaret Club Hostess Hand Signals — 6 completely distinct silhouettes
        /// using clavicles, wrists, and finger poses so players read them visually with zero spoiler text!
        /// </summary>
        private void ApplyHostessHandSignal(int sigIdx, float s1, float s2, float passNorm, float lerp)
        {
            // Counter-rotate -26 deg from her +28 deg inward seated body so she glances cleanly toward the manager ONLY during her 2-pass signal!
            ApplyTorsoAndHead(lerp, leanFwd: 6f, yawTotal: -26f + s1 * 3f, headPitch: -2f + s1 * 2f, headTilt: 3.5f);

            switch (sigIdx)
            {
                case 0: // Guest Glass: Right arm raised HIGH above shoulder holding wide tumbler (CupGrip), 2 upward lifts + crisp wrist-flick
                    activeState = CabaretAnimStateName.Hostess_Signal_GuestGlass;
                    float lift = Mathf.Abs(s2) * 10f;
                    float flick = Mathf.Sin(Time.time * 9.0f) * 10f;
                    ApplyArm(false, new Vector3(52f + lift, -12f, -14f), new Vector3(0f, -68f - lift, 0f), new Vector3(flick, -18f, -20f + flick * 0.5f), FingerPose.CupGrip, lerp);
                    ApplyArm(true,  new Vector3(16f,  12f, -74f),        new Vector3(0f,  48f, 0f),        Vector3.zero,                 FingerPose.Relaxed, lerp);
                    break;

                case 1: // Ladies' Glass: Right hand delicate flute pinch at cheek height (pinky poised) + Left hand resting on chest/collarbone
                    activeState = CabaretAnimStateName.Hostess_Signal_LadysGlass;
                    float poise = s2 * 8f;
                    ApplyArm(false, new Vector3(44f + poise * 0.5f, -22f, 44f), new Vector3(0f, -94f - poise, 0f), new Vector3(-16f, 0f, -28f), FingerPose.FluteDelicate, lerp);
                    ApplyArm(true,  new Vector3(36f,  34f, -58f),               new Vector3(0f,  98f, 0f),         new Vector3(0f, 18f, 16f),   FingerPose.OpenFlat,      lerp);
                    break;

                case 2: // Ice: Single Right hand raised chest-high forward forming crisp "C" pinch (PinchC), pulsing forward twice; Left hand stays down
                    activeState = CabaretAnimStateName.Hostess_Signal_Ice;
                    float pulse = Mathf.Abs(s2) * 12f;
                    ApplyArm(false, new Vector3(46f + pulse, -16f, 46f), new Vector3(0f, -66f + pulse * 0.5f, 0f), new Vector3(0f, -40f, -18f), FingerPose.PinchC,  lerp);
                    ApplyArm(true,  new Vector3(16f,  12f, -74f),        new Vector3(0f,  48f, 0f),                Vector3.zero,                FingerPose.Relaxed, lerp);
                    break;

                case 3: // Ashtray: Left palm flat UP as tray at chest height + Right 2 fingers tapping downward onto left palm
                    activeState = CabaretAnimStateName.Hostess_Signal_Ashtray;
                    float tap = Mathf.Abs(s2) * 20f;
                    ApplyArm(true,  new Vector3(40f,  26f, -50f), new Vector3(0f,  74f, 0f),         new Vector3(150f, 0f, -10f), FingerPose.OpenFlat,     lerp);
                    ApplyArm(false, new Vector3(46f, -24f,  46f), new Vector3(0f, -80f - tap, 0f),   new Vector3(-15f, 0f, -12f + tap * 0.5f), FingerPose.TwoFingerTap, lerp);
                    break;

                case 4: // Menu: Elbows tucked neatly in front of waist; hands/wrists hinge open & closed like holding a compact menu booklet
                    activeState = CabaretAnimStateName.Hostess_Signal_Menu;
                    float openK = Mathf.Sin(passNorm * Mathf.PI); // 0 closed -> 1 open hands -> 0 closed
                    ApplyArm(true,  new Vector3(42f,  26f - openK * 4f, -54f), new Vector3(0f,  92f - openK * 10f, 0f), new Vector3(110f * openK,  openK * 14f, -8f), FingerPose.OpenFlat, lerp);
                    ApplyArm(false, new Vector3(42f, -26f + openK * 4f,  54f), new Vector3(0f, -92f + openK * 10f, 0f), new Vector3(110f * openK, -openK * 14f,  8f), FingerPose.OpenFlat, lerp);
                    break;

                default: // 5 = Towel (Oshibori): Both fists side-by-side at chest, wrists counter-twisting sharply
                    activeState = CabaretAnimStateName.Hostess_Signal_Towel;
                    float twist = s2 * 44f;
                    ApplyArm(true,  new Vector3(48f,  24f, -44f), new Vector3(0f,  82f, 0f), new Vector3( twist, 0f,  14f), FingerPose.Fist, lerp);
                    ApplyArm(false, new Vector3(48f, -24f,  44f), new Vector3(0f, -82f, 0f), new Vector3(-twist, 0f, -14f), FingerPose.Fist, lerp);
                    break;
            }
        }

        private void ApplyHospitalityBow(float t, float lerp)
        {
            _hips.localPosition = Vector3.Lerp(_hips.localPosition, _hipsRestPos, lerp);
            BlendBone(_hips,  _hipsRestRot, Vector3.zero, lerp);
            // Smooth animated 45-deg Japanese ojigi bow (anticipation -> deep bow hold -> smooth rise)
            float bowPhase = Mathf.Repeat(t * 0.42f, 1f);
            float bowCurve = bowPhase < 0.20f
                ? Mathf.SmoothStep(0f, 1f, bowPhase / 0.20f)
                : (bowPhase < 0.65f ? 1f : Mathf.SmoothStep(1f, 0f, (bowPhase - 0.65f) / 0.35f));
            ApplyTorsoAndHead(lerp, leanFwd: 4f + bowCurve * 34f, yawTotal: 0f, headPitch: 2f + bowCurve * 12f, headTilt: 0f);
            ApplyArm(true,  new Vector3(20f + bowCurve * 6f,  18f, -66f), new Vector3(0f,  66f, 0f), new Vector3(0f,  12f,  8f), FingerPose.OpenFlat, lerp);
            ApplyArm(false, new Vector3(20f + bowCurve * 6f, -18f,  66f), new Vector3(0f, -66f, 0f), new Vector3(0f, -12f, -8f), FingerPose.OpenFlat, lerp);
            BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3(0f, 0f, -1.5f), lerp);
            BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3(0f, 0f,  1.5f), lerp);
            BlendBone(_lLowerLeg, _lLowerLegRest, Vector3.zero, lerp);
            BlendBone(_rLowerLeg, _rLowerLegRest, Vector3.zero, lerp);
            BlendBone(_lFoot,     _lFootRest,     Vector3.zero, lerp);
            BlendBone(_rFoot,     _rFootRest,     Vector3.zero, lerp);
        }

        private void ApplyStaffAmbient(float t, float lerp, float fastLerp)
        {
            _hips.localPosition = Vector3.Lerp(_hips.localPosition, _hipsRestPos, lerp);
            BlendBone(_hips, _hipsRestRot, Vector3.zero, lerp);
            BlendBone(_lUpperLeg, _lUpperLegRest, new Vector3(0f, 0f, -2f), lerp);
            BlendBone(_rUpperLeg, _rUpperLegRest, new Vector3(0f, 0f,  2f), lerp);
            BlendBone(_lLowerLeg, _lLowerLegRest, Vector3.zero, lerp);
            BlendBone(_rLowerLeg, _rLowerLegRest, Vector3.zero, lerp);

            if (staffRole == StaffAnimRole.Bartender)
            {
                bool shakeCycle = Mathf.Repeat(t * 0.14f, 1f) < 0.55f;
                if (shakeCycle)
                {
                    activeState = CabaretAnimStateName.Bartender_ShakeCocktail;
                    float shake = Mathf.Sin(t * 15f) * 14f;
                    ApplyTorsoAndHead(fastLerp, leanFwd: 4f, yawTotal: Mathf.Sin(t * 2f) * 8f, headPitch: -4f, headTilt: Mathf.Sin(t * 2.5f) * 4f);
                    ApplyArm(true,  new Vector3(68f + shake,  24f, -40f), new Vector3(0f,  86f, 0f), Vector3.zero, FingerPose.CupGrip, fastLerp);
                    ApplyArm(false, new Vector3(68f + shake, -24f,  40f), new Vector3(0f, -86f, 0f), Vector3.zero, FingerPose.CupGrip, fastLerp);
                }
                else
                {
                    activeState = CabaretAnimStateName.Bartender_PolishGlass;
                    float polish = Mathf.Sin(t * 7f) * 10f;
                    ApplyTorsoAndHead(lerp, leanFwd: 5f, yawTotal: 6f, headPitch: 10f, headTilt: 3f);
                    ApplyArm(true,  new Vector3(42f,  22f, -52f), new Vector3(0f,  86f, 0f), Vector3.zero, FingerPose.FluteDelicate, lerp);
                    ApplyArm(false, new Vector3(44f, -22f + polish * 0.5f, 48f), new Vector3(0f, -92f + polish, 0f), Vector3.zero, FingerPose.OpenFlat, lerp);
                }
            }
            else
            {
                activeState = CabaretAnimStateName.FrontDesk_ClipboardGreet;
                float greetEnv = ComputeBurstEnvelope(t, 6.5f, 0.42f, 0.25f);
                ApplyTorsoAndHead(lerp, leanFwd: 3f + greetEnv * 24f, yawTotal: Mathf.Sin(t * 0.6f) * 10f, headPitch: 6f + greetEnv * 10f, headTilt: 0f);
                ApplyArm(true,  new Vector3(36f,  22f, -54f), new Vector3(0f,  82f, 0f), new Vector3(20f, 0f, 0f), FingerPose.OpenFlat, lerp);
                ApplyArm(false, Vector3.Lerp(new Vector3(14f, -8f, 74f), new Vector3(38f, -18f, 46f), greetEnv),
                    Vector3.Lerp(new Vector3(0f, -28f, 0f), new Vector3(0f, -64f, 0f), greetEnv), Vector3.zero, FingerPose.OpenFlat, lerp);
            }
        }

        private void SyncHeldProps()
        {
            if (_rHand == null) return;

            bool showGlass  = (activeHeldProp == HeldPropType.WhiskyGlass);
            bool showBottle = (activeHeldProp == HeldPropType.ChampagneBottle);
            bool showFlute  = (activeHeldProp == HeldPropType.ChampagneFlute);
            bool showCigar  = (activeHeldProp == HeldPropType.CubanCigar);

            if (showGlass && _handGlassProp == null)
            {
                if (handWhiskyTemplate != null)
                    _handGlassProp = BuildGripPropFromTemplate(handWhiskyTemplate, "CustomerHandWhiskyGlass", new Vector3(-0.050f, -0.024f, -0.020f), new Vector3(0f, -0.040f, 0f), 1.0f);
                else
                    _handGlassProp = CreateFallbackWhiskyGlassProp();
            }
            if (showBottle && _handBottleProp == null && handBottleTemplate != null)
                _handBottleProp = BuildGripPropFromTemplate(handBottleTemplate, "HostessHandChampagneBottle", new Vector3(-0.048f, -0.025f, -0.022f), Vector3.zero, 1.0f);
            if (showFlute && _handFluteProp == null && handFluteTemplate != null)
                _handFluteProp = BuildGripPropFromTemplate(handFluteTemplate, "HostessHandChampagneFlute", new Vector3(-0.048f, -0.022f, -0.020f), Vector3.zero, 1.0f);
            if (showCigar && _handCigarProp == null)
            {
                var cigarPrefab = Resources.Load<GameObject>("Props/Prop_CubanCigar");
                if (cigarPrefab != null)
                {
                    _handCigarProp = BuildGripPropFromTemplate(cigarPrefab, "CustomerHandCubanCigar", new Vector3(-0.048f, -0.018f, -0.016f), Vector3.zero, 1.0f);
                    // Attach subtle glowing ember + curling smoke wisp particle system at cigar tip
                    var tipGo = new GameObject("CigarSmokeWisp");
                    tipGo.transform.SetParent(_handCigarProp.transform, false);
                    tipGo.transform.localPosition = new Vector3(0f, 0.065f, 0f);
                    _cigarSmokePs = tipGo.AddComponent<ParticleSystem>();
                    var main = _cigarSmokePs.main;
                    main.loop = false;
                    main.playOnAwake = false;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.065f);
                    main.startColor = new Color(0.86f, 0.88f, 0.94f, 0.28f);
                    main.gravityModifier = -0.04f;
                    main.maxParticles = 24;
                    var em = _cigarSmokePs.emission;
                    em.rateOverTime = 5f;
                    var shape = _cigarSmokePs.shape;
                    shape.shapeType = ParticleSystemShapeType.Cone;
                    shape.angle = 14f;
                    shape.radius = 0.008f;
                }
            }
            if (_cigarSmokePs != null)
            {
                bool shouldSmoke = showCigar && activeState == CabaretAnimStateName.Customer_SmokeCigar;
                if (shouldSmoke && !_cigarSmokePs.isPlaying) _cigarSmokePs.Play();
                else if (!shouldSmoke && _cigarSmokePs.isPlaying) _cigarSmokePs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            if (_handGlassProp != null && _handGlassProp.activeSelf != showGlass)
                _handGlassProp.SetActive(showGlass);
            if (_handBottleProp != null)
            {
                if (showBottle)
                    _handBottleProp.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(90f, 128f, _pourTiltWeight));
                if (_handBottleProp.activeSelf != showBottle)
                    _handBottleProp.SetActive(showBottle);
            }
            if (_handFluteProp != null && _handFluteProp.activeSelf != showFlute)
                _handFluteProp.SetActive(showFlute);
            if (_handCigarProp != null && _handCigarProp.activeSelf != showCigar)
                _handCigarProp.SetActive(showCigar);

            if (!isHostess && wristWatchTemplate != null && _wristWatchProp == null && _lHand != null)
            {
                _wristWatchProp = Instantiate(wristWatchTemplate, _lHand, false);
                _wristWatchProp.name = "CustomerWristWatch";
                StripPropPhysics(_wristWatchProp);
                float invScale = 1f / Mathf.Max(0.25f, transform.lossyScale.x);
                _wristWatchProp.transform.localPosition = new Vector3(0.028f, 0.002f, -0.004f);
                _wristWatchProp.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                _wristWatchProp.transform.localScale = Vector3.one * invScale;
                _wristWatchProp.SetActive(true);
            }
        }

        private GameObject BuildGripPropFromTemplate(GameObject template, string propName, Vector3 gripLocalPos, Vector3 modelOffset, float desiredWorldScale)
        {
            var gripRoot = new GameObject(propName);
            gripRoot.transform.SetParent(_rHand, false);
            gripRoot.transform.localPosition = gripLocalPos;
            gripRoot.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            float invCharScale = desiredWorldScale / Mathf.Max(0.25f, transform.lossyScale.x);
            gripRoot.transform.localScale = Vector3.one * invCharScale;

            var child = Instantiate(template, gripRoot.transform, false);
            child.name = "Mesh";
            child.transform.localPosition = modelOffset;
            child.transform.localRotation = Quaternion.identity;
            child.transform.localScale = template.transform.localScale;
            StripPropPhysics(child);
            child.SetActive(true);
            foreach (var r in child.GetComponentsInChildren<Renderer>(true))
                r.enabled = true;
            return gripRoot;
        }

        private static void StripPropPhysics(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
        }

        private GameObject CreateFallbackWhiskyGlassProp()
        {
            var glassRoot = new GameObject("CustomerHandWhiskyGlass");
            glassRoot.transform.SetParent(_rHand, false);
            glassRoot.transform.localPosition = new Vector3(-0.055f, -0.025f, -0.025f);
            glassRoot.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var sh = Shader.Find("CabaretClub/URP/AnimeToon") ?? Shader.Find("Universal Render Pipeline/Lit");

            var rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rim.name = "GlassBody";
            var c1 = rim.GetComponent<Collider>(); if (c1 != null) Destroy(c1);
            rim.transform.SetParent(glassRoot.transform, false);
            rim.transform.localScale = new Vector3(0.082f, 0.058f, 0.082f);
            var r1 = rim.GetComponent<Renderer>();
            if (r1 != null)
            {
                var m1 = new Material(sh);
                m1.SetColor("_BaseColor", new Color(0.92f, 0.96f, 1.0f, 1f));
                if (m1.HasProperty("_SpecStrength")) m1.SetFloat("_SpecStrength", 0.65f);
                if (m1.HasProperty("_RimStrength")) m1.SetFloat("_RimStrength", 0.85f);
                r1.sharedMaterial = m1;
            }

            var liq = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            liq.name = "WhiskyCore";
            var c2 = liq.GetComponent<Collider>(); if (c2 != null) Destroy(c2);
            liq.transform.SetParent(glassRoot.transform, false);
            liq.transform.localPosition = new Vector3(0f, -0.012f, 0f);
            liq.transform.localScale = new Vector3(0.086f, 0.036f, 0.086f);
            var r2 = liq.GetComponent<Renderer>();
            if (r2 != null)
            {
                var m2 = new Material(sh);
                m2.SetColor("_BaseColor", new Color(0.96f, 0.58f, 0.12f, 1f));
                if (m2.HasProperty("_SpecStrength")) m2.SetFloat("_SpecStrength", 0.55f);
                r2.sharedMaterial = m2;
            }
            return glassRoot;
        }

        private void UpdateFacialExpressions(float t, float dt)
        {
            if (_faceSmr == null) return;

            float targetJoy = 0f, targetFun = 0f, targetAngry = 0f, targetSorrow = 0f, targetSurprised = 0f;
            float targetA = 0f, targetI = 0f, targetO = 0f;

            switch (activeState)
            {
                case CabaretAnimStateName.Fever_Cheer:
                case CabaretAnimStateName.Customer_Booth_Dance_Disco:
                case CabaretAnimStateName.Customer_Booth_Dance_Hype:
                case CabaretAnimStateName.Hostess_Champagne_Pop:
                case CabaretAnimStateName.Customer_HeartyLaugh:
                    targetJoy = 90f; targetA = 25f + Mathf.Abs(Mathf.Sin(t * 6f)) * 24f;
                    break;
                case CabaretAnimStateName.Hostess_Fever_Dance_BlowKiss:
                    targetJoy = 85f; targetFun = 40f;
                    targetO = Mathf.Repeat(t, 3.2f) > 2.2f ? 32f : 8f;
                    break;
                case CabaretAnimStateName.Hostess_LighterSpark:
                    targetFun = 55f; targetJoy = 30f;
                    break;
                case CabaretAnimStateName.Customer_Drink:
                    targetFun = 28f;
                    targetO = (_drinkTimer >= 2.25f) ? 16f : 0f;
                    break;
                case CabaretAnimStateName.Customer_Sheepish_Apology:
                    targetSorrow = 45f; targetFun = 20f;
                    break;
                case CabaretAnimStateName.VIP_CriticalAppraisal:
                    targetFun = currentMood >= 70f ? 50f : 0f; targetAngry = currentMood < 45f ? 55f : 0f;
                    break;
                case CabaretAnimStateName.Conversation_WhisperFlirt:
                    targetFun = 65f; targetJoy = 35f;
                    break;
                case CabaretAnimStateName.Customer_Drunk_Sway:
                    targetAngry = 55f; targetSorrow = 30f; targetO = 22f;
                    break;
                case CabaretAnimStateName.Customer_SmokeCigar:
                    targetFun = 35f;
                    targetO = (Mathf.Repeat(t, 6.0f) >= 2.2f && Mathf.Repeat(t, 6.0f) <= 5.0f) ? 38f : 12f;
                    break;
                case CabaretAnimStateName.Conversation_AnimatedStory:
                case CabaretAnimStateName.Hostess_Recoil_Rowdy:
                case CabaretAnimStateName.Hostess_Trouble_DefensiveStand:
                    targetSurprised = 75f; targetSorrow = 45f; targetO = 25f;
                    break;
                case CabaretAnimStateName.Hostess_Distressed_CoverFace:
                    targetSorrow = 85f;
                    break;
                case CabaretAnimStateName.Hostess_Checkout_Polite:
                    targetFun = 50f;
                    break;
                case CabaretAnimStateName.Customer_Troublemaker_TableSlam:
                case CabaretAnimStateName.Customer_Troublemaker_Agitated:
                case CabaretAnimStateName.Customer_Trouble_ConfrontStand:
                    targetAngry = 95f; targetO = 20f + Mathf.Abs(Mathf.Sin(t * 9f)) * 35f;
                    break;
                case CabaretAnimStateName.Customer_Unhappy_TurnAway:
                    targetSorrow = 55f; targetAngry = 30f;
                    break;
                case CabaretAnimStateName.React_Positive:
                    targetJoy = 90f; targetA = 20f;
                    break;
                case CabaretAnimStateName.React_Negative:
                    targetSorrow = 60f; targetAngry = 35f;
                    break;
                case CabaretAnimStateName.Customer_Happy_Turn:
                case CabaretAnimStateName.Customer_Toast:
                case CabaretAnimStateName.Hostess_Attend_Toast:
                    targetJoy = 65f;
                    break;
                case CabaretAnimStateName.Hostess_Attend_Pour:
                    targetFun = 45f;
                    break;
                case CabaretAnimStateName.Conversation_Talk:
                    targetFun = 40f;
                    float flap = Mathf.Max(0f, Mathf.Sin(t * 11f));
                    targetA = flap * 45f;
                    targetO = Mathf.Max(0f, Mathf.Cos(t * 7.5f)) * 22f;
                    targetI = Mathf.Max(0f, Mathf.Sin(t * 5.2f)) * 18f;
                    break;
                case CabaretAnimStateName.Conversation_Listen:
                case CabaretAnimStateName.Idle_Stand:
                case CabaretAnimStateName.Walk_Hostess:
                    targetFun = isHostess ? 32f : 18f;
                    break;
                case CabaretAnimStateName.Hostess_Signal_LadysGlass:
                case CabaretAnimStateName.Hostess_Signal_Menu:
                case CabaretAnimStateName.Hostess_Signal_GuestGlass:
                    targetFun = 30f;
                    break;
            }

            // Natural auto-blink every 2.8-5.5s (suppressed while eyes are squinted in Joy)
            float targetBlink = 0f;
            if (targetJoy < 50f)
            {
                if (_blinkPhase < 0f)
                {
                    _blinkTimer -= dt;
                    if (_blinkTimer <= 0f)
                    {
                        _blinkPhase = 0f;
                        _blinkTimer = Random.Range(2.8f, 5.5f);
                    }
                }
                else
                {
                    _blinkPhase += dt / 0.14f;
                    if (_blinkPhase >= 1f) _blinkPhase = -1f;
                    else targetBlink = Mathf.Sin(_blinkPhase * Mathf.PI) * 100f;
                }
            }

            float k = 1f - Mathf.Exp(-12f * dt);
            float kb = 1f - Mathf.Exp(-28f * dt);
            _wBlink     = Mathf.Lerp(_wBlink,     targetBlink,     kb);
            _wJoy       = Mathf.Lerp(_wJoy,       targetJoy,       k);
            _wFun       = Mathf.Lerp(_wFun,       targetFun,       k);
            _wAngry     = Mathf.Lerp(_wAngry,     targetAngry,     k);
            _wSorrow    = Mathf.Lerp(_wSorrow,    targetSorrow,    k);
            _wSurprised = Mathf.Lerp(_wSurprised, targetSurprised, k);
            _wMouthA    = Mathf.Lerp(_wMouthA,    targetA,         kb);
            _wMouthI    = Mathf.Lerp(_wMouthI,    targetI,         kb);
            _wMouthO    = Mathf.Lerp(_wMouthO,    targetO,         kb);

            SetBS(_bsBlink, _wBlink);
            SetBS(_bsJoy, _wJoy);
            SetBS(_bsFun, _wFun);
            SetBS(_bsAngry, _wAngry);
            SetBS(_bsSorrow, _wSorrow);
            SetBS(_bsSurprised, _wSurprised);
            SetBS(_bsMouthA, _wMouthA);
            SetBS(_bsMouthI, _wMouthI);
            SetBS(_bsMouthO, _wMouthO);
        }

        private void SetBS(int idx, float weight)
        {
            if (idx >= 0) _faceSmr.SetBlendShapeWeight(idx, weight);
        }
    }
}
