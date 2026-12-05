using UnityEngine;

namespace CabaretClub.UI
{
    /// <summary>
    /// Ensures 60fps mobile performance, keeps screen awake during shifts,
    /// and adjusts UI RectTransform for iOS/Android camera notches (Safe Area).
    /// </summary>
    public class MobileSafeAreaAndQuality : MonoBehaviour
    {
        public RectTransform safeAreaRoot;
        private Rect lastSafeArea = Rect.zero;

        private void Awake()
        {
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            SettingsMenuUI.ApplySavedSettings();
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.globalTextureMipmapLimit = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.antiAliasing = 4;
            ApplySafeArea();
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea)
                ApplySafeArea();
        }

        private void ApplySafeArea()
        {
            lastSafeArea = Screen.safeArea;
            if (safeAreaRoot == null || Screen.width == 0 || Screen.height == 0) return;

            Vector2 min = lastSafeArea.position;
            Vector2 max = lastSafeArea.position + lastSafeArea.size;
            min.x /= Screen.width;  max.x /= Screen.width;
            min.y /= Screen.height; max.y /= Screen.height;
            safeAreaRoot.anchorMin = min;
            safeAreaRoot.anchorMax = max;
        }
    }
}
