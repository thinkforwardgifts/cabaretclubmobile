using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Gently drifts warm amber & ruby disco-ball caustic bokeh speckles across the club carpet
    /// (authentic Classic Cabaret Club atmospheric detail). Zero GC via MaterialPropertyBlock.
    /// </summary>
    public class DiscoCausticsDrifter : MonoBehaviour
    {
        public Vector2 driftSpeed = new Vector2(0.035f, 0.022f);
        public Vector2 tiling = new Vector2(6f, 3f);

        private Renderer rend;
        private MaterialPropertyBlock mpb;
        private CabaretClub.Core.ClubGameManager cachedGm;
        private float accumTime = 0f;
        private static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");

        private void Awake()
        {
            rend = GetComponent<Renderer>();
            mpb = new MaterialPropertyBlock();
            cachedGm = ClubSceneServices.Get<CabaretClub.Core.ClubGameManager>();
        }

        private void Update()
        {
            if (rend == null) rend = GetComponent<Renderer>();
            if (rend == null) return;
            bool fever = cachedGm != null && cachedGm.isFeverActive;
            bool showDisco = fever || ClubDecorManager.HasDiscoUpgradeActive();
            if (rend.enabled != showDisco)
                rend.enabled = showDisco;
            if (!showDisco) return;

            if (mpb == null) mpb = new MaterialPropertyBlock();
            float speedMult = fever ? 2.4f : 1.0f;
            accumTime += Time.unscaledDeltaTime * speedMult;
            float ox = (accumTime * driftSpeed.x) % 1f;
            float oy = (accumTime * driftSpeed.y) % 1f;
            rend.GetPropertyBlock(mpb);
            mpb.SetVector(BaseMapStId, new Vector4(tiling.x, tiling.y, ox, oy));
            rend.SetPropertyBlock(mpb);
        }
    }
}
