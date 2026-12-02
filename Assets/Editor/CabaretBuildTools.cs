#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace CabaretClub.Editor
{
    public static class CabaretBuildTools
    {
        [MenuItem("CabaretClub/Configure Mobile Landscape Settings")]
        public static void ConfigureMobileLandscape()
        {
            PlayerSettings.companyName = "ThinkForwardGifts";
            PlayerSettings.productName = "King of Cabaret";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            Debug.Log("[CabaretClub] Configured Landscape Mobile PlayerSettings for Club Velvet (v1.0.0)!");
        }
    }
}
#endif
