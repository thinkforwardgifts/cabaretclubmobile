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
        public Color normalColor = new Color(1f, 0.88f, 0.96f);
        public Color feverGold = new Color(1f, 0.82f, 0.15f);
        public Color feverMagenta = new Color(1f, 0.15f, 0.65f);

        private void Update()
        {
            if (gameManager == null || mainClubLight == null) return;

            if (gameManager.isFeverActive)
            {
                float t = Mathf.PingPong(Time.time * 2.5f, 1f);
                mainClubLight.color = Color.Lerp(feverGold, feverMagenta, t);
                mainClubLight.intensity = 1.65f;
            }
            else
            {
                mainClubLight.color = Color.Lerp(mainClubLight.color, normalColor, Time.deltaTime * 4f);
                mainClubLight.intensity = Mathf.Lerp(mainClubLight.intensity, 1.15f, Time.deltaTime * 4f);
            }
        }
    }
}
