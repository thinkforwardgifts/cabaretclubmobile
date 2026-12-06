#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.Editor
{
    /// <summary>
    /// Automated pure-Unity 3D VRoid Anime Portrait Studio Generator.
    /// Renders crisp 512x512 1:1 cel-shaded portraits directly from the 3D VRoid bases
    /// (with matching dress/suit colors, hair colors, 3D accessories, and VRM facial expressions)
    /// into Assets/Resources/Portraits/ and Assets/Resources/Portraits/Customers/,
    /// replacing all legacy realistic/pixel/chroma-corrupted 2D portraits.
    /// </summary>
    [InitializeOnLoad]
    public static class CabaretPortraitStudioGenerator
    {
        private const string StampPath = "Assets/Resources/Portraits/.anime_portraits_v1.stamp";
        private const int StudioLayer = 30;
        private const int PortraitSize = 512;

        private struct HostessPortraitSpec
        {
            public string key;
            public string hostessId;
            public float bodyYaw;
            public float headTilt;
            public float funWeight;
            public float joyWeight;
            public string headPropPath;
            public Vector3 headPropPos;
            public Color headPropColor;
            public string neckPropPath;
            public Color backdropColor;
        }

        private struct CustomerPortraitSpec
        {
            public string key;
            public Color suitColor;
            public Color hairColor;
            public float bodyYaw;
            public bool wearsGlasses;
            public float funWeight;
            public float angryWeight;
            public Color backdropColor;
        }

        static CabaretPortraitStudioGenerator()
        {
            EditorApplication.delayCall += TryAutoGenerateOnce;
        }

        private static void TryAutoGenerateOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += TryAutoGenerateOnce;
                return;
            }
            if (File.Exists(StampPath) || File.Exists("Assets/Resources/Portraits/h1.png"))
                return;

            GenerateAll3DAnimePortraits();
        }

        [MenuItem("CabaretClub/Render 3D Anime Portraits (All Hostesses & Customers)")]
        public static void GenerateAll3DAnimePortraits()
        {
            if (File.Exists(StampPath) || File.Exists("Assets/Resources/Portraits/h1.png"))
            {
                Debug.Log("[CabaretPortraitStudio] Skipping 3D portrait generation — 2D Anime Portraits (.stamp or h1.png) already present.");
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[CabaretPortraitStudio] Exit Play Mode first before rendering 3D portraits.");
                return;
            }

            var hostessPrefab = LoadModelPrefab("Assets/Resources/HostessModels/Hostess_Plat_01.glb");
            var customerPrefab = LoadModelPrefab("Assets/Models/Customers/Hero_Customer_Businessman.glb");
            var toonShader = Shader.Find("CabaretClub/URP/AnimeToon");

            if (hostessPrefab == null || customerPrefab == null || toonShader == null)
            {
                Debug.LogWarning("[CabaretPortraitStudio] Missing VRoid base model or CabaretAnimeToon shader; deferring portrait capture.");
                return;
            }

            Directory.CreateDirectory("Assets/Resources/Portraits");
            Directory.CreateDirectory("Assets/Resources/Portraits/Customers");

            // 1. Purge duplicate legacy .jpg portraits so Resources.Load<Sprite>("Portraits/hX") NEVER hits stale pixel/photo JPGs!
            for (int i = 1; i <= 12; i++)
            {
                string jpgPath = $"Assets/Resources/Portraits/h{i}.jpg";
                if (File.Exists(jpgPath))
                    AssetDatabase.DeleteAsset(jpgPath);
            }

            // Temporarily mute scene directional lights so GetMainLight() in CabaretAnimeToon uses our exact Studio Key Light
            var disabledSceneDirLights = new List<Light>();
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l != null && l.enabled && l.type == LightType.Directional)
                {
                    l.enabled = false;
                    disabledSceneDirLights.Add(l);
                }
            }

            GameObject studioRoot = new GameObject("__CabaretPortraitStudioTemp") { hideFlags = HideFlags.HideAndDontSave };
            Vector3 origin = new Vector3(0f, -650f, 0f);
            studioRoot.transform.position = origin;

            RenderTexture rt = new RenderTexture(PortraitSize, PortraitSize, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4,
                useMipMap = false
            };
            rt.Create();
            Texture2D readTex = new Texture2D(PortraitSize, PortraitSize, TextureFormat.RGBA32, false);

            try
            {
                // Studio 3-Point Cabaret Portrait Lighting Rig (isolated on StudioLayer)
                var keyLightObj = new GameObject("StudioKeyDirLight", typeof(Light)) { hideFlags = HideFlags.HideAndDontSave };
                keyLightObj.transform.SetParent(studioRoot.transform, false);
                // Character faces -Z, so camera is at -Z looking +Z -> rotate key light to shine from front-left (-Z/+X/+Y) toward +Z!
                keyLightObj.transform.rotation = Quaternion.Euler(22f, -22f, 0f);
                var keyLight = keyLightObj.GetComponent<Light>();
                keyLight.type = LightType.Directional;
                keyLight.color = new Color(1.00f, 0.95f, 0.90f);
                keyLight.intensity = 0.92f;
                keyLight.cullingMask = 1 << StudioLayer;
                keyLight.shadows = LightShadows.None;

                var fillObj = new GameObject("StudioWarmFill", typeof(Light)) { hideFlags = HideFlags.HideAndDontSave };
                fillObj.transform.SetParent(studioRoot.transform, false);
                fillObj.transform.localPosition = new Vector3(-0.65f, 1.45f, -0.95f);
                var fillLight = fillObj.GetComponent<Light>();
                fillLight.type = LightType.Point;
                fillLight.color = new Color(1.00f, 0.82f, 0.62f);
                fillLight.intensity = 1.15f;
                fillLight.range = 3.5f;
                fillLight.cullingMask = 1 << StudioLayer;
                fillLight.shadows = LightShadows.None;

                var rimObj = new GameObject("StudioGoldRim", typeof(Light)) { hideFlags = HideFlags.HideAndDontSave };
                rimObj.transform.SetParent(studioRoot.transform, false);
                rimObj.transform.localPosition = new Vector3(0.55f, 1.65f, 0.85f);
                var rimLight = rimObj.GetComponent<Light>();
                rimLight.type = LightType.Point;
                rimLight.color = new Color(1.00f, 0.80f, 0.42f);
                rimLight.intensity = 1.6f;
                rimLight.range = 3.2f;
                rimLight.cullingMask = 1 << StudioLayer;
                rimLight.shadows = LightShadows.None;

                var camObj = new GameObject("StudioPortraitCam", typeof(Camera)) { hideFlags = HideFlags.HideAndDontSave };
                camObj.transform.SetParent(studioRoot.transform, false);
                var cam = camObj.GetComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.orthographic = false;
                cam.fieldOfView = 24f;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 8f;
                cam.cullingMask = 1 << StudioLayer;
                cam.targetTexture = rt;
                cam.allowMSAA = true;
                var urpCam = camObj.AddComponent<UniversalAdditionalCameraData>();
                urpCam.renderPostProcessing = false;

                // 2. Render all 12 Hostess Portraits (h1..h12) matching Booth3DVisuals.GetHostessSignatureColors 1:1
                HostessPortraitSpec[] hostessSpecs = BuildHostessSpecs();
                for (int i = 0; i < hostessSpecs.Length; i++)
                {
                    var spec = hostessSpecs[i];
                    var (dressCol, hairCol) = Booth3DVisuals.GetHostessSignatureColors(spec.hostessId);
                    RenderHostessPortrait(studioRoot.transform, cam, rt, readTex, hostessPrefab, toonShader, spec, dressCol, hairCol);
                }

                // 3. Render all 8 Customer Archetype Portraits (cust_01..cust_08)
                CustomerPortraitSpec[] custSpecs = BuildCustomerSpecs();
                var glassesPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Props/Prop_Glasses.glb");
                for (int i = 0; i < custSpecs.Length; i++)
                {
                    RenderCustomerPortrait(studioRoot.transform, cam, rt, readTex, customerPrefab, glassesPrefab, toonShader, custSpecs[i]);
                }

                File.WriteAllText(StampPath, DateTime.UtcNow.ToString("O"));
            }
            finally
            {
                foreach (var l in disabledSceneDirLights)
                    if (l != null) l.enabled = true;

                RenderTexture.active = null;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(readTex);
                UnityEngine.Object.DestroyImmediate(studioRoot);
            }

            AssetDatabase.Refresh();
            ConfigureSpriteImporters();
            PortraitCache.Clear();
            Debug.Log("[CabaretPortraitStudio] Rendered 20 crisp 3D VRoid Anime Portraits (h1..h12 & cust_01..cust_08) and purged legacy 2D portraits!");
        }

        private static void RenderHostessPortrait(
            Transform studioRoot, Camera cam, RenderTexture rt, Texture2D readTex,
            GameObject prefab, Shader toonShader, HostessPortraitSpec spec, Color dressCol, Color hairCol)
        {
            var inst = UnityEngine.Object.Instantiate(prefab, studioRoot, false);
            inst.hideFlags = HideFlags.HideAndDontSave;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.Euler(0f, spec.bodyYaw, 0f);
            inst.transform.localScale = Vector3.one * 1.16f;

            var createdMats = ApplyStudioToonMaterials(inst, toonShader, dressCol, hairCol, isHostess: true);
            PosePortraitSkeleton(inst, isHostess: true, spec.headTilt, spec.funWeight, spec.joyWeight, 0f,
                out Transform headBone, out Transform chestBone);

            if (headBone != null && !string.IsNullOrEmpty(spec.headPropPath))
                AttachPortraitProp(headBone, spec.headPropPath, spec.headPropPos, Quaternion.Euler(0f, 180f, 0f), spec.headPropColor, toonShader, createdMats);
            if (chestBone != null && !string.IsNullOrEmpty(spec.neckPropPath))
                AttachPortraitProp(chestBone, spec.neckPropPath, new Vector3(0f, 0.072f, -0.01f), Quaternion.Euler(0f, 180f, 0f), new Color(0.96f, 0.94f, 0.88f), toonShader, createdMats);

            SetLayerRecursive(inst, StudioLayer);

            Vector3 headPos = headBone != null ? headBone.position : (studioRoot.position + new Vector3(0f, 1.44f, 0f));
            Vector3 focus = headPos + new Vector3(0f, 0.042f, 0f);
            cam.backgroundColor = spec.backdropColor;
            cam.transform.position = focus + new Vector3(0f, 0.020f, -1.00f);
            cam.transform.LookAt(focus);

            CaptureToPng(cam, rt, readTex, $"Assets/Resources/Portraits/{spec.key}.png");

            UnityEngine.Object.DestroyImmediate(inst);
            for (int m = 0; m < createdMats.Count; m++)
                if (createdMats[m] != null) UnityEngine.Object.DestroyImmediate(createdMats[m]);
        }

        private static void RenderCustomerPortrait(
            Transform studioRoot, Camera cam, RenderTexture rt, Texture2D readTex,
            GameObject prefab, GameObject glassesPrefab, Shader toonShader, CustomerPortraitSpec spec)
        {
            var inst = UnityEngine.Object.Instantiate(prefab, studioRoot, false);
            inst.hideFlags = HideFlags.HideAndDontSave;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.Euler(0f, spec.bodyYaw, 0f);
            inst.transform.localScale = Vector3.one * 1.02f;

            var createdMats = ApplyStudioToonMaterials(inst, toonShader, spec.suitColor, spec.hairColor, isHostess: false);
            PosePortraitSkeleton(inst, isHostess: false, headTilt: 0f, spec.funWeight, 0f, spec.angryWeight,
                out Transform headBone, out _);

            if (spec.wearsGlasses && glassesPrefab != null && headBone != null)
            {
                var gInst = UnityEngine.Object.Instantiate(glassesPrefab, headBone, false);
                gInst.hideFlags = HideFlags.HideAndDontSave;
                gInst.transform.localPosition = new Vector3(0f, 0.085f, -0.095f);
                gInst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                gInst.transform.localScale = Vector3.one * 0.85f;
            }

            SetLayerRecursive(inst, StudioLayer);

            Vector3 headPos = headBone != null ? headBone.position : (studioRoot.position + new Vector3(0f, 1.54f, 0f));
            Vector3 focus = headPos + new Vector3(0f, 0.036f, 0f);
            cam.backgroundColor = spec.backdropColor;
            cam.transform.position = focus + new Vector3(0f, 0.018f, -1.04f);
            cam.transform.LookAt(focus);

            CaptureToPng(cam, rt, readTex, $"Assets/Resources/Portraits/Customers/{spec.key}.png");

            UnityEngine.Object.DestroyImmediate(inst);
            for (int m = 0; m < createdMats.Count; m++)
                if (createdMats[m] != null) UnityEngine.Object.DestroyImmediate(createdMats[m]);
        }

        private static void CaptureToPng(Camera cam, RenderTexture rt, Texture2D readTex, string outPath)
        {
            bool prevSrgb = GL.sRGBWrite;
            GL.sRGBWrite = true;
            cam.Render();
            RenderTexture.active = rt;
            readTex.ReadPixels(new Rect(0, 0, PortraitSize, PortraitSize), 0, 0);
            readTex.Apply();
            RenderTexture.active = null;
            GL.sRGBWrite = prevSrgb;

            // Add subtle warm cabaret vignette frame directly in pixel buffer so portraits feel rich & grounded
            Color[] pixels = readTex.GetPixels();
            for (int y = 0; y < PortraitSize; y++)
            {
                float ny = (y + 0.5f) / PortraitSize * 2f - 1f;
                for (int x = 0; x < PortraitSize; x++)
                {
                    float nx = (x + 0.5f) / PortraitSize * 2f - 1f;
                    float r2 = nx * nx + ny * ny;
                    float vig = Mathf.Clamp01(1f - Mathf.Max(0f, r2 - 0.55f) * 0.42f);
                    int idx = y * PortraitSize + x;
                    Color c = pixels[idx];
                    c.r *= vig;
                    c.g *= vig;
                    c.b *= vig;
                    c.a = 1f;
                    pixels[idx] = c;
                }
            }
            readTex.SetPixels(pixels);
            readTex.Apply();

            byte[] png = readTex.EncodeToPNG();
            File.WriteAllBytes(outPath, png);
        }

        private static void PosePortraitSkeleton(
            GameObject root, bool isHostess, float headTilt, float funW, float joyW, float angryW,
            out Transform headBone, out Transform chestBone)
        {
            headBone = null;
            chestBone = null;

            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "J_Bip_C_Spine":
                        t.localRotation *= Quaternion.Euler(-2.5f, isHostess ? -4f : 3f, 0f);
                        break;
                    case "J_Bip_C_Chest":
                    case "J_Bip_C_UpperChest":
                        chestBone = t;
                        t.localRotation *= Quaternion.Euler(-1.5f, isHostess ? -3f : 2f, 0f);
                        break;
                    case "J_Bip_C_Neck":
                        t.localRotation *= Quaternion.Euler(1.5f, isHostess ? -3f : 2f, 0f);
                        break;
                    case "J_Bip_C_Head":
                        headBone = t;
                        // Turn head slightly back toward camera for engaging eye contact!
                        t.localRotation *= Quaternion.Euler(2.0f, isHostess ? -6f : 5f, headTilt);
                        break;
                    case "J_Bip_L_Shoulder":
                        t.localRotation *= Quaternion.Euler(0f, 0f, -3f);
                        break;
                    case "J_Bip_R_Shoulder":
                        t.localRotation *= Quaternion.Euler(0f, 0f, 3f);
                        break;
                    case "J_Bip_L_UpperArm":
                        t.localRotation *= Quaternion.Euler(8f, 4f, -73f);
                        break;
                    case "J_Bip_R_UpperArm":
                        t.localRotation *= Quaternion.Euler(8f, -4f, 73f);
                        break;
                    case "J_Bip_L_LowerArm":
                        t.localRotation *= Quaternion.Euler(0f, 18f, 0f);
                        break;
                    case "J_Bip_R_LowerArm":
                        t.localRotation *= Quaternion.Euler(0f, -18f, 0f);
                        break;
                }
            }

            // Apply VRM facial blendshapes for warm, expressive anime portraits
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr == null || smr.sharedMesh == null || smr.sharedMesh.blendShapeCount == 0) continue;
                var mesh = smr.sharedMesh;
                for (int i = 0; i < mesh.blendShapeCount; i++)
                {
                    string n = mesh.GetBlendShapeName(i).ToLower();
                    if (funW > 0f && (n.EndsWith("fcl_all_fun") || n == "fun"))
                        smr.SetBlendShapeWeight(i, funW);
                    else if (joyW > 0f && (n.EndsWith("fcl_all_joy") || n == "joy"))
                        smr.SetBlendShapeWeight(i, joyW);
                    else if (angryW > 0f && (n.EndsWith("fcl_all_angry") || n == "angry"))
                        smr.SetBlendShapeWeight(i, angryW);
                }
            }
        }

        private static List<Material> ApplyStudioToonMaterials(
            GameObject root, Shader toonShader, Color outfitColor, Color hairColor, bool isHostess)
        {
            var created = new List<Material>();
            Color outfitTint = isHostess ? Color.Lerp(Color.white, outfitColor, 0.68f) : Color.Lerp(Color.white, outfitColor, 0.42f);
            Color hairTint   = Color.Lerp(Color.white, hairColor, isHostess ? 0.50f : 0.62f);

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.name.ToLower();
                var srcMats = r.sharedMaterials;
                var newMats = new Material[srcMats.Length];
                for (int i = 0; i < srcMats.Length; i++)
                {
                    var sm = srcMats[i];
                    if (sm == null) continue;
                    var nm = new Material(toonShader) { hideFlags = HideFlags.HideAndDontSave };
                    created.Add(nm);

                    string mn = sm.name.ToLower();
                    Texture mainTex = sm.HasProperty("_BaseMap") ? sm.GetTexture("_BaseMap")
                                    : (sm.HasProperty("_MainTex") ? sm.GetTexture("_MainTex") : sm.mainTexture);
                    if (mainTex != null) nm.SetTexture("_BaseMap", mainTex);

                    Color baseCol = sm.HasProperty("_BaseColor") ? sm.GetColor("_BaseColor")
                                  : (sm.HasProperty("_Color") ? sm.GetColor("_Color") : Color.white);

                    bool needsCutout = mn.Contains("eyelash") || mn.Contains("lash") || mn.Contains("brow")
                                    || mn.Contains("eyeline") || mn.Contains("eyehighlight") || mn.Contains("eyeextra")
                                    || mn.Contains("hair") || mn.Contains("lace") || mn.Contains("cloth")
                                    || mn.Contains("onepiece") || mn.Contains("tops");
                    nm.SetFloat("_Cutoff", needsCutout ? 0.35f : 0.0f);

                    if (rn.Contains("body_skin") || mn.Contains("skin") || (mn.Contains("face") && !needsCutout))
                    {
                        nm.SetColor("_BaseColor", baseCol);
                        nm.SetColor("_ShadowTint", new Color(0.88f, 0.74f, 0.77f, 1f));
                        nm.SetFloat("_ShadowSmooth", 0.18f);
                        nm.SetFloat("_SpecStrength", 0.02f);
                        nm.SetFloat("_RimStrength", 0.24f);
                    }
                    else if (rn.Contains("eye") || mn.Contains("eye"))
                    {
                        nm.SetColor("_BaseColor", baseCol);
                        nm.SetColor("_ShadowTint", new Color(0.95f, 0.93f, 0.96f, 1f));
                        nm.SetFloat("_ShadowSmooth", 0.25f);
                        nm.SetFloat("_SpecStrength", 0.26f);
                        nm.SetFloat("_RimStrength", 0.06f);
                    }
                    else if (rn.Contains("hair") || mn.Contains("hair") || mn.Contains("brow"))
                    {
                        nm.SetColor("_BaseColor", baseCol * hairTint);
                        nm.SetColor("_ShadowTint", new Color(0.72f, 0.60f, 0.68f, 1f));
                        nm.SetFloat("_SpecStrength", 0.22f);
                        nm.SetFloat("_SpecSmooth", 32f);
                        nm.SetFloat("_RimStrength", 0.42f);
                    }
                    else
                    {
                        bool isOutfit = rn.Contains("dress") || rn.Contains("suit") || mn.Contains("onepiece")
                                     || mn.Contains("dress") || mn.Contains("suit") || mn.Contains("tops")
                                     || mn.Contains("bottoms") || mn.Contains("skirt") || mn.Contains("cloth")
                                     || mn.Contains("coat") || mn.Contains("jacket");
                        nm.SetColor("_BaseColor", isOutfit ? (baseCol * outfitTint) : baseCol);
                        nm.SetColor("_ShadowTint", isHostess ? new Color(0.70f, 0.58f, 0.66f, 1f) : new Color(0.68f, 0.62f, 0.68f, 1f));
                        nm.SetFloat("_SpecStrength", isHostess ? 0.14f : 0.04f);
                        nm.SetFloat("_SpecSmooth", isHostess ? 24f : 12f);
                        nm.SetFloat("_RimStrength", isHostess ? 0.38f : 0.32f);
                    }
                    newMats[i] = nm;
                }
                r.sharedMaterials = newMats;
            }
            return created;
        }

        private static void AttachPortraitProp(
            Transform parent, string resourcePath, Vector3 localPos, Quaternion localRot,
            Color tint, Shader toonShader, List<Material> matPool)
        {
            var prefab = Resources.Load<GameObject>(resourcePath)
                      ?? LoadModelPrefab($"Assets/Resources/{resourcePath}.glb");
            if (prefab == null) return;
            var inst = UnityEngine.Object.Instantiate(prefab, parent, false);
            inst.hideFlags = HideFlags.HideAndDontSave;
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            inst.transform.localScale = Vector3.one;

            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var m = new Material(toonShader) { hideFlags = HideFlags.HideAndDontSave };
                matPool.Add(m);
                m.SetColor("_BaseColor", tint);
                m.SetFloat("_SpecStrength", 0.45f);
                m.SetFloat("_RimStrength", 0.40f);
                r.sharedMaterial = m;
            }
        }

        private static void ConfigureSpriteImporters()
        {
            var paths = new List<string>();
            for (int i = 1; i <= 12; i++)
                paths.Add($"Assets/Resources/Portraits/h{i}.png");
            for (int i = 1; i <= 8; i++)
                paths.Add($"Assets/Resources/Portraits/Customers/cust_{i:00}.png");

            foreach (string path in paths)
            {
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool dirty = false;
                if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
                if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                if (imp.maxTextureSize != 512) { imp.maxTextureSize = 512; dirty = true; }
                if (dirty) imp.SaveAndReimport();
            }
        }

        private static GameObject LoadModelPrefab(string assetPath)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(assetPath)
                ?? AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<GameObject>().FirstOrDefault();
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            if (go == null) return;
            go.layer = layer;
            foreach (Transform ch in go.transform)
                SetLayerRecursive(ch.gameObject, layer);
        }

        private static HostessPortraitSpec[] BuildHostessSpecs() => new[]
        {
            // Starting 6 Aces (hos_01..hos_06 -> h1..h6) + 6 Recruit Archetype Portraits (h7..h12)
            new HostessPortraitSpec { key="h1",  hostessId="hos_01", bodyYaw= 15f, headTilt= 3.5f, funWeight=45f, joyWeight=18f, headPropPath="Props3D/Prop_Hair_RosePin",     headPropPos=new Vector3(0f, 0.165f, -0.01f),  headPropColor=new Color(0.95f,0.48f,0.62f), neckPropPath="Props3D/Prop_Necklace_Pearl",   backdropColor=new Color(0.20f,0.06f,0.13f,1f) },
            new HostessPortraitSpec { key="h2",  hostessId="hos_02", bodyYaw=-15f, headTilt=-2.5f, funWeight=28f, joyWeight= 0f, headPropPath="Props3D/Prop_Tiara_Diamond",    headPropPos=new Vector3(0f, 0.168f, -0.01f),  headPropColor=new Color(0.92f,0.96f,1.00f), neckPropPath="Props3D/Prop_Necklace_Tennis",  backdropColor=new Color(0.07f,0.10f,0.22f,1f) },
            new HostessPortraitSpec { key="h3",  hostessId="hos_03", bodyYaw= 16f, headTilt= 4.5f, funWeight=55f, joyWeight=32f, headPropPath="Props3D/Prop_Earrings_Hoops",   headPropPos=new Vector3(0f, 0.025f,  0.004f), headPropColor=new Color(0.98f,0.80f,0.28f), neckPropPath=null,                            backdropColor=new Color(0.22f,0.13f,0.05f,1f) },
            new HostessPortraitSpec { key="h4",  hostessId="hos_04", bodyYaw=-14f, headTilt=-3.0f, funWeight=35f, joyWeight= 8f, headPropPath="Props3D/Prop_Earrings_Drops",   headPropPos=new Vector3(0f, 0.025f,  0.004f), headPropColor=new Color(0.86f,0.12f,0.22f), neckPropPath="Props3D/Prop_Necklace_Choker",  backdropColor=new Color(0.22f,0.04f,0.09f,1f) },
            new HostessPortraitSpec { key="h5",  hostessId="hos_05", bodyYaw= 14f, headTilt= 4.0f, funWeight=50f, joyWeight=26f, headPropPath="Props3D/Prop_Hair_Butterfly",   headPropPos=new Vector3(0f, 0.165f, -0.01f),  headPropColor=new Color(0.96f,0.76f,0.88f), neckPropPath="Props3D/Prop_Necklace_Pendant", backdropColor=new Color(0.21f,0.08f,0.12f,1f) },
            new HostessPortraitSpec { key="h6",  hostessId="hos_06", bodyYaw=-16f, headTilt=-2.0f, funWeight=25f, joyWeight= 0f, headPropPath="Props3D/Prop_Glasses_Classic",  headPropPos=new Vector3(0f, 0.080f, -0.095f), headPropColor=new Color(0.88f,0.90f,0.96f), neckPropPath="Props3D/Prop_Necklace_Pearl",   backdropColor=new Color(0.14f,0.07f,0.22f,1f) },
            new HostessPortraitSpec { key="h7",  hostessId="h7",     bodyYaw= 13f, headTilt= 2.0f, funWeight=30f, joyWeight= 5f, headPropPath="Props3D/Prop_Earrings_Studs",   headPropPos=new Vector3(0f, 0.025f,  0.004f), headPropColor=new Color(0.92f,0.94f,0.98f), neckPropPath=null,                            backdropColor=new Color(0.11f,0.11f,0.16f,1f) },
            new HostessPortraitSpec { key="h8",  hostessId="h8",     bodyYaw=-14f, headTilt=-3.5f, funWeight=42f, joyWeight=16f, headPropPath="Props3D/Prop_Tiara_Crown",      headPropPos=new Vector3(0f, 0.168f, -0.01f),  headPropColor=new Color(0.98f,0.82f,0.30f), neckPropPath="Props3D/Prop_Necklace_Pearl",   backdropColor=new Color(0.20f,0.15f,0.07f,1f) },
            new HostessPortraitSpec { key="h9",  hostessId="h9",     bodyYaw= 15f, headTilt= 3.5f, funWeight=48f, joyWeight=22f, headPropPath="Props3D/Prop_Glasses_CatEye",   headPropPos=new Vector3(0f, 0.080f, -0.095f), headPropColor=new Color(0.92f,0.74f,0.28f), neckPropPath=null,                            backdropColor=new Color(0.06f,0.16f,0.18f,1f) },
            new HostessPortraitSpec { key="h10", hostessId="h10",    bodyYaw=-13f, headTilt= 3.0f, funWeight=44f, joyWeight=18f, headPropPath="Props3D/Prop_Hair_Comb",        headPropPos=new Vector3(0f, 0.165f, -0.01f),  headPropColor=new Color(0.96f,0.92f,0.86f), neckPropPath="Props3D/Prop_Necklace_Choker",  backdropColor=new Color(0.19f,0.07f,0.13f,1f) },
            new HostessPortraitSpec { key="h11", hostessId="h11",    bodyYaw= 14f, headTilt=-2.5f, funWeight=32f, joyWeight= 8f, headPropPath="Props3D/Prop_Earrings_Drops",   headPropPos=new Vector3(0f, 0.025f,  0.004f), headPropColor=new Color(0.28f,0.52f,0.96f), neckPropPath="Props3D/Prop_Necklace_Pendant", backdropColor=new Color(0.06f,0.11f,0.22f,1f) },
            new HostessPortraitSpec { key="h12", hostessId="h12",    bodyYaw=-15f, headTilt= 3.0f, funWeight=40f, joyWeight=15f, headPropPath="Props3D/Prop_Hair_Butterfly",   headPropPos=new Vector3(0f, 0.165f, -0.01f),  headPropColor=new Color(0.84f,0.92f,1.00f), neckPropPath="Props3D/Prop_Necklace_Tennis",  backdropColor=new Color(0.15f,0.14f,0.20f,1f) }
        };

        private static CustomerPortraitSpec[] BuildCustomerSpecs() => new[]
        {
            new CustomerPortraitSpec { key="cust_01", suitColor=new Color(0.11f,0.14f,0.22f), hairColor=new Color(0.08f,0.07f,0.09f), bodyYaw=-14f, wearsGlasses=false, funWeight=24f, angryWeight= 0f, backdropColor=new Color(0.10f,0.11f,0.17f,1f) },
            new CustomerPortraitSpec { key="cust_02", suitColor=new Color(0.13f,0.14f,0.16f), hairColor=new Color(0.18f,0.11f,0.07f), bodyYaw= 14f, wearsGlasses=true,  funWeight=18f, angryWeight= 0f, backdropColor=new Color(0.14f,0.11f,0.10f,1f) },
            new CustomerPortraitSpec { key="cust_03", suitColor=new Color(0.34f,0.06f,0.14f), hairColor=new Color(0.62f,0.44f,0.20f), bodyYaw=-15f, wearsGlasses=false, funWeight=40f, angryWeight= 0f, backdropColor=new Color(0.20f,0.06f,0.10f,1f) },
            new CustomerPortraitSpec { key="cust_04", suitColor=new Color(0.12f,0.09f,0.08f), hairColor=new Color(0.76f,0.76f,0.80f), bodyYaw= 15f, wearsGlasses=true,  funWeight=15f, angryWeight= 0f, backdropColor=new Color(0.16f,0.13f,0.09f,1f) },
            new CustomerPortraitSpec { key="cust_05", suitColor=new Color(0.20f,0.22f,0.25f), hairColor=new Color(0.12f,0.10f,0.09f), bodyYaw=-12f, wearsGlasses=true,  funWeight= 5f, angryWeight= 0f, backdropColor=new Color(0.11f,0.12f,0.14f,1f) },
            new CustomerPortraitSpec { key="cust_06", suitColor=new Color(0.12f,0.19f,0.30f), hairColor=new Color(0.36f,0.18f,0.09f), bodyYaw= 15f, wearsGlasses=false, funWeight=48f, angryWeight= 0f, backdropColor=new Color(0.09f,0.15f,0.20f,1f) },
            new CustomerPortraitSpec { key="cust_07", suitColor=new Color(0.07f,0.07f,0.09f), hairColor=new Color(0.28f,0.28f,0.32f), bodyYaw=-14f, wearsGlasses=false, funWeight= 0f, angryWeight=28f, backdropColor=new Color(0.14f,0.07f,0.09f,1f) },
            new CustomerPortraitSpec { key="cust_08", suitColor=new Color(0.24f,0.16f,0.12f), hairColor=new Color(0.22f,0.14f,0.10f), bodyYaw= 13f, wearsGlasses=false, funWeight=32f, angryWeight= 0f, backdropColor=new Color(0.16f,0.11f,0.08f,1f) }
        };
    }
}
#endif
