using System.Collections.Generic;
using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.Floor
{
    public class ClubThemeDef
    {
        public string id;
        public string name;
        public int diamondCost;
        public string perkLabel;
        public Color carpetTint;
        public Color accentLight;
    }

    public class ClubCenterpieceDef
    {
        public string id;
        public string name;
        public int yenCost;
        public string perkLabel;
        public Vector3 floorPos;
        public Color glowColor;
    }

    public static class ClubDecorCatalog
    {
        public static readonly ClubThemeDef[] Themes =
        {
            new ClubThemeDef
            {
                id = "theme_classic",
                name = "Velvet Crimson",
                diamondCost = 0,
                perkLabel = "Classic Cabaret Standard",
                carpetTint = Color.white,
                accentLight = new Color(1.00f, 0.76f, 0.44f)
            },
            new ClubThemeDef
            {
                id = "theme_imperial",
                name = "Imperial Gold Lounge",
                diamondCost = 250,
                perkLabel = "+15% Guest Spend",
                carpetTint = new Color(1.18f, 1.06f, 0.84f),
                accentLight = new Color(1.00f, 0.86f, 0.44f)
            },
            new ClubThemeDef
            {
                id = "theme_roppongi",
                name = "Neon Roppongi Cyber",
                diamondCost = 350,
                perkLabel = "+20% Champagne Time Charge",
                carpetTint = new Color(0.92f, 0.96f, 1.08f),
                accentLight = new Color(0.84f, 0.42f, 1.00f)
            },
            new ClubThemeDef
            {
                id = "theme_sakura",
                name = "Kyoto Sakura Blossom",
                diamondCost = 450,
                perkLabel = "+15% Region Fans & +15% Slower Mood",
                carpetTint = new Color(1.06f, 0.94f, 1.00f),
                accentLight = new Color(1.00f, 0.68f, 0.84f)
            }
        };

        public static readonly ClubCenterpieceDef[] Centerpieces =
        {
            new ClubCenterpieceDef
            {
                id = "cp_champagne",
                name = "Crystal Champagne Tower",
                yenCost = 150000,
                perkLabel = "+2% Guest Spend",
                floorPos = new Vector3(-1.85f, 0.24f, 4.75f),
                glowColor = new Color(1.00f, 0.88f, 0.52f)
            },
            new ClubCenterpieceDef
            {
                id = "cp_disco",
                name = "Grand Diamond Disco Orb",
                yenCost = 320000,
                perkLabel = "+3% Champagne Time Charge",
                floorPos = new Vector3(0.0f, 3.95f, 2.40f),
                glowColor = new Color(0.75f, 0.92f, 1.00f)
            },
            new ClubCenterpieceDef
            {
                id = "cp_koi",
                name = "Illuminated Koi Bar",
                yenCost = 550000,
                perkLabel = "+3% Slower Stamina Drain",
                floorPos = new Vector3(2.40f, 0.24f, 4.46f),
                glowColor = new Color(0.22f, 0.88f, 1.00f)
            },
            new ClubCenterpieceDef
            {
                id = "cp_vip_statue",
                name = "Stage Grand Piano",
                yenCost = 850000,
                perkLabel = "+3% Guest Spend",
                floorPos = new Vector3(-4.95f, 0.24f, 4.65f),
                glowColor = new Color(1.00f, 0.82f, 0.42f)
            },
            new ClubCenterpieceDef
            {
                id = "cp_chandelier",
                name = "Rose Crystal Chandelier",
                yenCost = 1400000,
                perkLabel = "+4% Slower Mood Decay",
                floorPos = new Vector3(0.0f, 4.78f, 1.95f),
                glowColor = new Color(1.00f, 0.58f, 0.80f)
            },
            new ClubCenterpieceDef
            {
                id = "cp_orchid",
                name = "Imperial Orchid Display",
                yenCost = 2400000,
                perkLabel = "+4% Guest Spend",
                floorPos = new Vector3(6.45f, 0.0f, 2.35f),
                glowColor = new Color(0.95f, 0.48f, 0.90f)
            }
        };

        public static ClubThemeDef FindTheme(string id)
        {
            foreach (var t in Themes)
                if (t.id == id) return t;
            return Themes[0];
        }

        public static float GetGuestSpendMult(ClubProgressionManager p)
        {
            if (p == null) return 1f;
            float m = 1f;
            if (p.activeThemeId == "theme_imperial") m += 0.15f;
            if (p.activeCenterpieceIds != null && p.activeCenterpieceIds.Contains("cp_champagne")) m += 0.02f;
            if (p.activeCenterpieceIds != null && p.activeCenterpieceIds.Contains("cp_vip_statue")) m += 0.03f;
            if (p.activeCenterpieceIds != null && p.activeCenterpieceIds.Contains("cp_orchid")) m += 0.04f;
            return m;
        }

        public static float GetShowtimeChargeMult(ClubProgressionManager p)
        {
            if (p == null) return 1f;
            float m = 1f;
            if (p.activeThemeId == "theme_roppongi") m += 0.20f;
            if (p.activeCenterpieceIds != null && p.activeCenterpieceIds.Contains("cp_disco")) m += 0.03f;
            return m;
        }

        public static float GetMoodDecayMult(ClubProgressionManager p)
        {
            if (p == null) return 1f;
            float m = p.activeThemeId == "theme_sakura" ? 0.85f : 1f;
            if (p.activeCenterpieceIds != null && p.activeCenterpieceIds.Contains("cp_chandelier")) m *= 0.96f;
            return m;
        }

        public static float GetStaminaDrainMult(ClubProgressionManager p) =>
            (p != null && p.activeCenterpieceIds != null && p.activeCenterpieceIds.Contains("cp_koi")) ? 0.97f : 1f;

        public static float GetRegionFanMult(ClubProgressionManager p) =>
            (p != null && p.activeThemeId == "theme_sakura") ? 1.15f : 1f;
    }

    public static class ClubDecorManager
    {
        private static readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();
        private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseColorFactorProp = Shader.PropertyToID("baseColorFactor");
        private static readonly int ShadowTintProp = Shader.PropertyToID("_ShadowTint");
        private static readonly int AmbientLiftProp = Shader.PropertyToID("_AmbientLift");
        private static readonly int BaseMapProp = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseMapSTProp = Shader.PropertyToID("_BaseMap_ST");
        private static readonly int MainTexProp = Shader.PropertyToID("_MainTex");
        private static readonly int EmissionColorProp = Shader.PropertyToID("_EmissionColor");
        private static readonly int SmoothnessProp = Shader.PropertyToID("_Smoothness");
        private static readonly int GlossinessProp = Shader.PropertyToID("_Glossiness");
        private static Texture2D _classicCarpetTex;
        private static Texture2D _imperialCarpetTex;
        private static Texture2D _roppongiCarpetTex;
        private static Texture2D _sakuraCarpetTex;
        private static Texture2D _sakuraWallTex;
        private static readonly System.Collections.Generic.Dictionary<Material, Texture> _origMainTex = new System.Collections.Generic.Dictionary<Material, Texture>();

        private static readonly (string id, Vector3[] positions, Color glow)[] UpgradeFixtures =
        {
            ("ambiance", new[] { new Vector3(0.0f, 0.02f, -4.2f) }, new Color(0.96f, 0.90f, 0.78f)),
            ("sound",    new[] { new Vector3(-4.2f, 0.02f, 5.4f), new Vector3(4.2f, 0.02f, 5.4f) }, new Color(0.65f, 0.92f, 1.00f)),
            ("spa",      new[] { new Vector3(4.6f, 0.02f, 3.6f) }, new Color(0.45f, 0.95f, 0.72f)),
        };

        public static void ApplyDecor(ClubProgressionManager prog)
        {
            if (prog == null) return;
            ApplyState(prog, prog.activeThemeId, prog.activeCenterpieceIds, null, null);
        }

        public static void ApplyQAState(string themeId, List<string> centerpieces)
        {
            ApplyState(null, themeId, centerpieces, null, null);
        }

        /// <summary>
        /// Temporarily previews a selected Theme, Centerpiece, or Club Upgrade (+1 level)
        /// live on the actual 3D club interior before the player commits to buying/equipping it.
        /// </summary>
        public static void ApplyPreview(ClubProgressionManager prog, string previewThemeId, string previewCenterpieceId, string previewUpgradeId = null)
        {
            string themeId = !string.IsNullOrEmpty(previewThemeId) ? previewThemeId : prog?.activeThemeId;
            ApplyState(prog, themeId, prog?.activeCenterpieceIds, previewCenterpieceId, previewUpgradeId);
        }

        private static void ToggleBoothVipProp(Transform boothRoot, string propName, string resPath, bool active, Vector3 localPos)
        {
            var existing = boothRoot.Find(propName);
            if (!active)
            {
                if (existing != null) existing.gameObject.SetActive(false);
                return;
            }
            if (existing == null)
            {
                var prefab = Resources.Load<GameObject>(resPath);
                if (prefab == null) return;
                var inst = Object.Instantiate(prefab, boothRoot, false);
                inst.name = propName;
                inst.transform.localPosition = localPos;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;
                existing = inst.transform;
            }
            existing.gameObject.SetActive(true);
        }

        private static int EffectiveUpgradeLevel(ClubProgressionManager prog, string id, string previewUpgradeId)
        {
            int lvl = prog != null ? prog.GetUpgradeLevel(id) : 0;
            if (id == previewUpgradeId && lvl < 10) lvl += 1;
            return lvl;
        }

        private static void ApplyState(ClubProgressionManager prog, string themeId, List<string> activeCenterpieces, string extraPreviewCenterpieceId, string previewUpgradeId)
        {
            var theme = ClubDecorCatalog.FindTheme(themeId);
            int decorLvl    = EffectiveUpgradeLevel(prog, "decor",    previewUpgradeId);
            int ambianceLvl = EffectiveUpgradeLevel(prog, "ambiance", previewUpgradeId);
            int soundLvl    = EffectiveUpgradeLevel(prog, "sound",    previewUpgradeId);
            int spaLvl      = EffectiveUpgradeLevel(prog, "spa",      previewUpgradeId);

            // 1. Floor & Aisle Runner Theme texture + tint + Marble Polish (_Smoothness)
            Texture2D themeCarpetTex = null;
            if (theme.id == "theme_imperial")
                themeCarpetTex = _imperialCarpetTex != null ? _imperialCarpetTex : (_imperialCarpetTex = Resources.Load<Texture2D>("Textures/cabaret_carpet_imperial"));
            else if (theme.id == "theme_roppongi")
                themeCarpetTex = _roppongiCarpetTex != null ? _roppongiCarpetTex : (_roppongiCarpetTex = Resources.Load<Texture2D>("Textures/cabaret_carpet_roppongi"));
            else if (theme.id == "theme_sakura")
                themeCarpetTex = _sakuraCarpetTex != null ? _sakuraCarpetTex : (_sakuraCarpetTex = Resources.Load<Texture2D>("Textures/cabaret_carpet_sakura"));

            if (themeCarpetTex != null && themeCarpetTex.wrapMode != TextureWrapMode.Repeat)
                themeCarpetTex.wrapMode = TextureWrapMode.Repeat;

            if (_sakuraWallTex == null) _sakuraWallTex = Resources.Load<Texture2D>("Textures/sakura_wall_panel");

            foreach (var floorName in new[] { "CabaretDiamondFloor", "RedCarpetAisle", "MiddleHallwayRunner" })
            {
                var floor = GameObject.Find(floorName);
                if (floor == null) continue;
                var r = floor.GetComponent<Renderer>();
                if (r != null && r.sharedMaterial != null)
                {
                    if (_classicCarpetTex == null)
                        _classicCarpetTex = (r.sharedMaterial.HasProperty(BaseMapProp) ? r.sharedMaterial.GetTexture(BaseMapProp) : r.sharedMaterial.mainTexture) as Texture2D;

                    bool isRunner = floorName == "MiddleHallwayRunner" || floorName == "RedCarpetAisle";
                    Texture2D targetTex = (theme.id == "theme_classic" || themeCarpetTex == null) ? _classicCarpetTex : themeCarpetTex;
                    if (isRunner && (theme.id == "theme_imperial" || theme.id == "theme_sakura"))
                        targetTex = Texture2D.whiteTexture;

                    if (targetTex != null)
                    {
                        if (r.sharedMaterial.HasProperty(BaseMapProp)) r.sharedMaterial.SetTexture(BaseMapProp, targetTex);
                        if (r.sharedMaterial.HasProperty(MainTexProp)) r.sharedMaterial.SetTexture(MainTexProp, targetTex);
                        r.sharedMaterial.mainTexture = targetTex;
                    }

                    if (theme.id == "theme_classic" && ambianceLvl == 0)
                    {
                        r.SetPropertyBlock(null);
                    }
                    else
                    {
                        Color tint = isRunner
                            ? (theme.id == "theme_imperial" ? new Color(0.92f, 0.84f, 0.62f)
                             : theme.id == "theme_sakura"   ? new Color(0.92f, 0.84f, 0.82f)
                             : theme.id == "theme_roppongi" ? new Color(0.22f, 0.34f, 0.78f)
                             : new Color(theme.carpetTint.r * 0.76f, theme.carpetTint.g * 0.72f, theme.carpetTint.b * 0.76f))
                            : theme.carpetTint;
                        Color floorShadow = theme.id == "theme_imperial" ? new Color(0.62f, 0.42f, 0.12f, 1f)
                                          : theme.id == "theme_roppongi" ? new Color(0.08f, 0.14f, 0.40f, 1f)
                                          : theme.id == "theme_sakura"   ? new Color(0.32f, 0.08f, 0.20f, 1f)
                                          : new Color(0.62f, 0.36f, 0.44f, 1f);
                        Color floorLift   = theme.id == "theme_imperial" ? new Color(0.42f, 0.28f, 0.06f, 1f)
                                          : theme.id == "theme_roppongi" ? new Color(0.03f, 0.06f, 0.18f, 1f)
                                          : theme.id == "theme_sakura"   ? new Color(0.18f, 0.05f, 0.12f, 1f)
                                          : new Color(0.36f, 0.16f, 0.22f, 1f);
                        if (isRunner && (theme.id == "theme_imperial" || theme.id == "theme_sakura"))
                            floorLift = tint * 0.45f;

                        float smoothness = Mathf.Lerp(isRunner ? 0.16f : 0.18f, 0.85f, ambianceLvl / 10f);
                        _mpb.Clear();
                        if (targetTex != null)
                        {
                            _mpb.SetTexture(BaseMapProp, targetTex);
                            _mpb.SetTexture(MainTexProp, targetTex);
                        }
                        else
                        {
                            Debug.LogWarning($"[ClubDecor] targetTex NULL for {floorName} theme={theme.id}");
                        }
                        Debug.Log($"[ClubDecor] Floor {floorName} theme={theme.id} tex={(targetTex != null ? targetTex.name : "NULL")} shader={r.sharedMaterial.shader.name}");
                        _mpb.SetColor(BaseColorProp, tint);
                        _mpb.SetColor(ShadowTintProp, floorShadow);
                        _mpb.SetColor(AmbientLiftProp, floorLift);
                        _mpb.SetFloat(SmoothnessProp, smoothness);
                        _mpb.SetFloat(GlossinessProp, smoothness);
                        r.SetPropertyBlock(_mpb);
                    }
                }
            }

            // 1a. Theme-tinted Wall Panels, Sconce Glow, and Architectural Trim (preserving Velvet Crimson baseline!)
            bool isCustomTheme = theme.id != "theme_classic";
            Color wallPanelTint = theme.id == "theme_imperial" ? new Color(0.95f, 0.84f, 0.56f)
                                : theme.id == "theme_roppongi" ? new Color(0.09f, 0.11f, 0.22f)
                                : theme.id == "theme_sakura"   ? new Color(0.98f, 0.88f, 0.88f)
                                : new Color(0.52f, 0.14f, 0.16f);
            Color wallAccentTint = theme.id == "theme_imperial" ? new Color(0.98f, 0.82f, 0.28f)
                                 : theme.id == "theme_roppongi" ? new Color(0.18f, 0.90f, 1.00f)
                                 : theme.id == "theme_sakura"   ? new Color(0.96f, 0.72f, 0.82f)
                                 : new Color(0.76f, 0.58f, 0.22f);
            Color roppongiMagenta = new Color(1.00f, 0.24f, 0.88f);

            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r == null) continue;
                string rn = r.name;
                if (rn.StartsWith("WallPanel_LeftBack_") || rn.StartsWith("LeftWallPanel_"))
                {
                    if (!isCustomTheme) { r.SetPropertyBlock(null); continue; }
                    _mpb.Clear();
                    if (!rn.Contains("Frame"))
                    {
                        _mpb.SetColor(BaseColorProp, wallPanelTint);
                        if (theme.id == "theme_sakura" && _sakuraWallTex != null)
                        {
                            _mpb.SetTexture(BaseMapProp, _sakuraWallTex);
                            _mpb.SetTexture(MainTexProp, _sakuraWallTex);
                        }
                        else
                        {
                            _mpb.SetTexture(BaseMapProp, Texture2D.whiteTexture);
                            _mpb.SetTexture(MainTexProp, Texture2D.whiteTexture);
                        }
                    }
                    else
                    {
                        _mpb.SetColor(BaseColorProp, wallAccentTint);
                        if (theme.id == "theme_roppongi") _mpb.SetColor(EmissionColorProp, wallAccentTint * 0.85f);
                    }
                    r.SetPropertyBlock(_mpb);
                }
                else if (rn.StartsWith("WallDiamond_") || rn.StartsWith("LeftWallDiamond_"))
                {
                    if (!isCustomTheme) { r.SetPropertyBlock(null); continue; }
                    Color dCol = (theme.id == "theme_roppongi" && rn.Contains("_3")) ? roppongiMagenta : wallAccentTint;
                    _mpb.Clear();
                    _mpb.SetColor(BaseColorProp, dCol);
                    if (theme.id == "theme_roppongi") _mpb.SetColor(EmissionColorProp, dCol * 0.75f);
                    r.SetPropertyBlock(_mpb);
                }
                else if (rn == "BackWall" || rn == "LeftWall" || rn == "RightWall" || rn == "WallPanel_RightDoorFrame" || rn.Contains("curtain") || rn.StartsWith("Pilaster") || rn.StartsWith("LeftWallPilaster"))
                {
                    if (!isCustomTheme) { r.SetPropertyBlock(null); continue; }
                    Color woodTint = theme.id == "theme_imperial" ? new Color(1.05f, 0.90f, 0.56f)
                                   : theme.id == "theme_roppongi" ? new Color(0.10f, 0.12f, 0.22f)
                                   : new Color(1.18f, 1.00f, 0.90f);
                    _mpb.Clear();
                    _mpb.SetColor(BaseColorProp, woodTint);
                    _mpb.SetColor(ShadowTintProp, woodTint * 0.65f);
                    _mpb.SetColor(AmbientLiftProp, woodTint * 0.25f);
                    r.SetPropertyBlock(_mpb);
                }
                else if (rn.Contains("SconceShade") || rn.Contains("SideSconce"))
                {
                    if (!isCustomTheme) { r.SetPropertyBlock(null); continue; }
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetColor(BaseColorProp, theme.accentLight);
                    r.SetPropertyBlock(_mpb);
                }
                else if (rn.StartsWith("MiddleHallwayGoldTrim"))
                {
                    if (!isCustomTheme) { r.SetPropertyBlock(null); continue; }
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetColor(BaseColorProp, theme.id == "theme_roppongi" ? wallAccentTint : wallAccentTint);
                    r.SetPropertyBlock(_mpb);
                }
            }

            // Also tint ClubInterior_StudioGLB wall panels/curtains when a custom theme is active (or clear on classic!)
            var studioEnv = GameObject.Find("ClubInterior_StudioGLB");
            if (studioEnv != null)
            {
                int panelIdx = 0;
                foreach (var r in studioEnv.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    if (!isCustomTheme) { r.enabled = true; r.SetPropertyBlock(null); continue; }
                    string rn = r.name.ToLower();
                    if (rn.Contains("diamond"))
                    {
                        r.enabled = false;
                        continue;
                    }
                    r.enabled = true;
                    if (rn.Contains("door"))
                    {
                        Color dCol = theme.id == "theme_roppongi" ? new Color(0.08f, 0.10f, 0.18f)
                                   : theme.id == "theme_imperial" ? new Color(0.62f, 0.46f, 0.20f)
                                   : new Color(0.76f, 0.56f, 0.44f);
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, dCol);
                        _mpb.SetColor(BaseColorFactorProp, dCol);
                        _mpb.SetColor(ShadowTintProp, dCol * 0.65f);
                        _mpb.SetColor(AmbientLiftProp, dCol * 0.20f);
                        r.SetPropertyBlock(_mpb);
                    }
                    else if (rn.Contains("panel") || rn.Contains("wall") || rn.Contains("damask") || rn.Contains("curtain") || rn.Contains("drape"))
                    {
                        Color envTint = theme.id == "theme_imperial" ? new Color(1.16f, 0.96f, 0.58f)
                                      : theme.id == "theme_roppongi" ? new Color(0.11f, 0.13f, 0.28f)
                                      : new Color(1.16f, 1.02f, 0.98f);
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, envTint);
                        _mpb.SetColor(BaseColorFactorProp, envTint);
                        r.SetPropertyBlock(_mpb);
                    }
                    else if (rn.Contains("trim") || rn.Contains("gold") || rn.Contains("frame"))
                    {
                        Color dCol = (theme.id == "theme_roppongi" && (++panelIdx % 2 == 0)) ? roppongiMagenta : wallAccentTint;
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, dCol);
                        _mpb.SetColor(BaseColorFactorProp, dCol);
                        _mpb.SetColor(ShadowTintProp, dCol * 0.70f);
                        _mpb.SetColor(AmbientLiftProp, dCol * 0.35f);
                        if (theme.id == "theme_roppongi") _mpb.SetColor(EmissionColorProp, dCol * 0.65f);
                        r.SetPropertyBlock(_mpb);
                    }
                }
            }

            // 1b. Theme-morphed Micro-Prop colors (throw pillows, oshibori trays, votive glow)
            Color pillowTint = theme.id == "theme_imperial" ? new Color(0.96f, 0.86f, 0.58f)
                             : theme.id == "theme_roppongi" ? new Color(0.42f, 0.20f, 0.65f)
                             : theme.id == "theme_sakura"   ? new Color(0.95f, 0.62f, 0.76f)
                             : new Color(0.58f, 0.08f, 0.18f);
            Color trayTint   = theme.id == "theme_imperial" ? new Color(0.85f, 0.68f, 0.24f)
                             : theme.id == "theme_roppongi" ? new Color(0.10f, 0.11f, 0.15f)
                             : theme.id == "theme_sakura"   ? new Color(0.76f, 0.58f, 0.42f)
                             : new Color(0.12f, 0.06f, 0.06f);
            foreach (var booth in Object.FindObjectsByType<Booth3DVisuals>(FindObjectsSortMode.None))
            {
                if (booth == null) continue;
                foreach (var r in booth.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    if (r.name.StartsWith("MicroProp_Pillow"))
                    {
                        r.GetPropertyBlock(_mpb);
                        _mpb.SetColor(BaseColorProp, pillowTint);
                        r.SetPropertyBlock(_mpb);
                    }
                    else if (r.name == "MicroProp_OshiboriTray")
                    {
                        r.GetPropertyBlock(_mpb);
                        _mpb.SetColor(BaseColorProp, trayTint);
                        r.SetPropertyBlock(_mpb);
                    }
                }
            }

            // 2. Transform every Booth in the club based on Theme + Decor level
            // Cream-gold in Imperial, cool slate-charcoal in Roppongi, warm cream-blush in Sakura!
            Color themeBoothVelvet = theme.id == "theme_imperial" ? new Color(0.96f, 0.88f, 0.68f)
                                   : theme.id == "theme_roppongi" ? new Color(0.22f, 0.24f, 0.34f)
                                   : theme.id == "theme_sakura"   ? new Color(1.02f, 0.94f, 0.90f)
                                   : Color.white;
            Color themeShadowTint  = theme.id == "theme_imperial" ? new Color(0.70f, 0.56f, 0.34f, 1f)
                                   : theme.id == "theme_roppongi" ? new Color(0.12f, 0.14f, 0.26f, 1f)
                                   : theme.id == "theme_sakura"   ? new Color(0.74f, 0.60f, 0.60f, 1f)
                                   : new Color(0.46f, 0.22f, 0.34f, 1f);
            Color themeAmbientLift = theme.id == "theme_imperial" ? new Color(0.48f, 0.38f, 0.20f, 1f)
                                   : theme.id == "theme_roppongi" ? new Color(0.08f, 0.10f, 0.20f, 1f)
                                   : theme.id == "theme_sakura"   ? new Color(0.50f, 0.42f, 0.42f, 1f)
                                   : new Color(0.18f, 0.09f, 0.14f, 1f);
            Color boothVelvet = decorLvl >= 8 ? new Color(0.14f, 0.10f, 0.18f) // 24K Obsidian & Gold VIP
                              : decorLvl >= 4 ? new Color(0.32f, 0.04f, 0.18f) // Imperial Wine Burgundy
                              : decorLvl >= 1 ? new Color(0.55f, 0.04f, 0.10f) // Royal Crimson Velvet
                              : themeBoothVelvet;
            int boothIdx = 0;
            foreach (var booth in Object.FindObjectsByType<Booth3DVisuals>(FindObjectsSortMode.None))
            {
                if (booth == null) continue;
                boothIdx++;
                Color boothNeon = (boothIdx % 2 == 0) ? roppongiMagenta : wallAccentTint;
                foreach (var lt in booth.GetComponentsInChildren<Light>(true))
                {
                    if (lt == null) continue;
                    lt.intensity = 1.2f + decorLvl * 0.18f + ambianceLvl * 0.08f;
                    if (theme.id == "theme_roppongi") lt.color = boothNeon;
                    else if (theme.id == "theme_sakura") lt.color = new Color(1.0f, 0.76f, 0.84f);
                    else lt.color = new Color(1.0f, 0.82f, 0.48f);
                }
                foreach (var r in booth.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || r.sharedMaterial == null) continue;
                    string rn = r.name.ToLower();
                    string mn = r.sharedMaterial.name.ToLower();
                    if (rn.Contains("shadow") || rn.Contains("contact"))
                        continue;
                    if (!rn.Contains("orb") && (rn.Contains("pillar") || rn.Contains("column") || rn.Contains("pedestal") || rn.Contains("post") || rn.Contains("plinth") || rn.Contains("stand")))
                    {
                        if (!isCustomTheme) { r.SetPropertyBlock(null); continue; }
                        Color pilCol = theme.id == "theme_roppongi" ? new Color(0.08f, 0.09f, 0.14f)
                                     : theme.id == "theme_imperial" ? new Color(0.96f, 0.90f, 0.76f)
                                     : new Color(0.98f, 0.92f, 0.90f);
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, pilCol);
                        _mpb.SetColor(BaseColorFactorProp, pilCol);
                        _mpb.SetColor(ShadowTintProp, pilCol * 0.65f);
                        _mpb.SetColor(AmbientLiftProp, pilCol * 0.20f);
                        r.SetPropertyBlock(_mpb);
                        continue;
                    }
                    if (!rn.Contains("orb") && !rn.Contains("stained") && !rn.Contains("curveglass") && !rn.Contains("table") && !rn.Contains("lamp")
                        && (rn.Contains("wood") || rn.Contains("frame") || rn.Contains("rail") || rn.Contains("skirt")))
                    {
                        if (!isCustomTheme) { r.SetPropertyBlock(null); continue; }
                        Color fCol = theme.id == "theme_roppongi" ? new Color(0.09f, 0.10f, 0.16f)
                                   : theme.id == "theme_imperial" ? new Color(0.78f, 0.64f, 0.34f)
                                   : new Color(0.84f, 0.70f, 0.56f);
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, fCol);
                        _mpb.SetColor(BaseColorFactorProp, fCol);
                        _mpb.SetColor(ShadowTintProp, fCol * 0.65f);
                        _mpb.SetColor(AmbientLiftProp, fCol * 0.22f);
                        r.SetPropertyBlock(_mpb);
                        continue;
                    }
                    if (!rn.Contains("wood") && !rn.Contains("frame") && !rn.Contains("rail") && !rn.Contains("skirt")
                        && (rn.Contains("sofa") || rn.Contains("cushion") || rn.Contains("seat") || rn.Contains("booth") || rn.Contains("ottoman")
                            || mn.Contains("velvet") || mn.Contains("sofa") || mn.Contains("cushion")))
                    {
                        if (decorLvl == 0 && !isCustomTheme)
                        {
                            if (_origMainTex.TryGetValue(r.sharedMaterial, out var origT) && origT != null)
                            {
                                if (r.sharedMaterial.HasProperty(BaseMapProp)) r.sharedMaterial.SetTexture(BaseMapProp, origT);
                                r.sharedMaterial.mainTexture = origT;
                            }
                            r.SetPropertyBlock(null);
                            continue;
                        }
                        if (!_origMainTex.ContainsKey(r.sharedMaterial))
                            _origMainTex[r.sharedMaterial] = r.sharedMaterial.HasProperty(BaseMapProp) ? r.sharedMaterial.GetTexture(BaseMapProp) : r.sharedMaterial.mainTexture;

                        // Neutralize red velvet albedo on light cream/slate themes so cream & charcoal velvet look authentic!
                        if (theme.id == "theme_imperial" || theme.id == "theme_sakura" || theme.id == "theme_roppongi")
                        {
                            if (r.sharedMaterial.HasProperty(BaseMapProp)) r.sharedMaterial.SetTexture(BaseMapProp, Texture2D.whiteTexture);
                            r.sharedMaterial.mainTexture = Texture2D.whiteTexture;
                        }

                        Color c = decorLvl == 0 ? themeBoothVelvet : Color.Lerp(themeBoothVelvet, boothVelvet, 0.65f + decorLvl * 0.03f);
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, c);
                        _mpb.SetColor(BaseColorFactorProp, c);
                        _mpb.SetColor(ShadowTintProp, themeShadowTint);
                        _mpb.SetColor(AmbientLiftProp, themeAmbientLift);
                        r.SetPropertyBlock(_mpb);
                    }
                    else if (rn.Contains("orb"))
                    {
                        string wantedLamp = !isCustomTheme ? null
                                          : theme.id == "theme_imperial" ? "lamp_imperial"
                                          : theme.id == "theme_sakura"   ? "lamp_sakura"
                                          : (boothIdx % 2 == 0 ? "lamp_roppongi_magenta" : "lamp_roppongi_cyan");
                        r.enabled = !isCustomTheme;
                        if (!isCustomTheme) r.SetPropertyBlock(null);
                        for (int ci = 0; ci < r.transform.childCount; ci++)
                        {
                            var ch = r.transform.GetChild(ci);
                            if (ch.name.StartsWith("ThemeLamp_"))
                                ch.gameObject.SetActive(wantedLamp != null && ch.name == $"ThemeLamp_{wantedLamp}");
                        }
                        if (wantedLamp != null && r.transform.Find($"ThemeLamp_{wantedLamp}") == null)
                        {
                            var lampPrefab = Resources.Load<GameObject>($"Props3D/ClubDecor/{wantedLamp}");
                            if (lampPrefab != null)
                            {
                                var lamp = Object.Instantiate(lampPrefab, r.transform, false);
                                lamp.name = $"ThemeLamp_{wantedLamp}";
                                lamp.transform.localPosition = Vector3.zero;
                                lamp.transform.localRotation = Quaternion.identity;
                                // Counter-scale if Orb itself is scaled
                                Vector3 ls = r.transform.localScale;
                                lamp.transform.localScale = new Vector3(
                                    ls.x > 0.01f ? 1f / ls.x : 1f,
                                    ls.y > 0.01f ? 1f / ls.y : 1f,
                                    ls.z > 0.01f ? 1f / ls.z : 1f);
                            }
                        }
                    }
                    else if (rn.StartsWith("stained") || rn.StartsWith("curveglass") || rn.Contains("lampshade") || rn.Contains("shade"))
                    {
                        if (!isCustomTheme) { r.SetPropertyBlock(null); continue; }
                        Color acc = theme.id == "theme_roppongi" ? boothNeon
                                  : theme.id == "theme_sakura"   ? new Color(1.0f, 0.72f, 0.84f)
                                  : new Color(1.0f, 0.84f, 0.44f);
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, acc);
                        _mpb.SetColor(BaseColorFactorProp, acc);
                        r.SetPropertyBlock(_mpb);
                    }
                }

                // Flagship Lv.4+ Champagne Ice Bucket & Lv.8+ 24K Gold Crown Crest on every booth
                ToggleBoothVipProp(booth.transform, "BoothVIP_Bucket", "Props3D/ClubDecor/booth_vip_bucket", decorLvl >= 4, new Vector3(0.24f, 0.72f, 0.35f));
                ToggleBoothVipProp(booth.transform, "BoothVIP_Crest",  "Props3D/ClubDecor/booth_vip_crest",  decorLvl >= 8, new Vector3(0.0f,  1.05f, -0.55f));
            }

            // 3. Theme-shift room lights (including Directional / MainFillLight for true Roppongi cyber mood!) & chandeliers
            int chandIdx = 0;
            foreach (var tf in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tf == null || tf.name != "UpgradeChandelier") continue;
                chandIdx++;
                Color chandCol = theme.id == "theme_roppongi" ? (chandIdx % 2 == 0 ? roppongiMagenta : wallAccentTint)
                               : theme.id == "theme_sakura"   ? new Color(1.0f, 0.72f, 0.84f)
                               : theme.id == "theme_imperial" ? new Color(1.0f, 0.86f, 0.44f)
                               : Color.white;
                foreach (var cr in tf.GetComponentsInChildren<Renderer>(true))
                {
                    if (cr == null) continue;
                    if (!isCustomTheme) { cr.SetPropertyBlock(null); continue; }
                    _mpb.Clear();
                    _mpb.SetColor(BaseColorProp, chandCol);
                    _mpb.SetColor(BaseColorFactorProp, chandCol);
                    if (theme.id == "theme_roppongi" || theme.id == "theme_sakura")
                        _mpb.SetColor(EmissionColorProp, chandCol * 0.45f);
                    cr.SetPropertyBlock(_mpb);
                }
            }

            foreach (var lt in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (lt == null) continue;
                string ln = lt.name.ToLower();
                if (lt.type == LightType.Directional || ln.Contains("mainfill"))
                {
                    lt.color = !isCustomTheme ? new Color(1.0f, 0.93f, 0.82f)
                             : theme.id == "theme_roppongi" ? new Color(0.58f, 0.72f, 1.00f)
                             : theme.id == "theme_sakura"   ? new Color(1.00f, 0.86f, 0.90f)
                             : new Color(1.00f, 0.90f, 0.64f);
                    continue;
                }
                if (ln.Contains("winglight") || ln.Contains("sconce") || ln.Contains("foregroundcarpetfill") || ln.Contains("boothwarmfill") || ln.Contains("discowarmglow") || ln.Contains("entrancefoyerglow"))
                {
                    Color baseWarm = new Color(1.0f, 0.80f, 0.48f);
                    Color targetCol = theme.id == "theme_roppongi" ? new Color(0.45f, 0.68f, 1.00f)
                                    : theme.id == "theme_sakura"   ? new Color(1.00f, 0.76f, 0.86f)
                                    : theme.id == "theme_imperial" ? new Color(1.00f, 0.88f, 0.48f)
                                    : baseWarm;
                    lt.color = isCustomTheme ? targetCol : baseWarm;
                }
                if (ln.Contains("chand") || ln.Contains("disco") || ln.Contains("stage"))
                    lt.intensity = 1.8f + soundLvl * 0.28f;
                else if (ln.Contains("bar") || ln.Contains("hero"))
                    lt.intensity = 1.6f + spaLvl * 0.26f;
            }

            // 4. Spawn / toggle architectural Upgrade Fixtures (Entrance Medallion, Twin Acoustic Towers, VIP Spa Bar)
            var root = GameObject.Find("ClubDecorCenterpieces");
            if (root == null) root = new GameObject("ClubDecorCenterpieces");

            foreach (var (upId, positions, upGlow) in UpgradeFixtures)
            {
                int lvl = EffectiveUpgradeLevel(prog, upId, previewUpgradeId);
                string key = $"up_{upId}";
                for (int pi = 0; pi < positions.Length; pi++)
                {
                    string slotName = positions.Length == 1 ? key : $"{key}_{pi}";
                    var existing = root.transform.Find(slotName);
                    if (lvl <= 0)
                    {
                        if (existing != null) existing.gameObject.SetActive(false);
                        continue;
                    }
                    if (existing == null)
                    {
                        var holder = new GameObject(slotName);
                        holder.transform.SetParent(root.transform, false);
                        holder.transform.position = positions[pi];
                        var glb = Resources.Load<GameObject>($"Props3D/ClubDecor/{key}");
                        if (glb != null)
                        {
                            var model = Object.Instantiate(glb, holder.transform, false);
                            model.name = "Model3D";
                        }
                        var ltObj = new GameObject("GlowLight");
                        ltObj.transform.SetParent(holder.transform, false);
                        bool isPiano = key == "cp_vip_statue";
                        bool isChamp = key == "cp_champagne";
                        ltObj.transform.localPosition = isPiano
                            ? new Vector3(0.8f, 2.3f, -1.1f)
                            : (isChamp ? new Vector3(0.2f, 2.1f, -0.7f) : new Vector3(0f, 1.2f, 0f));
                        var lt = ltObj.AddComponent<Light>();
                        lt.type = LightType.Point;
                        lt.renderMode = (isPiano || isChamp) ? LightRenderMode.ForcePixel : LightRenderMode.ForceVertex;
                        lt.shadows = LightShadows.None;
                        lt.color = upGlow;
                        lt.intensity = isPiano ? 6.0f : (isChamp ? 3.5f : 1.8f);
                        lt.range = isPiano ? 6.5f : (isChamp ? 4.5f : 4.0f);
                        existing = holder.transform;
                    }
                    existing.gameObject.SetActive(true);
                }
            }

            bool hasDisco = (activeCenterpieces != null && activeCenterpieces.Contains("cp_disco")) || extraPreviewCenterpieceId == "cp_disco";
            bool hasPiano = (activeCenterpieces != null && activeCenterpieces.Contains("cp_vip_statue")) || extraPreviewCenterpieceId == "cp_vip_statue";
            bool hasChand = (activeCenterpieces != null && activeCenterpieces.Contains("cp_chandelier")) || extraPreviewCenterpieceId == "cp_chandelier";

            // Search including inactive objects so toggling works reliably even when starting disabled
            foreach (var tf in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tf == null) continue;
                if (tf.name == "MosaicDiscoBall") tf.gameObject.SetActive(hasDisco);
                else if (tf.name == "CabaretTrophyCase3D") tf.gameObject.SetActive(!hasPiano);
                else if (tf.name == "BasePendant") tf.gameObject.SetActive(!hasChand);
                else if (tf.name == "UpgradeChandelier") tf.gameObject.SetActive(hasChand);
            }

            foreach (var cp in ClubDecorCatalog.Centerpieces)
            {
                bool active = (activeCenterpieces != null && activeCenterpieces.Contains(cp.id))
                           || cp.id == extraPreviewCenterpieceId;
                var existing = root.transform.Find(cp.id);
                if (!active)
                {
                    if (existing != null) existing.gameObject.SetActive(false);
                    continue;
                }

                if (existing == null)
                {
                    var holder = new GameObject(cp.id);
                    holder.transform.SetParent(root.transform, false);
                    holder.transform.position = cp.floorPos;

                    var glbPrefab = Resources.Load<GameObject>($"Props3D/ClubDecor/{cp.id}");
                    if (glbPrefab != null && cp.id != "cp_disco" && cp.id != "cp_chandelier")
                    {
                        var model = Object.Instantiate(glbPrefab, holder.transform, false);
                        model.name = "Model3D";
                        model.transform.localPosition = Vector3.zero;
                        model.transform.localRotation = Quaternion.identity;
                        model.transform.localScale = Vector3.one;
                    }
                    else if (cp.id == "cp_chandelier")
                    {
                        // Also spawn sculpted rose crystal chandelier accent if needed; main chandeliers tinted above
                    }

                    var ltObj = new GameObject("GlowLight");
                    ltObj.transform.SetParent(holder.transform, false);
                    ltObj.transform.localPosition = new Vector3(0f, 1.35f, 0f);
                    var lt = ltObj.AddComponent<Light>();
                    lt.type = LightType.Point;
                    lt.renderMode = LightRenderMode.ForceVertex;
                    lt.shadows = LightShadows.None;
                    lt.color = cp.glowColor;
                    lt.intensity = 2.2f;
                    lt.range = 4.0f;
                    existing = holder.transform;
                }
                existing.gameObject.SetActive(true);
            }

            // 5. Golden highlight ring showing exact placement of currently previewed item
            UpdatePreviewHighlightRing(root.transform, extraPreviewCenterpieceId, previewUpgradeId);
        }

        private static void UpdatePreviewHighlightRing(Transform root, string previewCpId, string previewUpId)
        {
            var ring = root.Find("DecorPreviewRing");
            Vector3? targetPos = null;
            if (!string.IsNullOrEmpty(previewCpId))
            {
                foreach (var cp in ClubDecorCatalog.Centerpieces)
                    if (cp.id == previewCpId) { targetPos = new Vector3(cp.floorPos.x, 0.04f, cp.floorPos.z); break; }
            }
            else if (!string.IsNullOrEmpty(previewUpId))
            {
                foreach (var (id, positions, _) in UpgradeFixtures)
                    if (id == previewUpId && positions.Length > 0) { targetPos = new Vector3(positions[0].x, 0.04f, positions[0].z); break; }
                if (previewUpId == "decor") targetPos = new Vector3(-2.4f, 0.04f, 0.8f);
            }

            if (!targetPos.HasValue)
            {
                if (ring != null) ring.gameObject.SetActive(false);
                return;
            }
            if (ring == null)
            {
                var rGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rGo.name = "DecorPreviewRing";
                rGo.transform.SetParent(root, false);
                rGo.transform.localScale = new Vector3(1.35f, 0.015f, 1.35f);
                var col = rGo.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
                var rend = rGo.GetComponent<Renderer>();
                if (rend != null)
                {
                    rend.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default"));
                    rend.sharedMaterial.color = new Color(1.0f, 0.84f, 0.28f, 0.85f);
                }
                ring = rGo.transform;
            }
            ring.position = targetPos.Value;
            ring.gameObject.SetActive(true);
        }

        public static Vector3? GetPreviewFocusWorldPos(string previewCpId, string previewUpId)
        {
            if (!string.IsNullOrEmpty(previewCpId))
            {
                foreach (var cp in ClubDecorCatalog.Centerpieces)
                    if (cp.id == previewCpId) return cp.floorPos;
            }
            if (!string.IsNullOrEmpty(previewUpId))
            {
                foreach (var (id, positions, _) in UpgradeFixtures)
                    if (id == previewUpId && positions.Length > 0) return positions[0];
                if (previewUpId == "decor") return new Vector3(-2.4f, 0.9f, 0.8f);
            }
            return null;
        }
    }
}
