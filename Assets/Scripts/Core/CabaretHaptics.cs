using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace CabaretClub.Core
{
    /// <summary>
    /// Cross-platform mobile tactile feedback helper (iOS UIImpactFeedbackGenerator / Android VibrationEffect).
    /// Zero-op in Editor/Desktop so playtesting stays quiet.
    /// </summary>
    public static class CabaretHaptics
    {
        private const string PrefKey = "Cabaret_HapticsEnabled";
        private static float lastHapticTime = -10f;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void CabaretTriggerImpactHaptic(int style);
#endif

        public static bool IsEnabled
        {
            get => PlayerPrefs.GetInt(PrefKey, 1) == 1;
            set { PlayerPrefs.SetInt(PrefKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static void LightTap() => Trigger(0.035f, 12, 85, 0);
        public static void MediumImpact() => Trigger(0.06f, 26, 165, 1);
        public static void FeverBurst() => Trigger(0.10f, 45, 240, 2);

        private static void Trigger(float cooldown, long androidMs, int androidAmp, int iosStyle)
        {
            if (!IsEnabled) return;
            if (Time.unscaledTime - lastHapticTime < cooldown) return;
            lastHapticTime = Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator != null)
                {
                    using var ve = new AndroidJavaClass("android.os.VibrationEffect");
                    using var effect = ve.CallStatic<AndroidJavaObject>("createOneShot", androidMs, androidAmp);
                    vibrator.Call("vibrate", effect);
                    return;
                }
            }
            catch { }
            Handheld.Vibrate();
#elif UNITY_IOS && !UNITY_EDITOR
            try { CabaretTriggerImpactHaptic(iosStyle); }
            catch { Handheld.Vibrate(); }
#endif
        }
    }
}
