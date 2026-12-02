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

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            lampMpb = new MaterialPropertyBlock();
            cachedVfx = FindAnyObjectByType<ClubVFXManager>();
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
                    customerMover.WalkToSeat(transform, new Vector3(-0.6f, 0f, 0.9f));
                }
                else customerMover.WalkOut();
                prevHasGuest = hasGuest;
            }

            if (hostessMover != null && hasHostess != prevHasHostess)
            {
                if (hasHostess) hostessMover.WalkToSeat(transform, new Vector3(0.50f, 0f, 0.78f));
                else
                {
                    hostessMover.WalkOut();
                    if (cachedVfx != null) cachedVfx.PlayBoothSparkle(transform.position, new Color(1f, 0.85f, 0.2f));
                }
                prevHasHostess = hasHostess;
            }

            if (lampRenderer != null && table.currentState != lastLampState)
            {
                lastLampState = table.currentState;
                Color lampColor = table.currentState switch
                {
                    TableState.WaitingForHostess => new Color(0.25f, 0.85f, 1.00f),
                    TableState.NeedsAttention    => new Color(1.00f, 0.82f, 0.12f),
                    TableState.ReadyToCheckout   => new Color(1.00f, 0.72f, 0.15f),
                    TableState.ActiveService     => new Color(1.00f, 0.78f, 0.42f),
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
