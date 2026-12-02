using UnityEngine;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Gently drifts warm amber & ruby disco-ball caustic bokeh speckles across the club carpet
    /// (authentic Yakuza 0 Club Sunshine atmospheric detail). Zero GC via MaterialPropertyBlock.
    /// </summary>
    public class DiscoCausticsDrifter : MonoBehaviour
    {
        public Vector2 driftSpeed = new Vector2(0.035f, 0.022f);
        public Vector2 tiling = new Vector2(6f, 3f);

        private Renderer rend;
        private MaterialPropertyBlock mpb;
        private static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");

        private void Awake()
        {
            rend = GetComponent<Renderer>();
            mpb = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (rend == null) rend = GetComponent<Renderer>();
            if (rend == null) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            float t = Time.time;
            float ox = (t * driftSpeed.x) % 1f;
            float oy = (t * driftSpeed.y) % 1f;
            rend.GetPropertyBlock(mpb);
            mpb.SetVector(BaseMapStId, new Vector4(tiling.x, tiling.y, ox, oy));
            rend.SetPropertyBlock(mpb);
        }
    }
}
