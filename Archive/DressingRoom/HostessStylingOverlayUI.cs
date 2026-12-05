using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.UI
{
    /// <summary>
    /// Static uniform portraits are used for Platinum hostesses (matching arch_h01..h40),
    /// so any legacy dynamic 2D overlay layers are simply cleared.
    /// </summary>
    public static class HostessStylingOverlayUI
    {
        public static void Apply(RectTransform portraitHost, HostessData hostess,
            string overrideDressId = null, string overrideJewelryId = null, string overridePerfumeId = null)
        {
            if (portraitHost == null) return;
            for (int i = portraitHost.childCount - 1; i >= 0; i--)
            {
                var child = portraitHost.GetChild(i);
                if (child != null && child.name.StartsWith("StylingOverlay_"))
                    Object.Destroy(child.gameObject);
            }
        }
    }
}
