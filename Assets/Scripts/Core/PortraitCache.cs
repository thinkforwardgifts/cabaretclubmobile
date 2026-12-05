using System.Collections.Generic;
using UnityEngine;

namespace CabaretClub.Core
{
    /// <summary>
    /// Zero-allocation runtime cache for hostess portrait sprites.
    /// Prevents per-frame Resources.Load calls across BoothWorldHUD, HostessBenchUI, and Roster UI.
    /// </summary>
    public static class PortraitCache
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>(32);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad() => Cache.Clear();

        public static void Clear() => Cache.Clear();

        public static Sprite Get(string hostessId, int unusedFallbackIndex = 0)
        {
            string key = ResolveKey(hostessId);
            if (string.IsNullOrEmpty(key))
            {
                Debug.LogError($"[PortraitCache] Empty portrait key for hostessId='{hostessId}'.");
                return null;
            }
            if (Cache.TryGetValue(key, out var cached))
                return cached;

            Sprite sp = Resources.Load<Sprite>($"Portraits/{key}");
            if (sp == null)
            {
                var all = Resources.LoadAll<Sprite>($"Portraits/{key}");
                if (all != null && all.Length > 0) sp = all[0];
            }
            if (sp == null)
            {
                Debug.LogError($"[PortraitCache] Missing sprite at Resources/Portraits/{key} (hostessId='{hostessId}').");
                return null;
            }
            Cache[key] = sp;
            return sp;
        }

        private static string ResolveKey(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            // Non-Platinum Recruit lookup (r01..r40 -> assigned portraitKey)
            var recruit = RecruitRosterCatalog.FindById(id);
            if (recruit != null && !string.IsNullOrEmpty(recruit.portraitKey))
                return recruit.portraitKey;
            if (id.StartsWith("h") && !id.StartsWith("hos_"))
                return id;
            if (id.StartsWith("hos_") && int.TryParse(id.Substring(4), out int n))
            {
                if (n >= 1 && n <= 8) return $"plat_{n:02d}";
            }
            return id;
        }
    }
}
