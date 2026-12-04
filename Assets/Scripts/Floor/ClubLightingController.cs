using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Pulses the 3D club spotlight between champagne gold and hot magenta during Fever Time.
    /// </summary>
    public class ClubLightingController : MonoBehaviour
    {
        public ClubGameManager gameManager;
        public Light mainClubLight;
        public bool suspended = false;
        public Color normalColor = new Color(1f, 0.82f, 0.62f); // Warm 2900K Sotenbori tungsten
        public float normalIntensity = 0.10f; // Subtle shadow caster; practical lights drive 90% of room illumination
        public Color feverGold = new Color(1.00f, 0.85f, 0.44f);
        public Color feverMagenta = new Color(0.98f, 0.68f, 0.56f); // Warm rose-amber cabaret wash (replaces neon purple)

        private void Update()
        {
            if (suspended || gameManager == null || mainClubLight == null) return;

            if (gameManager.isFeverActive)
            {
                // Dignified champagne-gold to velvet rose-amber breathing pulse instead of harsh strobe
                float breathe = 0.5f - 0.5f * Mathf.Cos(Time.time * 1.15f);
                Color warmChampagne = new Color(1.00f, 0.86f, 0.46f);
                Color warmRoseAmber = new Color(0.96f, 0.68f, 0.58f);
                mainClubLight.color = Color.Lerp(warmChampagne, warmRoseAmber, breathe);
                mainClubLight.intensity = Mathf.Lerp(0.54f, 0.72f, breathe);
            }
            else
            {
                mainClubLight.color = Color.Lerp(mainClubLight.color, normalColor, Time.deltaTime * 4f);
                mainClubLight.intensity = Mathf.Lerp(mainClubLight.intensity, normalIntensity, Time.deltaTime * 4f);
            }
        }
    }
}
