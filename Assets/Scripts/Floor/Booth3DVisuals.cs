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
                if (hasHostess) hostessMover.WalkToSeat(transform, new Vector3(0.6f, 0f, 0.9f));
                else
                {
                    hostessMover.WalkOut();
                    var vfx = FindAnyObjectByType<ClubVFXManager>();
                    if (vfx != null) vfx.PlayBoothSparkle(transform.position, new Color(1f, 0.85f, 0.2f));
                }
                prevHasHostess = hasHostess;
            }

            if (lampRenderer != null)
            {
                Color lampColor = table.currentState switch
                {
                    TableState.WaitingForHostess => new Color(0.25f, 0.85f, 1.00f),
                    TableState.NeedsAttention    => new Color(1.00f, 0.82f, 0.12f),
                    TableState.ReadyToCheckout   => new Color(1.00f, 0.72f, 0.15f),
                    TableState.ActiveService     => new Color(1.00f, 0.78f, 0.42f),
                    _                            => new Color(0.65f, 0.48f, 0.25f)
                };
                var mat = lampRenderer.material;
                mat.color = lampColor;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", lampColor * (table.currentState == TableState.Empty ? 0.6f : 1.8f));
            }
        }
    }
}
