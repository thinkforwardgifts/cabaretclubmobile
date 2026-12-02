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
        private CabaretClub.Customization.DressUpController cachedDressUp;
        private bool wavedForCheckout = false;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            lampMpb = new MaterialPropertyBlock();
            cachedVfx = FindAnyObjectByType<ClubVFXManager>();
            cachedGm = FindAnyObjectByType<CabaretClub.Core.ClubGameManager>();
            cachedDressUp = FindAnyObjectByType<CabaretClub.Customization.DressUpController>();
        }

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
                        var cSprite = customerMover.GetComponentInChildren<CharacterSprite3D>(true);
                        if (cSprite != null) cSprite.ApplyCustomer(table.currentCustomer);
                        customerMover.ApplySuitColor(table.currentCustomer.SuitColor);
                        var cAnim = customerMover.GetComponent<CustomerCharacterAnimator>();
                        if (cAnim != null) cAnim.ConfigureForCustomer(table.currentCustomer);
                    }
                    customerMover.WalkToSeat(transform, new Vector3(-0.6f, 0f, 0.9f), () =>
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
                    var hSprite = hostessMover.GetComponentInChildren<CharacterSprite3D>(true);
                    if (hSprite != null && table.assignedHostess != null)
                    {
                        var loadout = cachedDressUp != null ? cachedDressUp.GetLoadout(table.assignedHostess.id) : null;
                        hSprite.ApplyHostess(
                            table.assignedHostess,
                            loadout?.dressId,
                            loadout?.hairstyleId,
                            loadout?.makeupId,
                            loadout?.accessoryId);
                        hSprite.PlayReaction(table.currentMatchScore >= 62f);
                    }
                    hostessMover.WalkToSeat(transform, new Vector3(0.50f, 0f, 0.78f));
                    if (cachedVfx != null) cachedVfx.PlayBoothSparkle(transform.position, new Color(1f, 0.85f, 0.2f));
                    if (customerMover != null)
                    {
                        customerMover.TriggerReaction(table.currentMatchScore >= 62f ? "ReactPos" : "ReactNeg");
                        var cSprite = customerMover.GetComponentInChildren<CharacterSprite3D>(true);
                        if (cSprite != null) cSprite.PlayReaction(table.currentMatchScore >= 62f);
                    }
                }
                else
                {
                    hostessMover.WalkOut();
                }
                prevHasHostess = hasHostess;
            }

            // Drive live customer animation states (Sitting_Idle vs Sitting_Talking, Rowdy, Fever, Checkout Wave)
            if (customerMover != null && hasGuest)
            {
                bool fever = cachedGm != null && cachedGm.isFeverActive;
                customerMover.SetAnimStates(hasHostess, table.isRowdyEvent, fever);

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
