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
                    // Tint customer suit by guest tier (Navy Average, Charcoal Wealthy, Gold/Cream Mega-Rich)
                    Color suitColor = table.currentCustomer.tier switch
                    {
                        CabaretClub.Core.CustomerTier.MegaRich => new Color(0.92f, 0.82f, 0.55f),
                        CabaretClub.Core.CustomerTier.Wealthy  => new Color(0.25f, 0.25f, 0.30f),
                        _                                      => new Color(0.15f, 0.28f, 0.48f)
                    };
                    foreach (var r in customerMover.GetComponentsInChildren<Renderer>(true))
                        r.material.color = suitColor;

                    customerMover.WalkToSeat(transform, new Vector3(-0.6f, 0f, 0.9f));
                }
                else customerMover.WalkOut();
                prevHasGuest = hasGuest;
            }

            if (hostessMover != null && hasHostess != prevHasHostess)
            {
                if (hasHostess) hostessMover.WalkToSeat(transform, new Vector3(0.6f, 0f, 0.9f));
                else hostessMover.WalkOut();
                prevHasHostess = hasHostess;
            }

            if (lampRenderer != null)
            {
                Color lampColor = table.currentState switch
                {
                    TableState.WaitingForHostess => Color.cyan,
                    TableState.NeedsAttention    => Color.yellow,
                    TableState.ActiveService     => new Color(1f, 0.2f, 0.6f),
                    _                            => new Color(0.25f, 0.1f, 0.35f)
                };
                lampRenderer.material.color = lampColor;
            }
        }
    }
}
