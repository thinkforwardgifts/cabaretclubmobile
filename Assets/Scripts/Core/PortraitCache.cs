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

            if (key == "vip_golden_critic")
            {
                Sprite vipSp = Resources.Load<Sprite>("SpecialGuests/Portrait_VIP_GoldJacket_Critic");
                if (vipSp == null)
                {
                    var tex = Resources.Load<Texture2D>("SpecialGuests/Portrait_VIP_GoldJacket_Critic");
                    if (tex != null)
                        vipSp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                }
                if (vipSp != null)
                {
                    Cache[key] = vipSp;
                    return vipSp;
                }
            }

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
            // Non-Platinum Recruit lookup (r01..r40 -> V2 3D sprite Hostesses_v2/arch_h01_v2..h40_v2)
            var recruit = RecruitRosterCatalog.FindById(id);
            if (recruit != null && !string.IsNullOrEmpty(recruit.portraitKey))
                return $"Hostesses_v2/{recruit.portraitKey}_v2";
            if (id.StartsWith("hos_") && int.TryParse(id.Substring(4), out int n) && n >= 1 && n <= 8)
                return $"Hostesses_v2/plat_{n:D2}_v2";
            if (id.StartsWith("h") && !id.StartsWith("hos_"))
            {
                string rest = id.Substring(1);
                int underscore = rest.IndexOf('_');
                string numPart = underscore >= 0 ? rest.Substring(0, underscore) : rest;
                if (int.TryParse(numPart, out int hn) && hn >= 1 && hn <= 8)
                    return $"Hostesses_v2/plat_{hn:D2}_v2";
                return id;
            }
            return id;
        }
    }
}
