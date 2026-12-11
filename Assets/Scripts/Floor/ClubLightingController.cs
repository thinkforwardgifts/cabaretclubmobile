using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using CabaretClub.Core;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Drives warm 2900K jewel-tone club lighting, URP Post-Processing (ACES, Bloom, SplitToning, Vignette),
    /// and Fever Time champagne-gold / rose-magenta illumination across the cabaret floor.
    /// </summary>
    public class ClubLightingController : MonoBehaviour
    {
        public ClubGameManager gameManager;
        public Light mainClubLight;
        public bool suspended = false;
        public Color normalColor = new Color(1f, 0.82f, 0.60f); // Warm 2900K Ginza lounge tungsten
        public float normalIntensity = 0.36f;
        public Color feverGold = new Color(1.00f, 0.85f, 0.44f);
        public Color feverMagenta = new Color(0.98f, 0.56f, 0.78f);

        public enum QualityTier { LowMid, High }

        private Volume postVolume;
        private Bloom bloom;
        private ColorAdjustments colorAdj;
        private DepthOfField dof;
        private Light accentMagenta;
        private Light accentCyan;
        public QualityTier currentQualityTier = QualityTier.LowMid;

        private void Start()
        {
            if (Application.targetFrameRate < 60)
                Application.targetFrameRate = 60;
            SetupJewelToneAtmosphereAndPost();
            QualityTier defaultTier = (Application.isMobilePlatform && SystemInfo.graphicsMemorySize < 6144)
                ? QualityTier.LowMid
                : QualityTier.High;
            ApplyQualityTier(defaultTier);
        }

        private void SetupJewelToneAtmosphereAndPost()
        {
            // Warm mahogany-amber ambient so dark booths & suits retain readable detail
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.24f, 0.22f, 1f);

            var cam = Camera.main;
            if (cam != null)
            {
                var urpCam = cam.GetUniversalAdditionalCameraData();
                if (urpCam != null)
                    urpCam.renderPostProcessing = true;
            }

            if (postVolume == null)
            {
                var volGo = new GameObject("ClubJewelPostVolume");
                volGo.transform.SetParent(transform, false);
                postVolume = volGo.AddComponent<Volume>();
                postVolume.isGlobal = true;
                postVolume.priority = 10f;

                var profile = ScriptableObject.CreateInstance<VolumeProfile>();

                var tm = profile.Add<Tonemapping>(true);
                tm.mode.Override(TonemappingMode.ACES);

                bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(0.92f);
                bloom.intensity.Override(0.42f);
                bloom.scatter.Override(0.68f);
                bloom.tint.Override(new Color(1.00f, 0.88f, 0.74f, 1f));

                colorAdj = profile.Add<ColorAdjustments>(true);
                colorAdj.postExposure.Override(0.28f);
                colorAdj.contrast.Override(8f);
                colorAdj.saturation.Override(16f);

                var split = profile.Add<SplitToning>(true);
                split.shadows.Override(new Color(0.28f, 0.18f, 0.16f, 1f));    // Warm espresso shadows
                split.highlights.Override(new Color(1.00f, 0.86f, 0.62f, 1f)); // Champagne-gold highlights
                split.balance.Override(-6f);

                var vig = profile.Add<Vignette>(true);
                vig.color.Override(new Color(0.10f, 0.04f, 0.06f, 1f));
                vig.intensity.Override(0.15f);
                vig.smoothness.Override(0.48f);

                dof = profile.Add<DepthOfField>(true);
                dof.gaussianStart.Override(11f);
                dof.gaussianEnd.Override(24f);
                dof.gaussianMaxRadius.Override(0.8f);
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
                dof.mode.Override(DepthOfFieldMode.Gaussian);
#else
                dof.mode.Override(DepthOfFieldMode.Bokeh);
                dof.focusDistance.Override(9.5f);
                dof.focalLength.Override(32f);
                dof.aperture.Override(8.5f);
#endif

                postVolume.profile = profile;
            }

            SetupBoothTabletopLightsAndContactShadows();
            SetupJewelNeonAccents();
        }

        private void SetupBoothTabletopLightsAndContactShadows()
        {
            var shadowTex = CreateSoftContactShadowTexture();
            var shadowMat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default"));
            shadowMat.mainTexture = shadowTex;
            shadowMat.color = new Color(0.08f, 0.03f, 0.14f, 0.52f);
            shadowMat.SetFloat("_Surface", 1f);
            shadowMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            shadowMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            shadowMat.SetInt("_ZWrite", 0);
            shadowMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            shadowMat.renderQueue = 2450;

            foreach (var booth in ClubSceneServices.GetAll<Booth3DVisuals>(true))
            {
                if (booth == null) continue;
                if (booth.transform.Find("WarmTablePoolLight") == null)
                {
                    var ltGo = new GameObject("WarmTablePoolLight");
                    ltGo.transform.SetParent(booth.transform, false);
                    ltGo.transform.localPosition = new Vector3(0f, 1.15f, 0.15f);
                    var lt = ltGo.AddComponent<Light>();
                    lt.type = LightType.Point;
                    lt.renderMode = LightRenderMode.Auto;
                    lt.shadows = LightShadows.None;
                    lt.color = new Color(1.00f, 0.78f, 0.44f, 1f);
                    lt.intensity = 2.20f;
                    lt.range = 4.2f;
                }

                if (booth.transform.Find("BoothContactShadow") == null)
                {
                    var shGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    shGo.name = "BoothContactShadow";
                    shGo.transform.SetParent(booth.transform, false);
                    shGo.transform.localPosition = new Vector3(0f, 0.012f, 0f);
                    shGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    shGo.transform.localScale = new Vector3(2.85f, 2.55f, 1f);
                    var col = shGo.GetComponent<Collider>();
                    if (col != null) Object.Destroy(col);
                    var rend = shGo.GetComponent<Renderer>();
                    if (rend != null)
                    {
                        rend.sharedMaterial = shadowMat;
                        rend.shadowCastingMode = ShadowCastingMode.Off;
                        rend.receiveShadows = false;
                    }
                }
            }
        }

        private void SetupJewelNeonAccents()
        {
            var magTr = transform.Find("JewelAccentMagenta");
            accentMagenta = magTr != null ? magTr.GetComponent<Light>() : CreateAccentLight("JewelAccentMagenta", new Vector3(-5.2f, 2.4f, 4.2f), new Color(0.98f, 0.28f, 0.72f), 0.95f, 7.8f);
            var cyanTr = transform.Find("JewelAccentCyan");
            accentCyan = cyanTr != null ? cyanTr.GetComponent<Light>() : CreateAccentLight("JewelAccentCyan", new Vector3(5.2f, 2.4f, 4.2f), new Color(0.22f, 0.86f, 1.00f), 0.90f, 7.8f);
        }

        /// <summary>
        /// Balances ambient, main key, and accent lights per club theme so foreground characters read +25% brighter than walls.
        /// </summary>
        public void ApplyThemeLighting(string themeId)
        {
            if (themeId == "theme_imperial")
            {
                normalColor = new Color(1.00f, 0.88f, 0.56f);
                normalIntensity = 0.38f;
                RenderSettings.ambientLight = new Color(0.36f, 0.26f, 0.18f, 1f);
                if (accentMagenta != null) accentMagenta.color = new Color(1.00f, 0.76f, 0.32f);
                if (accentCyan != null) accentCyan.color = new Color(1.00f, 0.88f, 0.54f);
            }
            else if (themeId == "theme_roppongi")
            {
                normalColor = new Color(0.86f, 0.84f, 1.00f);
                normalIntensity = 0.34f;
                RenderSettings.ambientLight = new Color(0.22f, 0.22f, 0.38f, 1f);
                if (accentMagenta != null) accentMagenta.color = new Color(0.96f, 0.22f, 0.88f);
                if (accentCyan != null) accentCyan.color = new Color(0.18f, 0.90f, 1.00f);
            }
            else if (themeId == "theme_sakura")
            {
                normalColor = new Color(1.00f, 0.84f, 0.90f);
                normalIntensity = 0.37f;
                RenderSettings.ambientLight = new Color(0.36f, 0.24f, 0.28f, 1f);
                if (accentMagenta != null) accentMagenta.color = new Color(1.00f, 0.58f, 0.78f);
                if (accentCyan != null) accentCyan.color = new Color(1.00f, 0.86f, 0.72f);
            }
            else
            {
                normalColor = new Color(1f, 0.84f, 0.58f);
                normalIntensity = 0.36f;
                RenderSettings.ambientLight = new Color(0.34f, 0.24f, 0.22f, 1f);
                if (accentMagenta != null) accentMagenta.color = new Color(0.98f, 0.28f, 0.72f);
                if (accentCyan != null) accentCyan.color = new Color(0.22f, 0.86f, 1.00f);
            }
        }

        public void ApplyQualityTier(QualityTier tier)
        {
            currentQualityTier = tier;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
                urp.msaaSampleCount = (tier == QualityTier.High) ? 4 : 2;
            if (dof != null)
                dof.mode.Override(tier == QualityTier.High ? DepthOfFieldMode.Bokeh : DepthOfFieldMode.Gaussian);
        }

        private Light CreateAccentLight(string name, Vector3 localPos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = localPos;
            var lt = go.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.renderMode = LightRenderMode.ForceVertex;
            lt.shadows = LightShadows.None;
            lt.color = color;
            lt.intensity = intensity;
            lt.range = range;
            return lt;
        }

        private static Texture2D CreateSoftContactShadowTexture()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float ny = (y / (float)(size - 1)) * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private void Update()
        {
            if (suspended || gameManager == null || mainClubLight == null) return;

            if (gameManager.isFeverActive)
            {
                // Vibrant champagne-gold to neon rose-magenta Fever pulse
                float breathe = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * 1.65f);
                mainClubLight.color = Color.Lerp(feverGold, feverMagenta, breathe);
                mainClubLight.intensity = Mathf.Lerp(0.70f, 0.92f, breathe);
                if (bloom != null) bloom.intensity.Override(Mathf.Lerp(0.54f, 0.72f, breathe));
                if (colorAdj != null) colorAdj.saturation.Override(24f);
            }
            else
            {
                mainClubLight.color = Color.Lerp(mainClubLight.color, normalColor, Time.deltaTime * 4f);
                mainClubLight.intensity = Mathf.Lerp(mainClubLight.intensity, normalIntensity, Time.deltaTime * 4f);
                if (bloom != null) bloom.intensity.Override(Mathf.Lerp(bloom.intensity.value, 0.42f, Time.deltaTime * 4f));
                if (colorAdj != null) colorAdj.saturation.Override(Mathf.Lerp(colorAdj.saturation.value, 16f, Time.deltaTime * 4f));
            }
        }

        private void OnDestroy()
        {
            if (postVolume != null && postVolume.sharedProfile != null)
            {
                Destroy(postVolume.sharedProfile);
                postVolume.sharedProfile = null;
            }
        }
    }
}
