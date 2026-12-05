using System.Collections.Generic;
using UnityEngine;

namespace CabaretClub.Core
{
    /// <summary>
    /// Loads and applies the per-hostess 3D Blender Styling Suite GLBs
    /// (Resources/Props3D/PlatinumStyling/{girl}_{item}.glb) in-shift on
    /// seated hostesses, in the Dressing Room 3D stage, and as 3D HUD portrait snapshots.
    /// </summary>
    public static class StylingSuite3DApplier
    {
        private const string TagPrefix = "Slot3D_Styling_";

        private static readonly Dictionary<string, string> HostessPrefixMap = new Dictionary<string, string>
        {
            { "hos_01", "yuzuki" },
            { "hos_02", "sakura" },
            { "hos_03", "hinata" },
            { "hos_04", "reiko"  },
            { "hos_05", "koharu" },
            { "hos_06", "chika"  },
            { "hos_07", "kanae"  },
            { "hos_08", "mirai"  },
        };

        private static readonly Dictionary<string, string> ItemKeyMap = new Dictionary<string, string>
        {
            { "sty_dress_velvet",     "velvet"     },
            { "sty_dress_sakura",     "sakura"     },
            { "sty_dress_sequin",     "sequin"     },
            { "sty_dress_champagne",  "champagne"  },
            { "sty_dress_pastel",     "pastel"     },
            { "sty_dress_crimson",    "crimson"    },
            { "sty_jewel_tiara",      "tiara"      },
            { "sty_jewel_choker",     "choker"     },
            { "sty_jewel_catears",    "catears"    },
            { "sty_jewel_pearls",     "pearls"     },
            { "sty_jewel_butterfly",  "butterfly"  },
            { "sty_jewel_fanbrooch",  "fanbrooch"  },
            { "sty_jewel_watch",      "watch"      },
            { "sty_acc_goldclutch",   "goldclutch" },
            { "sty_acc_furstole",     "furstole"   },
            { "sty_acc_minibag",      "minibag"    },
        };

        public static string GetHostessPrefix(string hostessId)
        {
            if (string.IsNullOrEmpty(hostessId)) return null;
            return HostessPrefixMap.TryGetValue(hostessId, out var p) ? p : null;
        }

        public static string GetItemKey(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            return ItemKeyMap.TryGetValue(itemId, out var k) ? k : null;
        }

        public static void ClearInShiftStyling(GameObject hostessRoot)
        {
            if (hostessRoot == null) return;
            var toDestroy = new List<GameObject>();
            foreach (var tr in hostessRoot.GetComponentsInChildren<Transform>(true))
            {
                if (tr != null && tr.name.StartsWith(TagPrefix))
                    toDestroy.Add(tr.gameObject);
            }
            for (int i = 0; i < toDestroy.Count; i++)
                Object.Destroy(toDestroy[i]);

            SetBaseDressRenderersEnabled(hostessRoot, true);
        }

        /// <summary>
        /// Swaps the 3D dress mesh (when a Styling dress is equipped) and attaches equipped
        /// modular 3D accessories onto an in-shift hostess rig.
        /// </summary>
        public static void ApplyToInShiftHostess(GameObject hostessRoot, HostessData hostess)
        {
            if (hostessRoot == null || hostess == null) return;
            ClearInShiftStyling(hostessRoot);

            string prefix = GetHostessPrefix(hostess.id);
            if (string.IsNullOrEmpty(prefix)) return;

            AttachModularAccessory(hostessRoot.transform, prefix, hostess.equippedJewelryId, "Jewel");
            AttachModularAccessory(hostessRoot.transform, prefix, hostess.equippedPerfumeId, "Accent");
            AttachPerfumeAura(hostessRoot.transform, hostess.equippedPerfumeId);
        }

        private static bool IsBaseDressRenderer(Renderer r)
        {
            if (r == null) return false;
            string rn = r.name.ToLower();
            if (rn.Contains("dress") || rn.Contains("onepiece") || rn.Contains("skirt") || rn.Contains("tops"))
                return true;
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string mn = mats[i].name.ToLower();
                if (mn.Contains("skin") || mn.Contains("face") || mn.Contains("eye") || mn.Contains("lash"))
                    continue;
                if (mn.Contains("onepiece") || mn.Contains("dress") || mn.Contains("tops") || mn.Contains("skirt") || mn.Contains("cloth"))
                    return true;
            }
            return false;
        }

        private static void SetBaseDressRenderersEnabled(GameObject root, bool enabled)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r != null && !r.name.StartsWith(TagPrefix) && IsBaseDressRenderer(r))
                    r.enabled = enabled;
            }
        }

        private static void SwapInShiftDressMesh(Transform root, string girlPrefix, string dressKey)
        {
            var prefab = Resources.Load<GameObject>($"Props3D/PlatinumStyling/{girlPrefix}_{dressKey}");
            if (prefab == null) return;

            // Build bone lookup on target in-shift hostess
            var targetBones = new Dictionary<string, Transform>();
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (tr != null && !targetBones.ContainsKey(tr.name))
                    targetBones[tr.name] = tr;
            }

            Transform spineBone = FindBone(root, "Spine") ?? root;

            var temp = Object.Instantiate(prefab, root, false);
            temp.transform.localPosition = Vector3.zero;
            temp.transform.localRotation = Quaternion.identity;
            temp.transform.localScale = Vector3.one;

            SetBaseDressRenderersEnabled(root.gameObject, false);

            var dressParts = new List<Renderer>();
            foreach (var r in temp.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                string rn = r.name;
                if (rn.StartsWith("Dress_") || rn.Contains("DressShoe") || rn.Contains("Torus") || rn.Contains("Sphere"))
                    dressParts.Add(r);
            }

            foreach (var r in dressParts)
            {
                var go = r.gameObject;
                go.name = $"{TagPrefix}Dress_{go.name}";
                if (r is SkinnedMeshRenderer smr)
                {
                    var oldBones = smr.bones;
                    var newBones = new Transform[oldBones.Length];
                    for (int i = 0; i < oldBones.Length; i++)
                    {
                        if (oldBones[i] != null && targetBones.TryGetValue(oldBones[i].name, out var mapped))
                            newBones[i] = mapped;
                        else
                            newBones[i] = spineBone;
                    }
                    smr.bones = newBones;
                    if (smr.rootBone != null && targetBones.TryGetValue(smr.rootBone.name, out var newRoot))
                        smr.rootBone = newRoot;
                    go.transform.SetParent(root, worldPositionStays: true);
                }
                else
                {
                    string hint = go.name.Contains("Shoe") ? (go.transform.localPosition.x >= 0f ? "L_Foot" : "R_Foot") : "Spine";
                    Transform targetParent = FindBone(root, hint) ?? spineBone;
                    go.transform.SetParent(targetParent, worldPositionStays: true);
                }
            }

            Object.Destroy(temp);
        }

        private static Transform FindBone(Transform root, string hint)
        {
            if (string.IsNullOrEmpty(hint)) return null;
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (tr != null && tr.name.Contains(hint))
                    return tr;
            }
            return null;
        }

        private static void AttachModularAccessory(Transform root, string girlPrefix, string itemId, string slotTag)
        {
            string key = GetItemKey(itemId);
            if (string.IsNullOrEmpty(key)) return;

            var prefab = Resources.Load<GameObject>($"Props3D/PlatinumStyling/{girlPrefix}_{key}");
            if (prefab == null) return;

            string boneHint = key switch
            {
                "tiara" or "catears" or "butterfly" or "pearls" => "Head",
                "choker"                                        => "Neck",
                "fanbrooch" or "furstole"                       => "Chest",
                "watch" or "minibag"                            => "L_LowerArm",
                "goldclutch"                                    => "R_LowerArm",
                _                                               => ""
            };

            Transform targetParent = FindBone(root, boneHint) ?? root;

            var inst = Object.Instantiate(prefab, root, false);
            inst.name = $"{TagPrefix}{slotTag}_{key}";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            if (targetParent != root)
                inst.transform.SetParent(targetParent, worldPositionStays: true);
        }

        public static void AttachPerfumeAura(Transform root, string perfumeId)
        {
            if (root == null || (perfumeId != "sty_acc_sakura_perf" && perfumeId != "sty_acc_oud_perf"))
                return;

            bool isSakura = perfumeId == "sty_acc_sakura_perf";
            Transform chest = FindBone(root, "Chest") ?? root;

            var go = new GameObject($"{TagPrefix}PerfumeAura");
            go.transform.SetParent(chest, false);
            go.transform.localPosition = new Vector3(0f, 0.08f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.036f);
            main.maxParticles = 28;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startColor = isSakura
                ? new ParticleSystem.MinMaxGradient(new Color(1f, 0.72f, 0.86f, 0.95f), new Color(1f, 0.92f, 0.65f, 0.95f))
                : new ParticleSystem.MinMaxGradient(new Color(1f, 0.80f, 0.35f, 0.95f), new Color(0.76f, 0.45f, 0.95f, 0.90f));

            var em = ps.emission;
            em.rateOverTime = 12f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.24f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.y = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = grad;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                     ?? Shader.Find("Particles/Standard Unlit")
                     ?? Shader.Find("Sprites/Default");
            if (sh != null)
            {
                var mat = new Material(sh);
                mat.color = isSakura ? new Color(1f, 0.82f, 0.90f, 1f) : new Color(1f, 0.84f, 0.45f, 1f);
                mat.mainTexture = GetSoftSparkleTex();
                psr.sharedMaterial = mat;
            }
            ps.Simulate(1.0f, true, true);
            ps.Play();
        }

        private static Texture2D _softSparkleTex;
        private static Texture2D GetSoftSparkleTex()
        {
            if (_softSparkleTex != null) return _softSparkleTex;
            const int sz = 32;
            _softSparkleTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            var cols = new Color32[sz * sz];
            float c = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - c) / c;
                    float dy = (y - c) / c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * a;
                    byte ab = (byte)Mathf.RoundToInt(a * 255f);
                    cols[y * sz + x] = new Color32(255, 255, 255, ab);
                }
            }
            _softSparkleTex.SetPixels32(cols);
            _softSparkleTex.Apply();
            return _softSparkleTex;
        }
    }

    /// <summary>
    /// Off-screen 3D studio stage + RenderTexture for the Dressing Room / Makeup Booth
    /// AND on-demand waist-up 3D portrait snapshots for 2D HUD cards (no 2D sprite overlays needed).
    /// </summary>
    public sealed class StylingSuite3DPreviewStage : MonoBehaviour
    {
        private static StylingSuite3DPreviewStage _instance;
        private static readonly Dictionary<string, Sprite> PortraitSpriteCache = new Dictionary<string, Sprite>();

        private Camera _cam;
        private Camera _portraitCam;
        private RenderTexture _rt;
        private RenderTexture _portraitRt;
        private Transform _turntable;
        private GameObject _currentModel;
        private string _lastSignature;

        private static StylingSuite3DPreviewStage EnsureInstance()
        {
            if (_instance == null)
            {
                var go = new GameObject("StylingSuite3DPreviewStage");
                DontDestroyOnLoad(go);
                go.transform.position = new Vector3(0f, -420f, 0f);
                _instance = go.AddComponent<StylingSuite3DPreviewStage>();
                _instance.InitStage();
            }
            return _instance;
        }

        public static RenderTexture Show(string hostessId, string dressId, string jewelryId, string perfumeId)
        {
            var inst = EnsureInstance();
            inst.gameObject.SetActive(true);
            inst._cam.enabled = true;
            inst._turntable.localRotation = Quaternion.identity;
            inst.UpdatePreview(hostessId, dressId, jewelryId, perfumeId);
            float headY = inst.MeasureHeadY();
            inst._cam.transform.localPosition = new Vector3(0f, headY - 0.16f, -1.14f);
            inst._cam.transform.localRotation = Quaternion.Euler(2f, 0f, 0f);
            return inst._rt;
        }

        public static void Hide()
        {
            if (_instance != null)
            {
                if (_instance._cam != null) _instance._cam.enabled = false;
                _instance.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Renders and caches a waist-up 3D Blender portrait Sprite of the hostess
        /// with her currently equipped (or overridden) dress and modular 3D accessories.
        /// </summary>
        public static Sprite RenderPortraitSprite(HostessData hostess,
            string overrideDressId = null, string overrideJewelryId = null, string overridePerfumeId = null)
        {
            if (hostess == null) return null;
            string prefix   = StylingSuite3DApplier.GetHostessPrefix(hostess.id) ?? "yuzuki";
            string dressKey = StylingSuite3DApplier.GetItemKey(overrideDressId ?? hostess.equippedDressId) ?? "default";
            string jewelKey = StylingSuite3DApplier.GetItemKey(overrideJewelryId ?? hostess.equippedJewelryId) ?? "";
            string accKey   = StylingSuite3DApplier.GetItemKey(overridePerfumeId ?? hostess.equippedPerfumeId) ?? "";
            string perfId   = (overridePerfumeId ?? hostess.equippedPerfumeId) ?? "";

            string sig = $"{prefix}|{dressKey}|{jewelKey}|{accKey}|{perfId}";
            if (PortraitSpriteCache.TryGetValue(sig, out var cached) && cached != null)
                return cached;

            var inst = EnsureInstance();
            bool wasActive = inst.gameObject.activeSelf;
            Quaternion prevRot = inst._turntable.localRotation;

            inst.gameObject.SetActive(true);
            inst._turntable.localRotation = Quaternion.identity;
            inst.UpdatePreview(hostess.id, overrideDressId ?? hostess.equippedDressId,
                overrideJewelryId ?? hostess.equippedJewelryId, overridePerfumeId ?? hostess.equippedPerfumeId);

            // Set portrait camera to exact hostess head-to-waist height
            float headY = inst.MeasureHeadY();
            inst._portraitCam.transform.localPosition = new Vector3(0f, headY - 0.14f, -1.12f);
            inst._portraitCam.transform.localRotation = Quaternion.Euler(2f, 0f, 0f);
            inst._portraitCam.Render();

            var prevActive = RenderTexture.active;
            RenderTexture.active = inst._portraitRt;
            var tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);

            // Key out the solid dark-plum backdrop so the portrait blends transparently like arch_h01..h40
            var pixels = tex.GetPixels32();
            Color32 bg = pixels[0];
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                int dr = Mathf.Abs(p.r - bg.r);
                int dg = Mathf.Abs(p.g - bg.g);
                int db = Mathf.Abs(p.b - bg.b);
                if (dr + dg + db < 14)
                    pixels[i] = new Color32(0, 0, 0, 0);
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            RenderTexture.active = prevActive;

            inst._turntable.localRotation = prevRot;
            if (!wasActive) inst.gameObject.SetActive(false);

            var sp = Sprite.Create(tex, new Rect(0, 0, 256, 256), new Vector2(0.5f, 0.5f), 100f);
            sp.name = $"3DPortrait_{sig}";
            PortraitSpriteCache[sig] = sp;
            return sp;
        }

        private float MeasureHeadY()
        {
            if (_currentModel == null) return 1.35f;
            foreach (var tr in _currentModel.GetComponentsInChildren<Transform>(true))
            {
                if (tr != null && tr.name.Contains("C_Head"))
                    return tr.position.y - transform.position.y;
            }
            return 1.35f;
        }

        private void InitStage()
        {
            _rt = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32) { name = "StylingSuite3D_RT" };
            _rt.Create();
            _portraitRt = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32) { name = "StylingSuite3D_PortraitRT" };
            _portraitRt.Create();

            // Waist-up front-facing camera (-Z looking toward +Z)
            var camGo = new GameObject("PreviewCamera");
            camGo.transform.SetParent(transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.19f, -1.14f);
            camGo.transform.localRotation = Quaternion.Euler(2f, 0f, 0f);
            _cam = camGo.AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.08f, 0.03f, 0.07f, 1f);
            _cam.fieldOfView = 30f;
            _cam.nearClipPlane = 0.1f;
            _cam.farClipPlane = 20f;
            _cam.targetTexture = _rt;

            var pCamGo = new GameObject("PortraitSnapshotCamera");
            pCamGo.transform.SetParent(transform, false);
            pCamGo.transform.localPosition = new Vector3(0f, 1.22f, -1.12f);
            pCamGo.transform.localRotation = Quaternion.Euler(2f, 0f, 0f);
            _portraitCam = pCamGo.AddComponent<Camera>();
            _portraitCam.enabled = false;
            _portraitCam.clearFlags = CameraClearFlags.SolidColor;
            _portraitCam.backgroundColor = new Color(0.04f, 0.015f, 0.035f, 1f);
            _portraitCam.fieldOfView = 30f;
            _portraitCam.nearClipPlane = 0.1f;
            _portraitCam.farClipPlane = 20f;
            _portraitCam.targetTexture = _portraitRt;

            // Local Point lights (not Directional, so they don't add to main club scene lighting)
            var keyLightGo = new GameObject("KeyLight");
            keyLightGo.transform.SetParent(transform, false);
            keyLightGo.transform.localPosition = new Vector3(1.4f, 1.8f, -2.4f);
            var keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Point;
            keyLight.range = 8f;
            keyLight.intensity = 2.4f;
            keyLight.color = new Color(1f, 0.96f, 0.92f);

            var fillLightGo = new GameObject("FillLight");
            fillLightGo.transform.SetParent(transform, false);
            fillLightGo.transform.localPosition = new Vector3(-1.6f, 1.2f, -2.0f);
            var fillLight = fillLightGo.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.range = 8f;
            fillLight.intensity = 1.2f;
            fillLight.color = new Color(0.95f, 0.80f, 0.92f);

            var ttGo = new GameObject("Turntable");
            ttGo.transform.SetParent(transform, false);
            ttGo.transform.localPosition = Vector3.zero;
            _turntable = ttGo.transform;
        }

        private void UpdatePreview(string hostessId, string dressId, string jewelryId, string perfumeId)
        {
            string prefix = StylingSuite3DApplier.GetHostessPrefix(hostessId) ?? "yuzuki";
            string dressKey = StylingSuite3DApplier.GetItemKey(dressId) ?? "default";
            string jewelKey = StylingSuite3DApplier.GetItemKey(jewelryId) ?? "";
            string accKey   = StylingSuite3DApplier.GetItemKey(perfumeId) ?? "";
            string perfId   = perfumeId ?? "";

            string sig = $"{prefix}|{dressKey}|{jewelKey}|{accKey}|{perfId}";
            if (sig == _lastSignature && _currentModel != null) return;
            _lastSignature = sig;

            if (_currentModel != null)
                Destroy(_currentModel);

            var dressPrefab = Resources.Load<GameObject>($"Props3D/PlatinumStyling/{prefix}_{dressKey}");
            if (dressPrefab == null) return;

            _currentModel = Instantiate(dressPrefab, _turntable, false);
            _currentModel.transform.localPosition = Vector3.zero;
            _currentModel.transform.localRotation = Quaternion.identity;

            DropArmsToAPose(_currentModel.transform);
            AttachStageAccessory(prefix, jewelKey);
            AttachStageAccessory(prefix, accKey);
            StylingSuite3DApplier.AttachPerfumeAura(_currentModel.transform, perfId);
        }

        private static void DropArmsToAPose(Transform modelRoot)
        {
            if (modelRoot == null) return;
            DropArm(modelRoot, "L_UpperArm", "L_LowerArm");
            DropArm(modelRoot, "R_UpperArm", "R_LowerArm");
        }

        private static void DropArm(Transform root, string upperHint, string lowerHint)
        {
            Transform upper = null, lower = null;
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (tr == null) continue;
                if (upper == null && tr.name.Contains(upperHint)) upper = tr;
                else if (lower == null && tr.name.Contains(lowerHint)) lower = tr;
            }
            if (upper == null || lower == null) return;
            Vector3 curDir = (lower.position - upper.position).normalized;
            if (curDir.sqrMagnitude < 0.001f) return;
            float signX = curDir.x >= 0f ? 1f : -1f;
            Vector3 desiredDir = new Vector3(signX * 0.28f, -0.95f, 0.06f).normalized;
            upper.rotation = Quaternion.FromToRotation(curDir, desiredDir) * upper.rotation;
        }

        private void AttachStageAccessory(string prefix, string key)
        {
            if (string.IsNullOrEmpty(key) || _currentModel == null) return;
            var accPrefab = Resources.Load<GameObject>($"Props3D/PlatinumStyling/{prefix}_{key}");
            if (accPrefab == null) return;
            var inst = Instantiate(accPrefab, _currentModel.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
        }

        private void Update()
        {
            if (_turntable != null && _turntable.localRotation != Quaternion.identity)
                _turntable.localRotation = Quaternion.identity;
        }

        private void OnDestroy()
        {
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            if (_portraitRt != null) { _portraitRt.Release(); Destroy(_portraitRt); }
        }
    }
}
