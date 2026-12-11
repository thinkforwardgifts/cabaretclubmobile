using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Drives 3D Customer and 3D Hostess walk-in/walk-out movement and booth lamp color
    /// based on TableController.currentState.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class Booth3DVisuals : MonoBehaviour
    {
        public TableController table;
        public ClubNPCMover customerMover;
        public ClubNPCMover[] customerVariantMovers; // Indexed by CustomerOutfitStyle (0=Suit..4=DesignerBlazer)
        public ClubNPCMover hostessMover;
        public Renderer lampRenderer;
        public GameObject tableDrinkProps; // Bottles, glasses & ice bucket on the 3D table
        public GameObject whiskyGlassPrefab;
        public GameObject wristWatchPrefab;

        private bool prevHasGuest = false;
        private bool prevHasHostess = false;
        private string prevHostessId = null;
        private bool prevRowdy = false;
        private float nextTableKickTime = 0f;
        private TableState lastLampState = (TableState)(-1);
        private MaterialPropertyBlock lampMpb;
        private ClubVFXManager cachedVfx;
        private CabaretClub.Core.ClubGameManager cachedGm;
        private CabaretVrmPoseDriver customerPose;
        private CabaretVrmPoseDriver hostessPose;
        private RuntimeAnimatorController _customerAnimCtrlTemplate;
        private ClubNPCMover _fallbackCustomerMover;
        private RuntimeAnimatorController _hostessAnimCtrlTemplate;
        private ClubNPCMover _fallbackHostessMover;
        private readonly System.Collections.Generic.Dictionary<int, ClubNPCMover> _archetypeMoverPool
            = new System.Collections.Generic.Dictionary<int, ClubNPCMover>();
        private readonly System.Collections.Generic.Dictionary<string, ClubNPCMover> _hostessModelPool
            = new System.Collections.Generic.Dictionary<string, ClubNPCMover>();
        private ClubNPCMover altHostessMover; // Dual-buffer mover so outgoing & incoming hostesses rotate simultaneously!
        private bool wavedForCheckout = false;
        private ParticleSystem feverCurrencyPs;
        private bool isClosingDismissal = false;

        // Cached tabletop renderers toggled 1-to-1 with character hand props (coasters & ice bucket remain on table!)
        private readonly System.Collections.Generic.List<Renderer> _customerTableGlassRenderers = new System.Collections.Generic.List<Renderer>();
        private readonly System.Collections.Generic.List<Renderer> _tableBottleRenderers = new System.Collections.Generic.List<Renderer>();
        private readonly System.Collections.Generic.List<Renderer> _hostessTableFluteRenderers = new System.Collections.Generic.List<Renderer>();
        private GameObject _propTemplatesRoot;
        private GameObject _handBottleTemplate;
        private GameObject _handFluteTemplate;
        private GameObject _handWhiskyTemplate;
        private bool _boothPropsDiscovered = false;
        private GameObject _dynamicBarPropInstance;
        private string _activeDynamicBarKey;

        // Cached tabletop props for rowdy troublemaker physics scatter + clean auto-reset
        private readonly System.Collections.Generic.List<(Transform tr, Vector3 localPos, Quaternion localRot, Rigidbody rb)> _tablePropCache
            = new System.Collections.Generic.List<(Transform, Vector3, Quaternion, Rigidbody)>();
        private bool _propsCached = false;
        private bool _propsScattered = false;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            lampMpb = new MaterialPropertyBlock();
            cachedVfx = ClubSceneServices.Get<ClubVFXManager>();
            cachedGm = ClubSceneServices.Get<CabaretClub.Core.ClubGameManager>();
            EnsureBoothPropTemplates();
            if (customerMover != null)
            {
                _fallbackCustomerMover = customerMover;
                var cAnim = customerMover.GetComponentInChildren<Animator>(true);
                if (cAnim != null) _customerAnimCtrlTemplate = cAnim.runtimeAnimatorController;
                customerPose = customerMover.GetComponent<CabaretVrmPoseDriver>();
                ApplyPropTemplatesToDriver(customerPose, isHostess: false);
            }
            if (customerVariantMovers != null)
            {
                for (int vi = 0; vi < customerVariantMovers.Length; vi++)
                {
                    if (customerVariantMovers[vi] != null)
                        ApplyPropTemplatesToDriver(customerVariantMovers[vi].GetComponent<CabaretVrmPoseDriver>(), isHostess: false);
                }
            }
            if (hostessMover != null)
            {
                _fallbackHostessMover = hostessMover;
                var hAnim = hostessMover.GetComponentInChildren<Animator>(true);
                if (hAnim != null) _hostessAnimCtrlTemplate = hAnim.runtimeAnimatorController;
                hostessPose = hostessMover.GetComponent<CabaretVrmPoseDriver>();
                ApplyPropTemplatesToDriver(hostessPose, isHostess: true);
                EnsureAltHostessMover();
            }
        }

        private ClubNPCMover EnsureAltHostessMover()
        {
            if (altHostessMover != null || hostessMover == null) return altHostessMover;
            var clone = Instantiate(hostessMover.gameObject, transform);
            clone.name = $"{hostessMover.gameObject.name}_SwapAlt";
            clone.SetActive(false);
            altHostessMover = clone.GetComponent<ClubNPCMover>();
            if (altHostessMover != null)
                ApplyPropTemplatesToDriver(altHostessMover.GetComponent<CabaretVrmPoseDriver>(), isHostess: true);
            return altHostessMover;
        }

        private void ApplyPropTemplatesToDriver(CabaretVrmPoseDriver driver, bool isHostess)
        {
            if (driver == null) return;
            EnsureBoothPropTemplates();
            if (isHostess)
                driver.SetCustomHandPropTemplates(null, _handBottleTemplate, _handFluteTemplate, null);
            else
                driver.SetCustomHandPropTemplates(_handWhiskyTemplate, null, null, wristWatchPrefab);
        }

        private void EnsureBoothPropTemplates()
        {
            if (_boothPropsDiscovered) return;
            _boothPropsDiscovered = true;

            _propTemplatesRoot = new GameObject("BoothHandPropTemplates");
            _propTemplatesRoot.transform.SetParent(transform, false);
            _propTemplatesRoot.SetActive(false);

            // 1. Locate Customer Tumbler on CocktailTable3D (whichever TumblerL/TumblerR sits closer to Customer -X side; keep Coaster visible!)
            var leftParts = new System.Collections.Generic.List<(Transform tr, Renderer r)>();
            var rightParts = new System.Collections.Generic.List<(Transform tr, Renderer r)>();
            float leftXSum = 0f, rightXSum = 0f;
            var allTransforms = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                var tr = allTransforms[i];
                if (tr == null || (tableDrinkProps != null && tr.IsChildOf(tableDrinkProps.transform))) continue;
                string n = tr.name;
                if (n.Contains("Coaster")) continue;
                var r = tr.GetComponent<Renderer>();
                if (r == null) continue;
                if (n.Contains("TumblerL"))
                {
                    leftParts.Add((tr, r));
                    leftXSum += transform.InverseTransformPoint(tr.position).x;
                }
                else if (n.Contains("TumblerR"))
                {
                    rightParts.Add((tr, r));
                    rightXSum += transform.InverseTransformPoint(tr.position).x;
                }
            }

            var custTumbler = leftParts;
            if (rightParts.Count > 0 && (leftParts.Count == 0 || (rightXSum / rightParts.Count) < (leftXSum / leftParts.Count)))
                custTumbler = rightParts;
            for (int i = 0; i < custTumbler.Count; i++)
                _customerTableGlassRenderers.Add(custTumbler[i].r);

            if (whiskyGlassPrefab != null)
                _handWhiskyTemplate = whiskyGlassPrefab;
            else if (custTumbler.Count > 0)
                _handWhiskyTemplate = BuildGroupedHandTemplate("HandWhiskyTemplate", custTumbler, custTumbler[0].tr.position, 1f);

            // 2. Locate Champagne Bottle & Hostess Flute inside TableDrinkProps (Champagne_Set)
            if (tableDrinkProps != null)
            {
                Transform bottleBody = null, bottleNeck = null;
                var fluteA = new System.Collections.Generic.List<(Transform tr, Renderer r)>();
                var fluteB = new System.Collections.Generic.List<(Transform tr, Renderer r)>();
                float fluteAX = 0f, fluteBX = 0f;

                for (int i = 0; i < tableDrinkProps.transform.childCount; i++)
                {
                    var ch = tableDrinkProps.transform.GetChild(i);
                    var r = ch.GetComponent<Renderer>();
                    if (ch.name == "ChampagneBody")
                    {
                        bottleBody = ch;
                        if (r != null) _tableBottleRenderers.Add(r);
                    }
                    else if (ch.name == "ChampagneNeck")
                    {
                        bottleNeck = ch;
                        if (r != null) _tableBottleRenderers.Add(r);
                    }
                    else if (ch.name.EndsWith("_0.14") && ch.name.StartsWith("Flute") && r != null)
                    {
                        fluteA.Add((ch, r));
                        fluteAX += transform.InverseTransformPoint(ch.position).x;
                    }
                    else if (ch.name.EndsWith("_0.3") && ch.name.StartsWith("Flute") && r != null)
                    {
                        fluteB.Add((ch, r));
                        fluteBX += transform.InverseTransformPoint(ch.position).x;
                    }
                }

                if (bottleBody != null)
                {
                    float propScale = tableDrinkProps.transform.localScale.x;
                    _handBottleTemplate = new GameObject("HandBottleTemplate");
                    _handBottleTemplate.transform.SetParent(_propTemplatesRoot.transform, false);
                    _handBottleTemplate.transform.localScale = Vector3.one * propScale;

                    CloneRendererChild(bottleBody, _handBottleTemplate.transform, Vector3.zero, Quaternion.identity);
                    if (bottleNeck != null)
                    {
                        Vector3 relNeck = Quaternion.Inverse(bottleBody.localRotation) * (bottleNeck.localPosition - bottleBody.localPosition);
                        CloneRendererChild(bottleNeck, _handBottleTemplate.transform, relNeck, Quaternion.identity);
                    }
                }

                // Pick the flute on Hostess side (highest booth-local X; fall back to fluteA)
                var hostFlute = fluteA;
                if (fluteB.Count > 0 && (fluteA.Count == 0 || (fluteBX / fluteB.Count) > (fluteAX / fluteA.Count)))
                    hostFlute = fluteB;
                if (hostFlute.Count > 0)
                {
                    Vector3 stemCenter = hostFlute[0].tr.position;
                    for (int i = 0; i < hostFlute.Count; i++)
                    {
                        _hostessTableFluteRenderers.Add(hostFlute[i].r);
                        if (hostFlute[i].tr.name.Contains("Stem"))
                            stemCenter = hostFlute[i].tr.position;
                    }
                    float propScale = tableDrinkProps.transform.localScale.x;
                    _handFluteTemplate = BuildGroupedHandTemplate("HandFluteTemplate", hostFlute, stemCenter, propScale);
                }
            }
        }

        private GameObject BuildGroupedHandTemplate(string rootName, System.Collections.Generic.List<(Transform tr, Renderer r)> parts, Vector3 worldAnchor, float childScale)
        {
            var root = new GameObject(rootName);
            root.transform.SetParent(_propTemplatesRoot.transform, false);
            root.transform.localScale = Vector3.one * childScale;
            Vector3 localAnchor = transform.InverseTransformPoint(worldAnchor);
            for (int i = 0; i < parts.Count; i++)
            {
                Vector3 localOffset = (transform.InverseTransformPoint(parts[i].tr.position) - localAnchor) / Mathf.Max(0.05f, childScale);
                CloneRendererChild(parts[i].tr, root.transform, localOffset, Quaternion.identity);
            }
            return root;
        }

        private static GameObject CloneRendererChild(Transform src, Transform parent, Vector3 localPos, Quaternion localRot)
        {
            var go = new GameObject(src.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = src.localScale;
            var mfSrc = src.GetComponent<MeshFilter>();
            var mrSrc = src.GetComponent<MeshRenderer>();
            if (mfSrc != null && mrSrc != null)
            {
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mfSrc.sharedMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = mrSrc.sharedMaterials;
            }
            return go;
        }

        private void ApplyHostessAppearance(ClubNPCMover mover, CabaretClub.Core.HostessData hostess)
        {
            if (mover == null || hostess == null) return;
            var recruit = CabaretClub.Core.RecruitRosterCatalog.FindById(hostess.id);
            if (recruit != null)
            {
                if (!mover.usesBespokeModel)
                    mover.ApplyHostessLook(recruit.fixedDressColor, recruit.fixedHairColor, recruit.fixedSkinColor);
            }
            else
            {
                if (!mover.usesBespokeModel)
                {
                    var (dressCol, hairCol) = GetHostessSignatureColors(hostess.id);
                    mover.ApplyHostessLook(dressCol, hairCol);
                }
            }
        }

        private static string ResolveHostessModelKey(CabaretClub.Core.HostessData hostess)
        {
            if (hostess == null) return null;
            var recruit = CabaretClub.Core.RecruitRosterCatalog.FindById(hostess.id);
            if (recruit != null && !string.IsNullOrEmpty(recruit.portraitKey) && recruit.portraitKey.StartsWith("arch_h"))
            {
                if (int.TryParse(recruit.portraitKey.Substring(6), out int hNum))
                {
                    int clamped = Mathf.Clamp(hNum, 1, 40);
                    return $"HostessModels_v2/arch_h{clamped:00}_v2";
                }
            }
            if (!string.IsNullOrEmpty(hostess.id))
            {
                string digits = "";
                for (int i = 0; i < hostess.id.Length; i++)
                {
                    if (char.IsDigit(hostess.id[i])) digits += hostess.id[i];
                }
                if (int.TryParse(digits, out int platNum) && platNum >= 1 && platNum <= 8)
                    return $"HostessModels_v2/Hostess_Plat_{platNum:00}_v2";
            }
            return null;
        }

        public void PrewarmShiftModels(System.Collections.Generic.List<CabaretClub.Core.HostessData> lineup)
        {
            if (lineup == null || lineup.Count == 0) return;
            for (int i = 0; i < lineup.Count; i++)
            {
                var h = lineup[i];
                if (h != null) SelectHostessMoverForHostess(h, null);
            }
        }

        private static float MeasureCharacterHeight(GameObject go)
        {
            if (go == null) return 0f;
            var rends = go.GetComponentsInChildren<Renderer>(true);
            bool hasBounds = false;
            Bounds combined = default;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null) continue;
                var b = rends[i].bounds;
                if (b.size.sqrMagnitude < 0.0001f) continue;
                if (!hasBounds) { combined = b; hasBounds = true; }
                else combined.Encapsulate(b);
            }
            return hasBounds ? combined.size.y : 0f;
        }

        private ClubNPCMover SelectHostessMoverForHostess(CabaretClub.Core.HostessData hostess, ClubNPCMover outgoing)
        {
            string modelKey = ResolveHostessModelKey(hostess);
            ClubNPCMover chosen = null;
            if (!string.IsNullOrEmpty(modelKey))
            {
                string slotKey = modelKey + "_A";
                if (_hostessModelPool.TryGetValue(slotKey, out var slotA) && slotA == outgoing)
                    slotKey = modelKey + "_B";

                if (!_hostessModelPool.TryGetValue(slotKey, out chosen) || chosen == null)
                {
                    var prefab = Resources.Load<GameObject>(modelKey);
                    if (prefab != null)
                    {
                        var clone = Instantiate(prefab, transform);
                        clone.name = $"Hostess3D_{hostess.id}_{slotKey[^1]}";
                        clone.transform.localPosition = new Vector3(0.56f, 0.24f, 0.84f);
                        clone.transform.localScale = Vector3.one;
                        float rawH = MeasureCharacterHeight(clone);
                        if (rawH > 0.5f)
                        {
                            float clampedH = Mathf.Clamp(rawH, 1.58f, 1.72f);
                            clone.transform.localScale = Vector3.one * (clampedH / rawH);
                        }
                        CabaretCharacterShaderHelper.ApplyAnimeToonShader(clone);

                        var vAnim = clone.GetComponent<Animator>();
                        if (vAnim == null) vAnim = clone.AddComponent<Animator>();
                        if (_hostessAnimCtrlTemplate != null)
                            vAnim.runtimeAnimatorController = _hostessAnimCtrlTemplate;

                        var vPose = clone.GetComponent<CabaretVrmPoseDriver>();
                        if (vPose == null) vPose = clone.AddComponent<CabaretVrmPoseDriver>();
                        vPose.isHostess = true;
                        if (modelKey.Contains("Hostess_Plat_"))
                            vPose.vrmFacingOffsetYaw = 0f;

                        chosen = clone.GetComponent<ClubNPCMover>();
                        if (chosen == null) chosen = clone.AddComponent<ClubNPCMover>();
                        chosen.isCustomer = false;
                        chosen.usesBespokeModel = true;

                        clone.SetActive(false);
                        _hostessModelPool[slotKey] = chosen;
                    }
                }
            }

            if (chosen == null)
            {
                chosen = (_fallbackHostessMover != null && _fallbackHostessMover != outgoing)
                    ? _fallbackHostessMover
                    : EnsureAltHostessMover();
            }

            foreach (var kv in _hostessModelPool)
            {
                if (kv.Value != null && kv.Value != chosen && kv.Value != outgoing && kv.Value.gameObject.activeSelf)
                    kv.Value.gameObject.SetActive(false);
            }
            if (_fallbackHostessMover != null && _fallbackHostessMover != chosen && _fallbackHostessMover != outgoing && _fallbackHostessMover.gameObject.activeSelf)
                _fallbackHostessMover.gameObject.SetActive(false);
            if (altHostessMover != null && altHostessMover != chosen && altHostessMover != outgoing && altHostessMover.gameObject.activeSelf)
                altHostessMover.gameObject.SetActive(false);

            hostessMover = chosen;
            hostessPose = chosen != null ? chosen.GetComponent<CabaretVrmPoseDriver>() : null;
            if (hostessPose != null)
                ApplyPropTemplatesToDriver(hostessPose, isHostess: true);
            if (chosen != null && hostess != null && hostess.IsHeadliner)
                CabaretClub.Core.Accessory3DApplier.ApplyAll(chosen.gameObject, hostess.id, hostess.GetEquippedAccessoryIds());
            return chosen;
        }

        private void Start()
        {
            if (table != null)
            {
                table.OnHandSignalCorrect += HandleHandSignalCorrect;
                table.OnHandSignalWrong   += HandleHandSignalWrong;
                table.OnHandSignalMissed  += HandleHandSignalMissed;
            }
        }

        private void OnDestroy()
        {
            if (table != null)
            {
                table.OnHandSignalCorrect -= HandleHandSignalCorrect;
                table.OnHandSignalWrong   -= HandleHandSignalWrong;
                table.OnHandSignalMissed  -= HandleHandSignalMissed;
            }
        }

        private void HandleHandSignalCorrect(TableController t)
        {
            if (hostessMover != null)
            {
                hostessMover.SetHostess3DAnim(true, false, -1);
                hostessMover.TriggerReaction("ReactPos");
                if (cachedVfx != null) cachedVfx.PlayPinkHeartsBurst(hostessMover.transform.position);
            }
            if (customerMover != null) customerMover.TriggerReaction("ReactPos");
            ShowBoothHudBonus("+♥", new Color(1f, 0.52f, 0.80f));
        }

        private void HandleHandSignalWrong(TableController t)
        {
            if (hostessMover != null)
            {
                hostessMover.SetHostess3DAnim(true, false, -1);
                if (cachedVfx != null) cachedVfx.PlayRedCrossBurst(hostessMover.transform.position);
            }
            if (customerMover != null) customerMover.TriggerReaction("ReactNeg");
            ShowBoothHudBonus("×", new Color(0.906f, 0.298f, 0.235f));
        }

        private void HandleHandSignalMissed(TableController t)
        {
            if (hostessMover != null)
            {
                hostessMover.SetHostess3DAnim(true, false, -1);
                if (cachedVfx != null) cachedVfx.PlayRedCrossBurst(hostessMover.transform.position);
            }
            if (customerMover != null) customerMover.TriggerReaction("ReactNeg");
            ShowBoothHudBonus("Missed!", new Color(0.906f, 0.298f, 0.235f));
        }

        private void ShowBoothHudBonus(string msg, Color col)
        {
            var huds = ClubSceneServices.GetAll<CabaretClub.UI.BoothWorldHUD>(true);
            for (int i = 0; i < huds.Length; i++)
            {
                if (huds[i] != null && huds[i].table == table)
                {
                    huds[i].ShowFloatingBonus(msg, col);
                    break;
                }
            }
        }

        public static (Color dress, Color hair) GetHostessSignatureColors(string id) => id switch
        {
            "h1" or "hos_01" => (new Color(0.88f, 0.44f, 0.58f), new Color(0.18f, 0.10f, 0.07f)), // Yuzuki: Blossom-Rose satin & warm espresso hair
            "h2" or "hos_02" => (new Color(0.10f, 0.24f, 0.62f), new Color(0.05f, 0.04f, 0.06f)), // Sakura: Sapphire velvet & silky jet-black hair
            "h3" or "hos_03" => (new Color(0.88f, 0.64f, 0.18f), new Color(0.42f, 0.18f, 0.09f)), // Hinata: Amber-Gold cocktail & chestnut-auburn hair
            "h4" or "hos_04" => (new Color(0.68f, 0.06f, 0.16f), new Color(0.24f, 0.06f, 0.10f)), // Reiko: Scarlet-Crimson satin & dark burgundy hair
            "h5" or "hos_05" => (new Color(0.92f, 0.54f, 0.48f), new Color(0.52f, 0.34f, 0.16f)), // Koharu: Coral-Peach idol gown & honey-brown hair
            "h6" or "hos_06" => (new Color(0.38f, 0.12f, 0.58f), new Color(0.08f, 0.07f, 0.16f)), // Ayaka: Royal-Violet gown & midnight-indigo hair
            "h7" or "hos_07" => (new Color(0.16f, 0.16f, 0.22f), new Color(0.05f, 0.04f, 0.05f)), // Charcoal lace & raven hair
            "h8" or "hos_08" => (new Color(0.86f, 0.74f, 0.42f), new Color(0.62f, 0.44f, 0.20f)), // Champagne gold & honey waves
            "h9" or "hos_09" => (new Color(0.08f, 0.48f, 0.54f), new Color(0.38f, 0.14f, 0.08f)), // Teal sequin & auburn hair
            "h10" or "hos_10"=> (new Color(0.78f, 0.30f, 0.46f), new Color(0.28f, 0.15f, 0.09f)), // Rose velvet & warm brown hair
            "h11" or "hos_11"=> (new Color(0.08f, 0.28f, 0.66f), new Color(0.06f, 0.05f, 0.06f)), // Cobalt couture & black hair
            "h12" or "hos_12"=> (new Color(0.78f, 0.82f, 0.90f), new Color(0.82f, 0.74f, 0.58f)), // Silver-frost gown & platinum blonde hair
            _                => (new Color(0.54f, 0.08f, 0.24f), new Color(0.07f, 0.04f, 0.03f))
        };

        private ClubNPCMover SelectCustomerMoverForCustomer(CabaretClub.Core.CustomerData customer)
        {
            bool isGolden = customer != null && customer.isGoldenCritic;
            int archIdx = isGolden ? 999 : (customer != null ? (int)customer.archetype : (int)CabaretClub.Core.CustomerArchetype.Businessman);

            if (!_archetypeMoverPool.TryGetValue(archIdx, out var chosen) || chosen == null)
            {
                var prefab = isGolden
                    ? Resources.Load<GameObject>("SpecialGuests/VIP_GoldJacket_Critic")
                    : Resources.Load<GameObject>($"CustomerModels/Cust_{archIdx:00}");
                if (prefab != null)
                {
                    var clone = Instantiate(prefab, transform);
                    clone.name = isGolden ? "Customer3D_VIP_GoldJacket_Critic" : $"Customer3D_{archIdx:00}_{customer.archetype}";
                    clone.transform.localPosition = new Vector3(-0.6f, 0.24f, 0.86f);
                    clone.transform.localScale = Vector3.one * 1.02f;
                    CabaretCharacterShaderHelper.ApplyAnimeToonShader(clone);

                    var vAnim = clone.GetComponent<Animator>();
                    if (vAnim == null) vAnim = clone.AddComponent<Animator>();
                    if (_customerAnimCtrlTemplate != null)
                        vAnim.runtimeAnimatorController = _customerAnimCtrlTemplate;

                    var vPose = clone.GetComponent<CabaretVrmPoseDriver>();
                    if (vPose == null) vPose = clone.AddComponent<CabaretVrmPoseDriver>();
                    vPose.isHostess = false;

                    chosen = clone.GetComponent<ClubNPCMover>();
                    if (chosen == null) chosen = clone.AddComponent<ClubNPCMover>();
                    chosen.isCustomer = true;
                    chosen.usesBespokeModel = true;

                    var vCharAnim = clone.GetComponent<CustomerCharacterAnimator>();
                    if (vCharAnim == null) vCharAnim = clone.AddComponent<CustomerCharacterAnimator>();
                    vCharAnim.table = table;

                    clone.SetActive(false);
                    _archetypeMoverPool[archIdx] = chosen;
                }
            }

            if (chosen == null)
                chosen = _fallbackCustomerMover != null ? _fallbackCustomerMover : customerMover;

            if (customerVariantMovers != null)
            {
                for (int i = 0; i < customerVariantMovers.Length; i++)
                {
                    var m = customerVariantMovers[i];
                    if (m != null && m != chosen && m.gameObject.activeSelf)
                        m.gameObject.SetActive(false);
                }
            }
            foreach (var kv in _archetypeMoverPool)
            {
                if (kv.Value != null && kv.Value != chosen && kv.Value.gameObject.activeSelf)
                    kv.Value.gameObject.SetActive(false);
            }
            if (_fallbackCustomerMover != null && _fallbackCustomerMover != chosen && _fallbackCustomerMover.gameObject.activeSelf)
                _fallbackCustomerMover.gameObject.SetActive(false);
            if (customerMover != null && customerMover != chosen && customerMover.gameObject.activeSelf)
                customerMover.gameObject.SetActive(false);

            customerMover = chosen;
            customerPose = chosen != null ? chosen.GetComponent<CabaretVrmPoseDriver>() : null;
            if (customerPose != null)
                ApplyPropTemplatesToDriver(customerPose, isHostess: false);
            return chosen;
        }

        /// <summary>
        /// Plays the shift-closing bow and exit sequence for both the seated customer and hostess
        /// without altering table state or awarding extra checkout payouts.
        /// </summary>
        public void TriggerClosingBowAndLeave()
        {
            isClosingDismissal = true;
            if (feverCurrencyPs != null && feverCurrencyPs.isPlaying)
                feverCurrencyPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            if (customerMover != null && customerMover.gameObject.activeInHierarchy)
                customerMover.BowAndLeaveClosing(0.85f);
            if (hostessMover != null && hostessMover.gameObject.activeInHierarchy)
                hostessMover.BowAndLeaveClosing(0.85f);
        }

        private void Update()
        {
            if (table == null) return;
            if (cachedGm == null) cachedGm = ClubSceneServices.Get<CabaretClub.Core.ClubGameManager>();
            if (cachedGm != null && cachedGm.isClosingShift)
            {
                if (feverCurrencyPs != null && feverCurrencyPs.isPlaying)
                    feverCurrencyPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                return;
            }
            if (isClosingDismissal) isClosingDismissal = false;

            bool hasGuest = table.currentState != TableState.Empty;
            bool hasHostess = table.assignedHostess != null && hasGuest;

            if (tableDrinkProps != null && tableDrinkProps.activeSelf != hasHostess)
                tableDrinkProps.SetActive(hasHostess);

            SyncDynamicBarStockProp(hasGuest);

            if ((customerMover != null || _fallbackCustomerMover != null || (customerVariantMovers != null && customerVariantMovers.Length > 0)) && hasGuest != prevHasGuest)
            {
                if (hasGuest)
                {
                    var activeCust = SelectCustomerMoverForCustomer(table.currentCustomer);
                    if (activeCust != null)
                    {
                        if (table.currentCustomer != null)
                        {
                            activeCust.ApplyCustomerLook(table.currentCustomer);
                            var cAnim = activeCust.GetComponent<CustomerCharacterAnimator>();
                            if (cAnim != null) cAnim.ConfigureForCustomer(table.currentCustomer);
                        }
                        activeCust.WalkToSeat(transform, new Vector3(-0.52f, 0f, 0.72f), () =>
                        {
                            if (table != null) table.OnGuestFinishedWalkIn();
                        });
                    }
                }
                else
                {
                    if (customerMover != null) customerMover.WalkOut();
                    if (_propsScattered) ResetTableProps();
                    prevRowdy = false;
                }
                prevHasGuest = hasGuest;
            }

            string currentHostessId = hasHostess ? table.assignedHostess.id : null;
            if ((hostessMover != null || _fallbackHostessMover != null) && (hasHostess != prevHasHostess || (hasHostess && currentHostessId != prevHostessId)))
            {
                if (hasHostess)
                {
                    bool isDirectRotation = prevHasHostess && !string.IsNullOrEmpty(prevHostessId);
                    var outgoing = isDirectRotation ? hostessMover : null;
                    var incoming = SelectHostessMoverForHostess(table.assignedHostess, outgoing);
                    if (isDirectRotation && outgoing != null && outgoing != incoming)
                    {
                        outgoing.SetHostess3DAnim(false, false, -1);
                        outgoing.WalkOut();
                    }

                    ApplyHostessAppearance(hostessMover, table.assignedHostess);
                    var seatMover = hostessMover;
                    hostessMover.WalkToSeat(transform, new Vector3(0.50f, 0f, 0.74f), () =>
                    {
                        if (seatMover == hostessMover)
                            seatMover.TriggerReaction("ReactPos");
                    });

                    if (cachedVfx == null) cachedVfx = ClubSceneServices.Get<ClubVFXManager>();
                    if (cachedVfx != null)
                    {
                        cachedVfx.PlayBoothSparkle(transform.position, isDirectRotation ? new Color(1f, 0.55f, 0.85f) : new Color(1f, 0.85f, 0.2f));
                        if (isDirectRotation && table.currentMatchScore >= 76f)
                            cachedVfx.PlayPinkHeartsBurst(transform.position + new Vector3(0.50f, 0f, 0.74f));
                    }
                    if (customerMover != null)
                        customerMover.TriggerReaction(table.currentMatchScore >= 60f ? "ReactPos" : "ReactNeg");
                }
                else
                {
                    hostessMover.SetHostess3DAnim(false, false, -1);
                    hostessMover.WalkOut();
                }
                prevHasHostess = hasHostess;
                prevHostessId = currentHostessId;
            }

            // Drive live 3D skeletal animations & conversational social facing for BOTH Customer and Hostess!
            // Keep Fever out of skeletal overrides so normal conversation, drinks & hand signals play naturally;
            // Fever instead spawns swirling airborne currency VFX around ONLY the Fever-activated tables!
            bool fever = hasGuest && cachedGm != null && cachedGm.isFeverActive && table.isInFever;
            int seed = table.tableNumber;

            if (fever)
            {
                if (cachedVfx == null) cachedVfx = ClubSceneServices.Get<ClubVFXManager>();
                if (feverCurrencyPs == null && cachedVfx != null)
                    feverCurrencyPs = cachedVfx.CreateBoothCurrencySystem(transform);
                if (feverCurrencyPs != null && !feverCurrencyPs.isPlaying)
                    feverCurrencyPs.Play();
            }
            else if (feverCurrencyPs != null && feverCurrencyPs.isPlaying)
            {
                feverCurrencyPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            if (customerMover != null && hasGuest)
            {
                // Strictly decouple Troublemaker Rowdy events from low-mood Unhappy_TurnAway!
                bool rowdy = table.isRowdyEvent;
                customerMover.SetAnimStates(hasHostess, rowdy, false);
                if (customerPose == null) customerPose = customerMover.GetComponent<CabaretVrmPoseDriver>();
                if (customerPose != null)
                {
                    customerPose.hasPartnerAtTable = hasHostess;
                    customerPose.currentMood = table.customerMood;
                    customerPose.isWaitingImpatient = (table.currentState == TableState.WaitingForHostess && !table.isGuestWalkingIn && table.patienceRemaining <= 12f);
                    customerPose.tableSeed = seed;
                }

                // Rowdy troublemaker physically kicks / knocks tabletop glasses & bottles + crimson distress burst!
                if (table.isRowdyEvent)
                {
                    if (!prevRowdy && cachedVfx != null)
                        cachedVfx.PlayDistressBurst(transform.position);
                    if (!prevRowdy || Time.time >= nextTableKickTime)
                    {
                        KickTablePropsWithPhysics();
                        nextTableKickTime = Time.time + 1.45f;
                    }
                }
                else if (prevRowdy || _propsScattered)
                {
                    ResetTableProps();
                }
                prevRowdy = table.isRowdyEvent;

                bool shouldWave = table.currentState == TableState.ReadyToCheckout ||
                                  (table.currentState == TableState.WaitingForHostess && !table.isGuestWalkingIn && table.patienceRemaining <= 8f);
                if (shouldWave && !wavedForCheckout)
                {
                    wavedForCheckout = true;
                    customerMover.TriggerReaction("Wave");
                }
                else if (!shouldWave)
                {
                    wavedForCheckout = false;
                }
            }

            if (hostessMover != null && hasHostess)
            {
                int sigIdx = (table.currentState == TableState.NeedsAttention && table.activeSignal.HasValue)
                    ? (int)table.activeSignal.Value
                    : -1;
                hostessMover.SetHostess3DAnim(true, false, sigIdx);
                if (hostessPose == null) hostessPose = hostessMover.GetComponent<CabaretVrmPoseDriver>();
                if (hostessPose != null)
                {
                    hostessPose.hasPartnerAtTable = hasGuest;
                    hostessPose.currentMood = table.customerMood;
                    hostessPose.isPartnerRowdy = table.isRowdyEvent;
                    hostessPose.isReadyToCheckout = (table.currentState == TableState.ReadyToCheckout);
                    hostessPose.isGeneralAssist = (table.currentState == TableState.NeedsAttention && !table.isRowdyEvent && !table.activeSignal.HasValue && table.activeDrinkOrder != null);
                    hostessPose.useDirectHandSignalIdx = true;
                    hostessPose.activeHandSignalIdx = sigIdx;
                    hostessPose.tableSeed = seed;
                }
            }

            if (lampRenderer != null)
            {
                bool isUrgent = table.currentState == TableState.NeedsAttention || table.currentState == TableState.ReadyToCheckout;
                if (table.currentState != lastLampState || isUrgent || fever)
                {
                    lastLampState = table.currentState;
                    float pulse = (isUrgent || fever) ? (0.5f + 0.5f * Mathf.Sin(Time.time * (table.isRowdyEvent ? 9f : 5.5f))) : 0f;
                    Color lampColor = table.currentState switch
                    {
                        TableState.WaitingForHostess => new Color(1.00f, 0.86f, 0.44f),
                        TableState.NeedsAttention    => table.isRowdyEvent
                            ? Color.Lerp(new Color(1.00f, 0.18f, 0.22f), new Color(1.00f, 0.62f, 0.22f), pulse)
                            : Color.Lerp(new Color(0.20f, 0.88f, 1.00f), new Color(0.98f, 0.42f, 0.88f), pulse),
                        TableState.ReadyToCheckout   => Color.Lerp(new Color(0.24f, 0.96f, 0.62f), new Color(1.00f, 0.86f, 0.30f), pulse),
                        TableState.ActiveService     => fever
                            ? Color.Lerp(new Color(1.00f, 0.36f, 0.82f), new Color(1.00f, 0.86f, 0.32f), pulse)
                            : new Color(1.00f, 0.78f, 0.44f),
                        _                            => new Color(0.56f, 0.40f, 0.24f)
                    };
                    float emIntensity = table.currentState == TableState.Empty ? 0.6f
                                      : (isUrgent || fever) ? Mathf.Lerp(1.8f, 3.0f, pulse)
                                      : 1.55f;
                    if (lampMpb == null) lampMpb = new MaterialPropertyBlock();
                    lampRenderer.GetPropertyBlock(lampMpb);
                    lampMpb.SetColor(BaseColorId, lampColor);
                    lampMpb.SetColor(EmissionColorId, lampColor * emIntensity);
                    lampRenderer.SetPropertyBlock(lampMpb);
                }
            }
        }

        private void EnsureTablePropsCached()
        {
            if (_propsCached || tableDrinkProps == null) return;
            _propsCached = true;

            // Invisible tabletop collider so knocked bottles & glasses tumble across the marble surface instead of falling through
            var tablePlane = new GameObject("TabletopPhysicsSurface");
            tablePlane.transform.SetParent(tableDrinkProps.transform, false);
            tablePlane.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            var col = tablePlane.AddComponent<BoxCollider>();
            col.size = new Vector3(1.55f, 0.04f, 0.95f);

            for (int i = 0; i < tableDrinkProps.transform.childCount; i++)
            {
                var ch = tableDrinkProps.transform.GetChild(i);
                if (ch.name == "TabletopPhysicsSurface") continue;
                if (ch.GetComponentInChildren<Renderer>() == null) continue;

                if (ch.GetComponent<Collider>() == null)
                {
                    var bc = ch.gameObject.AddComponent<BoxCollider>();
                    bc.size = new Vector3(0.10f, 0.16f, 0.10f);
                    bc.center = new Vector3(0f, 0.08f, 0f);
                }
                var rb = ch.GetComponent<Rigidbody>();
                if (rb == null) rb = ch.gameObject.AddComponent<Rigidbody>();
                rb.mass = 0.25f;
                rb.linearDamping = 1.2f;
                rb.angularDamping = 1.0f;
                rb.isKinematic = true;
                rb.useGravity = true;

                _tablePropCache.Add((ch, ch.localPosition, ch.localRotation, rb));
            }
        }

        private void KickTablePropsWithPhysics()
        {
            if (tableDrinkProps == null || !tableDrinkProps.activeInHierarchy) return;
            EnsureTablePropsCached();
            if (_tablePropCache.Count == 0) return;

            _propsScattered = true;
            foreach (var item in _tablePropCache)
            {
                if (item.rb == null) continue;
                item.rb.isKinematic = false;
                Vector3 kickDir = new Vector3(Random.Range(-1.1f, 1.3f), Random.Range(0.9f, 1.8f), Random.Range(-0.9f, 0.7f));
                item.rb.AddForce(kickDir * Random.Range(0.45f, 0.95f), ForceMode.Impulse);
                item.rb.AddTorque(Random.insideUnitSphere * Random.Range(1.2f, 2.8f), ForceMode.Impulse);
            }

            if (CabaretClub.Audio.ClubAudioEvents.Instance != null)
                CabaretClub.Audio.ClubAudioEvents.Instance.PlayGlassClink();
        }

        private void LateUpdate()
        {
            // Keep tabletop glassware / champagne bottle hidden cleanly ONLY while held in hand (restores to table coaster/cooler!)
            bool custHoldingGlass = !_propsScattered && customerPose != null && customerPose.gameObject.activeInHierarchy &&
                                    customerPose.activeHeldProp == HeldPropType.WhiskyGlass;
            SetRenderersVisible(_customerTableGlassRenderers, !custHoldingGlass);

            bool hostHoldingBottle = !_propsScattered && hostessPose != null && hostessPose.gameObject.activeInHierarchy &&
                                     hostessPose.activeHeldProp == HeldPropType.ChampagneBottle;
            SetRenderersVisible(_tableBottleRenderers, !hostHoldingBottle);

            bool hostHoldingFlute = !_propsScattered && hostessPose != null && hostessPose.gameObject.activeInHierarchy &&
                                    hostessPose.activeHeldProp == HeldPropType.ChampagneFlute;
            SetRenderersVisible(_hostessTableFluteRenderers, !hostHoldingFlute);
        }

        private void SyncDynamicBarStockProp(bool hasGuest)
        {
            if (!hasGuest || table == null || table.currentCustomer == null)
            {
                if (_dynamicBarPropInstance != null)
                {
                    Destroy(_dynamicBarPropInstance);
                    _dynamicBarPropInstance = null;
                }
                _activeDynamicBarKey = null;
                if (customerPose != null) customerPose.prefersCubanCigar = false;
                return;
            }

            string desiredKey = table.servedBarItemId;
            var tier = table.currentCustomer.tier;
            if (string.IsNullOrEmpty(desiredKey))
            {
                if (tier == CustomerTier.VIP || tier == CustomerTier.MegaRich)
                    desiredKey = (table.tableNumber % 2 == 0) ? "champagne" : "cuban";
                else if (tier == CustomerTier.Wealthy)
                    desiredKey = (table.tableNumber % 2 == 0) ? "tequila" : "wine";
            }

            if (customerPose != null)
                customerPose.prefersCubanCigar = desiredKey == "cuban" || desiredKey == "clove" || tier == CustomerTier.VIP || tier == CustomerTier.MegaRich;

            if (desiredKey == _activeDynamicBarKey)
            {
                if (_dynamicBarPropInstance != null && (_activeDynamicBarKey == "cuban"))
                {
                    bool guestHoldingCigar = customerPose != null && customerPose.gameObject.activeInHierarchy &&
                                             customerPose.activeHeldProp == HeldPropType.CubanCigar;
                    if (_dynamicBarPropInstance.activeSelf == guestHoldingCigar)
                        _dynamicBarPropInstance.SetActive(!guestHoldingCigar);
                }
                return;
            }

            if (_dynamicBarPropInstance != null)
            {
                Destroy(_dynamicBarPropInstance);
                _dynamicBarPropInstance = null;
            }
            _activeDynamicBarKey = desiredKey;
            if (string.IsNullOrEmpty(desiredKey)) return;

            string resPath = desiredKey switch
            {
                "sake"      => "Props/Prop_Bar_JunmaiSake",
                "wine"      => "Props/Prop_Bar_VintageWine",
                "tequila"   => "Props/Prop_Bar_GoldTequila",
                "champagne" => "Props/Prop_Bar_DomChampagne",
                "clove"     => "Props/Prop_Bar_CloveCigars",
                "cuban"     => "Props/Prop_CubanCigar",
                _           => null
            };
            if (string.IsNullOrEmpty(resPath)) return;

            var prefab = Resources.Load<GameObject>(resPath);
            if (prefab == null) return;

            Transform parent = tableDrinkProps != null ? tableDrinkProps.transform : transform;
            _dynamicBarPropInstance = Instantiate(prefab, parent, false);
            _dynamicBarPropInstance.name = $"DynamicBarStock_{desiredKey}";
            if (desiredKey == "cuban" || desiredKey == "clove")
            {
                _dynamicBarPropInstance.transform.localPosition = new Vector3(-0.16f, 0.02f, -0.08f);
                _dynamicBarPropInstance.transform.localRotation = Quaternion.Euler(0f, 32f, 0f);
                _dynamicBarPropInstance.transform.localScale = Vector3.one * 0.95f;
            }
            else
            {
                _dynamicBarPropInstance.transform.localPosition = new Vector3(0.06f, 0.01f, 0.10f);
                _dynamicBarPropInstance.transform.localRotation = Quaternion.identity;
                _dynamicBarPropInstance.transform.localScale = Vector3.one * 0.92f;
                CabaretClub.Audio.ClubAudioEvents.Instance?.PlayBarStockBottleClink();
            }
        }

        private static void SetRenderersVisible(System.Collections.Generic.List<Renderer> renderers, bool visible)
        {
            for (int i = 0; i < renderers.Count; i++)
            {
                if (renderers[i] != null && renderers[i].enabled != visible)
                    renderers[i].enabled = visible;
            }
        }

        private void ResetTableProps()
        {
            _propsScattered = false;
            foreach (var item in _tablePropCache)
            {
                if (item.tr == null || item.rb == null) continue;
                item.rb.isKinematic = true;
                item.tr.localPosition = item.localPos;
                item.tr.localRotation = item.localRot;
            }
        }
    }
}
