using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Studio-grade 3D Particle VFX & Fever Disco Beams for King of Cabaret.
    /// Includes authentic Classic Cabaret feedback juice:
    /// - Floating Pink Hearts + Concentric Target Ring burst above the hostess on correct orders & happy moments
    /// - Rising Golden Bokeh Orbs & Confetti during Fever Time
    /// - Crimson Distress burst on Rowdy Trouble events
    /// </summary>
    public class ClubVFXManager : MonoBehaviour
    {
        public ClubGameManager gameManager;
        public Transform[] feverBeamPivots;

        private ParticleSystem ambientMotes;
        private ParticleSystem feverBurst;
        private ParticleSystem feverGoldOrbs;
        private ParticleSystem boothBurst;
        private ParticleSystem pinkHeartsBurst;
        private ParticleSystem pinkRingBurst;
        private ParticleSystem redCrossBurst;
        private ParticleSystem distressBurst;

        private Material particleMat;
        private Material heartMat;
        private Material ringMat;
        private Material crossMat;
        private Material currencyBillMat;
        private Material currencyCoinMat;
        private Material confettiMat;
        private bool prevFever = false;

        private Material feverBeamMat;
        private Mesh feverConeMesh;

        private void Start()
        {
            particleMat     = CreateSoftParticleMaterial();
            heartMat        = CreateHeartParticleMaterial();
            ringMat         = CreateRingParticleMaterial();
            crossMat        = CreateCrossParticleMaterial();
            currencyBillMat = CreateCurrencyBillMaterial();
            currencyCoinMat = CreateCurrencyCoinMaterial();
            confettiMat     = CreateConfettiFlipbookMaterial();

            ambientMotes    = CreateAmbientMotes();
            feverBurst      = CreateBurstSystem("FeverConfettiVFX", 160, 0.24f, 5.5f, confettiMat, useFlipbook4x4: true);
            feverGoldOrbs   = CreateFeverGoldOrbs();
            boothBurst      = CreateBurstSystem("BoothSparkleVFX", 28, 0.16f, 2.2f, particleMat, useFlipbook4x4: true);
            pinkHeartsBurst = CreatePinkHeartsSystem();
            pinkRingBurst   = CreatePinkRingSystem();
            redCrossBurst   = CreateRedCrossSystem();
            distressBurst   = CreateBurstSystem("TroubleDistressVFX", 18, 0.20f, 1.8f, particleMat, useFlipbook4x4: true);

            UpgradeFeverBeamPivots();
        }

        private void UpgradeFeverBeamPivots()
        {
            if (feverBeamPivots == null || feverBeamPivots.Length == 0) return;
            feverConeMesh = CreateSmoothSpotBeamMesh(segments: 48, length: 6.2f, topRadius: 0.14f, bottomRadius: 1.85f);
            feverBeamMat = CreateDignifiedBeamMaterial();

            for (int i = 0; i < feverBeamPivots.Length; i++)
            {
                var pivot = feverBeamPivots[i];
                if (pivot == null) continue;

                // Replace any legacy blocky 20-sided opaque cylinder beam with a smooth 48-segment gradient haze cone + real Spotlight
                var beamTr = pivot.Find("Beam");
                if (beamTr != null)
                {
                    beamTr.localPosition = Vector3.zero;
                    beamTr.localRotation = Quaternion.identity;
                    beamTr.localScale = Vector3.one;
                    var mf = beamTr.GetComponent<MeshFilter>();
                    if (mf != null && feverConeMesh != null) mf.sharedMesh = feverConeMesh;
                    var mr = beamTr.GetComponent<MeshRenderer>();
                    if (mr != null && feverBeamMat != null)
                    {
                        mr.sharedMaterial = feverBeamMat;
                        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        mr.receiveShadows = false;
                        var mpb = new MaterialPropertyBlock();
                        mr.GetPropertyBlock(mpb);
                        Color beamTint = (i % 2 == 0)
                            ? new Color(1.00f, 0.86f, 0.48f, 0.085f)
                            : new Color(0.98f, 0.72f, 0.62f, 0.075f);
                        mpb.SetColor("_BaseColor", beamTint);
                        mr.SetPropertyBlock(mpb);
                    }
                }

                var spot = pivot.GetComponentInChildren<Light>(true);
                if (spot == null)
                {
                    var sObj = new GameObject("FeverSpotLight", typeof(Light));
                    sObj.transform.SetParent(pivot, false);
                    sObj.transform.localPosition = Vector3.zero;
                    sObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    spot = sObj.GetComponent<Light>();
                }
                spot.type = LightType.Spot;
                spot.spotAngle = 46f;
                spot.innerSpotAngle = 20f;
                spot.range = 14f;
                spot.intensity = 7.5f;
                spot.shadows = LightShadows.None;
                spot.color = (i % 2 == 0)
                    ? new Color(1.00f, 0.86f, 0.48f)
                    : new Color(0.98f, 0.72f, 0.62f);
            }
        }

        /// <summary>Builds an open-ended 48-segment tapered cone whose vertex alpha fades smoothly to zero toward the base.</summary>
        public static Mesh CreateSmoothSpotBeamMesh(int segments = 48, float length = 6.2f, float topRadius = 0.14f, float bottomRadius = 1.85f)
        {
            const int rings = 6;
            int vertsPerRing = segments + 1;
            int vertCount = rings * vertsPerRing;
            var verts = new Vector3[vertCount];
            var cols = new Color[vertCount];
            var tris = new int[(rings - 1) * segments * 6];

            for (int r = 0; r < rings; r++)
            {
                float t = (float)r / (rings - 1);
                float y = -t * length;
                float radius = Mathf.Lerp(topRadius, bottomRadius, t);
                float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 4.5f));
                float fadeOut = Mathf.Pow(1f - t, 1.9f);
                float alpha = fadeIn * fadeOut;
                Color ringCol = new Color(1f, 1f, 1f, alpha);

                for (int s = 0; s <= segments; s++)
                {
                    float ang = ((float)s / segments) * Mathf.PI * 2f;
                    int idx = r * vertsPerRing + s;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * radius, y, Mathf.Sin(ang) * radius);
                    cols[idx] = ringCol;
                }
            }

            int ti = 0;
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int i0 = r * vertsPerRing + s;
                    int i1 = i0 + 1;
                    int i2 = (r + 1) * vertsPerRing + s;
                    int i3 = i2 + 1;
                    tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                    tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
                }
            }

            var mesh = new Mesh { name = "DignifiedFeverSpotCone" };
            mesh.vertices = verts;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material CreateDignifiedBeamMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                      ?? Shader.Find("Particles/Standard Unlit")
                      ?? Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(shader);
            m.SetColor("_BaseColor", new Color(1.00f, 0.86f, 0.48f, 0.085f));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f); // Additive
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3120;
            return m;
        }

        private void Update()
        {
            bool fever = gameManager != null && gameManager.isFeverActive;
            bool hasDiscoUpgrade = ClubDecorManager.HasDiscoUpgradeActive();
            bool showDiscoLights = fever || hasDiscoUpgrade;

            if (fever && !prevFever)
                PlayFeverBurst();

            if (feverGoldOrbs != null)
            {
                if (fever && !feverGoldOrbs.isPlaying) feverGoldOrbs.Play();
                else if (!fever && feverGoldOrbs.isPlaying) feverGoldOrbs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            prevFever = fever;
            if (feverBeamPivots != null)
            {
                float speedScale = fever ? 1.0f : 0.48f;
                for (int i = 0; i < feverBeamPivots.Length; i++)
                {
                    if (feverBeamPivots[i] == null) continue;
                    feverBeamPivots[i].gameObject.SetActive(showDiscoLights);
                    if (showDiscoLights)
                    {
                        float dir = (i % 2 == 0) ? 1f : -1f;
                        // Slow, stately cabaret spotlight sweep (boosted during Fever Time)
                        feverBeamPivots[i].localRotation = Quaternion.Euler(
                            26f + Mathf.Sin(Time.unscaledTime * 0.65f * speedScale + i * 2.1f) * 8f,
                            dir * (18f + Mathf.Sin(Time.unscaledTime * 0.45f * speedScale + i * 1.4f) * 24f),
                            0f);
                    }
                }
            }
        }

        public void PlayFeverBurst()
        {
            if (feverBurst == null) return;
            feverBurst.transform.position = new Vector3(3f, 6.2f, 0f);
            feverBurst.Play();
        }

        public void PlayBoothSparkle(Vector3 worldPos, Color color)
        {
            if (boothBurst == null) return;
            var main = boothBurst.main;
            main.startColor = color;
            boothBurst.transform.position = worldPos + Vector3.up * 1.1f;
            boothBurst.Play();
        }

        /// <summary>Authentic Classic Cabaret floating pink hearts + glowing concentric target ring above the hostess!</summary>
        public void PlayPinkHeartsBurst(Vector3 hostessWorldPos)
        {
            Vector3 anchor = hostessWorldPos + new Vector3(0f, 1.48f, 0f);
            if (pinkHeartsBurst != null)
            {
                pinkHeartsBurst.transform.position = anchor;
                pinkHeartsBurst.Play();
            }
            if (pinkRingBurst != null)
            {
                pinkRingBurst.transform.position = anchor + new Vector3(-0.22f, 0.12f, -0.15f);
                pinkRingBurst.Play();
            }
        }

        /// <summary>Unmistakable glowing Red X (Cross) burst above the hostess when a hand signal is answered wrong!</summary>
        public void PlayRedCrossBurst(Vector3 hostessWorldPos)
        {
            Vector3 anchor = hostessWorldPos + new Vector3(-0.18f, 1.56f, -0.15f);
            if (redCrossBurst != null)
            {
                redCrossBurst.transform.position = anchor;
                redCrossBurst.Play();
            }
            PlayDistressBurst(hostessWorldPos);
        }

        /// <summary>Crimson distress burst above the booth during Rowdy Trouble events.</summary>
        public void PlayDistressBurst(Vector3 worldPos)
        {
            if (distressBurst == null) return;
            var main = distressBurst.main;
            main.startColor = new Color(1f, 0.16f, 0.24f, 1f);
            distressBurst.transform.position = worldPos + Vector3.up * 1.45f;
            distressBurst.Play();
        }

        /// <summary>
        /// Creates a per-booth swirling Yen banknote &amp; gold coin particle system for Fever Time.
        /// Attached directly to Fever-activated tables so currency flies around ONLY those tables.
        /// </summary>
        public ParticleSystem CreateBoothCurrencySystem(Transform boothRoot)
        {
            if (boothRoot == null) return null;
            if (currencyBillMat == null) currencyBillMat = CreateCurrencyBillMaterial();
            if (currencyCoinMat == null) currencyCoinMat = CreateCurrencyCoinMaterial();

            var rootObj = new GameObject("FeverTableCurrencyVFX");
            rootObj.transform.SetParent(boothRoot, false);
            rootObj.transform.localPosition = new Vector3(0f, 0.85f, 0.22f);

            // 1. Primary Swirling Banknote Bills orbiting the booth table
            var psBills = rootObj.AddComponent<ParticleSystem>();
            psBills.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var bMain = psBills.main;
            bMain.loop = true;
            bMain.playOnAwake = false;
            bMain.duration = 2.0f;
            bMain.startLifetime = new ParticleSystem.MinMaxCurve(1.45f, 2.15f);
            bMain.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            bMain.startSize3D = true;
            bMain.startSizeX = new ParticleSystem.MinMaxCurve(0.28f, 0.36f);
            bMain.startSizeY = new ParticleSystem.MinMaxCurve(0.16f, 0.21f);
            bMain.startSizeZ = 1f;
            bMain.startRotation3D = true;
            bMain.startRotationX = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            bMain.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            bMain.startRotationZ = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            bMain.gravityModifier = -0.04f;
            bMain.simulationSpace = ParticleSystemSimulationSpace.Local;
            bMain.maxParticles = 48;
            bMain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.95f, 1.00f, 0.84f, 1f),
                new Color(1.00f, 0.94f, 0.66f, 1f));

            var bEm = psBills.emission;
            bEm.enabled = true;
            bEm.rateOverTime = 20f;
            bEm.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });

            var bShape = psBills.shape;
            bShape.shapeType = ParticleSystemShapeType.Donut;
            bShape.radius = 1.05f;
            bShape.donutRadius = 0.38f;
            bShape.rotation = new Vector3(90f, 0f, 0f);

            var bVel = psBills.velocityOverLifetime;
            bVel.enabled = true;
            bVel.space = ParticleSystemSimulationSpace.Local;
            bVel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            bVel.orbitalY = new ParticleSystem.MinMaxCurve(2.4f, 3.4f);
            bVel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            bVel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            bVel.y = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
            bVel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            bVel.radial = new ParticleSystem.MinMaxCurve(-0.15f, 0.22f);

            var bRot = psBills.rotationOverLifetime;
            bRot.enabled = true;
            bRot.separateAxes = true;
            bRot.x = new ParticleSystem.MinMaxCurve(-3.2f, 3.2f);
            bRot.y = new ParticleSystem.MinMaxCurve(2.2f, 4.8f);
            bRot.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);

            var bCol = psBills.colorOverLifetime;
            bCol.enabled = true;
            var bGrad = new Gradient();
            bGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.14f), new GradientAlphaKey(0.95f, 0.72f), new GradientAlphaKey(0f, 1f) });
            bCol.color = bGrad;

            var bRend = rootObj.GetComponent<ParticleSystemRenderer>();
            bRend.sharedMaterial = currencyBillMat;
            bRend.renderMode = ParticleSystemRenderMode.Billboard;

            // 2. Child Emitter: Glinting Spinning Gold Yen Coins orbiting inside the bill vortex
            var coinObj = new GameObject("FeverCoinsSub");
            coinObj.transform.SetParent(rootObj.transform, false);
            var psCoins = coinObj.AddComponent<ParticleSystem>();
            psCoins.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var cMain = psCoins.main;
            cMain.loop = true;
            cMain.playOnAwake = false;
            cMain.duration = 2.0f;
            cMain.startLifetime = new ParticleSystem.MinMaxCurve(1.15f, 1.85f);
            cMain.startSpeed = new ParticleSystem.MinMaxCurve(0.20f, 0.45f);
            cMain.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.16f);
            cMain.gravityModifier = -0.05f;
            cMain.simulationSpace = ParticleSystemSimulationSpace.Local;
            cMain.maxParticles = 32;
            cMain.startColor = Color.white;

            var cEm = psCoins.emission;
            cEm.enabled = true;
            cEm.rateOverTime = 14f;
            cEm.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });

            var cShape = psCoins.shape;
            cShape.shapeType = ParticleSystemShapeType.Donut;
            cShape.radius = 0.88f;
            cShape.donutRadius = 0.30f;
            cShape.rotation = new Vector3(90f, 0f, 0f);

            var cVel = psCoins.velocityOverLifetime;
            cVel.enabled = true;
            cVel.space = ParticleSystemSimulationSpace.Local;
            cVel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            cVel.orbitalY = new ParticleSystem.MinMaxCurve(-3.6f, -2.5f);
            cVel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            cVel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            cVel.y = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
            cVel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var cRot = psCoins.rotationOverLifetime;
            cRot.enabled = true;
            cRot.z = new ParticleSystem.MinMaxCurve(-5f, 5f);

            var cCol = psCoins.colorOverLifetime;
            cCol.enabled = true;
            cCol.color = bGrad;

            EnableFlipbook4x4(psCoins);
            coinObj.GetComponent<ParticleSystemRenderer>().sharedMaterial = currencyCoinMat;
            return psBills;
        }

        private Material CreateCurrencyBillMaterial()
        {
            int w = 64, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Crisp horizontal banknote spanning x: 3..60, y: 12..51
                    if (x < 3 || x > 60 || y < 12 || y > 51)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    bool outerBorder = (x == 3 || x == 60 || y == 12 || y == 51);
                    bool innerFrame  = (x == 6 || x == 57 || y == 15 || y == 48) && (x >= 6 && x <= 57 && y >= 15 && y <= 48);
                    float u = (x - 32f) / 28f;
                    float v = (y - 32f) / 18f;
                    float oval = u * u + v * v;

                    // Crisp 10,000-Yen-inspired pale sage-gold bill with emerald border & vermilion seal
                    Color paper = new Color(0.84f, 0.90f, 0.72f, 1f);
                    Color borderCol = new Color(0.22f, 0.48f, 0.30f, 1f);
                    Color sealCol = new Color(0.92f, 0.30f, 0.24f, 1f);
                    Color goldCol = new Color(0.98f, 0.84f, 0.30f, 1f);

                    Color px = paper;
                    if (outerBorder || innerFrame) px = borderCol;
                    else if (oval < 0.22f) px = Color.Lerp(paper, goldCol, 0.65f);
                    // Right-side vermilion stamp circle
                    float su = (x - 47f) / 4.2f;
                    float sv = (y - 31f) / 4.2f;
                    if (su * su + sv * sv <= 1f) px = sealCol;
                    // Bold center ¥ emblem strokes inside medallion
                    int cx = x - 31, cy = y - 31;
                    bool yenTop = (cy >= 1 && cy <= 7) && (Mathf.Abs(Mathf.Abs(cx) - (cy - 1) * 0.7f) <= 1.05f);
                    bool yenStem = (cx >= -1 && cx <= 1) && (cy >= -7 && cy <= 1);
                    bool yenBars = (cx >= -4 && cx <= 4) && (cy == -1 || cy == -4);
                    if (yenTop || yenStem || yenBars) px = new Color(0.14f, 0.34f, 0.20f, 1f);

                    tex.SetPixel(x, y, px);
                }
            }
            tex.Apply();
            return BuildUrpParticleMat(tex, additive: false);
        }

        private Material CreateCurrencyCoinMaterial()
        {
            var prebaked = Resources.Load<Texture2D>("VFX/VFX_CoinFlipbook");
            if (prebaked != null) return BuildUrpParticleMat(prebaked, additive: false);
            // Authored 4x4 (256x256) spinning & sparkling yen coin flipbook fallback
            const int tile = 64, grid = 4, sz = tile * grid;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int fy = 0; fy < grid; fy++)
            {
                for (int fx = 0; fx < grid; fx++)
                {
                    int frame = (grid - 1 - fy) * grid + fx;
                    float phase = (frame / 16f) * Mathf.PI * 2f;
                    float xScale = Mathf.Max(0.22f, Mathf.Abs(Mathf.Cos(phase)));
                    float glintPos = Mathf.Sin(phase) * 0.9f;

                    for (int py = 0; py < tile; py++)
                    {
                        for (int px = 0; px < tile; px++)
                        {
                            float nx = ((px + 0.5f) / tile * 2f - 1f) / xScale;
                            float ny = (py + 0.5f) / tile * 2f - 1f;
                            float r = Mathf.Sqrt(nx * nx + ny * ny);
                            if (r > 0.90f)
                            {
                                tex.SetPixel(fx * tile + px, fy * tile + py, Color.clear);
                                continue;
                            }
                            float rim = r > 0.74f ? 1f : 0f;
                            float shine = Mathf.Clamp01(1f - Mathf.Abs(nx + ny - glintPos) * 2.2f) * 0.45f;
                            Color baseGold = rim > 0.5f
                                ? new Color(1.00f, 0.92f, 0.48f, 1f)
                                : new Color(0.96f + shine, 0.76f + shine, 0.20f + shine * 0.4f, 1f);
                            baseGold.a = r > 0.84f ? Mathf.Clamp01((0.90f - r) / 0.06f) : 1f;

                            int cx = Mathf.RoundToInt(nx * 32f), cy = py - 32;
                            bool yenTop = (cy >= 2 && cy <= 12) && (Mathf.Abs(Mathf.Abs(cx) - (cy - 2) * 0.75f) <= 1.5f);
                            bool yenStem = (cx >= -1 && cx <= 1) && (cy >= -12 && cy <= 2);
                            bool yenBars = (cx >= -6 && cx <= 6) && (cy == -2 || cy == -6);
                            if (yenTop || yenStem || yenBars)
                                baseGold = new Color(0.55f, 0.34f, 0.04f, baseGold.a);

                            tex.SetPixel(fx * tile + px, fy * tile + py, baseGold);
                        }
                    }
                }
            }
            tex.Apply();
            return BuildUrpParticleMat(tex, additive: false);
        }

        private Material CreateConfettiFlipbookMaterial()
        {
            var prebaked = Resources.Load<Texture2D>("VFX/VFX_ConfettiFlipbook");
            if (prebaked != null) return BuildUrpParticleMat(prebaked, additive: false);
            // Authored 4x4 (256x256) tumbling Fever confetti ribbon flipbook fallback
            const int tile = 64, grid = 4, sz = tile * grid;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int fy = 0; fy < grid; fy++)
            {
                for (int fx = 0; fx < grid; fx++)
                {
                    int frame = (grid - 1 - fy) * grid + fx;
                    float phase = (frame / 16f) * Mathf.PI * 2f;
                    float twist = Mathf.Max(0.18f, Mathf.Abs(Mathf.Cos(phase)));
                    float ang = Mathf.Sin(phase) * 0.45f;
                    float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                    float spec = Mathf.Abs(Mathf.Sin(phase * 2f)) * 0.4f;

                    for (int py = 0; py < tile; py++)
                    {
                        for (int px = 0; px < tile; px++)
                        {
                            float ux = (px + 0.5f) / tile * 2f - 1f;
                            float uy = (py + 0.5f) / tile * 2f - 1f;
                            float rx = ux * ca - uy * sa;
                            float ry = ux * sa + uy * ca;
                            bool inRibbon = Mathf.Abs(rx) <= 0.72f * twist && Mathf.Abs(ry) <= 0.38f;
                            if (!inRibbon)
                            {
                                tex.SetPixel(fx * tile + px, fy * tile + py, Color.clear);
                                continue;
                            }
                            float edge = Mathf.Clamp01((0.72f * twist - Mathf.Abs(rx)) * 6f) * Mathf.Clamp01((0.38f - Mathf.Abs(ry)) * 6f);
                            float sheen = Mathf.Clamp01(1f - Mathf.Abs(rx * 2f + ry)) * (0.35f + spec);
                            tex.SetPixel(fx * tile + px, fy * tile + py, new Color(1f, 0.96f + sheen * 0.04f, 0.88f + sheen * 0.12f, edge));
                        }
                    }
                }
            }
            tex.Apply();
            return BuildUrpParticleMat(tex, additive: false);
        }

        private Material BuildUrpParticleMat(Texture2D tex, bool additive)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            var m = new Material(shader);
            m.mainTexture = tex;
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3100;
            return m;
        }

        private Material CreateSoftParticleMaterial()
        {
            var prebaked = Resources.Load<Texture2D>("VFX/VFX_SparkleFlipbook");
            if (prebaked != null) return BuildUrpParticleMat(prebaked, additive: true);
            // Authored 4x4 (256x256) faceted star-bokeh sparkle flipbook fallback
            const int tile = 64, grid = 4, sz = tile * grid;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int fy = 0; fy < grid; fy++)
            {
                for (int fx = 0; fx < grid; fx++)
                {
                    int frame = (grid - 1 - fy) * grid + fx;
                    float t = frame / 15f;
                    float pulse = 0.72f + 0.28f * Mathf.Sin(t * Mathf.PI);
                    float ang = t * Mathf.PI * 0.5f;
                    float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);

                    for (int py = 0; py < tile; py++)
                    {
                        for (int px = 0; px < tile; px++)
                        {
                            float dx = (px - tile * 0.5f) / (tile * 0.5f);
                            float dy = (py - tile * 0.5f) / (tile * 0.5f);
                            float r = Mathf.Sqrt(dx * dx + dy * dy);
                            float rx = dx * ca - dy * sa;
                            float ry = dx * sa + dy * ca;
                            float bokeh = Mathf.Pow(Mathf.Clamp01(1f - r), 2.0f) * 0.75f;
                            float star = Mathf.Clamp01(1f - Mathf.Min(Mathf.Abs(rx), Mathf.Abs(ry)) * 6.5f) * Mathf.Clamp01(1f - r * 1.1f);
                            float a = Mathf.Clamp01((bokeh + star * 0.85f) * pulse);
                            tex.SetPixel(fx * tile + px, fy * tile + py, new Color(1f, 0.96f, 0.88f, a));
                        }
                    }
                }
            }
            tex.Apply();
            return BuildUrpParticleMat(tex, additive: true);
        }

        private Material CreateHeartParticleMaterial()
        {
            var prebaked = Resources.Load<Texture2D>("VFX/VFX_HeartFlipbook");
            if (prebaked != null) return BuildUrpParticleMat(prebaked, additive: false);
            // Authored 4x4 (256x256) faceted crystal heart flipbook fallback
            const int tile = 64, grid = 4, sz = tile * grid;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int fy = 0; fy < grid; fy++)
            {
                for (int fx = 0; fx < grid; fx++)
                {
                    int frame = (grid - 1 - fy) * grid + fx;
                    float t = frame / 15f;
                    float pulse = 1.0f + Mathf.Sin(t * Mathf.PI * 2f) * 0.08f;
                    float sweep = -1.2f + t * 2.4f;

                    for (int py = 0; py < tile; py++)
                    {
                        for (int px = 0; px < tile; px++)
                        {
                            float nx = ((px + 0.5f) / tile * 2f - 1f) * (1.28f / pulse);
                            float ny = ((py + 0.5f) / tile * 2f - 1f) * (1.28f / pulse) + 0.12f;
                            float eq = Mathf.Pow(nx * nx + ny * ny - 1f, 3f) - nx * nx * ny * ny * ny;
                            float alpha = eq <= 0f ? 1f : Mathf.Clamp01(1f - eq * 6f);
                            // Faceted crystal specular bands
                            float facet = Mathf.Floor((nx * 3f + ny * 2f) * 2f) * 0.06f;
                            float glint = Mathf.Clamp01(1f - Mathf.Abs(nx + ny - sweep) * 2.5f) * 0.45f;
                            Color c = Color.Lerp(new Color(1f, 0.34f, 0.64f, alpha), new Color(1f, 0.82f, 0.94f, alpha), Mathf.Clamp01(ny * 0.55f + 0.45f + facet + glint));
                            c.a = alpha;
                            tex.SetPixel(fx * tile + px, fy * tile + py, c);
                        }
                    }
                }
            }
            tex.Apply();
            return BuildUrpParticleMat(tex, additive: false);
        }

        private Material CreateRingParticleMaterial()
        {
            var prebaked = Resources.Load<Texture2D>("VFX/VFX_RingFlipbook");
            if (prebaked != null) return BuildUrpParticleMat(prebaked, additive: true);
            // Authored 4x4 (256x256) champagne-cork shockwave ring flipbook fallback
            const int tile = 64, grid = 4, sz = tile * grid;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int fy = 0; fy < grid; fy++)
            {
                for (int fx = 0; fx < grid; fx++)
                {
                    int frame = (grid - 1 - fy) * grid + fx;
                    float t = frame / 15f;
                    float outerR = Mathf.Lerp(0.32f, 0.90f, t);
                    float innerR = Mathf.Lerp(0.14f, 0.56f, t);
                    float fade = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.9f + 0.15f;

                    for (int py = 0; py < tile; py++)
                    {
                        for (int px = 0; px < tile; px++)
                        {
                            float dx = (px - tile * 0.5f) / (tile * 0.5f);
                            float dy = (py - tile * 0.5f) / (tile * 0.5f);
                            float r = Mathf.Sqrt(dx * dx + dy * dy);
                            float ang = Mathf.Atan2(dy, dx);
                            float rays = 0.78f + 0.22f * Mathf.Cos(ang * 8f + t * 6.28f);
                            float outer = Mathf.Clamp01(1f - Mathf.Abs(r - outerR) / 0.11f);
                            float inner = Mathf.Clamp01(1f - Mathf.Abs(r - innerR) / 0.09f);
                            float a = Mathf.Clamp01((outer + inner * 0.8f) * rays * fade);
                            tex.SetPixel(fx * tile + px, fy * tile + py, new Color(1f, 0.56f, 0.80f, a));
                        }
                    }
                }
            }
            tex.Apply();
            return BuildUrpParticleMat(tex, additive: true);
        }

        private Material CreateCrossParticleMaterial()
        {
            int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float nx = (x + 0.5f) / sz * 2f - 1f;
                    float ny = (y + 0.5f) / sz * 2f - 1f;
                    float radial = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                    if (radial > 0.86f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    // Bold diagonal X stroke
                    float d1 = Mathf.Abs(nx - ny) * 0.7071f;
                    float d2 = Mathf.Abs(nx + ny) * 0.7071f;
                    float d = Mathf.Min(d1, d2);
                    float core = Mathf.Clamp01(1f - (d - 0.13f) / 0.08f);
                    float glow = Mathf.Clamp01(1f - d / 0.30f) * 0.45f;
                    float endCap = Mathf.Clamp01((0.86f - radial) / 0.12f);
                    float a = Mathf.Clamp01(Mathf.Max(core, glow) * endCap);
                    Color col = Color.Lerp(new Color(0.85f, 0.04f, 0.12f, a), new Color(1f, 0.24f, 0.30f, a), core);
                    col.a = a;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return BuildUrpParticleMat(tex, additive: false);
        }

        private ParticleSystem CreateAmbientMotes()
        {
            var go = new GameObject("AmbientGoldMotes");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(3f, 2.8f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 6f;
            main.startSpeed = 0.15f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.86f, 0.45f, 0.28f), new Color(1f, 0.72f, 0.35f, 0.18f));
            main.maxParticles = 60;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 5f, 14f);

            EnableFlipbook4x4(ps);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMat;
            return ps;
        }

        private ParticleSystem CreateFeverGoldOrbs()
        {
            var go = new GameObject("FeverGoldBokehOrbs");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(2f, 0.5f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            main.gravityModifier = -0.18f; // Gently float UPWARD across the club floor!
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.86f, 0.26f, 0.65f), new Color(1f, 0.68f, 0.18f, 0.45f));
            main.maxParticles = 90;

            var em = ps.emission;
            em.rateOverTime = 24f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(28f, 0.4f, 12f);

            EnableFlipbook4x4(ps);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMat;
            return ps;
        }

        private ParticleSystem CreatePinkHeartsSystem()
        {
            var go = new GameObject("PinkHeartsVFX");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 1.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.95f, 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.26f);
            main.gravityModifier = -0.22f; // Rise gracefully above the hostess's head!
            main.startColor = Color.white;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 6) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 26f;
            shape.radius = 0.22f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.18f), new GradientAlphaKey(1f, 0.72f), new GradientAlphaKey(0f, 1f) }
            );
            colLife.color = grad;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = heartMat;
            EnableFlipbook4x4(ps);
            return ps;
        }

        private ParticleSystem CreatePinkRingSystem()
        {
            var go = new GameObject("PinkConcentricRingVFX");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.75f;
            main.startLifetime = 0.65f;
            main.startSpeed = 0f;
            main.startSize = 0.55f;
            main.startColor = Color.white;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

            var szLife = ps.sizeOverLifetime;
            szLife.enabled = true;
            szLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 1.55f));

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0f, 1f) }
            );
            colLife.color = grad;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = ringMat;
            EnableFlipbook4x4(ps);
            return ps;
        }

        private ParticleSystem CreateRedCrossSystem()
        {
            var go = new GameObject("RedCrossWrongVFX");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.85f;
            main.startLifetime = 0.80f;
            main.startSpeed = 0f;
            main.startSize = 0.62f;
            main.startColor = Color.white;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

            var szLife = ps.sizeOverLifetime;
            szLife.enabled = true;
            szLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.45f),
                new Keyframe(0.18f, 1.25f),
                new Keyframe(0.35f, 1.00f),
                new Keyframe(1f, 1.05f)));

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f) }
            );
            colLife.color = grad;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = crossMat;
            return ps;
        }

        private static void EnableFlipbook4x4(ParticleSystem ps)
        {
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.numTilesX = 4;
            sheet.numTilesY = 4;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
            sheet.cycleCount = 1;
        }

        private ParticleSystem CreateBurstSystem(string name, int count, float size, float speed, Material mat, bool useFlipbook4x4 = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 1.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.gravityModifier = 0.35f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.15f, 1f), new Color(1f, 0.25f, 0.65f, 1f));

            var em = ps.emission;
            em.enabled = true;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
            em.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.6f;

            if (useFlipbook4x4) EnableFlipbook4x4(ps);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        private void OnDestroy()
        {
            void DisposeMat(ref Material m)
            {
                if (m == null) return;
                var tex = m.mainTexture;
                if (tex != null && string.IsNullOrEmpty(tex.name)) Destroy(tex);
                Destroy(m);
                m = null;
            }
            DisposeMat(ref particleMat);
            DisposeMat(ref heartMat);
            DisposeMat(ref ringMat);
            DisposeMat(ref crossMat);
            DisposeMat(ref currencyBillMat);
            DisposeMat(ref currencyCoinMat);
            DisposeMat(ref confettiMat);
            DisposeMat(ref feverBeamMat);
            if (feverConeMesh != null) { Destroy(feverConeMesh); feverConeMesh = null; }
        }
    }
}
