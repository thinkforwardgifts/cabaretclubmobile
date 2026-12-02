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
        public float normalIntensity = 0.14f; // Subtle shadow caster; practical lights drive 85%+ of room illumination
        public Color feverGold = new Color(1f, 0.82f, 0.15f);
        public Color feverMagenta = new Color(1f, 0.15f, 0.65f);

        private void Update()
        {
            if (suspended || gameManager == null || mainClubLight == null) return;

            if (gameManager.isFeverActive)
            {
                float t = Mathf.PingPong(Time.time * 2.5f, 1f);
                mainClubLight.color = Color.Lerp(feverGold, feverMagenta, t);
                mainClubLight.intensity = 1.15f;
            }
            else
            {
                mainClubLight.color = Color.Lerp(mainClubLight.color, normalColor, Time.deltaTime * 4f);
                mainClubLight.intensity = Mathf.Lerp(mainClubLight.intensity, normalIntensity, Time.deltaTime * 4f);
            }
        }
    }
}
