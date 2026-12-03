using UnityEngine;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Drives 3D Customer and 3D Hostess walk-in/walk-out movement and booth lamp color
    /// based on TableController.currentState.
    /// </summary>
    public class Booth3DVisuals : MonoBehaviour
    {
        public TableController table;
        public ClubNPCMover customerMover;
        public ClubNPCMover hostessMover;
        public Renderer lampRenderer;
        public GameObject tableDrinkProps; // Bottles, glasses & ice bucket on the 3D table

        private bool prevHasGuest = false;
        private bool prevHasHostess = false;
        private bool prevRowdy = false;
        private float nextTableKickTime = 0f;
        private TableState lastLampState = (TableState)(-1);
        private MaterialPropertyBlock lampMpb;
        private ClubVFXManager cachedVfx;
        private CabaretClub.Core.ClubGameManager cachedGm;
        private CabaretVrmPoseDriver customerPose;
        private CabaretVrmPoseDriver hostessPose;
        private bool wavedForCheckout = false;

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
            cachedVfx = FindAnyObjectByType<ClubVFXManager>();
            cachedGm = FindAnyObjectByType<CabaretClub.Core.ClubGameManager>();
            if (customerMover != null) customerPose = customerMover.GetComponent<CabaretVrmPoseDriver>();
            if (hostessMover != null)  hostessPose  = hostessMover.GetComponent<CabaretVrmPoseDriver>();
        }

        private void Start()
        {
            if (table != null)
                table.OnHandSignalCorrect += HandleHandSignalCorrect;
        }

        private void OnDestroy()
        {
            if (table != null)
                table.OnHandSignalCorrect -= HandleHandSignalCorrect;
        }

        private void HandleHandSignalCorrect(TableController t)
        {
            if (hostessMover != null) { hostessMover.SetHostess3DAnim(true, false, -1); hostessMover.TriggerReaction("ReactPos"); }
            if (customerMover != null) customerMover.TriggerReaction("ReactPos");
        }

        private static (Color dress, Color hair) GetHostessSignatureColors(string id) => id switch
        {
            "h1" => (new Color(0.10f, 0.22f, 0.56f), new Color(0.06f, 0.04f, 0.03f)), // Sakura: Sapphire velvet
            "h2" => (new Color(0.06f, 0.36f, 0.22f), new Color(0.10f, 0.06f, 0.04f)), // Emerald velvet
            "h3" => (new Color(0.34f, 0.10f, 0.48f), new Color(0.05f, 0.04f, 0.05f)), // Royal violet
            "h4" => (new Color(0.76f, 0.44f, 0.48f), new Color(0.22f, 0.14f, 0.08f)), // Rose gold
            "h5" => (new Color(0.62f, 0.06f, 0.14f), new Color(0.05f, 0.03f, 0.03f)), // Reiko: Scarlet satin
            "h8" => (new Color(0.78f, 0.64f, 0.36f), new Color(0.18f, 0.12f, 0.06f)), // Kaguya: Champagne gold
            _    => (new Color(0.54f, 0.08f, 0.24f), new Color(0.07f, 0.04f, 0.03f))
        };

        private void Update()
        {
            if (table == null) return;

            bool hasGuest = table.currentState != TableState.Empty;
            bool hasHostess = table.assignedHostess != null && hasGuest;

            if (tableDrinkProps != null && tableDrinkProps.activeSelf != hasHostess)
                tableDrinkProps.SetActive(hasHostess);

            if (customerMover != null && hasGuest != prevHasGuest)
            {
                if (hasGuest)
                {
                    if (table.currentCustomer != null)
                    {
                        customerMover.ApplySuitColor(table.currentCustomer.SuitColor);
                        var cAnim = customerMover.GetComponent<CustomerCharacterAnimator>();
                        if (cAnim != null) cAnim.ConfigureForCustomer(table.currentCustomer);
                    }
                    customerMover.WalkToSeat(transform, new Vector3(-0.58f, 0f, 0.86f), () =>
                    {
                        if (table != null) table.OnGuestFinishedWalkIn();
                    });
                }
                else
                {
                    customerMover.WalkOut();
                    if (_propsScattered) ResetTableProps();
                    prevRowdy = false;
                }
                prevHasGuest = hasGuest;
            }

            if (hostessMover != null && hasHostess != prevHasHostess)
            {
                if (hasHostess)
                {
                    if (table.assignedHostess != null)
                    {
                        var recruit = CabaretClub.Core.RecruitRosterCatalog.FindById(table.assignedHostess.id);
                        if (recruit != null)
                        {
                            // Non-Platinum Recruit: fixed signature dress & hair color
                            hostessMover.ApplyHostessLook(recruit.fixedDressColor, recruit.fixedHairColor);
                        }
                        else
                        {
                            var (dressCol, hairCol) = GetHostessSignatureColors(table.assignedHostess.id);
                            hostessMover.ApplyHostessLook(dressCol, hairCol);
                            // Platinum Hostess: permanently apply all equipped Dressing Room items (dress, hair, makeup, tiara, glasses, earrings, necklace)!
                            CabaretClub.Customization.PlatinumWardrobeCatalog.ApplyPermanentLookTo3D(hostessMover.gameObject, table.assignedHostess.id);
                        }
                    }
                    hostessMover.WalkToSeat(transform, new Vector3(0.54f, 0f, 0.82f));
                    hostessMover.TriggerReaction("ReactPos");
                    if (cachedVfx != null) cachedVfx.PlayBoothSparkle(transform.position, new Color(1f, 0.85f, 0.2f));
                    if (customerMover != null)
                        customerMover.TriggerReaction(table.currentMatchScore >= 62f ? "ReactPos" : "ReactNeg");
                }
                else
                {
                    hostessMover.SetHostess3DAnim(false, false, -1);
                    hostessMover.WalkOut();
                }
                prevHasHostess = hasHostess;
            }

            // Drive live 3D skeletal animations & conversational social facing for BOTH Customer and Hostess!
            bool fever = cachedGm != null && cachedGm.isFeverActive;
            int seed = table.tableNumber;

            if (customerMover != null && hasGuest)
            {
                bool angry = table.isRowdyEvent || (hasHostess && table.customerMood < 32f);
                customerMover.SetAnimStates(hasHostess, angry, fever);
                if (customerPose == null) customerPose = customerMover.GetComponent<CabaretVrmPoseDriver>();
                if (customerPose != null)
                {
                    customerPose.hasPartnerAtTable = hasHostess;
                    customerPose.currentMood = table.customerMood;
                    customerPose.tableSeed = seed;
                }

                // Rowdy troublemaker physically kicks / knocks tabletop glasses & bottles!
                if (table.isRowdyEvent)
                {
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
                hostessMover.SetHostess3DAnim(true, fever, sigIdx);
                if (hostessPose == null) hostessPose = hostessMover.GetComponent<CabaretVrmPoseDriver>();
                if (hostessPose != null)
                {
                    hostessPose.hasPartnerAtTable = hasGuest;
                    hostessPose.currentMood = table.customerMood;
                    hostessPose.isPartnerRowdy = table.isRowdyEvent;
                    hostessPose.tableSeed = seed;
                }
            }

            if (lampRenderer != null && table.currentState != lastLampState)
            {
                lastLampState = table.currentState;
                // Keep all 3D table lamps strictly within warm 2650K-2900K practical tungsten palette (no neon cyan!)
                Color lampColor = table.currentState switch
                {
                    TableState.WaitingForHostess => new Color(1.00f, 0.84f, 0.48f),
                    TableState.NeedsAttention    => new Color(1.00f, 0.76f, 0.18f),
                    TableState.ReadyToCheckout   => new Color(1.00f, 0.70f, 0.20f),
                    TableState.ActiveService     => new Color(1.00f, 0.80f, 0.44f),
                    _                            => new Color(0.65f, 0.48f, 0.25f)
                };
                lampRenderer.GetPropertyBlock(lampMpb);
                lampMpb.SetColor(BaseColorId, lampColor);
                lampMpb.SetColor(EmissionColorId, lampColor * (table.currentState == TableState.Empty ? 0.6f : 1.8f));
                lampRenderer.SetPropertyBlock(lampMpb);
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
