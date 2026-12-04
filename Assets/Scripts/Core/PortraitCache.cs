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

        public static void Clear() => Cache.Clear();

        public static Sprite Get(string hostessId, int fallbackIndex = 0)
        {
            string key = ResolveKey(hostessId, fallbackIndex);
            if (Cache.TryGetValue(key, out var cached))
                return cached;

            Sprite sp = Resources.Load<Sprite>($"Portraits/{key}");
            if (sp == null)
            {
                string fb = $"h{(Mathf.Abs(fallbackIndex) % 8) + 1}";
                sp = Resources.Load<Sprite>($"Portraits/{fb}");
            }
            Cache[key] = sp;
            return sp;
        }

        private static string ResolveKey(string id, int fallbackIndex)
        {
            if (string.IsNullOrEmpty(id))
                return $"h{(Mathf.Abs(fallbackIndex) % 12) + 1}";
            // Non-Platinum Recruit lookup (r01..r26 -> assigned realistic portrait)
            var recruit = RecruitRosterCatalog.FindById(id);
            if (recruit != null && !string.IsNullOrEmpty(recruit.portraitKey))
                return recruit.portraitKey;
            if (id.StartsWith("h") && !id.StartsWith("hos_"))
                return id;
            if (id.StartsWith("hos_") && int.TryParse(id.Substring(4), out int n))
                return $"h{((Mathf.Max(1, n) - 1) % 12) + 1}";
            return id;
        }
    }
}
