using UnityEngine;
using CabaretClub.Floor;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Toggles 3D Customer and 3D Hostess character models at a 3D booth
    /// based on TableController.currentState. Replace the placeholder meshes with VRoid/FBX prefabs!
    /// </summary>
    public class Booth3DVisuals : MonoBehaviour
    {
        public TableController table;
        public GameObject customerModel;
        public GameObject hostessModel;
        public Renderer lampRenderer;

        private void Update()
        {
            if (table == null) return;

            bool hasGuest = table.currentState != TableState.Empty;
            bool hasHostess = table.assignedHostess != null && hasGuest;

            if (customerModel != null && customerModel.activeSelf != hasGuest)
                customerModel.SetActive(hasGuest);

            if (hostessModel != null && hostessModel.activeSelf != hasHostess)
                hostessModel.SetActive(hasHostess);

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
