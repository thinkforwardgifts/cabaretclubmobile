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
        private string prevHostessId = null;
        private bool prevRowdy = false;
        private float nextTableKickTime = 0f;
        private TableState lastLampState = (TableState)(-1);
        private MaterialPropertyBlock lampMpb;
        private ClubVFXManager cachedVfx;
        private CabaretClub.Core.ClubGameManager cachedGm;
        private CabaretVrmPoseDriver customerPose;
        private CabaretVrmPoseDriver hostessPose;
        private ClubNPCMover altHostessMover; // Dual-buffer mover so outgoing & incoming hostesses rotate simultaneously!
        private bool wavedForCheckout = false;
        private ParticleSystem feverCurrencyPs;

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
            if (hostessMover != null)
            {
                hostessPose = hostessMover.GetComponent<CabaretVrmPoseDriver>();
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
            return altHostessMover;
        }

        private void ApplyHostessAppearance(ClubNPCMover mover, CabaretClub.Core.HostessData hostess)
        {
            if (mover == null || hostess == null) return;
            var recruit = CabaretClub.Core.RecruitRosterCatalog.FindById(hostess.id);
            if (recruit != null)
            {
                CabaretClub.Customization.PlatinumWardrobeCatalog.ClearSculptedProps(mover.gameObject);
                mover.ApplyHostessLook(recruit.fixedDressColor, recruit.fixedHairColor);
            }
            else
            {
                var (dressCol, hairCol) = GetHostessSignatureColors(hostess.id);
                mover.ApplyHostessLook(dressCol, hairCol);
                CabaretClub.Customization.PlatinumWardrobeCatalog.ApplyPermanentLookTo3D(mover.gameObject, hostess.id);
            }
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
            ShowBoothHudBonus("✕", new Color(1f, 0.18f, 0.24f));
        }

        private void HandleHandSignalMissed(TableController t)
        {
            if (hostessMover != null)
            {
                hostessMover.SetHostess3DAnim(true, false, -1);
                if (cachedVfx != null) cachedVfx.PlayRedCrossBurst(hostessMover.transform.position);
            }
            if (customerMover != null) customerMover.TriggerReaction("ReactNeg");
            ShowBoothHudBonus("✕ Missed!", new Color(1f, 0.20f, 0.26f));
        }

        private void ShowBoothHudBonus(string msg, Color col)
        {
            var huds = FindObjectsByType<CabaretClub.UI.BoothWorldHUD>(FindObjectsSortMode.None);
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
                        customerMover.ApplySuitColor(table.currentCustomer.SuitColor, table.currentCustomer.HairColor);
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

            string currentHostessId = hasHostess ? table.assignedHostess.id : null;
            if (hostessMover != null && (hasHostess != prevHasHostess || (hasHostess && currentHostessId != prevHostessId)))
            {
                if (hasHostess)
                {
                    bool isDirectRotation = prevHasHostess && !string.IsNullOrEmpty(prevHostessId);
                    if (isDirectRotation)
                    {
                        // Immediate Classic Cabaret simultaneous rotation: outgoing bows & exits while incoming enters cleanly!
                        var outgoing = hostessMover;
                        var incoming = EnsureAltHostessMover();
                        if (incoming != null)
                        {
                            hostessMover = incoming;
                            altHostessMover = outgoing;
                            hostessPose = hostessMover.GetComponent<CabaretVrmPoseDriver>();
                        }
                        outgoing.SetHostess3DAnim(false, false, -1);
                        outgoing.WalkOut();
                    }

                    ApplyHostessAppearance(hostessMover, table.assignedHostess);
                    var seatMover = hostessMover;
                    hostessMover.WalkToSeat(transform, new Vector3(0.54f, 0f, 0.82f), () =>
                    {
                        if (seatMover == hostessMover)
                            seatMover.TriggerReaction("ReactPos");
                    });

                    if (cachedVfx == null) cachedVfx = FindAnyObjectByType<ClubVFXManager>();
                    if (cachedVfx != null)
                    {
                        cachedVfx.PlayBoothSparkle(transform.position, isDirectRotation ? new Color(1f, 0.55f, 0.85f) : new Color(1f, 0.85f, 0.2f));
                        if (isDirectRotation && table.currentMatchScore >= 76f)
                            cachedVfx.PlayPinkHeartsBurst(transform.position + new Vector3(0.54f, 0f, 0.82f));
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
                if (cachedVfx == null) cachedVfx = FindAnyObjectByType<ClubVFXManager>();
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
                    hostessPose.tableSeed = seed;
                }
            }

            if (lampRenderer != null)
            {
                bool isUrgent = table.currentState == TableState.NeedsAttention || table.currentState == TableState.ReadyToCheckout;
                if (table.currentState != lastLampState || isUrgent)
                {
                    lastLampState = table.currentState;
                    float pulse = isUrgent ? (0.5f + 0.5f * Mathf.Sin(Time.time * (table.isRowdyEvent ? 9f : 5.5f))) : 0f;
                    Color lampColor = table.currentState switch
                    {
                        TableState.WaitingForHostess => new Color(1.00f, 0.84f, 0.48f),
                        TableState.NeedsAttention    => table.isRowdyEvent
                            ? Color.Lerp(new Color(1.00f, 0.28f, 0.20f), new Color(1.00f, 0.72f, 0.22f), pulse)
                            : new Color(1.00f, 0.80f, 0.22f),
                        TableState.ReadyToCheckout   => new Color(1.00f, 0.74f, 0.22f),
                        TableState.ActiveService     => new Color(1.00f, 0.80f, 0.44f),
                        _                            => new Color(0.65f, 0.48f, 0.25f)
                    };
                    float emIntensity = table.currentState == TableState.Empty ? 0.6f
                                      : isUrgent ? Mathf.Lerp(1.6f, 2.8f, pulse)
                                      : 1.5f;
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
