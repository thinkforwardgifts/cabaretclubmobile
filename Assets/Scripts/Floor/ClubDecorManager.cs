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
                carpetTint = new Color(0.95f, 0.78f, 0.42f),
                accentLight = new Color(1.00f, 0.86f, 0.45f)
            },
            new ClubThemeDef
            {
                id = "theme_roppongi",
                name = "Neon Roppongi Cyber",
                diamondCost = 350,
                perkLabel = "+20% Champagne Time Charge",
                carpetTint = new Color(0.45f, 0.55f, 0.96f),
                accentLight = new Color(0.95f, 0.35f, 0.90f)
            },
            new ClubThemeDef
            {
                id = "theme_sakura",
                name = "Kyoto Sakura Blossom",
                diamondCost = 450,
                perkLabel = "+15% Region Fans & +15% Slower Mood",
                carpetTint = new Color(0.96f, 0.62f, 0.78f),
                accentLight = new Color(1.00f, 0.74f, 0.86f)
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
                floorPos = new Vector3(0.0f, 4.35f, 2.65f),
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
                floorPos = new Vector3(-5.65f, 0.16f, 4.85f),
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
        private static readonly int SmoothnessProp = Shader.PropertyToID("_Smoothness");
        private static readonly int GlossinessProp = Shader.PropertyToID("_Glossiness");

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

            // 1. Floor & Aisle Runner Theme tint + Marble Polish (_Smoothness) driven by Ambiance level
            foreach (var floorName in new[] { "CabaretDiamondFloor", "RedCarpetAisle" })
            {
                var floor = GameObject.Find(floorName);
                if (floor == null) continue;
                var r = floor.GetComponent<Renderer>();
                if (r != null && r.sharedMaterial != null)
                {
                    float smoothness = Mathf.Lerp(0.25f, 0.92f, ambianceLvl / 10f);
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetColor(BaseColorProp, theme.carpetTint);
                    _mpb.SetFloat(SmoothnessProp, smoothness);
                    _mpb.SetFloat(GlossinessProp, smoothness);
                    r.SetPropertyBlock(_mpb);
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

            // 2. Transform every Booth in the club based on Decor level (Velvet richness + warm lamp glow)
            Color boothVelvet = decorLvl >= 8 ? new Color(0.14f, 0.10f, 0.18f) // 24K Obsidian & Gold VIP
                              : decorLvl >= 4 ? new Color(0.32f, 0.04f, 0.18f) // Imperial Wine Burgundy
                              : decorLvl >= 1 ? new Color(0.55f, 0.04f, 0.10f) // Royal Crimson Velvet
                              : Color.white;
            foreach (var booth in Object.FindObjectsByType<Booth3DVisuals>(FindObjectsSortMode.None))
            {
                if (booth == null) continue;
                foreach (var lt in booth.GetComponentsInChildren<Light>(true))
                {
                    if (lt != null)
                        lt.intensity = 1.2f + decorLvl * 0.18f + ambianceLvl * 0.08f;
                }
                foreach (var r in booth.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || r.sharedMaterial == null) continue;
                    string rn = r.name.ToLower();
                    if (rn.Contains("sofa") || rn.Contains("cushion") || rn.Contains("seat") || rn.Contains("booth"))
                    {
                        Color c = decorLvl == 0 ? Color.white : Color.Lerp(Color.white, boothVelvet, 0.65f + decorLvl * 0.03f);
                        r.GetPropertyBlock(_mpb);
                        _mpb.SetColor(BaseColorProp, c);
                        r.SetPropertyBlock(_mpb);
                    }
                }

                // Flagship Lv.4+ Champagne Ice Bucket & Lv.8+ 24K Gold Crown Crest on every booth
                ToggleBoothVipProp(booth.transform, "BoothVIP_Bucket", "Props3D/ClubDecor/booth_vip_bucket", decorLvl >= 4, new Vector3(0.24f, 0.72f, 0.35f));
                ToggleBoothVipProp(booth.transform, "BoothVIP_Crest",  "Props3D/ClubDecor/booth_vip_crest",  decorLvl >= 8, new Vector3(0.0f,  1.05f, -0.55f));
            }

            // 3. Boost ceiling Chandelier & Stage lights driven by Sound level + Bar lights driven by Spa level
            foreach (var lt in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (lt == null || lt.type == LightType.Directional) continue;
                string ln = lt.name.ToLower();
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
                        ltObj.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                        var lt = ltObj.AddComponent<Light>();
                        lt.type = LightType.Point;
                        lt.renderMode = LightRenderMode.ForceVertex;
                        lt.shadows = LightShadows.None;
                        lt.color = upGlow;
                        lt.intensity = 1.8f;
                        lt.range = 4.0f;
                        existing = holder.transform;
                    }
                    existing.gameObject.SetActive(true);
                }
            }

            bool hasDisco = (activeCenterpieces != null && activeCenterpieces.Contains("cp_disco")) || extraPreviewCenterpieceId == "cp_disco";
            bool hasPiano = (activeCenterpieces != null && activeCenterpieces.Contains("cp_vip_statue")) || extraPreviewCenterpieceId == "cp_vip_statue";
            bool hasRoseChand = (activeCenterpieces != null && activeCenterpieces.Contains("cp_chandelier")) || extraPreviewCenterpieceId == "cp_chandelier";

            var sceneDisco = GameObject.Find("MosaicDiscoBall");
            if (sceneDisco != null) sceneDisco.SetActive(hasDisco);
            var trophyCase = GameObject.Find("CabaretTrophyCase3D");
            if (trophyCase != null) trophyCase.SetActive(!hasPiano);

            // Tint existing ceiling chandeliers to Rose Crystal when cp_chandelier is equipped
            Color chandTint = hasRoseChand ? new Color(1.00f, 0.68f, 0.82f) : Color.white;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r != null && r.transform.parent != null && r.transform.parent.name.StartsWith("Chandelier_"))
                {
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetColor(BaseColorProp, chandTint);
                    r.SetPropertyBlock(_mpb);
                }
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

                    if (cp.id == "cp_koi")
                    {
                        // Integrated Illuminated Koi Aquarium front panel on the existing VIPBarCounter
                        var tank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        tank.name = "KoiAquariumTank";
                        tank.transform.SetParent(holder.transform, false);
                        tank.transform.localPosition = new Vector3(0f, 0.56f, 0f);
                        tank.transform.localScale = new Vector3(7.35f, 0.92f, 0.14f);
                        var tRend = tank.GetComponent<Renderer>();
                        if (tRend != null)
                        {
                            tRend.material.color = new Color(0.12f, 0.78f, 0.95f);
                            if (tRend.material.HasProperty("_EmissionColor"))
                            {
                                tRend.material.EnableKeyword("_EMISSION");
                                tRend.material.SetColor("_EmissionColor", new Color(0.18f, 0.86f, 1.0f) * 1.45f);
                            }
                        }
                    }
                    else if (cp.id == "cp_vip_statue")
                    {
                        // Back-left Stage Grand Piano + Bench on round dark-wood podium
                        var podium = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        podium.name = "PianoStagePodium";
                        podium.transform.SetParent(holder.transform, false);
                        podium.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                        podium.transform.localScale = new Vector3(2.85f, 0.08f, 2.45f);
                        podium.GetComponent<Renderer>().material.color = new Color(0.22f, 0.10f, 0.07f);

                        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        body.name = "GrandPianoBody";
                        body.transform.SetParent(holder.transform, false);
                        body.transform.localPosition = new Vector3(-0.15f, 0.82f, 0.1f);
                        body.transform.localRotation = Quaternion.Euler(0f, 24f, 0f);
                        body.transform.localScale = new Vector3(1.45f, 0.34f, 1.85f);
                        body.GetComponent<Renderer>().material.color = new Color(0.06f, 0.06f, 0.08f);

                        var bench = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        bench.name = "GrandPianoBench";
                        bench.transform.SetParent(holder.transform, false);
                        bench.transform.localPosition = new Vector3(0.45f, 0.44f, -0.68f);
                        bench.transform.localRotation = Quaternion.Euler(0f, 24f, 0f);
                        bench.transform.localScale = new Vector3(0.75f, 0.14f, 0.36f);
                        bench.GetComponent<Renderer>().material.color = new Color(0.08f, 0.07f, 0.09f);
                    }
                    else
                    {
                        var glbPrefab = Resources.Load<GameObject>($"Props3D/ClubDecor/{cp.id}");
                        if (glbPrefab != null && cp.id != "cp_disco" && cp.id != "cp_chandelier")
                        {
                            var model = Object.Instantiate(glbPrefab, holder.transform, false);
                            model.name = "Model3D";
                            model.transform.localPosition = Vector3.zero;
                            model.transform.localRotation = Quaternion.identity;
                            model.transform.localScale = Vector3.one;
                        }
                        else if (cp.id != "cp_disco" && cp.id != "cp_chandelier")
                        {
                            var ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                            ped.name = "Pedestal";
                            ped.transform.SetParent(holder.transform, false);
                            ped.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                            ped.transform.localScale = new Vector3(0.55f, 0.45f, 0.55f);
                            var pRend = ped.GetComponent<Renderer>();
                            if (pRend != null) pRend.material.color = new Color(0.12f, 0.08f, 0.14f);

                            var orb = GameObject.CreatePrimitive(cp.id == "cp_champagne" ? PrimitiveType.Cylinder : PrimitiveType.Sphere);
                            orb.name = "Accent";
                            orb.transform.SetParent(holder.transform, false);
                            orb.transform.localPosition = new Vector3(0f, 1.15f, 0f);
                            orb.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
                            var oRend = orb.GetComponent<Renderer>();
                            if (oRend != null)
                            {
                                oRend.material.color = cp.glowColor;
                                if (oRend.material.HasProperty("_EmissionColor"))
                                {
                                    oRend.material.EnableKeyword("_EMISSION");
                                    oRend.material.SetColor("_EmissionColor", cp.glowColor * 1.4f);
                                }
                            }
                        }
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
