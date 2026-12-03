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
        private TableState lastLampState = (TableState)(-1);
        private MaterialPropertyBlock lampMpb;
        private ClubVFXManager cachedVfx;
        private CabaretClub.Core.ClubGameManager cachedGm;
        private CabaretVrmPoseDriver customerPose;
        private CabaretVrmPoseDriver hostessPose;
        private bool wavedForCheckout = false;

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
                else customerMover.WalkOut();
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
            int seed = table.tableIndex;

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
    }
}
