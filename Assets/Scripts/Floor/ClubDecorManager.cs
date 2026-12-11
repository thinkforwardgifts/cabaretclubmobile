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
        public int diamondCost;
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
                perkLabel = "Classic Cabaret Standard (No Bonus)",
                carpetTint = Color.white,
                accentLight = new Color(1.00f, 0.76f, 0.44f)
            },
            new ClubThemeDef
            {
                id = "theme_imperial",
                name = "Imperial Gold Lounge",
                diamondCost = 250,
                perkLabel = "+15% Guest Spend & +10% VIP/Wealthy Tips",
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
                perkLabel = "+15% Fans, -15% Mood & -15% Stamina Drain",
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
                diamondCost = 0,
                perkLabel = "+4% Slower Mood Decay",
                floorPos = new Vector3(0.0f, 4.78f, 1.95f),
                glowColor = new Color(1.00f, 0.58f, 0.80f)
            },
            new ClubCenterpieceDef
            {
                id = "cp_orchid",
                name = "Imperial Orchid Display",
                yenCost = 2400000,
                diamondCost = 0,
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

        public static float GetVipTipMult(ClubProgressionManager p) =>
            (p != null && p.activeThemeId == "theme_imperial") ? 1.10f : 1f;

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

        public static float GetStaminaDrainMult(ClubProgressionManager p)
        {
            if (p == null) return 1f;
            float m = p.activeThemeId == "theme_sakura" ? 0.85f : 1f;
            if (p.activeCenterpieceIds != null && p.activeCenterpieceIds.Contains("cp_koi")) m *= 0.97f;
            return m;
        }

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
        private static readonly int RimColorProp = Shader.PropertyToID("_RimColor");
        private static readonly int SpecColorProp = Shader.PropertyToID("_SpecColor");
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
        private static Mesh _throwPillowMesh;

        private static Mesh GetOrBuildThrowPillowMesh()
        {
            if (_throwPillowMesh != null) return _throwPillowMesh;
            var mesh = new Mesh { name = "ThrowPillowMesh" };
            const int N = 10;
            int ringStride = N + 1;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Build front (+Z) and back (-Z) puffed pillow surfaces with pinched edges & corner ears
            for (int side = 0; side < 2; side++)
            {
                float zSign = side == 0 ? 1f : -1f;
                int baseIdx = verts.Count;
                for (int iy = 0; iy <= N; iy++)
                {
                    float v = (iy / (float)N) * 2f - 1f;
                    for (int ix = 0; ix <= N; ix++)
                    {
                        float u = (ix / (float)N) * 2f - 1f;
                        float ear = 1f + 0.06f * (u * u) * (v * v);
                        float px = u * 0.19f * ear;
                        float py = v * 0.18f * ear;
                        float edgeFalloff = Mathf.Clamp01((1f - u * u * 0.92f) * (1f - v * v * 0.92f));
                        float dimple = 1f - 0.14f * Mathf.Exp(-(u * u + v * v) * 5.5f);
                        float pz = zSign * (0.008f + 0.075f * Mathf.Sqrt(edgeFalloff) * dimple);
                        verts.Add(new Vector3(px, py, pz));
                        uvs.Add(new Vector2(ix / (float)N, iy / (float)N));
                    }
                }
                for (int iy = 0; iy < N; iy++)
                {
                    for (int ix = 0; ix < N; ix++)
                    {
                        int a = baseIdx + iy * ringStride + ix;
                        int b = a + 1;
                        int c = a + ringStride;
                        int d = c + 1;
                        if (side == 0)
                        {
                            tris.Add(a); tris.Add(c); tris.Add(b);
                            tris.Add(b); tris.Add(c); tris.Add(d);
                        }
                        else
                        {
                            tris.Add(a); tris.Add(b); tris.Add(c);
                            tris.Add(b); tris.Add(d); tris.Add(c);
                        }
                    }
                }
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _throwPillowMesh = mesh;
            return _throwPillowMesh;
        }
        private static Texture2D _neutralVelvetTex;
        private static readonly System.Collections.Generic.Dictionary<Material, Texture> _origMainTex = new System.Collections.Generic.Dictionary<Material, Texture>();

        private static readonly (string id, Vector3[] positions, Color glow)[] UpgradeFixtures =
        {
            ("ambiance", new[] { new Vector3(0.0f, 0.02f, -4.2f) }, new Color(0.96f, 0.90f, 0.78f)),
            ("sound",    new[] { new Vector3(-4.2f, 0.02f, 5.4f), new Vector3(4.2f, 0.02f, 5.4f) }, new Color(0.65f, 0.92f, 1.00f)),
            ("spa",      new[] { new Vector3(4.6f, 0.02f, 3.6f) }, new Color(0.45f, 0.95f, 0.72f)),
        };

        private static string _activeBlenderRoomPath;
        private static GameObject _activeBlenderRoomGo;

        public static void EnsureBlenderRoomForTier(ClubProgressionManager prog, string overrideThemeId = null)
        {
            var gm = ClubSceneServices.Get<CabaretClub.Core.ClubGameManager>();
            bool use8Booths = (prog != null && (prog.IsDistrictUnlocked(6) || (prog.activeLineupIds != null && prog.activeLineupIds.Count >= 7)))
                || (gm != null && gm.activeLineupIds.Count >= 7);
            int tier = use8Booths ? 8 : 6;
            string tid = !string.IsNullOrEmpty(overrideThemeId) ? overrideThemeId : (prog != null ? prog.activeThemeId : "theme_classic");
            string themeKey = tid switch
            {
                "theme_imperial" => "imperial",
                "theme_roppongi" => "roppongi",
                "theme_sakura"   => "sakura",
                _                => "classic"
            };
            bool hasDecor = themeKey != "classic";
            string path = tier switch
            {
                8 => hasDecor ? $"ClubRooms/Blender/club_8booth_grand_velvet_{(themeKey == "classic" ? "v2" : themeKey)}" : "ClubRooms/Blender/club_8booth_grand_velvet_base",
                6 => hasDecor ? $"ClubRooms/Blender/club_6booth_upgraded_{themeKey}" : "ClubRooms/Blender/club_6booth_starter",
                _ => hasDecor ? $"ClubRooms/Blender/club_4booth_upgraded_{themeKey}" : "ClubRooms/Blender/club_4booth_starter"
            };
            if (_activeBlenderRoomGo != null && _activeBlenderRoomPath == path)
                return;

            var old = GameObject.Find("ClubRoom_BlenderV2");
            if (old != null) Object.Destroy(old);
            _activeBlenderRoomGo = null;
            _activeBlenderRoomPath = null;

            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null) return;
            _activeBlenderRoomGo = Object.Instantiate(prefab, Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
            _activeBlenderRoomGo.name = "ClubRoom_BlenderV2";
            _activeBlenderRoomPath = path;

            if (tier == 4)
                SnapWallSconcesToWalls(_activeBlenderRoomGo);

            foreach (var r in _activeBlenderRoomGo.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                string gn = r.gameObject.name;
                bool hideCeiling = gn.StartsWith("Ceiling", System.StringComparison.OrdinalIgnoreCase);
                bool hideTier4Fixture = tier == 4 && (
                    gn.StartsWith("Chandelier", System.StringComparison.OrdinalIgnoreCase)
                    || (gn.StartsWith("Pendant", System.StringComparison.OrdinalIgnoreCase)
                        && _activeBlenderRoomGo.transform.InverseTransformPoint(r.transform.position).z >= 0f));
                if (hideCeiling || hideTier4Fixture)
                    r.enabled = false;
            }

            if (_activeBlenderRoomGo.transform.Find("ClubRoom_WarmFillLight") == null)
            {
                var fillGo = new GameObject("ClubRoom_WarmFillLight");
                fillGo.transform.SetParent(_activeBlenderRoomGo.transform, false);
                fillGo.transform.localPosition = new Vector3(0f, 4.2f, 0f);
                var l = fillGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1.0f, 0.88f, 0.74f);
                l.range = 32f;
                l.intensity = 4.5f;
                l.shadows = LightShadows.None;
            }
            if (_activeBlenderRoomGo.transform.Find("ClubRoom_WarmDirFill") == null)
            {
                var dirGo = new GameObject("ClubRoom_WarmDirFill");
                dirGo.transform.SetParent(_activeBlenderRoomGo.transform, false);
                dirGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                var dl = dirGo.AddComponent<Light>();
                dl.type = LightType.Directional;
                dl.color = new Color(1.0f, 0.90f, 0.78f);
                dl.intensity = 1.25f;
                dl.shadows = LightShadows.None;
            }
            // Re-tint scene ReflectionProbes to warm amber (instead of Unity's default blue
            // ClearFlags background) so PBR wood/leather keeps rich specular brightness with zero blue tint.
            foreach (var probe in ClubSceneServices.GetAll<ReflectionProbe>(true))
            {
                if (probe == null) continue;
                probe.enabled = true;
                probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
                probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
                probe.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.SolidColor;
                probe.backgroundColor = new Color(0.36f, 0.24f, 0.15f, 1f);
                probe.intensity = 0.95f;
                probe.RenderProbe();
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.48f, 0.36f, 0.28f);
            RenderSettings.ambientSkyColor = new Color(0.48f, 0.36f, 0.28f);
            RenderSettings.ambientEquatorColor = new Color(0.40f, 0.30f, 0.23f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.20f, 0.15f);
            RenderSettings.skybox = null;
            RenderSettings.reflectionIntensity = 0.85f;

            var studioEnv = GameObject.Find("ClubInterior_StudioGLB");
            if (studioEnv != null) studioEnv.SetActive(false);

            var legacyRoom = GameObject.Find("Club3DRoom");
            if (legacyRoom != null)
            {
                foreach (var r in legacyRoom.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    bool keep = false;
                    for (Transform p = r.transform; p != null && p != legacyRoom.transform; p = p.parent)
                    {
                        if (p.name.StartsWith("Booth3D_") || p.name.StartsWith("Customer3D_") || p.name.StartsWith("Hostess3D_")
                            || p.name == "ClubRoom_BlenderV2" || p.name == "FoyerTuxedoHost3D" || p.name == "HeroBartender3D")
                        {
                            keep = true;
                            break;
                        }
                    }
                    r.enabled = keep;
                }
            }
            PositionStaffInBlenderRoom(_activeBlenderRoomGo);
        }

        private static void PositionStaffInBlenderRoom(GameObject roomRoot)
        {
            if (roomRoot == null) return;
            Transform podium = null;
            Transform backBar = null;
            foreach (var tf in roomRoot.GetComponentsInChildren<Transform>(true))
            {
                if (tf.name == "HostessPodium_Base") podium = tf;
                else if (tf.name == "BackBar_Base") backBar = tf;
            }

            var hostGo = GameObject.Find("FoyerTuxedoHost3D");
            if (hostGo != null && podium != null)
            {
                Vector3 hostPos = podium.position + roomRoot.transform.TransformVector(new Vector3(0.55f, 0f, -0.25f));
                hostPos.y = 0f;
                hostGo.transform.position = hostPos;
                Vector3 lookTarget = new Vector3(0f, 0f, hostPos.z);
                if ((lookTarget - hostPos).sqrMagnitude > 0.01f)
                    hostGo.transform.rotation = Quaternion.LookRotation((lookTarget - hostPos).normalized, Vector3.up);
            }

            var bartenderGo = GameObject.Find("HeroBartender3D");
            if (bartenderGo != null && backBar != null)
            {
                Vector3 barPos = backBar.position + roomRoot.transform.TransformVector(new Vector3(0f, 0f, 0.72f));
                barPos.y = 0f;
                bartenderGo.transform.position = barPos;
                var patrol = bartenderGo.GetComponent<BartenderPatrol>();
                if (patrol != null)
                {
                    float lx = bartenderGo.transform.localPosition.x;
                    patrol.minX = lx - 1.5f;
                    patrol.maxX = lx + 1.5f;
                }
            }

            if (backBar != null)
                SyncBackBarInventoryShelf(backBar, roomRoot.transform);
        }

        public static void SyncBackBarInventoryShelf(Transform backBar, Transform roomRoot)
        {
            if (backBar == null) return;
            var existing = backBar.Find("BackBar_DynamicStock");
            if (existing != null) Object.Destroy(existing.gameObject);

            var shelfRoot = new GameObject("BackBar_DynamicStock");
            shelfRoot.transform.SetParent(backBar, false);

            var prog = ClubSceneServices.Get<CabaretClub.Core.ClubProgressionManager>();
            var inv = prog != null ? prog.inventory : null;

            string[] ids = { "sake", "wine", "tequila", "champagne", "clove", "cuban" };
            string[] resPaths = {
                "Props/Prop_Bar_JunmaiSake",
                "Props/Prop_Bar_VintageWine",
                "Props/Prop_Bar_GoldTequila",
                "Props/Prop_Bar_DomChampagne",
                "Props/Prop_Bar_CloveCigars",
                "Props/Prop_CubanCigar"
            };

            for (int i = 0; i < ids.Length; i++)
            {
                int stock = 1; // Default showcase when progression hasn't loaded yet
                bool unlocked = true;
                if (inv != null)
                {
                    var item = inv.Find(x => x != null && x.id == ids[i]);
                    if (item != null)
                    {
                        unlocked = item.unlocked;
                        stock = item.stock;
                    }
                }
                if (!unlocked && stock <= 0) continue;

                var prefab = Resources.Load<GameObject>(resPaths[i]);
                if (prefab == null) continue;

                int copies = inv == null ? 1 : Mathf.Clamp(Mathf.CeilToInt(stock / 3f), 1, 3);
                float slotX = -1.10f + i * 0.44f;
                for (int c = 0; c < copies; c++)
                {
                    var go = Object.Instantiate(prefab, shelfRoot.transform, false);
                    go.name = $"BackBar_{ids[i]}_{c}";
                    go.transform.localPosition = new Vector3(slotX + (c - 1) * 0.08f, 1.02f, -0.10f);
                    go.transform.localRotation = Quaternion.Euler(0f, (c * 14f) - 10f, 0f);
                    go.transform.localScale = Vector3.one * (ids[i] == "cuban" ? 1.15f : 0.95f);
                }
            }
        }

        private static void SnapWallSconcesToWalls(GameObject roomRoot)
        {
            if (roomRoot == null) return;
            Transform rootTf = roomRoot.transform;
            Transform leftWall = null, rightWall = null, backWall = null;
            var allTfs = roomRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < allTfs.Length; i++)
            {
                string n = allTfs[i].name;
                if (n == "Wall_Left_Damask") leftWall = allTfs[i];
                else if (n == "Wall_Right_Damask") rightWall = allTfs[i];
                else if (n == "Wall_Back_Damask") backWall = allTfs[i];
            }

            Vector3 leftLocal = leftWall != null ? rootTf.InverseTransformPoint(leftWall.position) : new Vector3(-6.20f, 0f, 0f);
            Vector3 rightLocal = rightWall != null ? rootTf.InverseTransformPoint(rightWall.position) : new Vector3(6.20f, 0f, 0f);
            Vector3 backLocal = backWall != null ? rootTf.InverseTransformPoint(backWall.position) : new Vector3(0f, 0f, -4.95f);

            for (int i = 0; i < allTfs.Length; i++)
            {
                Transform plate = allTfs[i];
                if (!plate.name.StartsWith("Sconce_") || !plate.name.EndsWith("_Plate")) continue;
                string prefix = plate.name.Substring(0, plate.name.Length - "Plate".Length);
                Vector3 pLocal = rootTf.InverseTransformPoint(plate.position);
                Vector3 deltaLocal = Vector3.zero;
                if (pLocal.x < -3.5f)
                    deltaLocal.x = (leftLocal.x + 0.08f) - pLocal.x;
                else if (pLocal.x > 3.5f)
                    deltaLocal.x = (rightLocal.x - 0.08f) - pLocal.x;
                else if (pLocal.z < -3.5f)
                    deltaLocal.z = (backLocal.z + 0.08f) - pLocal.z;

                if (deltaLocal.sqrMagnitude < 0.0001f) continue;
                Vector3 deltaWorld = rootTf.TransformVector(deltaLocal);
                for (int j = 0; j < allTfs.Length; j++)
                {
                    if (allTfs[j].name.StartsWith(prefix))
                        allTfs[j].position += deltaWorld;
                }
            }
        }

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
            EnsureBlenderRoomForTier(prog, themeId);
            var lighting = ClubSceneServices.Get<ClubLightingController>();
            if (lighting != null) lighting.ApplyThemeLighting(themeId);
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
            if (_neutralVelvetTex == null) _neutralVelvetTex = Resources.Load<Texture2D>("Textures/velvet_neutral");
            if (_neutralVelvetTex != null && _neutralVelvetTex.wrapMode != TextureWrapMode.Repeat)
                _neutralVelvetTex.wrapMode = TextureWrapMode.Repeat;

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
                    if (isRunner && theme.id == "theme_sakura")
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

            foreach (var r in ClubSceneServices.GetAll<Renderer>(true))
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
                else if (rn == "TableTopStone" || (r.sharedMaterial != null && r.sharedMaterial.name.ToLower().Contains("neromarquina")))
                {
                    if (r.sharedMaterial != null && !_origMainTex.ContainsKey(r.sharedMaterial))
                        _origMainTex[r.sharedMaterial] = r.sharedMaterial.HasProperty(BaseMapProp) ? r.sharedMaterial.GetTexture(BaseMapProp) : r.sharedMaterial.mainTexture;
                    if (theme.id == "theme_sakura")
                    {
                        Color hinokiTop = new Color(0.76f, 0.56f, 0.36f);
                        Texture2D fTex = _neutralVelvetTex != null ? _neutralVelvetTex : Texture2D.whiteTexture;
                        r.material.SetTexture(BaseMapProp, fTex);
                        r.material.mainTexture = fTex;
                        r.material.SetColor(BaseColorProp, hinokiTop);
                        r.material.SetColor(BaseColorFactorProp, hinokiTop);
                        r.material.SetColor(ShadowTintProp, hinokiTop * 0.68f);
                        r.material.SetColor(AmbientLiftProp, hinokiTop * 0.24f);
                        r.SetPropertyBlock(null);
                    }
                    else
                    {
                        if (r.sharedMaterial != null && _origMainTex.TryGetValue(r.sharedMaterial, out var ot) && ot != null)
                        {
                            r.material.SetTexture(BaseMapProp, ot);
                            r.material.mainTexture = ot;
                        }
                        if (theme.id == "theme_roppongi")
                        {
                            Color cyberTop = new Color(0.24f, 0.30f, 0.44f);
                            _mpb.Clear();
                            _mpb.SetColor(BaseColorProp, cyberTop);
                            _mpb.SetColor(BaseColorFactorProp, cyberTop);
                            _mpb.SetColor(ShadowTintProp, cyberTop * 0.65f);
                            r.SetPropertyBlock(_mpb);
                        }
                        else r.SetPropertyBlock(null);
                    }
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
                    if (rn == "Pilaster" && Mathf.Abs(r.transform.position.x) < 7.5f)
                    {
                        r.enabled = false;
                        continue;
                    }
                    if (!isCustomTheme)
                    {
                        if (r.sharedMaterial != null && _origMainTex.TryGetValue(r.sharedMaterial, out var ot) && ot != null)
                        {
                            if (r.sharedMaterial.HasProperty(BaseMapProp)) r.sharedMaterial.SetTexture(BaseMapProp, ot);
                            r.sharedMaterial.mainTexture = ot;
                        }
                        r.SetPropertyBlock(null);
                        continue;
                    }
                    if (r.sharedMaterial != null && !_origMainTex.ContainsKey(r.sharedMaterial))
                        _origMainTex[r.sharedMaterial] = r.sharedMaterial.HasProperty(BaseMapProp) ? r.sharedMaterial.GetTexture(BaseMapProp) : r.sharedMaterial.mainTexture;
                    Color woodTint = theme.id == "theme_imperial" ? new Color(0.46f, 0.28f, 0.12f)
                                   : theme.id == "theme_roppongi" ? new Color(0.10f, 0.12f, 0.22f)
                                   : new Color(0.68f, 0.48f, 0.30f);
                    _mpb.Clear();
                    if (_neutralVelvetTex != null && (rn.StartsWith("Pilaster") || rn.StartsWith("LeftWallPilaster")))
                    {
                        _mpb.SetTexture(BaseMapProp, _neutralVelvetTex);
                        _mpb.SetTexture(MainTexProp, _neutralVelvetTex);
                    }
                    _mpb.SetColor(BaseColorProp, woodTint);
                    _mpb.SetColor(ShadowTintProp, woodTint * 0.65f);
                    _mpb.SetColor(AmbientLiftProp, woodTint * 0.28f);
                    _mpb.SetColor(RimColorProp, woodTint * 0.55f);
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
            if (studioEnv != null && _activeBlenderRoomGo == null)
            {
                int panelIdx = 0;
                foreach (var r in studioEnv.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    if (!isCustomTheme) { r.enabled = true; r.SetPropertyBlock(null); continue; }
                    string rn = r.name.ToLower();
                    if (rn.Contains("alcovediamond") && theme.id == "theme_sakura")
                    {
                        r.enabled = false;
                        continue;
                    }
                    r.enabled = true;
                    if (rn.Contains("door") || rn.Contains("staffdoor"))
                    {
                        Color dCol = theme.id == "theme_roppongi" ? new Color(0.08f, 0.10f, 0.18f)
                                   : theme.id == "theme_imperial" ? new Color(0.56f, 0.40f, 0.18f)
                                   : new Color(0.76f, 0.56f, 0.40f);
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, dCol);
                        _mpb.SetColor(BaseColorFactorProp, dCol);
                        _mpb.SetColor(ShadowTintProp, dCol * 0.65f);
                        _mpb.SetColor(AmbientLiftProp, dCol * 0.20f);
                        r.SetPropertyBlock(_mpb);
                    }
                    else if (rn.Contains("foregroundcarpetfloor"))
                    {
                        Color fgCol = theme.id == "theme_imperial" ? new Color(0.76f, 0.62f, 0.40f)
                                    : theme.id == "theme_roppongi" ? new Color(0.18f, 0.22f, 0.42f)
                                    : new Color(0.62f, 0.34f, 0.48f);
                        Texture2D fgTex = themeCarpetTex != null ? themeCarpetTex : (_neutralVelvetTex != null ? _neutralVelvetTex : Texture2D.whiteTexture);
                        r.material.SetTexture(BaseMapProp, fgTex);
                        r.material.mainTexture = fgTex;
                        r.material.SetColor(BaseColorProp, fgCol);
                        r.material.SetColor(ShadowTintProp, fgCol * 0.70f);
                        r.material.SetColor(AmbientLiftProp, fgCol * 0.18f);
                        r.material.SetColor(RimColorProp, fgCol * 0.12f);
                        r.material.SetColor(SpecColorProp, fgCol * 0.12f);
                        r.SetPropertyBlock(null);
                    }
                    else if (rn.Contains("forerunnermed") && (rn.Contains("outerfield") || rn.Contains("diamondinset")))
                    {
                        Color medCol = theme.id == "theme_roppongi" ? new Color(0.06f, 0.09f, 0.22f)
                                     : theme.id == "theme_imperial" ? new Color(0.94f, 0.86f, 0.62f)
                                     : new Color(0.88f, 0.78f, 0.72f);
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, medCol);
                        _mpb.SetColor(BaseColorFactorProp, medCol);
                        _mpb.SetColor(ShadowTintProp, medCol * 0.70f);
                        _mpb.SetColor(AmbientLiftProp, medCol * 0.30f);
                        r.SetPropertyBlock(_mpb);
                    }
                    else if (rn.Contains("forerunnermed") && (rn.Contains("ring") || rn.Contains("star") || rn.Contains("boss") || rn.Contains("diamondouter")))
                    {
                        Color rCol = theme.id == "theme_roppongi" ? wallAccentTint
                                   : theme.id == "theme_imperial" ? new Color(0.96f, 0.82f, 0.34f)
                                   : new Color(0.86f, 0.62f, 0.48f);
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, rCol);
                        _mpb.SetColor(BaseColorFactorProp, rCol);
                        if (theme.id == "theme_roppongi") _mpb.SetColor(EmissionColorProp, rCol * 1.15f);
                        r.SetPropertyBlock(_mpb);
                    }
                    else if (rn.Contains("forerunner"))
                    {
                        bool isBorder = rn.Contains("border") || rn.Contains("diamondinset");
                        Color fgCol = theme.id == "theme_imperial"
                            ? (isBorder ? new Color(0.95f, 0.78f, 0.30f) : new Color(0.96f, 0.90f, 0.72f))
                            : theme.id == "theme_roppongi"
                            ? (rn.Contains("borders") ? roppongiMagenta : wallAccentTint)
                            : (isBorder ? new Color(0.76f, 0.56f, 0.44f) : new Color(0.88f, 0.80f, 0.76f));
                        Texture2D fgTex = _neutralVelvetTex != null ? _neutralVelvetTex : Texture2D.whiteTexture;
                        r.material.SetTexture(BaseMapProp, fgTex);
                        r.material.mainTexture = fgTex;
                        r.material.SetColor(BaseColorProp, fgCol);
                        r.material.SetColor(ShadowTintProp, fgCol * 0.72f);
                        r.material.SetColor(AmbientLiftProp, fgCol * 0.28f);
                        r.material.SetColor(RimColorProp, fgCol * 0.15f);
                        r.material.SetColor(SpecColorProp, fgCol * 0.15f);
                        if (theme.id == "theme_roppongi" && rn.Contains("border"))
                            r.material.SetColor(EmissionColorProp, fgCol * 1.35f);
                        else if (theme.id == "theme_imperial" && rn.Contains("border"))
                            r.material.SetColor(EmissionColorProp, fgCol * 0.35f);
                        else
                            r.material.SetColor(EmissionColorProp, Color.black);
                        r.SetPropertyBlock(null);
                    }
                    else if (rn.Contains("velvetrope"))
                    {
                        Color ropeCol = theme.id == "theme_imperial" ? new Color(0.88f, 0.68f, 0.20f)
                                      : theme.id == "theme_roppongi" ? new Color(0.32f, 0.14f, 0.56f)
                                      : new Color(0.86f, 0.48f, 0.64f);
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, ropeCol);
                        _mpb.SetColor(ShadowTintProp, ropeCol * 0.65f);
                        r.SetPropertyBlock(_mpb);
                    }
                    else if (rn.Contains("sidewalkforemed") && (rn.Contains("outerfield") || rn.Contains("diamondinset")))
                    {
                        Color medCol = theme.id == "theme_roppongi" ? new Color(0.06f, 0.09f, 0.22f)
                                     : theme.id == "theme_imperial" ? new Color(0.92f, 0.82f, 0.52f)
                                     : new Color(0.84f, 0.68f, 0.68f);
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, medCol);
                        _mpb.SetColor(BaseColorFactorProp, medCol);
                        _mpb.SetColor(ShadowTintProp, medCol * 0.70f);
                        _mpb.SetColor(AmbientLiftProp, medCol * 0.30f);
                        r.SetPropertyBlock(_mpb);
                    }
                    else if (rn.Contains("stepled"))
                    {
                        Color ledCol = theme.id == "theme_roppongi" ? wallAccentTint
                                     : theme.id == "theme_sakura"   ? new Color(1.0f, 0.72f, 0.84f)
                                     : new Color(1.0f, 0.84f, 0.42f);
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, ledCol);
                        _mpb.SetColor(EmissionColorProp, ledCol * 1.1f);
                        r.SetPropertyBlock(_mpb);
                    }
                    else if (rn.Contains("damask") && !rn.Contains("frame"))
                    {
                        Color envTint = theme.id == "theme_imperial" ? new Color(0.86f, 0.78f, 0.58f)
                                      : theme.id == "theme_roppongi" ? new Color(0.08f, 0.10f, 0.22f)
                                      : new Color(0.95f, 0.88f, 0.84f);
                        Texture2D wallTex = _neutralVelvetTex != null ? _neutralVelvetTex : Texture2D.whiteTexture;
                        r.material.SetTexture(BaseMapProp, wallTex);
                        r.material.mainTexture = wallTex;
                        r.material.SetColor(BaseColorProp, envTint);
                        r.material.SetColor(BaseColorFactorProp, envTint);
                        r.material.SetColor(ShadowTintProp, envTint * 0.75f);
                        r.material.SetColor(AmbientLiftProp, envTint * 0.30f);
                        r.material.SetColor(RimColorProp, envTint * 0.15f);
                        r.SetPropertyBlock(null);
                    }
                    else if (rn.Contains("panel") || rn.Contains("wall") || rn.Contains("curtain") || rn.Contains("drape"))
                    {
                        Color envTint = theme.id == "theme_imperial" ? new Color(1.16f, 0.96f, 0.58f)
                                      : theme.id == "theme_roppongi" ? new Color(0.11f, 0.13f, 0.28f)
                                      : new Color(1.16f, 1.00f, 0.92f);
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, envTint);
                        _mpb.SetColor(BaseColorFactorProp, envTint);
                        r.SetPropertyBlock(_mpb);
                    }
                    else if (rn.Contains("trim") || rn.Contains("gold") || rn.Contains("frame") || rn.Contains("alcovediamond") || ((rn.Contains("brass") || (r.sharedMaterial != null && r.sharedMaterial.name.ToLower().Contains("brass"))) && !rn.Contains("shade")))
                    {
                        Color dCol = (theme.id == "theme_roppongi" && (++panelIdx % 2 == 0)) ? roppongiMagenta : wallAccentTint;
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, dCol);
                        _mpb.SetColor(BaseColorFactorProp, dCol);
                        _mpb.SetColor(ShadowTintProp, dCol * 0.70f);
                        _mpb.SetColor(AmbientLiftProp, dCol * 0.35f);
                        if (theme.id == "theme_roppongi") _mpb.SetColor(EmissionColorProp, dCol * (rn.Contains("alcovediamond") ? 1.05f : 0.75f));
                        r.SetPropertyBlock(_mpb);
                    }
                }
            }

            // Spawn/update ForeRunnerCreamStrip between ForeRunnerBorderN and ForeRunnerBorderS
            var foreN = studioEnv != null ? studioEnv.transform.Find("ForeRunnerBorderN")?.GetComponent<Renderer>() : null;
            var foreS = studioEnv != null ? studioEnv.transform.Find("ForeRunnerBorderS")?.GetComponent<Renderer>() : null;
            var stripRoot = GameObject.Find("ClubDecorCenterpieces") ?? new GameObject("ClubDecorCenterpieces");
            var existingStrip = stripRoot.transform.Find("ForeRunnerCreamStrip");
            if (!isCustomTheme || foreN == null || foreS == null)
            {
                if (existingStrip != null) existingStrip.gameObject.SetActive(false);
            }
            else
            {
                if (existingStrip == null)
                {
                    var sq = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    sq.name = "ForeRunnerCreamStrip";
                    sq.transform.SetParent(stripRoot.transform, false);
                    var col = sq.GetComponent<Collider>();
                    if (col != null) Object.Destroy(col);
                    var sr = sq.GetComponent<Renderer>();
                    var shader = Shader.Find("CabaretClub/URP/AnimeEnv") ?? Shader.Find("Universal Render Pipeline/Lit");
                    if (shader != null) sr.sharedMaterial = new Material(shader);
                    existingStrip = sq.transform;
                }
                existingStrip.gameObject.SetActive(true);
                var bN = foreN.bounds;
                var bS = foreS.bounds;
                float minZ = Mathf.Min(bN.min.z, bS.min.z);
                float maxZ = Mathf.Max(bN.max.z, bS.max.z);
                float width = Mathf.Max(bN.size.x, bS.size.x);
                float centerX = (bN.center.x + bS.center.x) * 0.5f;
                float centerZ = (minZ + maxZ) * 0.5f;
                float depth = Mathf.Max(0.4f, maxZ - minZ - 0.08f);
                float floorY = Mathf.Max(bN.center.y, bS.center.y) - 0.002f;
                existingStrip.position = new Vector3(centerX, floorY, centerZ);
                existingStrip.rotation = Quaternion.Euler(90f, 0f, 0f);
                existingStrip.localScale = new Vector3(width, depth, 1f);
                var stripR = existingStrip.GetComponent<Renderer>();
                Color sCol = theme.id == "theme_imperial" ? new Color(1.00f, 0.94f, 0.76f)
                           : theme.id == "theme_roppongi" ? new Color(0.05f, 0.07f, 0.16f)
                           : new Color(0.94f, 0.88f, 0.80f);
                Texture2D sTex = _neutralVelvetTex != null ? _neutralVelvetTex : Texture2D.whiteTexture;
                _mpb.Clear();
                _mpb.SetTexture(BaseMapProp, sTex);
                _mpb.SetTexture(MainTexProp, sTex);
                _mpb.SetColor(BaseColorProp, sCol);
                _mpb.SetColor(ShadowTintProp, sCol * 0.78f);
                _mpb.SetColor(AmbientLiftProp, sCol * 0.36f);
                _mpb.SetColor(RimColorProp, Color.black);
                _mpb.SetColor(SpecColorProp, Color.black);
                if (theme.id == "theme_imperial" || theme.id == "theme_sakura")
                    _mpb.SetColor(EmissionColorProp, sCol * (theme.id == "theme_imperial" ? 0.32f : 0.24f));
                else
                    _mpb.SetColor(EmissionColorProp, Color.black);
                stripR.SetPropertyBlock(_mpb);
            }

            // 1b. Theme-morphed Micro-Prop colors (throw pillows, oshibori trays, votive glow)
            Color pillowTint = theme.id == "theme_imperial" ? new Color(0.98f, 0.86f, 0.52f)
                             : theme.id == "theme_roppongi" ? new Color(0.48f, 0.24f, 0.78f)
                             : theme.id == "theme_sakura"   ? new Color(0.95f, 0.62f, 0.76f)
                             : new Color(0.58f, 0.08f, 0.18f);
            Color trayTint   = theme.id == "theme_imperial" ? new Color(0.85f, 0.68f, 0.24f)
                             : theme.id == "theme_roppongi" ? new Color(0.10f, 0.11f, 0.15f)
                             : theme.id == "theme_sakura"   ? new Color(0.76f, 0.58f, 0.42f)
                             : new Color(0.12f, 0.06f, 0.06f);
            foreach (var booth in ClubSceneServices.GetAll<Booth3DVisuals>(true))
            {
                if (booth == null) continue;
                bool isStraightBooth = booth.transform.position.x > -3.0f;
                for (int pi = 0; pi < 2; pi++)
                {
                    string pName = pi == 0 ? "MicroProp_Pillow_L" : "MicroProp_Pillow_R";
                    var exP = booth.transform.Find(pName);
                    if (!isCustomTheme)
                    {
                        if (exP != null) exP.gameObject.SetActive(false);
                        continue;
                    }
                    if (exP != null && exP.GetComponent<MeshFilter>()?.sharedMesh?.name != "ThrowPillowMesh")
                    {
                        Object.DestroyImmediate(exP.gameObject);
                        exP = null;
                    }
                    if (exP == null)
                    {
                        var pq = new GameObject(pName, typeof(MeshFilter), typeof(MeshRenderer));
                        pq.transform.SetParent(booth.transform, false);
                        pq.GetComponent<MeshFilter>().sharedMesh = GetOrBuildThrowPillowMesh();
                        var pr = pq.GetComponent<MeshRenderer>();
                        var shader = Shader.Find("CabaretClub/URP/AnimeEnv") ?? Shader.Find("Universal Render Pipeline/Lit");
                        if (shader != null) pr.sharedMaterial = new Material(shader);
                        exP = pq.transform;
                    }
                    exP.gameObject.SetActive(true);
                    float sx = isStraightBooth ? (pi == 0 ? -0.88f : 0.88f) : (pi == 0 ? -0.64f : 0.64f);
                    float sz = isStraightBooth ? 0.44f : 0.52f;
                    exP.localPosition = new Vector3(sx, 0.64f, sz);
                    // +12 deg X-tilt leans the top of the upright pillow gently BACK against the backrest!
                    exP.localRotation = Quaternion.Euler(12f, pi == 0 ? (isStraightBooth ? 28f : 34f) : (isStraightBooth ? -28f : -34f), pi == 0 ? 4f : -4f);
                    exP.localScale = Vector3.one;
                    var pRend = exP.GetComponent<Renderer>();
                    if (pRend != null)
                    {
                        Texture2D pTex = _neutralVelvetTex != null ? _neutralVelvetTex : Texture2D.whiteTexture;
                        pRend.sharedMaterial.SetTexture(BaseMapProp, pTex);
                        pRend.sharedMaterial.mainTexture = pTex;
                    }
                }
                foreach (var r in booth.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    if (r.name.StartsWith("MicroProp_Pillow"))
                    {
                        bool isImpFrontPillow = theme.id == "theme_imperial" && booth.transform.position.z < -0.5f && booth.transform.position.x > -3.0f;
                        Color pCol = isImpFrontPillow ? new Color(0.70f, 0.50f, 0.22f)
                                   : theme.id == "theme_imperial" ? new Color(0.92f, 0.74f, 0.38f)
                                   : theme.id == "theme_sakura"   ? (r.name.EndsWith("_L") ? new Color(0.95f, 0.66f, 0.78f) : new Color(0.38f, 0.12f, 0.24f))
                                   : pillowTint;
                        r.GetPropertyBlock(_mpb);
                        _mpb.SetColor(BaseColorProp, pCol);
                        _mpb.SetColor(ShadowTintProp, pCol * 0.52f);
                        _mpb.SetColor(AmbientLiftProp, pCol * 0.18f);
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

            var heroBar = GameObject.Find("VIPBarCounter") ?? GameObject.Find("HeroBarAndBackBar3D");
            var backBarTf = GameObject.Find("BackBarCabinet")?.transform;
            if (heroBar != null)
            {
                foreach (var r in heroBar.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || r.sharedMaterial == null) continue;
                    if (backBarTf != null && r.transform.IsChildOf(backBarTf))
                        continue;
                    if (!isCustomTheme)
                    {
                        if (_origMainTex.TryGetValue(r.sharedMaterial, out var ot) && ot != null)
                        {
                            r.material.SetTexture(BaseMapProp, ot);
                            r.material.mainTexture = ot;
                        }
                        r.SetPropertyBlock(null);
                        continue;
                    }
                    string rn = r.name.ToLower();
                    if (rn.Contains("koi") || rn.Contains("water") || rn.Contains("glass") || rn.Contains("tank") || rn.Contains("fish") || rn.Contains("backlight")) continue;
                    if (!_origMainTex.ContainsKey(r.sharedMaterial))
                        _origMainTex[r.sharedMaterial] = r.sharedMaterial.HasProperty(BaseMapProp) ? r.sharedMaterial.GetTexture(BaseMapProp) : r.sharedMaterial.mainTexture;
                    bool isBarTrim = rn.Contains("brass") || rn.Contains("trim") || rn.Contains("rail");
                    Color barCol = theme.id == "theme_roppongi"
                                 ? (isBarTrim ? new Color(0.24f, 0.78f, 0.96f) : new Color(0.11f, 0.14f, 0.24f))
                                 : theme.id == "theme_imperial"
                                 ? (isBarTrim ? new Color(0.92f, 0.72f, 0.28f) : new Color(0.62f, 0.42f, 0.18f))
                                 : (isBarTrim ? new Color(0.84f, 0.64f, 0.46f) : new Color(0.72f, 0.52f, 0.34f));
                    if (theme.id == "theme_roppongi" && _neutralVelvetTex != null)
                    {
                        r.material.SetTexture(BaseMapProp, _neutralVelvetTex);
                        r.material.mainTexture = _neutralVelvetTex;
                    }
                    else if (_origMainTex.TryGetValue(r.sharedMaterial, out var ot) && ot != null)
                    {
                        r.material.SetTexture(BaseMapProp, ot);
                        r.material.mainTexture = ot;
                    }
                    _mpb.Clear();
                    _mpb.SetColor(BaseColorProp, barCol);
                    _mpb.SetColor(BaseColorFactorProp, barCol);
                    _mpb.SetColor(ShadowTintProp, barCol * 0.70f);
                    _mpb.SetColor(AmbientLiftProp, barCol * 0.24f);
                    if (theme.id == "theme_roppongi" && isBarTrim)
                        _mpb.SetColor(EmissionColorProp, barCol * 0.55f);
                    r.SetPropertyBlock(_mpb);
                }
            }

            // 1c. BackBarCabinet backlight panels (Cyan/Magenta in Roppongi, 24K Gold in Imperial, Soft Blossom in Sakura!)
            var backBar = GameObject.Find("BackBarCabinet");
            if (backBar != null)
            {
                foreach (var r in backBar.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    string rn = r.name.ToLower();
                    if (!isCustomTheme) { r.SetPropertyBlock(null); continue; }
                    if (rn.StartsWith("backlightpanel"))
                    {
                        Color blCol = theme.id == "theme_roppongi"
                            ? (rn.EndsWith("_0") ? wallAccentTint : roppongiMagenta)
                            : theme.id == "theme_imperial" ? new Color(1.0f, 0.72f, 0.24f)
                            : new Color(1.0f, 0.80f, 0.58f);
                        float emMult = theme.id == "theme_roppongi" ? 0.45f : 0.48f;
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, blCol);
                        _mpb.SetColor(BaseColorFactorProp, blCol);
                        _mpb.SetColor(EmissionColorProp, blCol * emMult);
                        r.SetPropertyBlock(_mpb);
                    }
                    else if (rn.Contains("wood") || rn.Contains("arch") || rn.Contains("shelf") || rn.Contains("pillar"))
                    {
                        if (theme.id == "theme_roppongi")
                        {
                            Color darkBar = new Color(0.10f, 0.12f, 0.20f);
                            _mpb.Clear();
                            _mpb.SetColor(BaseColorProp, darkBar);
                            _mpb.SetColor(BaseColorFactorProp, darkBar);
                            r.SetPropertyBlock(_mpb);
                        }
                        else if (theme.id == "theme_imperial" || theme.id == "theme_sakura")
                        {
                            Color warmBar = theme.id == "theme_imperial" ? new Color(0.76f, 0.54f, 0.22f) : new Color(0.76f, 0.54f, 0.34f);
                            _mpb.Clear();
                            _mpb.SetColor(BaseColorProp, warmBar);
                            _mpb.SetColor(BaseColorFactorProp, warmBar);
                            r.SetPropertyBlock(_mpb);
                        }
                        else r.SetPropertyBlock(null);
                    }
                }
            }

            // 1d. Kyoto Sakura Back-Wall & Side-Wall Transparent Blossom Branch Overlays (visible ONLY in theme_sakura!)
            var decorRootForDecals = GameObject.Find("ClubDecorCenterpieces") ?? new GameObject("ClubDecorCenterpieces");
            var sakuraDecalSpecs = new (Vector3 pos, Vector3 rot, Vector3 scale)[]
            {
                (new Vector3(-6.0f, 3.25f, 5.73f), Vector3.zero, new Vector3(1.30f, 2.35f, 1f)),
                (new Vector3(-3.6f, 3.25f, 5.73f), Vector3.zero, new Vector3(1.30f, 2.35f, 1f)),
                (new Vector3(6.0f, 3.25f, 5.73f), Vector3.zero, new Vector3(1.30f, 2.35f, 1f)),
                (new Vector3(-7.62f, 3.25f, 2.20f), new Vector3(0f, -90f, 0f), new Vector3(2.10f, 2.35f, 1f)),
            };
            for (int si = 0; si < sakuraDecalSpecs.Length; si++)
            {
                string dName = $"SakuraWallDecal_{si}";
                var existingD = decorRootForDecals.transform.Find(dName);
                if (theme.id != "theme_sakura" || _sakuraWallTex == null)
                {
                    if (existingD != null) existingD.gameObject.SetActive(false);
                    continue;
                }
                if (existingD == null)
                {
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    q.name = dName;
                    q.transform.SetParent(decorRootForDecals.transform, false);
                    var col = q.GetComponent<Collider>();
                    if (col != null) Object.Destroy(col);
                    existingD = q.transform;
                }
                var qr = existingD.GetComponent<Renderer>();
                if (qr != null)
                {
                    var uMat = new Material(Shader.Find("Sprites/Default"));
                    uMat.SetTexture(MainTexProp, _sakuraWallTex);
                    uMat.mainTexture = _sakuraWallTex;
                    uMat.color = Color.white;
                    qr.sharedMaterial = uMat;
                }
                existingD.position = sakuraDecalSpecs[si].pos;
                existingD.rotation = Quaternion.Euler(sakuraDecalSpecs[si].rot);
                existingD.localScale = sakuraDecalSpecs[si].scale;
                existingD.gameObject.SetActive(true);
            }

            // 2. Transform every Booth in the club based on Theme + Decor level
            // Imperial: Espresso front row + Caramel-Amber back/round booths; Roppongi: Dark Slate; Sakura: Deep Wine-Plum!
            Color boothVelvet = decorLvl >= 8 ? new Color(0.14f, 0.10f, 0.18f)
                              : decorLvl >= 4 ? new Color(0.32f, 0.04f, 0.18f)
                              : decorLvl >= 1 ? new Color(0.55f, 0.04f, 0.10f)
                              : Color.white;
            int boothIdx = 0;
            foreach (var booth in ClubSceneServices.GetAll<Booth3DVisuals>(true))
            {
                if (booth == null) continue;
                boothIdx++;
                bool isImpFront = theme.id == "theme_imperial" && booth.transform.position.z < -0.5f && booth.transform.position.x > -3.0f;
                Color themeBoothVelvet = theme.id == "theme_imperial"
                    ? (isImpFront ? new Color(0.46f, 0.31f, 0.18f) : new Color(0.84f, 0.56f, 0.24f))
                    : theme.id == "theme_roppongi" ? new Color(0.18f, 0.20f, 0.30f)
                    : theme.id == "theme_sakura"   ? new Color(0.30f, 0.09f, 0.19f)
                    : Color.white;
                Color themeShadowTint = theme.id == "theme_imperial"
                    ? (isImpFront ? new Color(0.20f, 0.12f, 0.05f, 1f) : new Color(0.42f, 0.25f, 0.08f, 1f))
                    : theme.id == "theme_roppongi" ? new Color(0.06f, 0.07f, 0.16f, 1f)
                    : theme.id == "theme_sakura"   ? new Color(0.16f, 0.04f, 0.10f, 1f)
                    : new Color(0.46f, 0.22f, 0.34f, 1f);
                Color themeAmbientLift = theme.id == "theme_imperial"
                    ? (isImpFront ? new Color(0.14f, 0.09f, 0.04f, 1f) : new Color(0.28f, 0.16f, 0.05f, 1f))
                    : theme.id == "theme_roppongi" ? new Color(0.05f, 0.06f, 0.14f, 1f)
                    : theme.id == "theme_sakura"   ? new Color(0.11f, 0.03f, 0.08f, 1f)
                    : new Color(0.18f, 0.09f, 0.14f, 1f);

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
                    if (rn.Contains("shadow") || rn.Contains("contact") || rn.Contains("reveal"))
                        continue;
                    if (!rn.Contains("orb") && (rn.Contains("cornerlamp") || rn.Contains("lamppedestal") || mn.Contains("travertine"))
                        && !rn.Contains("cap") && !rn.Contains("collar") && !rn.Contains("kick"))
                    {
                        if (!isCustomTheme) { r.SetPropertyBlock(null); continue; }
                        Color pilCol = theme.id == "theme_roppongi" ? new Color(0.08f, 0.09f, 0.14f)
                                     : theme.id == "theme_imperial" ? new Color(0.94f, 0.86f, 0.70f)
                                     : new Color(0.94f, 0.86f, 0.82f);
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, pilCol);
                        _mpb.SetColor(BaseColorFactorProp, pilCol);
                        _mpb.SetColor(ShadowTintProp, pilCol * 0.65f);
                        _mpb.SetColor(AmbientLiftProp, pilCol * 0.22f);
                        _mpb.SetColor(RimColorProp, pilCol * 0.30f);
                        r.SetPropertyBlock(_mpb);
                        continue;
                    }
                    if (rn.Contains("carpetplinth") || mn.Contains("tiercarpet"))
                    {
                        if (!isCustomTheme)
                        {
                            if (_origMainTex.TryGetValue(r.sharedMaterial, out var ot) && ot != null)
                            {
                                r.material.SetTexture(BaseMapProp, ot);
                                r.material.mainTexture = ot;
                            }
                            r.SetPropertyBlock(null);
                            continue;
                        }
                        Color cpCol = theme.id == "theme_roppongi" ? (booth.transform.position.z > -0.5f ? new Color(0.08f, 0.11f, 0.24f) : new Color(0.16f, 0.22f, 0.44f))
                                    : theme.id == "theme_imperial" ? (booth.transform.position.z > -0.5f ? new Color(0.18f, 0.12f, 0.05f) : new Color(0.36f, 0.26f, 0.12f))
                                    : (booth.transform.position.z > -0.5f ? new Color(0.22f, 0.08f, 0.16f) : new Color(0.42f, 0.18f, 0.32f));
                        Texture2D cpTex = themeCarpetTex != null ? themeCarpetTex : _classicCarpetTex;
                        if (cpTex != null)
                        {
                            r.material.SetTexture(BaseMapProp, cpTex);
                            r.material.mainTexture = cpTex;
                        }
                        r.material.SetColor(BaseColorProp, cpCol);
                        r.material.SetColor(ShadowTintProp, cpCol * 0.60f);
                        r.material.SetColor(AmbientLiftProp, cpCol * 0.08f);
                        r.material.SetColor(RimColorProp, Color.black);
                        r.material.SetColor(SpecColorProp, Color.black);
                        r.SetPropertyBlock(null);
                        continue;
                    }
                    if (!rn.Contains("orb") && !rn.Contains("stained") && !rn.Contains("curveglass") && !rn.Contains("table") && !rn.Contains("lamp") && !rn.Contains("brass")
                        && (rn.Contains("wood") || rn.Contains("frame") || rn.Contains("rail") || rn.Contains("skirt") || rn.Contains("plinth") || rn.Contains("molding") || rn.Contains("_base") || rn.Contains("side") || rn.Contains("outer") || rn.Contains("panel") || mn.Contains("mahogany")))
                    {
                        if (!isCustomTheme)
                        {
                            if (_origMainTex.TryGetValue(r.sharedMaterial, out var ot) && ot != null)
                            {
                                r.material.SetTexture(BaseMapProp, ot);
                                r.material.mainTexture = ot;
                            }
                            r.SetPropertyBlock(null);
                            continue;
                        }
                        if (!_origMainTex.ContainsKey(r.sharedMaterial))
                            _origMainTex[r.sharedMaterial] = r.sharedMaterial.HasProperty(BaseMapProp) ? r.sharedMaterial.GetTexture(BaseMapProp) : r.sharedMaterial.mainTexture;
                        Color fCol = theme.id == "theme_roppongi" ? new Color(0.10f, 0.14f, 0.26f)
                                   : theme.id == "theme_imperial" ? new Color(0.38f, 0.26f, 0.13f)
                                   : new Color(0.64f, 0.44f, 0.26f);
                        Texture2D fTex = _neutralVelvetTex != null ? _neutralVelvetTex : Texture2D.whiteTexture;
                        r.material.SetTexture(BaseMapProp, fTex);
                        r.material.mainTexture = fTex;
                        r.material.SetColor(BaseColorProp, fCol);
                        r.material.SetColor(BaseColorFactorProp, fCol);
                        bool isCurveWood = rn.StartsWith("curvewood");
                        r.material.SetColor(ShadowTintProp, fCol * (isCurveWood ? 0.72f : 0.54f));
                        r.material.SetColor(AmbientLiftProp, fCol * (isCurveWood ? 0.36f : 0.18f));
                        Color rimCol = theme.id == "theme_roppongi" ? new Color(0.18f, 0.42f, 0.68f) : fCol * 0.36f;
                        r.material.SetColor(RimColorProp, rimCol);
                        r.material.SetColor(SpecColorProp, rimCol);
                        r.SetPropertyBlock(null);
                        continue;
                    }
                    if (!rn.Contains("wood") && !rn.Contains("frame") && !rn.Contains("rail") && !rn.Contains("skirt")
                        && !rn.Contains("brass")
                        && (rn.Contains("sofa") || rn.Contains("cushion") || rn.Contains("seat") || rn.Contains("booth") || rn.Contains("ottoman") || rn.Contains("rib") || rn.Contains("back")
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

                        // Use woven neutral velvet texture (never flat whiteTexture!) so tufts & highlights stay rich
                        Texture2D velTex = _neutralVelvetTex != null ? _neutralVelvetTex : Texture2D.whiteTexture;
                        if (r.sharedMaterial.HasProperty(BaseMapProp)) r.sharedMaterial.SetTexture(BaseMapProp, velTex);
                        r.sharedMaterial.mainTexture = velTex;

                        Color c = isCustomTheme ? themeBoothVelvet : (decorLvl == 0 ? themeBoothVelvet : Color.Lerp(themeBoothVelvet, boothVelvet, 0.65f + decorLvl * 0.03f));
                        _mpb.Clear();
                        _mpb.SetTexture(BaseMapProp, velTex);
                        _mpb.SetTexture(MainTexProp, velTex);
                        _mpb.SetColor(BaseColorProp, c);
                        _mpb.SetColor(BaseColorFactorProp, c);
                        _mpb.SetColor(ShadowTintProp, themeShadowTint);
                        _mpb.SetColor(AmbientLiftProp, themeAmbientLift);
                        r.SetPropertyBlock(_mpb);
                    }
                    else if (rn.Contains("orb"))
                    {
                        if (_activeBlenderRoomGo != null) { r.enabled = false; continue; }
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
                                  : new Color(0.84f, 0.62f, 0.26f);
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, acc);
                        _mpb.SetColor(BaseColorFactorProp, acc);
                        if (theme.id == "theme_roppongi" && rn.Contains("shade"))
                            _mpb.SetColor(EmissionColorProp, acc * 1.4f);
                        r.SetPropertyBlock(_mpb);
                    }
                    else if (rn.Contains("tabletop") || rn.Contains("tablemarble") || mn.Contains("marble") || mn.Contains("neromarqu") || (rn.Contains("table") && (rn.Contains("top") || rn.Contains("marble") || rn.Contains("surface"))))
                    {
                        if (!isCustomTheme)
                        {
                            if (_origMainTex.TryGetValue(r.sharedMaterial, out var ot) && ot != null)
                            {
                                r.material.SetTexture(BaseMapProp, ot);
                                r.material.mainTexture = ot;
                            }
                            r.SetPropertyBlock(null);
                            continue;
                        }
                        if (!_origMainTex.ContainsKey(r.sharedMaterial))
                            _origMainTex[r.sharedMaterial] = r.sharedMaterial.HasProperty(BaseMapProp) ? r.sharedMaterial.GetTexture(BaseMapProp) : r.sharedMaterial.mainTexture;
                        if (theme.id == "theme_sakura")
                        {
                            // Kyoto Sakura concept art features warm honey-hinoki wood tabletops!
                            Color hinokiTop = new Color(0.76f, 0.56f, 0.36f);
                            Texture2D fTex = _neutralVelvetTex != null ? _neutralVelvetTex : Texture2D.whiteTexture;
                            r.material.SetTexture(BaseMapProp, fTex);
                            r.material.mainTexture = fTex;
                            r.material.SetColor(BaseColorProp, hinokiTop);
                            r.material.SetColor(BaseColorFactorProp, hinokiTop);
                            r.material.SetColor(ShadowTintProp, hinokiTop * 0.68f);
                            r.material.SetColor(AmbientLiftProp, hinokiTop * 0.24f);
                            r.SetPropertyBlock(null);
                        }
                        else if (theme.id == "theme_roppongi")
                        {
                            if (_origMainTex.TryGetValue(r.sharedMaterial, out var ot) && ot != null)
                            {
                                r.material.SetTexture(BaseMapProp, ot);
                                r.material.mainTexture = ot;
                            }
                            Color cyberTop = new Color(0.24f, 0.30f, 0.44f);
                            _mpb.Clear();
                            _mpb.SetColor(BaseColorProp, cyberTop);
                            _mpb.SetColor(BaseColorFactorProp, cyberTop);
                            _mpb.SetColor(ShadowTintProp, cyberTop * 0.65f);
                            r.SetPropertyBlock(_mpb);
                        }
                        else
                        {
                            if (_origMainTex.TryGetValue(r.sharedMaterial, out var ot) && ot != null)
                            {
                                r.material.SetTexture(BaseMapProp, ot);
                                r.material.mainTexture = ot;
                            }
                            r.SetPropertyBlock(null);
                        }
                        continue;
                    }
                    else if ((rn.Contains("brass") || mn.Contains("brass")) && !rn.Contains("lamp") && !rn.Contains("tray") && !rn.Contains("collar") && !rn.Contains("kick"))
                    {
                        if (!isCustomTheme) { r.SetPropertyBlock(null); continue; }
                        Color bCol = theme.id == "theme_roppongi" ? new Color(0.24f, 0.72f, 0.90f)
                                   : theme.id == "theme_sakura"   ? new Color(0.84f, 0.64f, 0.50f)
                                   : new Color(0.88f, 0.72f, 0.34f);
                        _mpb.Clear();
                        _mpb.SetColor(BaseColorProp, bCol);
                        _mpb.SetColor(BaseColorFactorProp, bCol);
                        _mpb.SetColor(ShadowTintProp, bCol * 0.70f);
                        _mpb.SetColor(AmbientLiftProp, bCol * 0.28f);
                        r.SetPropertyBlock(_mpb);
                    }
                }

                // Flagship Lv.4+ Champagne Ice Bucket & Lv.8+ 24K Gold Crown Crest on every booth
                ToggleBoothVipProp(booth.transform, "BoothVIP_Bucket", "Props3D/ClubDecor/booth_vip_bucket", decorLvl >= 4, new Vector3(0.24f, 0.72f, 0.35f));
                ToggleBoothVipProp(booth.transform, "BoothVIP_Crest",  "Props3D/ClubDecor/booth_vip_crest",  decorLvl >= 8, new Vector3(0.0f,  1.05f, -0.55f));
            }

            // 3. Theme-shift room lights (including Directional / MainFillLight for true Roppongi cyber mood!) & chandeliers
            int chandIdx = 0;
            foreach (var tf in ClubSceneServices.GetAll<Transform>(true))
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
                        _mpb.SetColor(EmissionColorProp, chandCol * 0.68f);
                    else
                        _mpb.SetColor(EmissionColorProp, chandCol * 0.30f);
                    cr.SetPropertyBlock(_mpb);
                }
            }

            foreach (var lt in ClubSceneServices.GetAll<Light>(true))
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
                if (lt.type != LightType.Directional && !ln.Contains("koi") && !ln.Contains("aquarium") && !ln.Contains("table"))
                {
                    Color baseWarm = new Color(1.0f, 0.80f, 0.48f);
                    Color targetCol = theme.id == "theme_roppongi" ? new Color(0.42f, 0.68f, 1.00f)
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
                        lt.intensity = isPiano ? 2.5f : (isChamp ? 2.2f : 1.4f);
                        lt.range = isPiano ? 4.2f : (isChamp ? 3.8f : 3.5f);
                        existing = holder.transform;
                    }
                    existing.gameObject.SetActive(true);
                    var gl = existing.Find("GlowLight")?.GetComponent<Light>();
                    if (gl != null)
                    {
                        gl.color = !isCustomTheme ? upGlow
                                 : theme.id == "theme_roppongi" ? new Color(0.45f, 0.72f, 1.00f)
                                 : theme.id == "theme_sakura"   ? new Color(1.00f, 0.78f, 0.88f)
                                 : new Color(1.00f, 0.88f, 0.48f);
                    }
                }
            }

            bool hasDisco = (activeCenterpieces != null && activeCenterpieces.Contains("cp_disco")) || extraPreviewCenterpieceId == "cp_disco";
            bool hasPiano = (activeCenterpieces != null && activeCenterpieces.Contains("cp_vip_statue")) || extraPreviewCenterpieceId == "cp_vip_statue";
            bool hasChand = (activeCenterpieces != null && activeCenterpieces.Contains("cp_chandelier")) || extraPreviewCenterpieceId == "cp_chandelier";

            // Search including inactive objects so toggling works reliably even when starting disabled
            foreach (var tf in ClubSceneServices.GetAll<Transform>(true))
            {
                if (tf == null) continue;
                if (tf.name == "MosaicDiscoBall") tf.gameObject.SetActive(hasDisco);
                else if (tf.name == "CabaretTrophyCase3D") tf.gameObject.SetActive(!hasPiano);
                else if (tf.name == "BasePendant") tf.gameObject.SetActive(!hasChand);
                else if (tf.name == "UpgradeChandelier") tf.gameObject.SetActive(hasChand);
            }

            // Hide starter upright piano when Stage Grand Piano (cp_vip_statue) is active
            if (_activeBlenderRoomGo != null && _activeBlenderRoomPath != null
                && (_activeBlenderRoomPath.Contains("_4booth_starter") || _activeBlenderRoomPath.Contains("_8booth_grand_velvet_base")))
            {
                bool showUprightPiano = !hasPiano;
                foreach (var r in _activeBlenderRoomGo.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    string gn = r.gameObject.name;
                    if (gn.StartsWith("UpPiano", System.StringComparison.OrdinalIgnoreCase)
                        || gn.StartsWith("Piano_", System.StringComparison.OrdinalIgnoreCase))
                        r.enabled = showUprightPiano;
                }
            }

            int activeTier = (prog != null && prog.IsDistrictUnlocked(6)) ? 8 : 6;

            foreach (var cp in ClubDecorCatalog.Centerpieces)
            {
                bool active = (activeCenterpieces != null && activeCenterpieces.Contains(cp.id))
                           || cp.id == extraPreviewCenterpieceId;
                // Avoid spawning a duplicate procedural centerpiece if the active Blender theme GLB already includes it
                if (active && _activeBlenderRoomGo != null)
                {
                    string bakedPrefix = cp.id == "cp_champagne" ? "Champagne"
                                       : cp.id == "cp_vip_statue" ? "GrandPiano"
                                       : cp.id == "cp_orchid" ? "Orchid"
                                       : cp.id == "cp_koi" ? "Koi"
                                       : cp.id == "cp_disco" ? "DiscoBall"
                                       : cp.id == "cp_chandelier" ? "Chandelier"
                                       : null;
                    if (bakedPrefix != null)
                    {
                        foreach (var r in _activeBlenderRoomGo.GetComponentsInChildren<Renderer>(true))
                        {
                            if (r != null && r.enabled && r.gameObject.name.StartsWith(bakedPrefix, System.StringComparison.OrdinalIgnoreCase))
                            {
                                active = false;
                                break;
                            }
                        }
                    }
                }
                var existing = root.transform.Find(cp.id);
                if (!active)
                {
                    if (existing != null) existing.gameObject.SetActive(false);
                    continue;
                }

                var (targetPos, targetScale) = GetCenterpiecePlacement(cp, activeTier);

                if (existing == null)
                {
                    var holder = new GameObject(cp.id);
                    holder.transform.SetParent(root.transform, false);
                    holder.transform.position = targetPos;
                    holder.transform.localScale = Vector3.one * targetScale;
                    existing = holder.transform;
                }
                else
                {
                    existing.position = targetPos;
                    existing.localScale = Vector3.one * targetScale;
                }

                if (existing.Find("Model3D") == null)
                {
                    var glbPrefab = Resources.Load<GameObject>($"Props3D/ClubDecor/{cp.id}");
                    if (glbPrefab != null && (_activeBlenderRoomGo != null || (cp.id != "cp_disco" && cp.id != "cp_chandelier")))
                    {
                        var model = Object.Instantiate(glbPrefab, existing, false);
                        model.name = "Model3D";
                        model.transform.localPosition = Vector3.zero;
                        model.transform.localRotation = Quaternion.identity;
                        model.transform.localScale = Vector3.one;
                    }
                }
                if (existing.Find("GlowLight") == null)
                {
                    var ltObj = new GameObject("GlowLight");
                    ltObj.transform.SetParent(existing, false);
                    ltObj.transform.localPosition = new Vector3(0f, 1.35f, 0f);
                    var lt = ltObj.AddComponent<Light>();
                    lt.type = LightType.Point;
                    lt.renderMode = LightRenderMode.ForceVertex;
                    lt.shadows = LightShadows.None;
                    lt.color = cp.glowColor;
                    lt.intensity = 2.2f;
                    lt.range = 4.0f;
                }
                existing.gameObject.SetActive(true);
                var gl2 = existing.Find("GlowLight")?.GetComponent<Light>();
                if (gl2 != null)
                {
                    gl2.color = !isCustomTheme ? cp.glowColor
                              : theme.id == "theme_roppongi" ? new Color(0.45f, 0.72f, 1.00f)
                              : theme.id == "theme_sakura"   ? new Color(1.00f, 0.78f, 0.88f)
                              : new Color(1.00f, 0.88f, 0.48f);
                }
            }

            // 5. Golden highlight ring showing exact placement of currently previewed item
            UpdatePreviewHighlightRing(root.transform, extraPreviewCenterpieceId, previewUpgradeId, activeTier);

            if (root.GetComponent<DiscoBallFeverController>() == null)
                root.AddComponent<DiscoBallFeverController>();
        }

        private static ClubGameManager _cachedGm;
        private static ClubGameManager GetCachedGm() => _cachedGm != null ? _cachedGm : (_cachedGm = ClubSceneServices.Get<ClubGameManager>());

        internal static bool HasDiscoUpgradeActive()
        {
            var gm = GetCachedGm();
            var p = gm != null ? gm.progression : null;
            return p?.activeCenterpieceIds != null && p.activeCenterpieceIds.Contains("cp_disco");
        }

        internal static GameObject EnsureRuntimeFeverDiscoBall(Transform root)
        {
            var existing = root.Find("cp_disco");
            if (existing != null) return existing.gameObject;

            int tier = _activeBlenderRoomPath != null && _activeBlenderRoomPath.Contains("_8booth_") ? 8
                     : _activeBlenderRoomPath != null && _activeBlenderRoomPath.Contains("_6booth_") ? 6
                     : 4;
            ClubCenterpieceDef discoDef = null;
            foreach (var cp in ClubDecorCatalog.Centerpieces)
                if (cp.id == "cp_disco") { discoDef = cp; break; }
            if (discoDef == null) return null;

            var (targetPos, targetScale) = GetCenterpiecePlacement(discoDef, tier);
            var holder = new GameObject("cp_disco");
            holder.transform.SetParent(root, false);
            holder.transform.position = targetPos;
            holder.transform.localScale = Vector3.one * targetScale;

            var glbPrefab = Resources.Load<GameObject>("Props3D/ClubDecor/cp_disco");
            if (glbPrefab != null)
            {
                var model = Object.Instantiate(glbPrefab, holder.transform, false);
                model.name = "Model3D";
            }
            else
            {
                // Fallback faceted chrome sphere if GLB is unavailable
                var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                orb.name = "Model3D";
                orb.transform.SetParent(holder.transform, false);
                orb.transform.localScale = Vector3.one * 0.72f;
                var col = orb.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            if (holder.transform.Find("GlowLight") == null)
            {
                var ltObj = new GameObject("GlowLight");
                ltObj.transform.SetParent(holder.transform, false);
                ltObj.transform.localPosition = new Vector3(0f, -0.35f, 0f);
                var lt = ltObj.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.renderMode = LightRenderMode.ForceVertex;
                lt.shadows = LightShadows.None;
                lt.color = discoDef.glowColor;
                lt.intensity = 2.4f;
                lt.range = 5.5f;
            }
            return holder;
        }

        private static (Vector3 pos, float scale) GetCenterpiecePlacement(ClubCenterpieceDef cp, int tier)
        {
            if (tier == 4)
            {
                switch (cp.id)
                {
                    case "cp_champagne":  return (new Vector3(-3.60f, 0.00f,  3.65f), 1.00f);
                    case "cp_disco":      return (new Vector3( 0.00f, 3.45f, -0.25f), 1.00f);
                    case "cp_koi":        return (new Vector3(-1.15f, 0.55f,  3.45f), 0.62f);
                    case "cp_vip_statue": return (new Vector3( 4.55f, 0.34f,  3.35f), 0.65f);
                    case "cp_chandelier": return (new Vector3( 0.00f, 3.55f,  1.35f), 1.00f);
                    case "cp_orchid":     return (new Vector3(-5.25f, 0.41f,  1.85f), 1.00f);
                }
            }
            else if (tier == 6)
            {
                switch (cp.id)
                {
                    case "cp_champagne":  return (new Vector3(-3.60f, 0.00f,  3.65f), 1.00f);
                    case "cp_disco":      return (new Vector3( 0.20f, 3.65f,  0.15f), 1.00f);
                    case "cp_koi":        return (new Vector3(-0.85f, 0.55f,  3.45f), 0.62f);
                    case "cp_vip_statue": return (new Vector3( 3.85f, 0.34f,  3.45f), 0.70f);
                    case "cp_chandelier": return (new Vector3( 0.20f, 3.75f,  1.55f), 1.00f);
                    case "cp_orchid":     return (new Vector3(-6.45f, 0.41f,  2.15f), 1.00f);
                }
            }
            else if (tier == 8)
            {
                switch (cp.id)
                {
                    case "cp_champagne":  return (new Vector3(-5.60f, 0.00f,  3.85f), 1.00f);
                    case "cp_disco":      return (new Vector3(-1.75f, 4.10f, -0.45f), 1.00f);
                    case "cp_koi":        return (new Vector3(-2.00f, 0.55f,  3.75f), 0.68f);
                    case "cp_vip_statue": return (new Vector3( 3.60f, 0.34f,  3.65f), 0.75f);
                    case "cp_chandelier": return (new Vector3(-1.75f, 4.20f,  1.45f), 1.00f);
                    case "cp_orchid":     return (new Vector3(-8.45f, 0.41f,  2.35f), 1.00f);
                }
            }
            return (cp.floorPos, 1.0f);
        }

        private static void UpdatePreviewHighlightRing(Transform root, string previewCpId, string previewUpId, int tier)
        {
            var ring = root.Find("DecorPreviewRing");
            Vector3? targetPos = null;
            if (!string.IsNullOrEmpty(previewCpId))
            {
                foreach (var cp in ClubDecorCatalog.Centerpieces)
                    if (cp.id == previewCpId) { var p = GetCenterpiecePlacement(cp, tier).pos; targetPos = new Vector3(p.x, 0.04f, p.z); break; }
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
                int tier = _activeBlenderRoomPath != null && _activeBlenderRoomPath.Contains("_8booth_") ? 8
                         : _activeBlenderRoomPath != null && _activeBlenderRoomPath.Contains("_6booth_") ? 6
                         : 4;
                foreach (var cp in ClubDecorCatalog.Centerpieces)
                    if (cp.id == previewCpId) return GetCenterpiecePlacement(cp, tier).pos;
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

    /// <summary>
    /// Spins the club's disco ball during Fever Time (and keeps it visible/spinning permanently
    /// if the player owns and activated the Grand Diamond Disco Orb upgrade "cp_disco").
    /// </summary>
    public class DiscoBallFeverController : MonoBehaviour
    {
        private bool prevShow = false;
        private readonly List<Transform> cachedBalls = new List<Transform>();
        private float rescanTimer = 0f;
        private ClubGameManager cachedGm;

        private void Update()
        {
            if (cachedGm == null) cachedGm = ClubSceneServices.Get<ClubGameManager>();
            var gm = cachedGm;
            bool fever = gm != null && gm.isFeverActive;
            bool hasUpgrade = gm?.progression?.activeCenterpieceIds != null
                           && gm.progression.activeCenterpieceIds.Contains("cp_disco");
            bool shouldShow = fever || hasUpgrade;

            rescanTimer -= Time.unscaledDeltaTime;
            if (shouldShow != prevShow || (shouldShow && (cachedBalls.Count == 0 || rescanTimer <= 0f)))
            {
                rescanTimer = 1.0f;
                cachedBalls.Clear();
                foreach (var tf in ClubSceneServices.GetAll<Transform>(true))
                {
                    if (tf == null) continue;
                    if (tf.name == "MosaicDiscoBall" || tf.name == "cp_disco" || tf.name.StartsWith("DiscoBall", System.StringComparison.OrdinalIgnoreCase))
                        cachedBalls.Add(tf);
                }

                if (shouldShow && cachedBalls.Count == 0)
                {
                    var created = ClubDecorManager.EnsureRuntimeFeverDiscoBall(transform);
                    if (created != null) cachedBalls.Add(created.transform);
                }

                for (int i = 0; i < cachedBalls.Count; i++)
                {
                    if (cachedBalls[i] != null)
                        cachedBalls[i].gameObject.SetActive(shouldShow);
                }
                prevShow = shouldShow;
            }

            if (shouldShow)
            {
                float degPerSec = fever ? 95f : 42f;
                float dy = degPerSec * Time.unscaledDeltaTime;
                for (int i = 0; i < cachedBalls.Count; i++)
                {
                    if (cachedBalls[i] != null && cachedBalls[i].gameObject.activeInHierarchy)
                        cachedBalls[i].Rotate(0f, dy, 0f, Space.World);
                }
            }
        }
    }
}
