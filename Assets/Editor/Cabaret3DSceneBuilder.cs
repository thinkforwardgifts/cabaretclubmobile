#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;
using CabaretClub.Audio;
using CabaretClub.Monetization;
using CabaretClub.UI;

namespace CabaretClub.Editor
{
    public static class Cabaret3DSceneBuilder
    {
        [MenuItem("CabaretClub/Build Separate Scenes (TitleScreen + Gameplay)")]
        public static void BuildSeparateScenes()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First", "Click the blue Play button to exit Play Mode, then click Build Separate Scenes again.", "OK");
                return;
            }
            Ensure3DUniversalRenderer();
            CabaretPortraitStudioGenerator.GenerateAll3DAnimePortraits();
            const string titlePath = "Assets/Scenes/TitleScreen.unity";
            const string gameplayPath = "Assets/Scenes/Gameplay.unity";

            // 1. Build & Save Gameplay Scene (clean Classic Cabaret 6-booth floor, NO TitleStage/aisle blocking booths!)
            var gpScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Build3DClubScene();
            foreach (var removeName in new[] { "TitleScreen", "TitlePlaques3D", "TitleDecorRoot" })
            {
                GameObject found;
                while ((found = GameObject.Find(removeName)) != null)
                    Object.DestroyImmediate(found);
            }
            var gpOffice = Object.FindAnyObjectByType<ClubOfficeScreen>(FindObjectsInactive.Include);
            if (gpOffice != null && gpOffice.officeRoot != null)
                gpOffice.officeRoot.SetActive(true);
            EditorSceneManager.SaveScene(gpScene, gameplayPath);

            // 2. Build & Save TitleScreen Scene (clear center booths 2 & 5 so red carpet -> stage -> 3D marquee is 100% unobstructed!)
            var titleScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Build3DClubScene();
            foreach (var blockBooth in new[] { "Booth3D_2", "Booth3D_5", "RowDividerWood", "RowDividerGold", "BoothHUDLayer" })
            {
                GameObject found;
                while ((found = GameObject.Find(blockBooth)) != null)
                    Object.DestroyImmediate(found);
            }
            var tUI = Object.FindAnyObjectByType<TitleScreenUI>(FindObjectsInactive.Include);
            if (tUI != null) tUI.gameplaySceneName = "Gameplay";
            var tCamCtrl = Object.FindAnyObjectByType<Club3DCameraController>(FindObjectsInactive.Include);
            if (tCamCtrl != null) tCamCtrl.titleEntranceHold = true;
            EditorSceneManager.SaveScene(titleScene, titlePath);

            // 3. Register both scenes in Build Settings (TitleScreen = 0, Gameplay = 1)
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(titlePath, true),
                new EditorBuildSettingsScene(gameplayPath, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[CabaretClub] Built Separate Scenes: TitleScreen (0) -> Gameplay (1) and registered in Build Settings! Press Play!");
        }

        [MenuItem("CabaretClub/Build 3D Club Scene")]
        public static void Build3DClubScene()
        {
            Ensure3DUniversalRenderer();
            ConfigureGeneratedTexturesAndSprites();
            EnsureUrpSSAOEnabled();

            foreach (var name in new[] { "GameManager", "Canvas", "Club3DRoom" })
            {
                var old = GameObject.Find(name);
                if (old != null) Object.DestroyImmediate(old);
            }

            string configPath = "Assets/ClubTierConfig.asset";
            var tierConfig = AssetDatabase.LoadAssetAtPath<ClubTierConfig>(configPath);
            if (tierConfig == null)
            {
                tierConfig = ScriptableObject.CreateInstance<ClubTierConfig>();
                AssetDatabase.CreateAsset(tierConfig, configPath);
                AssetDatabase.SaveAssets();
            }

            // 1. Setup 3D Perspective Camera
            var cam = Camera.main;
            if (cam == null)
            {
                var camObj = new GameObject("Main Camera", typeof(Camera));
                camObj.tag = "MainCamera";
                cam = camObj.GetComponent<Camera>();
            }
            cam.orthographic = false;
            cam.fieldOfView = 45f;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            cam.transform.position = new Vector3(-6f, 11f, -10f);
            cam.transform.rotation = Quaternion.Euler(42f, 0f, 0f);
            cam.backgroundColor = new Color(0.04f, 0.01f, 0.08f);
            var urpCam = cam.gameObject.GetComponent<UniversalAdditionalCameraData>();
            if (urpCam == null) urpCam = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            var camCtrl = cam.gameObject.GetComponent<Club3DCameraController>();
            if (camCtrl == null) camCtrl = cam.gameObject.AddComponent<Club3DCameraController>();
            camCtrl.tierConfig = tierConfig;
            camCtrl.cinematicShowcase = true;
            var trainCam = cam.gameObject.GetComponent<Training3DCameraController>();
            if (trainCam == null) trainCam = cam.gameObject.AddComponent<Training3DCameraController>();
            trainCam.floorCamera = camCtrl;

            // 2. Build Moody Sotenbori Cabaret Lighting (Practical-only warm pools, killed flat ambient fill)
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.11f, 0.06f, 0.09f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.06f, 0.025f, 0.045f);
            RenderSettings.fogDensity = 0.008f;

            var room = new GameObject("Club3DRoom");
            var vol = room.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.48f);
            bloom.threshold.Override(1.25f);
            bloom.scatter.Override(0.55f);
            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(-0.08f);
            colorAdj.contrast.Override(10f);
            colorAdj.saturation.Override(10f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.32f);
            vol.sharedProfile = profile;

            // Classic Cabaret Club High-Pile Crimson Damask Carpet Floor + Normal Map (Proper URP _BaseMap & _BumpMap tiling!)
            var floorObj = CreateBox(room.transform, "CabaretDiamondFloor", new Vector3(6f, -0.25f, 0.5f), new Vector3(44f, 0.5f, 20f), Color.white, metallic: 0.0f, smoothness: 0.08f);
            var yCarpet = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/cabaret_carpet.png");
            var yCarpetN = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/carpet_normal.png");
            if (yCarpet != null)
            {
                const string carpetMatPath = "Assets/Textures/PBR/ClubCarpetFloor.mat";
                var fm = AssetDatabase.LoadAssetAtPath<Material>(carpetMatPath);
                if (fm == null)
                {
                    fm = MakeMat(Color.white, metallic: 0.0f, smoothness: 0.08f);
                    AssetDatabase.CreateAsset(fm, carpetMatPath);
                }
                fm.SetColor("_BaseColor", Color.white);
                fm.SetFloat("_Metallic", 0.0f);
                fm.SetFloat("_Smoothness", 0.08f);
                fm.SetTexture("_BaseMap", yCarpet);
                fm.SetTextureScale("_BaseMap", new Vector2(26f, 12f));
                fm.mainTexture = yCarpet;
                fm.mainTextureScale = new Vector2(26f, 12f);
                if (yCarpetN != null)
                {
                    fm.EnableKeyword("_NORMALMAP");
                    fm.SetTexture("_BumpMap", yCarpetN);
                    fm.SetTextureScale("_BumpMap", new Vector2(26f, 12f));
                    fm.SetFloat("_BumpScale", 0.72f);
                }
                EditorUtility.SetDirty(fm);
                floorObj.GetComponent<Renderer>().sharedMaterial = fm;
            }
            // Soft even foreground & aisle fill (smooth carpet contrast without dark bands or hotspots)
            CreatePointLight(room.transform, "ForegroundCarpetFill", new Vector3(0f, 4.2f, -4.5f), new Color(1.0f, 0.76f, 0.48f), 1.15f, 8.5f);
            CreateTexturedBox(room.transform, "RedCarpetAisle", new Vector3(0f, -0.01f, -3.2f), new Vector3(2.8f, 0.04f, 10.5f), "carpet", new Vector2(1f, 3.5f), metallic: 0.02f, smoothness: 0.20f);
            CreateBox(room.transform, "CarpetGoldTrimL", new Vector3(-1.42f, 0.01f, -3.2f), new Vector3(0.06f, 0.045f, 10.5f), new Color(1f, 0.84f, 0.2f), metallic: 0.9f, smoothness: 0.78f);
            CreateBox(room.transform, "CarpetGoldTrimR", new Vector3(1.42f, 0.01f, -3.2f), new Vector3(0.06f, 0.045f, 10.5f), new Color(1f, 0.84f, 0.2f), metallic: 0.9f, smoothness: 0.78f);

            // Real Faceted Mirror-Tile 3D Disco Ball (Iconic Classic Cabaret Club centerpiece!)
            var discoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Props/Prop_DiscoBall.glb");
            if (discoPrefab != null)
            {
                var discoBall = (GameObject)PrefabUtility.InstantiatePrefab(discoPrefab, room.transform);
                discoBall.name = "MosaicDiscoBall";
                discoBall.transform.localPosition = new Vector3(0f, 4.35f, 2.65f);
                discoBall.transform.localScale = Vector3.one * 1.25f;
                discoBall.SetActive(false); // Enabled only when cp_disco add-on is equipped
            }
            else
            {
                var discoBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                discoBall.name = "MosaicDiscoBall";
                discoBall.transform.SetParent(room.transform, false);
                discoBall.transform.localPosition = new Vector3(0f, 4.35f, 2.65f);
                discoBall.transform.localScale = Vector3.one * 1.55f;
                discoBall.GetComponent<Renderer>().sharedMaterial = MakeMat(Color.white, metallic: 0.55f, smoothness: 0.85f, emission: 0.55f);
                discoBall.SetActive(false); // Enabled only when cp_disco add-on is equipped
            }
            CreatePointLight(room.transform, "DiscoWarmGlow", new Vector3(0f, 4.1f, 2.4f), new Color(1f, 0.78f, 0.42f), 2.2f, 5.8f, castShadows: true);
            CreatePointLight(room.transform, "EntranceFoyerGlow", new Vector3(-7.0f, 2.9f, 1.6f), new Color(1f, 0.80f, 0.46f), 1.8f, 7.5f, castShadows: true);

            // Center Cabaret Stage Podium (Polished Wood + Gold Rim + Footlights + Pleated Velvet Curtains)
            var stageFloor = CreateCylinder(room.transform, "TitleStage", new Vector3(0f, 0.14f, 2.8f), new Vector3(4.4f, 0.14f, 4.4f), new Color(0.32f, 0.14f, 0.09f), metallic: 0.20f, smoothness: 0.90f);
            var woodAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/wood_albedo.png");
            var woodNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/wood_normal.png");
            if (woodAlbedo != null) stageFloor.GetComponent<Renderer>().sharedMaterial.mainTexture = woodAlbedo;
            if (woodNormal != null)
            {
                var sm = stageFloor.GetComponent<Renderer>().sharedMaterial;
                sm.EnableKeyword("_NORMALMAP");
                sm.SetTexture("_BumpMap", woodNormal);
                sm.SetFloat("_BumpScale", 0.5f);
            }
            CreateCylinder(room.transform, "StageGoldRim", new Vector3(0f, 0.06f, 2.8f), new Vector3(4.65f, 0.06f, 4.65f), new Color(1f, 0.82f, 0.18f), metallic: 0.92f, smoothness: 0.85f, emission: 0.35f);
            for (int fl = -2; fl <= 2; fl++)
            {
                float ang = fl * 0.36f;
                Vector3 fPos = new Vector3(Mathf.Sin(ang) * 2.25f, 0.18f, 2.8f - Mathf.Cos(ang) * 2.25f);
                CreateCylinder(room.transform, $"StageFootlight_{fl + 2}", fPos, new Vector3(0.14f, 0.06f, 0.14f), new Color(1f, 0.86f, 0.45f), emission: 2.2f);
            }
            // Pleated Red Velvet Curtains & Gold-Trimmed Top Valance
            for (int cf = -2; cf <= 2; cf++)
                CreateCylinder(room.transform, $"VelvetFoldL_{cf + 2}", new Vector3(-3.8f + cf * 0.38f, 3.2f, 7.9f + Mathf.Abs(cf) * 0.06f), new Vector3(0.55f, 3.2f, 0.55f), new Color(0.48f, 0.04f, 0.14f), smoothness: 0.25f);
            for (int cf = -2; cf <= 2; cf++)
                CreateCylinder(room.transform, $"VelvetFoldR_{cf + 2}", new Vector3(3.8f + cf * 0.38f, 3.2f, 7.9f + Mathf.Abs(cf) * 0.06f), new Vector3(0.55f, 3.2f, 0.55f), new Color(0.48f, 0.04f, 0.14f), smoothness: 0.25f);
            CreateTexturedBox(room.transform, "StageValance", new Vector3(0f, 6.25f, 7.65f), new Vector3(9.4f, 0.85f, 0.45f), "velvet", new Vector2(4f, 1f), smoothness: 0.25f);
            CreateBox(room.transform, "StageValanceGold", new Vector3(0f, 5.80f, 7.45f), new Vector3(9.45f, 0.10f, 0.12f), new Color(1f, 0.84f, 0.22f), metallic: 0.92f, smoothness: 0.82f, emission: 0.3f);

            // Overhead Stage Lighting Truss + Soft Pink Accent Spot
            CreateBox(room.transform, "StageLightTruss", new Vector3(0f, 6.45f, 2.2f), new Vector3(5.2f, 0.12f, 0.16f), new Color(0.12f, 0.12f, 0.14f), metallic: 0.85f, smoothness: 0.65f);
            var pinkSpotObj = new GameObject("StagePinkSpot", typeof(Light));
            pinkSpotObj.transform.SetParent(room.transform, false);
            pinkSpotObj.transform.localPosition = new Vector3(-2.4f, 6.1f, 1.8f);
            pinkSpotObj.transform.LookAt(new Vector3(0f, 1.3f, 2.8f));
            var ps = pinkSpotObj.GetComponent<Light>();
            ps.type = LightType.Spot;
            ps.spotAngle = 48f;
            ps.range = 12f;
            ps.intensity = 6.5f;
            ps.color = new Color(1f, 0.45f, 0.72f);

            // Classic Cabaret Brass Railings & Mahogany Low Partitions framing the Red Carpet Aisle
            foreach (float rx in new[] { -2.25f, 2.25f })
            {
                CreateTexturedBox(room.transform, "AislePartitionBase", new Vector3(rx, 0.32f, -3.2f), new Vector3(0.18f, 0.64f, 9.6f), "wood", new Vector2(4f, 1f), smoothness: 0.55f);
                CreateBox(room.transform, "AisleGoldRail", new Vector3(rx, 0.78f, -3.2f), new Vector3(0.08f, 0.07f, 9.8f), new Color(1f, 0.84f, 0.22f), metallic: 0.92f, smoothness: 0.82f);
                foreach (float rz in new[] { -7.6f, -4.6f, -1.6f, 1.4f })
                    CreateCylinder(room.transform, "RailPost", new Vector3(rx, 0.42f, rz), new Vector3(0.09f, 0.42f, 0.09f), new Color(1f, 0.84f, 0.22f), metallic: 0.92f, smoothness: 0.82f);
            }

            // Drifting Classic Cabaret Disco-Ball Floor Caustics (warm amber/ruby bokeh speckles dancing across crimson carpet)
            var causticsTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/disco_caustics.png");
            if (causticsTex != null)
            {
                var cShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                var cMat = new Material(cShader);
                cMat.SetTexture("_BaseMap", causticsTex);
                cMat.mainTexture = causticsTex;
                cMat.SetColor("_BaseColor", new Color(1f, 0.90f, 0.72f, 0.34f));
                cMat.SetFloat("_Surface", 1f);
                cMat.SetFloat("_Blend", 2f);
                cMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                cMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                cMat.SetFloat("_ZWrite", 0f);
                cMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                cMat.renderQueue = 3010;
                foreach (var (cname, cy, cz, csx, csz) in new[] {
                    ("DiscoCaustics_Front", 0.035f, -2.5f, 1.6f, 0.65f),
                    ("DiscoCaustics_Back",  0.205f,  2.8f, 1.6f, 0.55f)
                })
                {
                    var cp = GameObject.CreatePrimitive(PrimitiveType.Plane);
                    cp.name = cname;
                    Object.DestroyImmediate(cp.GetComponent<Collider>());
                    cp.transform.SetParent(room.transform, false);
                    cp.transform.localPosition = new Vector3(0.5f, cy, cz);
                    cp.transform.localScale = new Vector3(csx, 1f, csz);
                    var cr = cp.GetComponent<Renderer>();
                    cr.sharedMaterial = cMat;
                    cr.shadowCastingMode = ShadowCastingMode.Off;
                    cr.receiveShadows = false;
                    cp.AddComponent<DiscoCausticsDrifter>();
                }
            }

            // Warm Wall Sconces along Back & Side Walls + Framed Coffered Ceiling (visible in upper 18% of camera!)
            CreateTexturedBox(room.transform, "CofferedCeiling", new Vector3(3f, 5.65f, 0f), new Vector3(46f, 0.4f, 22f), "wood", new Vector2(10f, 5f), smoothness: 0.30f);
            foreach (float bz in new[] { -4f, 0f, 3.8f })
                CreateBox(room.transform, "CeilingGoldBeam", new Vector3(3f, 5.40f, bz), new Vector3(45f, 0.16f, 0.24f), new Color(0.62f, 0.48f, 0.17f), metallic: 0.88f, smoothness: 0.65f);

            foreach (float sx in new[] { -12.5f, -6.5f, -0.5f, 6.5f, 11.5f, 18.0f })
            {
                CreateCylinder(room.transform, "SconceBracket", new Vector3(sx, 3.4f, 8.85f), new Vector3(0.16f, 0.10f, 0.16f), new Color(1f, 0.82f, 0.2f), metallic: 0.9f, smoothness: 0.8f);
                CreateCylinder(room.transform, "SconceShade", new Vector3(sx, 3.65f, 8.75f), new Vector3(0.24f, 0.22f, 0.24f), new Color(1f, 0.85f, 0.48f), emission: 1.8f);
            }
            foreach (float sz in new[] { -5.5f, 0f, 5.5f })
            {
                CreateTexturedBox(room.transform, "LeftDrape", new Vector3(-19.1f, 3.4f, sz), new Vector3(0.35f, 6.2f, 2.2f), "velvet", new Vector2(1f, 3f), smoothness: 0.25f);
                CreateTexturedBox(room.transform, "RightDrape", new Vector3(25.1f, 3.4f, sz), new Vector3(0.35f, 6.2f, 2.2f), "velvet", new Vector2(1f, 3f), smoothness: 0.25f);
                CreateCylinder(room.transform, "SideSconceL", new Vector3(-18.9f, 3.5f, sz + 2.4f), new Vector3(0.22f, 0.24f, 0.22f), new Color(1f, 0.85f, 0.48f), emission: 1.7f);
                CreateCylinder(room.transform, "SideSconceR", new Vector3(24.9f, 3.5f, sz + 2.4f), new Vector3(0.22f, 0.24f, 0.22f), new Color(1f, 0.85f, 0.48f), emission: 1.7f);
            }

            // Low Mahogany & Gold Booth Row Dividers (between front & back booth rows)
            // Middle hallway runner using the exact same cabaret_carpet diamond texture as the foyer, tinted slightly deeper with thin gold trim extending all the way to the East doorway
            var midRunner = CreateBox(room.transform, "MiddleHallwayRunner", new Vector3(0.9f, 0.008f, -0.05f), new Vector3(16.6f, 0.018f, 0.92f), new Color(0.68f, 0.58f, 0.62f), metallic: 0.02f, smoothness: 0.16f);
            if (yCarpet != null)
            {
                var mrMat = midRunner.GetComponent<Renderer>().sharedMaterial;
                mrMat.SetTexture("_BaseMap", yCarpet);
                mrMat.mainTexture = yCarpet;
                mrMat.SetTextureScale("_BaseMap", new Vector2(9.8f, 0.55f));
            }
            CreateBox(room.transform, "MiddleHallwayGoldTrimF", new Vector3(0.9f, 0.015f, -0.51f), new Vector3(16.6f, 0.022f, 0.045f), new Color(0.82f, 0.66f, 0.22f), metallic: 0.88f, smoothness: 0.72f);
            CreateBox(room.transform, "MiddleHallwayGoldTrimB", new Vector3(0.9f, 0.015f, 0.41f), new Vector3(16.6f, 0.022f, 0.045f), new Color(0.82f, 0.66f, 0.22f), metallic: 0.88f, smoothness: 0.72f);
            foreach (float dx in new[] { -4.5f, 0.5f, 5.5f })
                CreatePointLight(room.transform, "BoothWarmFill", new Vector3(dx, 3.8f, -0.05f), new Color(1f, 0.76f, 0.46f), 0.95f, 8.5f);

            // In-World 3D Marquee Sign above Stage
            var marquee = new GameObject("TitleSign3D");
            marquee.transform.SetParent(room.transform, false);
            marquee.transform.localPosition = new Vector3(0f, 4.15f, 6.2f);
            CreateBox(marquee.transform, "MarqueeBacking", Vector3.zero, new Vector3(7.6f, 1.85f, 0.22f), new Color(0.12f, 0.02f, 0.06f), metallic: 0.25f, smoothness: 0.6f);
            CreateBox(marquee.transform, "MarqueeGoldFrame", new Vector3(0f, 0f, 0.03f), new Vector3(7.85f, 2.08f, 0.14f), new Color(1f, 0.82f, 0.18f), metallic: 0.92f, smoothness: 0.82f, emission: 0.45f);
            CreateWorldText(marquee.transform, "SignTitle", "KING OF CABARET", new Vector3(0f, 0.28f, -0.14f), 6.2f, new Color(1f, 0.86f, 0.18f));
            CreateWorldText(marquee.transform, "SignSub", "NIGHTLIFE EMPIRE 3D", new Vector3(0f, -0.45f, -0.14f), 2.8f, new Color(1f, 0.95f, 0.85f));
            CreateTexturedBox(room.transform, "BackWall", new Vector3(6f, 3.2f, 6.2f), new Vector3(44f, 7.2f, 0.5f), "wood", new Vector2(12f, 2f), metallic: 0.05f, smoothness: 0.40f);
            CreateTexturedBox(room.transform, "LeftWall", new Vector3(-19.5f, 3.2f, 0f), new Vector3(0.5f, 7.2f, 20f), "wood", new Vector2(6f, 2f), metallic: 0.05f, smoothness: 0.40f);
            CreateTexturedBox(room.transform, "RightWall", new Vector3(24.5f, 3.2f, 0f), new Vector3(0.5f, 7.2f, 20f), "wood", new Vector2(6f, 2f), metallic: 0.05f, smoothness: 0.40f);
            CreateBox(room.transform, "GoldCorniceTrim", new Vector3(6f, 5.5f, 5.9f), new Vector3(44f, 0.14f, 0.16f), new Color(0.95f, 0.78f, 0.22f), metallic: 0.9f, smoothness: 0.78f);

            // Warm Wood Pilasters & Framed Wall Panels framing the ENTIRE Cabaret Club walls (far-left corner all the way to right)
            foreach (float px in new[] { -18.0f, -14.0f, -10.0f, -6.0f, -2.0f, 2.0f, 6.0f, 10.5f, 14.5f, 18.5f })
                CreateTexturedBox(room.transform, "Pilaster", new Vector3(px, 3f, 5.85f), new Vector3(0.45f, 6.5f, 0.45f), "wood", new Vector2(1f, 3f), metallic: 0.1f, smoothness: 0.5f);
            // Finish far-left back-wall bays (-16, -12, -8) with framed panels + gold diamonds matching the back wall
            foreach (float bx in new[] { -16.0f, -12.0f, -8.0f })
            {
                CreateBox(room.transform, $"WallPanel_LeftBack_{bx:0}", new Vector3(bx, 3.25f, 5.93f), new Vector3(3.3f, 3.8f, 0.06f), new Color(0.52f, 0.14f, 0.16f), smoothness: 0.25f);
                CreateBox(room.transform, $"WallPanel_LeftBackFrame_{bx:0}", new Vector3(bx, 3.25f, 5.90f), new Vector3(3.45f, 3.95f, 0.04f), new Color(0.76f, 0.58f, 0.22f), metallic: 0.8f, smoothness: 0.6f);
                foreach (float dy in new[] { 2.4f, 3.3f, 4.2f })
                {
                    var d = CreateBox(room.transform, $"WallDiamond_L_{bx:0}_{dy:0}", new Vector3(bx, dy, 5.87f), new Vector3(0.48f, 0.48f, 0.04f), new Color(0.76f, 0.58f, 0.22f), metallic: 0.75f, smoothness: 0.6f);
                    d.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                }
            }
            // Finish LeftWall (x = -19.2) along Z with matching pilasters, gold-framed panels, diamonds & cornice trim when scrolling left
            CreateBox(room.transform, "LeftWallGoldCornice", new Vector3(-19.15f, 5.5f, 0f), new Vector3(0.16f, 0.14f, 20f), new Color(0.95f, 0.78f, 0.22f), metallic: 0.9f, smoothness: 0.78f);
            foreach (float pz in new[] { -6.0f, -2.0f, 2.0f, 5.6f })
                CreateTexturedBox(room.transform, "LeftWallPilaster", new Vector3(-19.10f, 3f, pz), new Vector3(0.45f, 6.5f, 0.45f), "wood", new Vector2(1f, 3f), metallic: 0.1f, smoothness: 0.5f);
            foreach (float bz in new[] { -4.0f, 0.0f, 3.8f })
            {
                CreateBox(room.transform, $"LeftWallPanel_{bz:0}", new Vector3(-19.18f, 3.25f, bz), new Vector3(0.06f, 3.8f, 3.3f), new Color(0.52f, 0.14f, 0.16f), smoothness: 0.25f);
                CreateBox(room.transform, $"LeftWallPanelFrame_{bz:0}", new Vector3(-19.15f, 3.25f, bz), new Vector3(0.04f, 3.95f, 3.45f), new Color(0.76f, 0.58f, 0.22f), metallic: 0.8f, smoothness: 0.6f);
                foreach (float dy in new[] { 2.4f, 3.3f, 4.2f })
                {
                    var d = CreateBox(room.transform, $"LeftWallDiamond_{bz:0}_{dy:0}", new Vector3(-19.12f, dy, bz), new Vector3(0.04f, 0.48f, 0.48f), new Color(0.76f, 0.58f, 0.22f), metallic: 0.75f, smoothness: 0.6f);
                    d.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
                }
            }
            CreateBox(room.transform, "WallPanel_RightDoorFrame", new Vector3(8.2f, 2.8f, 5.88f), new Vector3(3.6f, 4.4f, 0.08f), new Color(0.18f, 0.08f, 0.06f), smoothness: 0.45f);
            CreatePointLight(room.transform, "RightEntranceSconce", new Vector3(8.2f, 3.6f, 4.8f), new Color(1f, 0.78f, 0.44f), 2.2f, 6.5f);

            // 3D Sculpted Hero Bar Counter, Illuminated 3-Tier Back Bar & 6 Oxblood Velvet Bar Stools (on +0.16m Elevated Tier)
            var bar = new GameObject("VIPBarCounter");
            bar.transform.SetParent(room.transform);
            var barPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Furniture/Bar_Counter.glb");
            if (barPrefab != null)
            {
                var barInst = (GameObject)PrefabUtility.InstantiatePrefab(barPrefab, bar.transform);
                barInst.name = "HeroBarAndBackBar3D";
                barInst.transform.localPosition = new Vector3(2.4f, 0.24f, 4.95f);
            }
            else
            {
                CreateBox(bar.transform, "BarBase", new Vector3(2.4f, 0.79f, 4.95f), new Vector3(7.6f, 1.1f, 0.9f), new Color(0.12f, 0.03f, 0.08f), smoothness: 0.5f);
                CreateBox(bar.transform, "BarMarbleTop", new Vector3(2.4f, 1.36f, 4.95f), new Vector3(7.8f, 0.10f, 1.0f), new Color(0.10f, 0.09f, 0.09f), metallic: 0.1f, smoothness: 0.85f);
            }
            var stoolPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Furniture/Bar_Stool.glb");
            for (int s = 0; s < 6; s++)
            {
                float sx = -0.35f + s * 1.10f;
                if (stoolPrefab != null)
                {
                    var st = (GameObject)PrefabUtility.InstantiatePrefab(stoolPrefab, bar.transform);
                    st.name = $"BarStool_{s + 1}";
                    st.transform.localPosition = new Vector3(sx, 0.24f, 4.18f);
                }
                else
                {
                    CreateCylinder(bar.transform, $"BarStool_{s + 1}", new Vector3(sx, 0.64f, 4.18f), new Vector3(0.42f, 0.4f, 0.42f), new Color(0.27f, 0.014f, 0.028f));
                }
            }
            // Bar counter micro-props: silver cocktail shakers & citrus garnish tray
            CreateCylinder(bar.transform, "MicroProp_BarShaker_1", new Vector3(0.05f, 1.52f, 4.80f), new Vector3(0.10f, 0.14f, 0.10f), new Color(0.86f, 0.88f, 0.92f), metallic: 0.88f, smoothness: 0.85f);
            CreateCylinder(bar.transform, "MicroProp_BarShaker_2", new Vector3(0.24f, 1.50f, 4.83f), new Vector3(0.09f, 0.12f, 0.09f), new Color(0.86f, 0.88f, 0.92f), metallic: 0.88f, smoothness: 0.85f);
            CreateBox(bar.transform, "MicroProp_BarGarnishTray", new Vector3(3.15f, 1.43f, 4.80f), new Vector3(0.42f, 0.04f, 0.24f), new Color(0.14f, 0.08f, 0.06f), metallic: 0.1f, smoothness: 0.65f);

            // Sculpted 3-Bay Anime Back Bar (exported from Blender 5.3: carved walnut arches, brass trim, backlit amber glass, 54 sculpted bottles & stemware racks)
            var backBarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Furniture/BackBar_3Bay.glb");
            if (backBarPrefab != null)
            {
                var bbInst = (GameObject)PrefabUtility.InstantiatePrefab(backBarPrefab, bar.transform);
                bbInst.name = "BackBarCabinet";
                bbInst.transform.localPosition = new Vector3(2.4f, 0.24f, 5.45f);
            }
            CreatePointLight(bar.transform, "BarLightL", new Vector3(0.4f, 3.1f, 5.2f), new Color(1f, 0.76f, 0.40f), 3.2f, 5.2f, castShadows: true);
            CreatePointLight(bar.transform, "BarLightR", new Vector3(4.4f, 3.1f, 5.2f), new Color(1f, 0.76f, 0.40f), 3.4f, 5.4f, castShadows: true);
            // Put Title-Screen stage showcase lights directly on room.transform so TitleDecorRoot hides them during Gameplay (balanced anime exposure — zero blow-out!)
            CreatePointLight(room.transform, "ShowcaseLight", new Vector3(0.5f, 3.2f, 2.2f), new Color(1f, 0.90f, 0.96f), 1.4f, 9f);
            var stageSpotObj = new GameObject("StageOverheadSpot", typeof(Light));
            stageSpotObj.transform.SetParent(room.transform, false);
            stageSpotObj.transform.localPosition = new Vector3(0f, 6.4f, 2.2f);
            stageSpotObj.transform.localRotation = Quaternion.Euler(82f, 0f, 0f);
            var ss = stageSpotObj.GetComponent<Light>();
            ss.type = LightType.Spot;
            ss.spotAngle = 52f;
            ss.range = 12f;
            ss.intensity = 3.5f;
            ss.color = new Color(1f, 0.88f, 0.72f);

            // Sculpted Crystal Chandeliers framed clearly in the upper 18% of the management camera flanking the Disco Ball!
            var chandPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Furniture/Chandelier.glb");
            foreach (float cx in new[] { -4.6f, -1.75f, 2.05f, 4.85f, 10.2f, 14.5f, 18.8f })
            {
                var chand = new GameObject($"Chandelier_{cx:0.0}");
                chand.transform.SetParent(room.transform);
                if (chandPrefab != null)
                {
                    var chInst = (GameObject)PrefabUtility.InstantiatePrefab(chandPrefab, chand.transform);
                    chInst.transform.localPosition = new Vector3(cx, 4.78f, 1.95f);
                    chInst.transform.localScale = Vector3.one * 0.76f;
                }
                else
                {
                    CreateCylinder(chand.transform, "ChandelierRing", new Vector3(cx, 4.78f, 1.95f), new Vector3(1.8f, 0.14f, 1.8f), new Color(0.75f, 0.58f, 0.20f), emission: 1.4f);
                    CreateCylinder(chand.transform, "CrystalDrop", new Vector3(cx, 4.38f, 1.95f), new Vector3(1.1f, 0.42f, 1.1f), new Color(1f, 0.90f, 0.70f), emission: 1.5f);
                }
                CreatePointLight(chand.transform, "WingLight", new Vector3(cx, 4.2f, 1.4f), new Color(1f, 0.82f, 0.52f), 5.2f, 7.2f);
                // Soft warm amber volumetric halo orb around each crystal chandelier for Classic Cabaret late-night haze
                var halo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                halo.name = "ChandelierHazeHalo";
                halo.transform.SetParent(chand.transform, false);
                halo.transform.localPosition = new Vector3(cx, 4.62f, 1.95f);
                halo.transform.localScale = Vector3.one * 1.45f;
                Object.DestroyImmediate(halo.GetComponent<Collider>());
                var hMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                hMat.SetColor("_BaseColor", new Color(1.0f, 0.78f, 0.42f, 0.045f));
                hMat.SetFloat("_Surface", 1f);
                hMat.SetFloat("_Blend", 2f);
                hMat.SetFloat("_ZWrite", 0f);
                hMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                hMat.renderQueue = 3100;
                halo.GetComponent<Renderer>().sharedMaterial = hMat;
            }

            var lightObj = new GameObject("ClubSpotlight", typeof(Light));
            lightObj.transform.SetParent(room.transform);
            lightObj.transform.position = new Vector3(3f, 12f, -2f);
            lightObj.transform.rotation = Quaternion.Euler(52f, -24f, 0f);
            var l = lightObj.GetComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 0.42f;
            l.color = new Color(1f, 0.84f, 0.66f);
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.78f;
            l.shadowBias = 0.04f;
            l.shadowNormalBias = 0.35f;

            // Studio ReflectionProbe + LightProbeGroup (for Baked GI on moving hostesses & customers)
            var lpObj = new GameObject("ClubLightProbes", typeof(LightProbeGroup));
            lpObj.transform.SetParent(room.transform, false);
            var probes = new List<Vector3>();
            foreach (float px in new[] { -5f, 0f, 5f, 11f, 16f })
                foreach (float py in new[] { 0.8f, 2.8f })
                    foreach (float pz in new[] { -3f, 0.5f, 4f })
                        probes.Add(new Vector3(px, py, pz));
            lpObj.GetComponent<LightProbeGroup>().probePositions = probes.ToArray();

            // Optional Studio Hand-Modeled Interior Override (Assets/Models/Environment/ClubInterior.glb)
            var customEnv = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Environment/ClubInterior.glb");
            if (customEnv != null)
            {
                var envInst = (GameObject)PrefabUtility.InstantiatePrefab(customEnv, room.transform);
                envInst.name = "ClubInterior_StudioGLB";
                foreach (var tr in envInst.GetComponentsInChildren<Transform>(true))
                {
                    if (tr == null) continue;
                    string n = tr.name;
                    if (n.StartsWith("ServiceCredenza") || n.StartsWith("Credenza")
                        || n.StartsWith("ForeChampStandR") || n.StartsWith("PlanterForeL") || n.StartsWith("ForeStanchionR")
                        || n.Contains("Step") || n.Contains("Riser") || n.Contains("Tier")
                        || n.Contains("Floor") || n.Contains("Carpet") || n.Contains("Rug")
                        || n.Contains("Plant") || n.Contains("Leaf"))
                        tr.gameObject.SetActive(false);
                    else if (tr.TryGetComponent<Renderer>(out var envR))
                    {
                        var b = envR.bounds;
                        if (b.center.y < 0.35f && b.center.z > -0.4f && b.center.z < 1.2f && b.size.y < 0.45f && b.size.z < 2.2f)
                            tr.gameObject.SetActive(false);
                    }
                }
            }

            // Studio ReflectionProbe for real marble/chrome/glass reflections
            var probeObj = new GameObject("ClubReflectionProbe", typeof(ReflectionProbe));
            probeObj.transform.SetParent(room.transform, false);
            probeObj.transform.localPosition = new Vector3(3f, 3.5f, 0f);
            var probe = probeObj.GetComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.size = new Vector3(48f, 12f, 24f);
            probe.intensity = 1.15f;

            // 3 Dignified Sweeping Cabaret Fever Spotlights (smooth feathered cones + real Spot Lights)
            var beamPivots = new Transform[3];
            float[] beamXs = { -4.0f, 1.5f, 9.2f };
            for (int bi = 0; bi < beamPivots.Length; bi++)
            {
                var bp = new GameObject($"FeverBeamPivot_{bi}");
                bp.transform.SetParent(room.transform, false);
                bp.transform.localPosition = new Vector3(beamXs[bi], 5.42f, 1.8f);

                var beam = new GameObject("Beam", typeof(MeshFilter), typeof(MeshRenderer));
                beam.transform.SetParent(bp.transform, false);
                beam.GetComponent<MeshFilter>().sharedMesh = ClubVFXManager.CreateSmoothSpotBeamMesh(48, 6.2f, 0.14f, 1.85f);
                var bShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                           ?? Shader.Find("Particles/Standard Unlit")
                           ?? Shader.Find("Universal Render Pipeline/Unlit");
                var bMat = new Material(bShader);
                bMat.SetColor("_BaseColor", (bi % 2 == 0)
                    ? new Color(1.00f, 0.86f, 0.48f, 0.085f)
                    : new Color(0.98f, 0.72f, 0.62f, 0.075f));
                bMat.SetFloat("_Surface", 1f);
                bMat.SetFloat("_Blend", 2f);
                bMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                bMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                bMat.SetFloat("_ZWrite", 0f);
                bMat.SetFloat("_Cull", 0f);
                bMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                bMat.renderQueue = 3120;
                var bRend = beam.GetComponent<MeshRenderer>();
                bRend.sharedMaterial = bMat;
                bRend.shadowCastingMode = ShadowCastingMode.Off;
                bRend.receiveShadows = false;

                var spotObj = new GameObject("FeverSpotLight", typeof(Light));
                spotObj.transform.SetParent(bp.transform, false);
                spotObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var spot = spotObj.GetComponent<Light>();
                spot.type = LightType.Spot;
                spot.spotAngle = 46f;
                spot.innerSpotAngle = 20f;
                spot.range = 14f;
                spot.intensity = 7.5f;
                spot.shadows = LightShadows.None;
                spot.color = (bi % 2 == 0) ? new Color(1.00f, 0.86f, 0.48f) : new Color(0.98f, 0.72f, 0.62f);

                bp.SetActive(false);
                beamPivots[bi] = bp.transform;
            }

            // 3. GameManager
            var gmObj = new GameObject("GameManager");
            var gm = gmObj.AddComponent<ClubGameManager>();
            gm.tierConfig = tierConfig;
            gm.progression = gmObj.AddComponent<ClubProgressionManager>();
            gmObj.AddComponent<AudioSource>();
            gmObj.AddComponent<MusicManager>();
            gmObj.AddComponent<HostessVoiceManager>();
            var audioEvents = gmObj.AddComponent<ClubAudioEvents>();
            audioEvents.gameManager = gm;
            var ads = gmObj.AddComponent<AdAndIapManager>();
            ads.tierConfig = tierConfig;
            ads.progression = gm.progression;
            var lightCtrl = gmObj.AddComponent<ClubLightingController>();
            lightCtrl.gameManager = gm;
            lightCtrl.mainClubLight = l;
            var vfxMgr = gmObj.AddComponent<ClubVFXManager>();
            vfxMgr.gameManager = gm;
            vfxMgr.feverBeamPivots = beamPivots;

            var existingEs = Object.FindAnyObjectByType<EventSystem>();
            if (existingEs != null) Object.DestroyImmediate(existingEs.gameObject);
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            var inputSysType = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSysType != null) es.AddComponent(inputSysType);
            else es.AddComponent<StandaloneInputModule>();

            // 4. 2D HUD Overlay
            var canvasObj = new GameObject("Canvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();
            canvasObj.AddComponent<CabaretUITheme>();
            // Crisp Screen-Space Layer for Booth Speech Bubbles (Child 0 so SafeAreaRoot, Bench & Modals always sit on top)
            var boothHudLayer = new GameObject("BoothHUDLayer", typeof(RectTransform));
            boothHudLayer.transform.SetParent(canvasObj.transform, false);
            SetAnchors(boothHudLayer, Vector2.zero, Vector2.one);

            var safeArea = canvasObj.AddComponent<MobileSafeAreaAndQuality>();
            var safeRootObj = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeRootObj.transform.SetParent(canvasObj.transform, false);
            SetAnchors(safeRootObj, Vector2.zero, Vector2.one);
            safeArea.safeAreaRoot = safeRootObj.GetComponent<RectTransform>();

            // Drag-and-Drop Hostess Controller (drag Standby -> Booth, or Booth -> Standby)
            var dragCtrl = canvasObj.AddComponent<HostessDragDropController>();
            dragCtrl.rootCanvas = canvas;

            // Classic Cabaret Pure Minimalist Top Bar with subtle dark contrast scrim so chandeliers/disco ball remain visible behind crisp text
            var hudObj = new GameObject("TopHUD", typeof(RectTransform));
            hudObj.transform.SetParent(safeRootObj.transform, false);
            SetAnchors(hudObj, new Vector2(0.0f, 0.90f), new Vector2(1.0f, 1.0f));
            var topScrim = hudObj.AddComponent<Image>();
            topScrim.color = new Color(0.03f, 0.01f, 0.02f, 0.42f);
            topScrim.raycastTarget = false;
            var hud = hudObj.AddComponent<ShiftHudUI>();
            hud.gameManager = gm;
            hud.standbyCountText = CreateText(hudObj.transform, "StandbyLbl", "Standby  8 / 8", 22, new Color(0.98f, 0.95f, 0.90f), new Vector2(0.012f, 0.22f), new Vector2(0.135f, 0.90f));
            hud.standbyCountText.alignment = TextAlignmentOptions.Left;
            CreateGoldRule(hudObj.transform, "StandbyRule", new Vector2(0.012f, 0.12f), new Vector2(0.135f, 0.17f));
            hud.shiftTimerText = CreateText(hudObj.transform, "TimerText", "03:00", 25, Color.white, new Vector2(0.445f, 0.16f), new Vector2(0.555f, 0.86f));
            CreateGoldRule(hudObj.transform, "TimerRule", new Vector2(0.445f, 0.10f), new Vector2(0.555f, 0.15f));
            hud.shiftTimerBar = CreateSlider(hudObj.transform, "TimerBar", new Color(0.96f, 0.82f, 0.26f), new Vector2(0.445f, 0.04f), new Vector2(0.555f, 0.09f));
            var chargesLbl = CreateText(hudObj.transform, "ChargesLbl", "Charges", 20, new Color(0.94f, 0.90f, 0.80f, 0.92f), new Vector2(0.65f, 0.18f), new Vector2(0.715f, 0.90f));
            chargesLbl.alignment = TextAlignmentOptions.Right;
            chargesLbl.gameObject.SetActive(false);
            var chargesBox = CreatePanel(hudObj.transform, "ChargesBox", new Color(1f, 0.96f, 0.84f, 0.96f), "UI/Cabaret_BubbleGold");
            SetAnchors(chargesBox, new Vector2(0.720f, 0.18f), new Vector2(0.930f, 0.86f));
            // Authentic Classic Cabaret square gold ¥ badge on left side of Charges box
            var yenBadge = CreatePanel(chargesBox.transform, "YenBadge", new Color(0.98f, 0.80f, 0.22f, 1f), null);
            SetAnchors(yenBadge, new Vector2(0.03f, 0.16f), new Vector2(0.14f, 0.84f));
            CreateText(yenBadge.transform, "YenSym", "¥", 20, new Color(0.14f, 0.08f, 0.01f), Vector2.zero, Vector2.one).fontStyle = FontStyles.Bold;
            hud.moneyText = CreateText(chargesBox.transform, "MoneyText", "0", 28, Color.white, new Vector2(0.16f, 0.04f), new Vector2(0.96f, 0.96f));
            hud.moneyText.alignment = TextAlignmentOptions.Right;
            hud.feverBar = CreateSlider(hudObj.transform, "FeverBar", new Color(1f, 0.82f, 0.20f), new Vector2(0.730f, -0.48f), new Vector2(0.882f, -0.18f));
            hud.feverLevelText = CreateText(hudObj.transform, "FeverLv", "Lv.0", 20, new Color(0.76f, 0.80f, 0.92f), new Vector2(0.728f, -1.04f), new Vector2(0.780f, -0.56f));
            hud.feverLevelText.fontStyle = FontStyles.Bold | FontStyles.Italic;
            hud.feverButton = CreateButton(hudObj.transform, "FeverBtn", "SHOWTIME", Color.white, new Vector2(0.888f, -1.10f), new Vector2(0.985f, -0.14f), "UI/Cabaret_BubbleGold", 21f);

            // FEVER TIME!! Slash Banner (1.8s celebration — slanted Classic Cabaret cut-in ribbon)
            var slashBanner = CreatePanel(canvasObj.transform, "FeverSlashBanner", new Color(0.54f, 0.06f, 0.34f, 0.96f), "UI/Cabaret_BubbleGold");
            SetAnchors(slashBanner, new Vector2(0.14f, 0.39f), new Vector2(0.86f, 0.61f));
            slashBanner.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0f, 0f, -3.5f);
            var slashTxt = CreateText(slashBanner.transform, "Txt", "CHAMPAGNE TIME!!", 56, Color.white, new Vector2(0.13f, 0.24f), new Vector2(0.87f, 0.78f));
            slashTxt.fontStyle = FontStyles.Bold | FontStyles.Italic;
            slashBanner.SetActive(false);
            hud.feverSlashBanner = slashBanner;

            // Live Rival VS Tug-of-War Bar (Single-row top center; ShiftHudUI handles live boss HUD)
            var vsObj = CreatePanel(canvasObj.transform, "RivalVsBar", Color.white, "UI/Studio_HairlineBox");
            SetAnchors(vsObj, new Vector2(0.295f, 0.91f), new Vector2(0.705f, 0.99f));
            var vsComp = vsObj.AddComponent<RivalVsBarUI>();
            vsComp.gameManager = gm;
            vsComp.barRoot = vsObj;
            vsComp.vsSlider = CreateSlider(vsObj.transform, "VsSlider", new Color(1f, 0.2f, 0.6f), new Vector2(0.02f, 0.12f), new Vector2(0.98f, 0.46f));
            vsComp.vsLabel = CreateText(vsObj.transform, "VsLabel", "YOU ¥0 VS RIVAL ¥0", 18, new Color(1f, 0.86f, 0.1f), new Vector2(0.02f, 0.48f), new Vector2(0.98f, 0.96f));
            vsObj.SetActive(false);

            // Management Hub & End-of-Shift Summary UI
            var fullUI = gmObj.AddComponent<CabaretFullUIManager>();
            fullUI.gameManager = gm;
            fullUI.progression = gm.progression;
            fullUI.adAndIap = ads;
            fullUI.trainingCamera = trainCam;

            var manageModal = CreatePanel(canvasObj.transform, "ManageModal", Color.white, "UI/Studio_HairlineBox");
            SetAnchors(manageModal, new Vector2(0.50f, 0.16f), new Vector2(0.97f, 0.86f));
            fullUI.manageModalRoot = manageModal;
            fullUI.manageTitleText = CreateText(manageModal.transform, "Title", "Management", 32, new Color(1f, 0.86f, 0.18f), new Vector2(0.05f, 0.84f), new Vector2(0.85f, 0.96f));
            CreateGoldRule(manageModal.transform, "ManageRule", new Vector2(0.05f, 0.825f), new Vector2(0.95f, 0.838f));
            fullUI.manageBodyText = CreateText(manageModal.transform, "Body", "", 20, new Color(1f, 0.97f, 0.92f), new Vector2(0.05f, 0.20f), new Vector2(0.95f, 0.80f));
            var closeManage = CreateButton(manageModal.transform, "CloseBtn", "X", Color.white, new Vector2(0.88f, 0.86f), new Vector2(0.96f, 0.96f), "UI/Studio_SelectedRow", 20);
            closeManage.onClick.AddListener(fullUI.CloseManage);
            fullUI.actionPrimaryBtn = CreateButton(manageModal.transform, "PrimaryAction", "Action", Color.white, new Vector2(0.24f, 0.05f), new Vector2(0.76f, 0.17f), "UI/Studio_SelectedRow", 22);
            fullUI.actionPrimaryLabel = fullUI.actionPrimaryBtn.GetComponentInChildren<TMP_Text>();
            manageModal.SetActive(false);

            // Scrollable Visual Hostess Roster Modal (Crisp Studio_HairlineBox + 8px grid)
            var rosterModal = CreatePanel(canvasObj.transform, "HostessRosterModal", Color.white, "UI/Studio_HairlineBox");
            SetAnchors(rosterModal, new Vector2(0.48f, 0.05f), new Vector2(0.985f, 0.95f));
            var rosterUI = rosterModal.AddComponent<HostessRosterPanelUI>();
            rosterUI.panelRoot = rosterModal;
            rosterUI.gameManager = gm;
            rosterUI.fullUI = fullUI;
            fullUI.rosterPanel = rosterUI;
            CreateText(rosterModal.transform, "RosterTitle", "HOSTESS ROSTER & STATS", 28, new Color(1f, 0.86f, 0.18f), new Vector2(0.04f, 0.90f), new Vector2(0.86f, 0.98f));
            CreateGoldRule(rosterModal.transform, "RosterRule", new Vector2(0.04f, 0.892f), new Vector2(0.96f, 0.902f));
            CreateButton(rosterModal.transform, "CloseRosterBtn", "X", Color.white, new Vector2(0.88f, 0.91f), new Vector2(0.97f, 0.975f), "UI/Studio_SelectedRow", 20).onClick.AddListener(rosterUI.CloseRoster);
            var scrollObj = new GameObject("ScrollView", typeof(RectTransform));
            scrollObj.transform.SetParent(rosterModal.transform, false);
            SetAnchors(scrollObj, new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.89f));
            var sr = scrollObj.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.vertical = true; sr.scrollSensitivity = 35f;
            var vp = new GameObject("Viewport", typeof(RectTransform));
            vp.transform.SetParent(scrollObj.transform, false);
            SetAnchors(vp, Vector2.zero, Vector2.one);
            vp.AddComponent<Image>().color = new Color(0, 0, 0, 0.01f);
            vp.AddComponent<Mask>().showMaskGraphic = false;
            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(vp.transform, false);
            SetAnchors(content, new Vector2(0, 1), new Vector2(1, 1));
            content.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            var vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10; vlg.padding = new RectOffset(6, 6, 6, 6);
            vlg.childControlWidth = true; vlg.childForceExpandWidth = true; vlg.childControlHeight = true; vlg.childForceExpandHeight = false;
            var csf = content.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = vp.GetComponent<RectTransform>();
            sr.content = content.GetComponent<RectTransform>();
            rosterUI.contentContainer = content.transform;
            rosterModal.SetActive(false);

            var summaryModal = CreatePanel(canvasObj.transform, "ShiftSummaryModal", new Color(0.11f, 0.03f, 0.09f, 0.96f), "UI/Card_Velvet");
            SetAnchors(summaryModal, new Vector2(0.09f, 0.06f), new Vector2(0.91f, 0.94f));
            fullUI.summaryModalRoot = summaryModal;
            CreateText(summaryModal.transform, "Title", "BUSINESS RESULTS", 28, new Color(1f, 0.90f, 0.45f), new Vector2(0.06f, 0.88f), new Vector2(0.94f, 0.97f));
            CreateGoldRule(summaryModal.transform, "SumRule", new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.87f));
            fullUI.summaryBodyText = CreateText(summaryModal.transform, "Body", "", 22, new Color(1f, 0.97f, 0.92f), new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.84f));
            fullUI.doubleCashAdBtn = CreateButton(summaryModal.transform, "DoubleAdBtn", "2x Profit (Ad / VIP)", Color.white, new Vector2(0.04f, 0.03f), new Vector2(0.36f, 0.115f), "UI/Studio_SelectedRow", 20);
            fullUI.closeSummaryBtn = CreateButton(summaryModal.transform, "CloseSummary", "Next  ▶  Stable Upgrades", Color.white, new Vector2(0.56f, 0.03f), new Vector2(0.96f, 0.115f), "UI/Studio_HairlineBox", 20);
            summaryModal.SetActive(false);

            // Top HUD kept 100% pure (Bar/Club/Date/Rivals live in Management Hub between shifts)

            // Club Office Management Hub (Crisp 1px Studio Hairline Box — zero smeared yellow borders!)
            var officePanel = CreatePanel(canvasObj.transform, "ClubOfficeScreen", Color.white, "UI/Studio_HairlineBox");
            SetAnchors(officePanel, new Vector2(0.02f, 0.04f), new Vector2(0.46f, 0.96f));
            var office = officePanel.AddComponent<ClubOfficeScreen>();
            office.officeRoot = officePanel;
            office.gameManager = gm;
            office.progression = gm.progression;
            office.fullUI = fullUI;
            fullUI.clubOffice = office;

            // Shift-Opening Cutscene ("Lights On -> Floor Sweep -> OPEN FOR BUSINESS!")
            var openBanner = CreatePanel(canvasObj.transform, "OpenShiftBanner", Color.white, "UI/Studio_HairlineBox");
            SetAnchors(openBanner, new Vector2(0.18f, 0.42f), new Vector2(0.82f, 0.58f));
            var obCg = openBanner.AddComponent<CanvasGroup>();
            obCg.alpha = 0f;
            obCg.blocksRaycasts = false;
            var obTxt = CreateText(openBanner.transform, "Txt", "OPEN FOR BUSINESS!", 48, new Color(1f, 0.86f, 0.18f), Vector2.zero, Vector2.one);
            var openCut = gmObj.AddComponent<OpeningShiftCutscene>();
            openCut.cameraController = camCtrl;
            openCut.bannerGroup = obCg;
            openCut.bannerText = obTxt;
            // First-Time Interactive Gameplay Tutorial Modal (Classic Cabaret Style — crisp Studio frame & 24px readable text)
            var tutModal = CreatePanel(canvasObj.transform, "GameplayTutorialModal", Color.white, "UI/Studio_HairlineBox");
            SetAnchors(tutModal, new Vector2(0.16f, 0.12f), new Vector2(0.84f, 0.88f));
            var tutUI = tutModal.AddComponent<GameplayTutorialUI>();
            tutUI.panelRoot = tutModal;
            tutUI.titleText = CreateText(tutModal.transform, "TutTitle", "Cabaret Club: Management Hub", 32, new Color(1f, 0.86f, 0.18f), new Vector2(0.05f, 0.84f), new Vector2(0.86f, 0.96f));
            CreateGoldRule(tutModal.transform, "TutRule", new Vector2(0.05f, 0.825f), new Vector2(0.95f, 0.838f));
            tutUI.closeBtn  = CreateButton(tutModal.transform, "CloseTut", "X", Color.white, new Vector2(0.90f, 0.86f), new Vector2(0.96f, 0.95f), "UI/Studio_SelectedRow", 22);
            tutUI.bodyText  = CreateText(tutModal.transform, "TutBody", "", 24, new Color(1f, 0.97f, 0.92f), new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.80f));
            tutUI.bodyText.alignment = TextAlignmentOptions.TopLeft;
            tutUI.prevBtn   = CreateButton(tutModal.transform, "PrevTut", "< PREV", Color.white, new Vector2(0.06f, 0.05f), new Vector2(0.28f, 0.17f), "UI/Studio_HairlineBox", 22);
            tutUI.pageText  = CreateText(tutModal.transform, "TutPage", "1 / 4", 22, new Color(1f, 0.86f, 0.20f), new Vector2(0.38f, 0.06f), new Vector2(0.62f, 0.16f));
            tutUI.nextBtn   = CreateButton(tutModal.transform, "NextTut", "NEXT >", Color.white, new Vector2(0.72f, 0.05f), new Vector2(0.94f, 0.17f), "UI/Studio_SelectedRow", 22);
            tutModal.SetActive(false);
            office.tutorialUI = tutUI;

            // Target Area Selector + Tutorial Help Button inside Management Hub
            office.areaCycleBtn = CreateButton(officePanel.transform, "TargetAreaBtn", "Area: Sotenbori East", Color.white, new Vector2(0.04f, 0.695f), new Vector2(0.71f, 0.752f), "UI/Studio_HairlineBox", 19);
            office.areaLabelText = office.areaCycleBtn.GetComponentInChildren<TMP_Text>();
            CreateButton(officePanel.transform, "TutHelpBtn", "? Guide", Color.white, new Vector2(0.73f, 0.695f), new Vector2(0.96f, 0.752f), "UI/Studio_SelectedRow", 19).onClick.AddListener(tutUI.OpenTutorial);

            // Bottom-Center 3-Line Rolling Event Log (compact height hugging crisp 20px text; hides on booth zoom)
            var logPanel = CreatePanel(canvasObj.transform, "ClubEventLog", Color.white, "UI/Studio_HairlineBox");
            SetAnchors(logPanel, new Vector2(0.380f, 0.02f), new Vector2(0.655f, 0.116f));
            var logUI = logPanel.AddComponent<ClubEventLogUI>();
            logUI.gameManager = gm;
            logUI.logText = CreateText(logPanel.transform, "LogTxt", "Club is open for business!", 20, new Color(1f, 0.97f, 0.92f), new Vector2(0.025f, 0.04f), new Vector2(0.975f, 0.96f));
            logUI.logText.alignment = TextAlignmentOptions.TopLeft;

            office.openingCutscene = openCut;

            CreateText(officePanel.transform, "ClubTitle", "KING OF CABARET\n<size=20><color=#FFD700>MANAGEMENT HUB</color></size>", 38, new Color(1f, 0.95f, 0.80f), new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.97f));
            CreateGoldRule(officePanel.transform, "HubTitleRule", new Vector2(0.08f, 0.825f), new Vector2(0.92f, 0.835f));
            office.officeStatsText = CreateText(officePanel.transform, "Stats", "Club Cash: ¥0  ·  Fans: 100  ·  Shifts: 0", 22, new Color(1f, 0.86f, 0.20f), new Vector2(0.04f, 0.76f), new Vector2(0.96f, 0.82f));

            // 2x2 Hero Card Grid (Crisp Studio_HairlineBox & Studio_SelectedRow + 24px/17px typography)
            var prepBtn = CreateButton(officePanel.transform, "OfficeLineupBtn", "PREPARE TO OPEN\n<size=17><color=#E8D8C8>Lineup & Fatigue</color></size>", Color.white, new Vector2(0.04f, 0.45f), new Vector2(0.485f, 0.68f), "UI/Studio_HairlineBox", 23);
            prepBtn.onClick.AddListener(fullUI.OpenLineup);
            AddButtonIcon(prepBtn, "Icon_Heart");

            office.openClubBtn = CreateButton(officePanel.transform, "OpenClubBtn", "OPEN FOR BUSINESS\n<size=17><color=#FFE8A0>Start 3-Min Shift</color></size>", Color.white, new Vector2(0.515f, 0.45f), new Vector2(0.96f, 0.68f), "UI/Studio_SelectedRow", 23);
            AddButtonIcon(office.openClubBtn, "Icon_Champagne");

            office.leaguesBtn = CreateButton(officePanel.transform, "OfficeLeaguesBtn", "RIVAL BATTLES\n<size=17><color=#E8D8C8>10 Cabaret Leagues</color></size>", Color.white, new Vector2(0.04f, 0.19f), new Vector2(0.485f, 0.42f), "UI/Studio_HairlineBox", 23);
            office.leaguesBtn.onClick.AddListener(fullUI.OpenLeagues);
            AddButtonIcon(office.leaguesBtn, "Icon_Crown");

            // Bottom Navigation Bar (Clean 20px bold tabs)
            CreateButton(officePanel.transform, "OfficeRecruitBtn", "Recruit", Color.white, new Vector2(0.04f, 0.03f), new Vector2(0.21f, 0.15f), "UI/Studio_HairlineBox", 20).onClick.AddListener(fullUI.OpenRecruit);
            office.barBtn = CreateButton(officePanel.transform, "OfficeBarBtn", "Bar", Color.white, new Vector2(0.225f, 0.03f), new Vector2(0.395f, 0.15f), "UI/Studio_HairlineBox", 20);
            office.barBtn.onClick.AddListener(fullUI.OpenInventory);
            office.upgradesBtn = CreateButton(officePanel.transform, "OfficeUpBtn", "Club", Color.white, new Vector2(0.41f, 0.03f), new Vector2(0.58f, 0.15f), "UI/Studio_HairlineBox", 20);
            office.upgradesBtn.onClick.AddListener(fullUI.OpenClubUpgrades);
            office.dateBtn = CreateButton(officePanel.transform, "OfficeDateBtn", "Date!", Color.white, new Vector2(0.595f, 0.03f), new Vector2(0.765f, 0.15f), "UI/Studio_HairlineBox", 20);
            office.dateBtn.onClick.AddListener(() => { officePanel.SetActive(false); fullUI.OpenTrainingDate(); });
            CreateButton(officePanel.transform, "OfficeVipBtn", "VIP", Color.white, new Vector2(0.78f, 0.03f), new Vector2(0.96f, 0.15f), "UI/Studio_SelectedRow", 20).onClick.AddListener(() => { officePanel.SetActive(false); fullUI.OpenVipStore(); });
            fullUI.closeSummaryBtn.onClick.AddListener(office.ShowOffice);
            officePanel.SetActive(false);

            // Live 3D Cinematic Intro & Title Screen
            var titlePanel = new GameObject("TitleScreen", typeof(RectTransform));
            titlePanel.transform.SetParent(canvasObj.transform, false);
            SetAnchors(titlePanel, Vector2.zero, Vector2.one);
            var titleUI = titlePanel.AddComponent<TitleScreenUI>();
            titleUI.titleRoot = titlePanel;
            titleUI.clubOffice = office;
            titleUI.progression = gm.progression;

            var director = titlePanel.AddComponent<CinematicIntroDirector>();
            director.cameraController = camCtrl;
            titleUI.introDirector = director;

            var fadeObj = new GameObject("IntroFadeOverlay", typeof(RectTransform));
            fadeObj.transform.SetParent(titlePanel.transform, false);
            SetAnchors(fadeObj, Vector2.zero, Vector2.one);
            var fadeImg = fadeObj.AddComponent<Image>();
            fadeImg.color = Color.black;
            fadeImg.raycastTarget = false;
            director.fadeOverlay = fadeObj.AddComponent<CanvasGroup>();
            director.fadeOverlay.alpha = 0f;

            var charCard = CreatePanel(titlePanel.transform, "CharacterFocusCard", Color.white, "UI/Studio_HairlineBox");
            SetAnchors(charCard, new Vector2(0.06f, 0.14f), new Vector2(0.42f, 0.62f));
            director.characterGroup = charCard.AddComponent<CanvasGroup>();
            director.characterGroup.alpha = 0f;
            var charPortObj = new GameObject("Portrait", typeof(RectTransform));
            charPortObj.transform.SetParent(charCard.transform, false);
            SetAnchors(charPortObj, new Vector2(0.15f, 0.28f), new Vector2(0.85f, 0.92f));
            director.characterPortrait = charPortObj.AddComponent<Image>();
            director.characterPortrait.preserveAspect = true;
            director.characterNameText = CreateText(charCard.transform, "CharName", "SAKURA", 28, new Color(1f, 0.84f, 0f), new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.28f));
            director.characterRoleText = CreateText(charCard.transform, "CharRole", "Platinum Ace", 16, new Color(1f, 0.95f, 0.85f), new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.15f));

            var logoBanner = CreatePanel(titlePanel.transform, "LogoBanner", Color.white, "UI/Studio_HairlineBox");
            SetAnchors(logoBanner, new Vector2(0.24f, 0.66f), new Vector2(0.76f, 0.90f));
            director.logoGroup = logoBanner.AddComponent<CanvasGroup>();
            director.logoTransform = logoBanner.GetComponent<RectTransform>();
            CreateGoldRule(logoBanner.transform, "GoldRuleTop", new Vector2(0.14f, 0.88f), new Vector2(0.86f, 0.90f));
            CreateGoldRule(logoBanner.transform, "GoldRuleBottom", new Vector2(0.18f, 0.33f), new Vector2(0.82f, 0.35f));
            CreateText(logoBanner.transform, "GameLogo", "KING OF CABARET", 54, new Color(1f, 0.86f, 0.15f), new Vector2(0.04f, 0.35f), new Vector2(0.96f, 0.88f));
            CreateText(logoBanner.transform, "SubLogo", "CABARET CLUB MANAGEMENT", 22, new Color(1f, 0.95f, 0.85f), new Vector2(0.1f, 0.06f), new Vector2(0.9f, 0.33f));

            var menuGroupObj = new GameObject("TitleMenuGroup", typeof(RectTransform));
            menuGroupObj.transform.SetParent(titlePanel.transform, false);
            SetAnchors(menuGroupObj, Vector2.zero, Vector2.one);
            director.menuGroup = menuGroupObj.AddComponent<CanvasGroup>();
            titleUI.continueBtn = CreateButton(menuGroupObj.transform, "ContinueBtn", "Continue", Color.white, new Vector2(0.36f, 0.26f), new Vector2(0.64f, 0.35f), "UI/Studio_HairlineBox");
            titleUI.newGameBtn  = CreateButton(menuGroupObj.transform, "NewGameBtn",  "Start Game", Color.white, new Vector2(0.36f, 0.15f), new Vector2(0.64f, 0.24f), "UI/Studio_HairlineBox");

            var studioObj = new GameObject("StudioMark", typeof(RectTransform));
            studioObj.transform.SetParent(titlePanel.transform, false);
            SetAnchors(studioObj, new Vector2(0.76f, 0.02f), new Vector2(0.98f, 0.08f));
            director.studioGroup = studioObj.AddComponent<CanvasGroup>();
            CreateText(studioObj.transform, "Txt", "ThinkForwardGifts", 16, new Color(0.96f, 0.92f, 0.82f, 0.82f), Vector2.zero, Vector2.one);
            director.skipHintText = CreateText(titlePanel.transform, "SkipHint", "Tap anywhere to skip intro...", 16, new Color(1f, 1f, 1f, 0.65f), new Vector2(0.02f, 0.02f), new Vector2(0.28f, 0.07f));

            // Credits & Attribution Modal (Crisp 1px Studio_HairlineBox — Required for VRoid Hub Commercial Compliance)
            var creditsPanel = CreatePanel(canvasObj.transform, "CreditsModal", Color.white, "UI/Studio_HairlineBox");
            SetAnchors(creditsPanel, new Vector2(0.20f, 0.18f), new Vector2(0.80f, 0.82f));
            CreateText(creditsPanel.transform, "Title", "CREDITS & ATTRIBUTIONS", 30, new Color(1f, 0.86f, 0.18f), new Vector2(0.05f, 0.84f), new Vector2(0.95f, 0.96f));
            CreateGoldRule(creditsPanel.transform, "CreditsRule", new Vector2(0.10f, 0.82f), new Vector2(0.90f, 0.835f));
            CreateText(creditsPanel.transform, "Body",
                "King of Cabaret — ThinkForwardGifts\n\n" +
                "3D Anime Characters: VRoid Studio / VRoid Hub Commercial-Use VRM Models (Unity glTFast)\n" +
                "Environment & Shading: Custom Unity URP Anime Cel Shaders (CabaretAnimeToon & CabaretAnimeEnv)\n" +
                "UI & Audio: Original Procedural Audio Suite & Classic Thin-Box Cabaret HUD",
                19, new Color(0.98f, 0.96f, 0.92f), new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.80f));
            CreateButton(creditsPanel.transform, "CloseCredits", "Close", Color.white, new Vector2(0.36f, 0.05f), new Vector2(0.64f, 0.16f), "UI/Studio_SelectedRow", 20).onClick.AddListener(() => creditsPanel.SetActive(false));
            creditsPanel.SetActive(false);
            titleUI.creditsModalRoot = creditsPanel;

            // Hide legacy LogoBanner / TitleMenuGroup — TitleScreenUI builds the sleek 1px Cabaret2DTitleOverlay stack over the live 3D club backdrop (ZERO chunky 3D carpet plaques!)
            logoBanner.SetActive(false);
            menuGroupObj.SetActive(false);
            titleUI.titleWorldRoot = null;

            var introPanel = CreatePanel(canvasObj.transform, "IntroScreen", Color.white, "UI/Studio_HairlineBox");
            SetAnchors(introPanel, new Vector2(0.12f, 0.06f), new Vector2(0.88f, 0.36f));
            titleUI.introRoot = introPanel;
            titleUI.introBodyText = CreateText(introPanel.transform, "IntroText", "", 22, new Color(0.99f, 0.97f, 0.92f), new Vector2(0.04f, 0.28f), new Vector2(0.96f, 0.92f));
            titleUI.nextIntroBtn = CreateButton(introPanel.transform, "NextIntro", "NEXT >", Color.white, new Vector2(0.70f, 0.06f), new Vector2(0.95f, 0.25f), "UI/Studio_SelectedRow");
            titleUI.skipIntroBtn = CreateButton(introPanel.transform, "SkipIntro", "SKIP", Color.white, new Vector2(0.05f, 0.06f), new Vector2(0.25f, 0.25f), "UI/Studio_HairlineBox");
            introPanel.SetActive(false);

            // Hand-Signal Vertical Stack (Speech-bubble prompt separated clearly above 4 slim choice rows!)
            var signalPopupObj = new GameObject("HandSignalPopup", typeof(RectTransform));
            signalPopupObj.transform.SetParent(canvasObj.transform, false);
            SetAnchors(signalPopupObj, new Vector2(0.03f, 0.605f), new Vector2(0.285f, 0.935f));
            var sigVlg = signalPopupObj.AddComponent<VerticalLayoutGroup>();
            sigVlg.spacing = 4;
            sigVlg.padding = new RectOffset(0, 0, 0, 0);
            sigVlg.childControlWidth = true; sigVlg.childForceExpandWidth = true;
            sigVlg.childControlHeight = true; sigVlg.childForceExpandHeight = true;
            var signalPopup = signalPopupObj.AddComponent<HandSignalPopupUI>();
            signalPopup.panelRoot = signalPopupObj;
            var sigHdr = CreatePanel(signalPopupObj.transform, "HeaderBox", Color.white, "UI/Cabaret_Bubble");
            signalPopup.headerText = CreateText(sigHdr.transform, "Header", "She's giving a signal.", 26, new Color(1f, 0.94f, 0.74f), new Vector2(0.055f, 0.04f), new Vector2(0.96f, 0.96f));
            signalPopup.headerText.alignment = TextAlignmentOptions.Left;
            CabaretUITheme.StylePromptHeaderBox(signalPopupObj.transform, signalPopup.headerText, addGapSpacer: true);
            signalPopup.guestGlassBtn = CreateStudioMenuRow(signalPopupObj.transform, "GuestGlass", "Guest glass",   "UI/Studio_HairlineBox", "Icon_Cocktail");
            signalPopup.ladysGlassBtn = CreateStudioMenuRow(signalPopupObj.transform, "LadysGlass", "Ladies' glass", "UI/Studio_HairlineBox", "Icon_Cocktail");
            signalPopup.iceBtn        = CreateStudioMenuRow(signalPopupObj.transform, "Ice",        "Refill ice",    "UI/Studio_HairlineBox", "Icon_Ice");
            signalPopup.ashtrayBtn    = CreateStudioMenuRow(signalPopupObj.transform, "Ashtray",    "Change ashtray","UI/Studio_HairlineBox", "Icon_Cigar");
            signalPopup.menuBtn       = CreateStudioMenuRow(signalPopupObj.transform, "Menu",       "Menu",          "UI/Studio_HairlineBox", "Icon_Menu");
            signalPopup.towelBtn      = CreateStudioMenuRow(signalPopupObj.transform, "Towel",      "Guest towel",   "UI/Studio_HairlineBox", "Icon_Towel");
            signalPopup.serveDrinkBtn  = CreateStudioMenuRow(signalPopupObj.transform, "ServeDrink",  "Serve Drink",        "UI/Btn_Gold",           "Icon_Champagne");
            signalPopup.scoldRowdyBtn  = CreateStudioMenuRow(signalPopupObj.transform, "ScoldGirl",   "Scold girl",         "UI/Studio_HairlineBox", null);
            signalPopup.apologyGiftBtn = CreateStudioMenuRow(signalPopupObj.transform, "ApologyGift", "Give apology gift",  "UI/Studio_HairlineBox", null);
            signalPopup.protectGirlBtn = CreateStudioMenuRow(signalPopupObj.transform, "ProtectGirl", "Protect girl",       "UI/Studio_HairlineBox", null);
            signalPopup.securityBtn    = CreateStudioMenuRow(signalPopupObj.transform, "SendHome",    "Send guest home",    "UI/Studio_HairlineBox", null);
            signalPopup.progression = gm.progression;
            signalPopupObj.SetActive(false);

            // Classic Cabaret "Time for the check." 4-Choice Checkout Menu (Exact Top-Left stack + Bottom-Center Thought Card!)
            var checkoutObj = new GameObject("CheckoutPopup", typeof(RectTransform));
            checkoutObj.transform.SetParent(canvasObj.transform, false);
            SetAnchors(checkoutObj, Vector2.zero, Vector2.one);
            var checkoutPopup = checkoutObj.AddComponent<CheckoutPopupUI>();
            checkoutPopup.panelRoot = checkoutObj;
            checkoutPopup.gameManager = gm;

            var chkStack = new GameObject("CheckoutStack", typeof(RectTransform));
            chkStack.transform.SetParent(checkoutObj.transform, false);
            SetAnchors(chkStack, new Vector2(0.03f, 0.605f), new Vector2(0.285f, 0.935f));
            var chkVlg = chkStack.AddComponent<VerticalLayoutGroup>();
            chkVlg.spacing = 4; chkVlg.padding = new RectOffset(0, 0, 0, 0);
            chkVlg.childControlWidth = true; chkVlg.childForceExpandWidth = true;
            chkVlg.childControlHeight = true; chkVlg.childForceExpandHeight = true;
            var chkHdr = CreatePanel(chkStack.transform, "HeaderBox", Color.white, "UI/Cabaret_Bubble");
            checkoutPopup.headerText   = CreateText(chkHdr.transform, "Header", "Time for the check.", 26, new Color(1f, 0.94f, 0.74f), new Vector2(0.055f, 0.04f), new Vector2(0.96f, 0.96f));
            checkoutPopup.headerText.alignment = TextAlignmentOptions.Left;
            CabaretUITheme.StylePromptHeaderBox(chkStack.transform, checkoutPopup.headerText, addGapSpacer: true);
            checkoutPopup.extendBtn    = CreateStudioMenuRow(chkStack.transform, "ExtendBtn",    "Extend session?", "UI/Studio_HairlineBox", null);
            checkoutPopup.giftBtn      = CreateStudioMenuRow(chkStack.transform, "GiftBtn",      "Give gift.",      "UI/Studio_HairlineBox", null);
            checkoutPopup.thankYouBtn  = CreateStudioMenuRow(chkStack.transform, "ThankYouBtn",  "Thank you.",      "UI/Studio_HairlineBox", null);
            checkoutPopup.apologizeBtn = CreateStudioMenuRow(chkStack.transform, "ApologizeBtn", "Our apologies.",  "UI/Studio_HairlineBox", null);

            // Authentic Classic Cabaret Warm Olive-Gold Translucent Guest Preference Box + Compact Centered 1px Outcome Toast Banner above it!
            var toastBanner = CreatePanel(checkoutObj.transform, "ToastBanner", Color.white, "UI/Studio_HairlineBox");
            SetAnchors(toastBanner, new Vector2(0.31f, 0.285f), new Vector2(0.69f, 0.368f));
            checkoutPopup.toastText = CreateText(toastBanner.transform, "ToastText", "", 27, new Color(1f, 0.96f, 0.86f), new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f));
            checkoutPopup.toastText.alignment = TextAlignmentOptions.Center;
            toastBanner.SetActive(false);

            var thoughtCard = CreatePanel(checkoutObj.transform, "GuestThoughtCard", Color.white, "UI/Cabaret_BubbleGold");
            SetAnchors(thoughtCard, new Vector2(0.380f, 0.02f), new Vector2(0.655f, 0.220f));
            var gPortFrame = CreatePanel(thoughtCard.transform, "GuestPortraitFrame", Color.white, "UI/Studio_HairlineBox");
            SetAnchors(gPortFrame, new Vector2(0.03f, 0.10f), new Vector2(0.24f, 0.90f));
            var gPortObj = new GameObject("GuestPortraitImg", typeof(RectTransform));
            gPortObj.transform.SetParent(gPortFrame.transform, false);
            SetAnchors(gPortObj, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f));
            checkoutPopup.guestPortraitImage = gPortObj.AddComponent<Image>();
            checkoutPopup.guestPortraitImage.preserveAspect = true;
            checkoutPopup.guestInfoText = CreateText(thoughtCard.transform, "GuestInfo", "", 21, new Color(1f, 0.97f, 0.92f), new Vector2(0.255f, 0.05f), new Vector2(0.975f, 0.95f));
            checkoutPopup.guestInfoText.alignment = TextAlignmentOptions.TopLeft;
            checkoutObj.SetActive(false);

            // Pan Left / Right 3D Camera Buttons (Positioned clear of the Left Hostess Column)
            var panLeftBtn = CreateButton(canvasObj.transform, "PanLeftBtn", "<", Color.white, new Vector2(0.19f, 0.45f), new Vector2(0.225f, 0.55f), "UI/Studio_HairlineBox");
            panLeftBtn.onClick.AddListener(camCtrl.PanLeft);
            var panRightBtn = CreateButton(canvasObj.transform, "PanRightBtn", ">", Color.white, new Vector2(0.955f, 0.45f), new Vector2(0.99f, 0.55f), "UI/Studio_HairlineBox");
            panRightBtn.onClick.AddListener(camCtrl.PanRight);

            // Ultra-Slim Classic Cabaret Left Standby Portrait Column (Clean portraits + thin HP bar)
            var benchObj = CreatePanel(safeRootObj.transform, "HostessBench", Color.white, "UI/Cabaret_Frame");
            SetAnchors(benchObj, new Vector2(0.015f, 0.04f), new Vector2(0.095f, 0.89f));
            var bench = benchObj.AddComponent<HostessBenchUI>();
            bench.gameManager = gm;
            bench.benchSlots = new List<HostessBenchSlot>();

            // Authentic Classic Cabaret Olive-Gold Guest Thought Card (Floor hover/select AND Help/Trouble zoom!)
            var guestPrevBox = CreatePanel(safeRootObj.transform, "FloorGuestPreview", Color.white, "UI/Cabaret_BubbleGold");
            SetAnchors(guestPrevBox, new Vector2(0.380f, 0.125f), new Vector2(0.655f, 0.255f));
            bench.waitingGuestPreviewRoot = guestPrevBox;
            bench.waitingGuestPreviewText = CreateText(guestPrevBox.transform, "GuestPrevTxt", "", 21, new Color(0.99f, 0.96f, 0.88f), new Vector2(0.255f, 0.05f), new Vector2(0.975f, 0.95f));
            bench.waitingGuestPreviewText.alignment = TextAlignmentOptions.TopLeft;
            guestPrevBox.SetActive(false);
            var benchGrid = benchObj.AddComponent<VerticalLayoutGroup>();
            benchGrid.spacing = 6;
            benchGrid.padding = new RectOffset(8, 8, 8, 8);
            benchGrid.childControlWidth = true;
            benchGrid.childForceExpandWidth = true;
            benchGrid.childForceExpandHeight = true;

            string[] portraitIds = { "h1", "h2", "h3", "h4", "h5", "h6", "h7", "h8" };
            for (int i = 0; i < 8; i++)
            {
                var cardObj = CreatePanel(benchObj.transform, $"BenchCard_{i + 1}", Color.white, "UI/Cabaret_Slot");
                var btn = cardObj.AddComponent<Button>();
                var portObj = new GameObject("Portrait", typeof(RectTransform));
                portObj.transform.SetParent(cardObj.transform, false);
                SetAnchors(portObj, new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.94f));
                var portImg = portObj.AddComponent<Image>();
                portImg.preserveAspect = true;
                portImg.raycastTarget = false;
                var sprite = Resources.Load<Sprite>($"Portraits/{portraitIds[i]}");
                if (sprite != null) portImg.sprite = sprite;

                var stamBar = CreateSlider(cardObj.transform, "Stamina", new Color(0.94f, 0.24f, 0.30f), new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.13f));
                var hl = CreatePanel(cardObj.transform, "SelectedHighlight", new Color(1f, 0.86f, 0.20f, 0.38f), "UI/Cabaret_BubbleGold");
                SetAnchors(hl, Vector2.zero, Vector2.one);
                if (hl.TryGetComponent<Image>(out var hlImg)) hlImg.raycastTarget = false;
                hl.SetActive(false);

                // Dimmed Standby Busy/Resting Overlay ("No. X" when seated, "Rest" when exhausted)
                var busyOv = new GameObject("BusyOverlay", typeof(RectTransform));
                busyOv.transform.SetParent(cardObj.transform, false);
                SetAnchors(busyOv, Vector2.zero, Vector2.one);
                var busyImg = busyOv.AddComponent<Image>();
                busyImg.color = new Color(0.04f, 0.02f, 0.05f, 0.68f);
                busyImg.raycastTarget = false;
                var busyTxt = CreateText(busyOv.transform, "BusyTxt", "No.1", 16, new Color(1f, 0.88f, 0.35f), Vector2.zero, Vector2.one);
                busyTxt.raycastTarget = false;
                busyOv.SetActive(false);

                // Live Match Preview Badge on Standby Slot (appears when player taps a Waiting table first!)
                var matchBadgeObj = new GameObject("MatchBadge", typeof(RectTransform));
                matchBadgeObj.transform.SetParent(cardObj.transform, false);
                SetAnchors(matchBadgeObj, new Vector2(0.56f, 0.54f), new Vector2(0.98f, 0.96f));
                var matchBadgeImg = matchBadgeObj.AddComponent<Image>();
                matchBadgeImg.preserveAspect = true;
                matchBadgeImg.raycastTarget = false;
                matchBadgeObj.SetActive(false);

                var slotDrag = cardObj.AddComponent<BenchSlotDragHandler>();
                slotDrag.benchUI = bench;
                slotDrag.slotIndex = i;

                bench.benchSlots.Add(new HostessBenchSlot { selectButton = btn, staminaBar = stamBar, selectedHighlight = hl, busyOverlay = busyOv, busyBadgeText = busyTxt, matchPreviewBadge = matchBadgeImg });
            }
            dragCtrl.benchUI = bench;
            dragCtrl.standbyDropZone = benchObj.GetComponent<RectTransform>();

            // Selected Hostess 5-Stat Detail Card (Exact Classic Cabaret bottom-left geometry next to Standby & Guest Thought Card!)
            var detailPanel = CreatePanel(canvasObj.transform, "SelectedHostessDetail", Color.white, "UI/Studio_HairlineBox");
            SetAnchors(detailPanel, new Vector2(0.110f, 0.02f), new Vector2(0.370f, 0.270f));
            bench.selectedDetailRoot = detailPanel;
            var dPortFrame = CreatePanel(detailPanel.transform, "PortraitFrame", Color.white, "UI/Studio_HairlineBox");
            SetAnchors(dPortFrame, new Vector2(0.025f, 0.22f), new Vector2(0.28f, 0.95f));
            var dPortObj = new GameObject("PortraitImg", typeof(RectTransform));
            dPortObj.transform.SetParent(dPortFrame.transform, false);
            SetAnchors(dPortObj, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
            bench.detailPortrait = dPortObj.AddComponent<Image>();
            bench.detailPortrait.preserveAspect = true;
            var dRankBg = CreatePanel(dPortFrame.transform, "RankBg", new Color(0.12f, 0.06f, 0.16f, 0.95f), "UI/Studio_HairlineBox");
            SetAnchors(dRankBg, new Vector2(0.02f, 0.72f), new Vector2(0.34f, 0.98f));
            bench.detailRankText = CreateText(dRankBg.transform, "RankTxt", "P", 24, new Color(0.88f, 0.96f, 1f), Vector2.zero, Vector2.one);

            bench.detailNameText = CreateText(detailPanel.transform, "DetailName", "Hostess", 27, Color.white, new Vector2(0.305f, 0.78f), new Vector2(0.97f, 0.97f));
            bench.detailNameText.alignment = TextAlignmentOptions.Left;
            CreateGoldRule(detailPanel.transform, "NameRule", new Vector2(0.305f, 0.755f), new Vector2(0.97f, 0.775f));
            CreateText(detailPanel.transform, "LblHP",    "HP",    21, new Color(1.00f, 0.62f, 0.22f), new Vector2(0.305f, 0.63f), new Vector2(0.47f, 0.75f)).alignment = TextAlignmentOptions.Left;
            bench.detailHpBar    = CreateSlider(detailPanel.transform, "BarHP",    new Color(1.00f, 0.52f, 0.14f), new Vector2(0.48f, 0.66f), new Vector2(0.97f, 0.72f));
            CreateText(detailPanel.transform, "LblTalk",  "BANTER",  21, new Color(0.22f, 0.78f, 1.00f), new Vector2(0.305f, 0.52f), new Vector2(0.47f, 0.64f)).alignment = TextAlignmentOptions.Left;
            bench.detailTalkBar  = CreateSlider(detailPanel.transform, "BarTalk",  new Color(0.22f, 0.78f, 1.00f), new Vector2(0.48f, 0.55f), new Vector2(0.97f, 0.61f));
            CreateText(detailPanel.transform, "LblParty", "ENERGY", 21, new Color(1.00f, 0.86f, 0.22f), new Vector2(0.305f, 0.41f), new Vector2(0.47f, 0.53f)).alignment = TextAlignmentOptions.Left;
            bench.detailPartyBar = CreateSlider(detailPanel.transform, "BarParty", new Color(1.00f, 0.86f, 0.22f), new Vector2(0.48f, 0.44f), new Vector2(0.97f, 0.50f));
            CreateText(detailPanel.transform, "LblLove",  "ROMANCE",  21, new Color(1.00f, 0.24f, 0.62f), new Vector2(0.305f, 0.30f), new Vector2(0.47f, 0.42f)).alignment = TextAlignmentOptions.Left;
            bench.detailLoveBar  = CreateSlider(detailPanel.transform, "BarLove",  new Color(1.00f, 0.24f, 0.62f), new Vector2(0.48f, 0.33f), new Vector2(0.97f, 0.39f));
            CreateText(detailPanel.transform, "LblSkill", "SERVICE", 21, new Color(0.24f, 0.90f, 0.42f), new Vector2(0.305f, 0.19f), new Vector2(0.47f, 0.31f)).alignment = TextAlignmentOptions.Left;
            bench.detailSkillBar = CreateSlider(detailPanel.transform, "BarSkill", new Color(0.24f, 0.90f, 0.42f), new Vector2(0.48f, 0.22f), new Vector2(0.97f, 0.28f));
            bench.detailLooksText = CreateText(detailPanel.transform, "DetailLooks", "Bold: 80  |  Elegant: 80  |  Sweet: 80  |  Playful: 80", 20, new Color(1f, 0.95f, 0.85f), new Vector2(0.025f, 0.02f), new Vector2(0.975f, 0.19f));
            detailPanel.SetActive(false);

            // Only include PanLeft/PanRight arrows when VIP 12-table second wing is unlocked (no floating arrows in 6-table mode!)
            panLeftBtn.gameObject.SetActive(false);
            panRightBtn.gameObject.SetActive(false);
            var hudArr = new[] { hudObj, benchObj, logPanel };
            titleUI.gameplayHudObjects = hudArr;
            office.gameplayHudObjects = hudArr;
            foreach (var g in hudArr) g.SetActive(false);

            // 5. Build 12 Sculpted 3D Velvet Booths (Left Wing 1-6, Right Wing 7-12) with Curved Corner + Straight Center Variety
            var npcCtrl = CabaretAnimatorSetup.BuildOrLoadController();
            var hostessCtrl = CabaretAnimatorSetup.BuildOrLoadHostessController();
            var bartenderCtrl = CabaretAnimatorSetup.BuildOrLoadBartenderController();
            var mpfbCustomerVariants = new List<GameObject>();
            foreach (var cp in CabaretAnimatorSetup.CustomerFbxPaths)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(cp)
                      ?? AssetDatabase.LoadAllAssetsAtPath(cp).OfType<GameObject>().FirstOrDefault();
                if (go != null) mpfbCustomerVariants.Add(go);
                else Debug.LogError($"[Cabaret3DSceneBuilder] Failed to load Customer model prefab at: {cp}");
            }
            var mpfbHostessVariants = new List<GameObject>();
            foreach (var hp in CabaretAnimatorSetup.HostessFbxPaths)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(hp)
                      ?? AssetDatabase.LoadAllAssetsAtPath(hp).OfType<GameObject>().FirstOrDefault();
                if (go != null) mpfbHostessVariants.Add(go);
                else Debug.LogError($"[Cabaret3DSceneBuilder] Failed to load Hostess model prefab at: {hp}");
            }
            var mpfbHostessPrefab = mpfbHostessVariants.Count > 0 ? mpfbHostessVariants[0] : AssetDatabase.LoadAssetAtPath<GameObject>(CabaretAnimatorSetup.HostessFbxPath);
            var mpfbBartenderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CabaretAnimatorSetup.BartenderFbxPath);
            var sofaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Furniture/Booth_Sofa.glb");
            var cornerSofaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Furniture/Booth_Sofa_Corner.glb");
            var tablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Furniture/Booth_Table.glb");
            var vipTablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Furniture/Booth_Table_VIP.glb");
            var midTablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Furniture/Booth_Table_Mid.glb");
            var champagnePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Furniture/Champagne_Set.glb");

            // Spawn 1 Center Stage Ace inside TitleDecorRoot (hidden automatically when gameplay shifts begin!)
            var titleDecorRoot = new GameObject("TitleDecorRoot");
            titleDecorRoot.transform.SetParent(room.transform, false);
            foreach (var moveName in new[] { "TitleStage", "StageGoldRim", "RedCarpetAisle", "CarpetGoldTrimL", "CarpetGoldTrimR", "AislePartitionBase", "AisleGoldRail", "RailPost", "StageFootlight_0", "StageFootlight_1", "StageFootlight_2", "StageFootlight_3", "StageFootlight_4", "TitleSign3D", "StageOverheadSpot", "StagePinkSpot", "ShowcaseLight" })
            {
                for (int ci = room.transform.childCount - 1; ci >= 0; ci--)
                {
                    var ch = room.transform.GetChild(ci);
                    if (ch.name == moveName) ch.SetParent(titleDecorRoot.transform, true);
                }
            }
            office.titleDecorRoot = titleDecorRoot;

            var shPrefab = mpfbHostessPrefab != null ? mpfbHostessPrefab : AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Hostesses/Hostess_h1.glb");
            if (shPrefab != null)
            {
                var shInst = (GameObject)PrefabUtility.InstantiatePrefab(shPrefab, titleDecorRoot.transform);
                shInst.name = "ShowcaseHostess_1";
                ApplyAnimeToonShader(shInst);
                shInst.transform.localPosition = new Vector3(0f, 0.28f, 2.8f);
                shInst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var shVrm = shInst.AddComponent<CabaretVrmPoseDriver>();
                shVrm.isHostess = true;
                shVrm.isStandingShowcase = true;
            }

            // Living 3D Anime Bartender behind the Hero Bar central mirror arch
            if (mpfbBartenderPrefab != null)
            {
                var btInst = (GameObject)PrefabUtility.InstantiatePrefab(mpfbBartenderPrefab, room.transform);
                btInst.name = "HeroBartender3D";
                ApplyAnimeToonShader(btInst);
                btInst.transform.localPosition = new Vector3(2.4f, 0.24f, 5.18f);
                btInst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                btInst.transform.localScale = Vector3.one * 1.02f;
                var btVrm = btInst.AddComponent<CabaretVrmPoseDriver>();
                btVrm.isHostess = false;
                btVrm.isStandingShowcase = true;
                btInst.AddComponent<BartenderPatrol>();
                PoseStandingIdleInEditMode(btInst);
            }

            // Sculpted Hero Club Props: 4-Tier Champagne Tower, Brass Floor Menu Stand & Foyer Coat Rack
            var towerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Props/Prop_ChampagneTower.glb");
            if (towerPrefab != null)
            {
                var tw = (GameObject)PrefabUtility.InstantiatePrefab(towerPrefab, room.transform);
                tw.name = "HeroChampagneTower3D";
                tw.transform.localPosition = new Vector3(-6.8f, 0.16f, 3.85f);
                CreatePointLight(tw.transform, "ChampagneTowerGlow", new Vector3(0f, 1.35f, -0.35f), new Color(1.0f, 0.84f, 0.42f), 2.8f, 3.6f);
            }
            var menuStandPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Props/Prop_Floor_MenuStand.glb");
            if (menuStandPrefab != null)
            {
                var ms = (GameObject)PrefabUtility.InstantiatePrefab(menuStandPrefab, room.transform);
                ms.name = "FoyerMenuStand3D";
                ms.transform.localPosition = new Vector3(7.15f, 0f, -2.55f);
                ms.transform.localRotation = Quaternion.Euler(0f, -35f, 0f);
            }
            var coatRackPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Props/Prop_Foyer_CoatRack.glb");
            if (coatRackPrefab != null)
            {
                var cr = (GameObject)PrefabUtility.InstantiatePrefab(coatRackPrefab, room.transform);
                cr.name = "FoyerCoatRack3D";
                cr.transform.localPosition = new Vector3(7.55f, 0f, 1.85f);
            }
            var trophyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Props/Prop_TrophyCase.glb");
            if (trophyPrefab != null)
            {
                var tcObj = (GameObject)PrefabUtility.InstantiatePrefab(trophyPrefab, room.transform);
                tcObj.name = "CabaretTrophyCase3D";
                tcObj.transform.localPosition = new Vector3(-5.65f, 0.16f, 4.95f);
                CreatePointLight(tcObj.transform, "TrophyCaseGlow", new Vector3(0f, 1.45f, -0.35f), new Color(1f, 0.80f, 0.38f), 0.65f, 2.4f);
            }

            // Living 3D Anime Club Staff: Tuxedo Floor Host & Entrance Security Bouncer
            var waiterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CabaretAnimatorSetup.WaiterFbxPath);
            if (waiterPrefab != null)
            {
                var wInst = (GameObject)PrefabUtility.InstantiatePrefab(waiterPrefab, room.transform);
                wInst.name = "FoyerTuxedoHost3D";
                ApplyAnimeToonShader(wInst);
                wInst.transform.localPosition = new Vector3(6.15f, 0f, -1.25f);
                wInst.transform.localRotation = Quaternion.Euler(0f, -110f, 0f);
                wInst.transform.localScale = Vector3.one * 1.02f;
                var wVrm = wInst.AddComponent<CabaretVrmPoseDriver>();
                wVrm.isHostess = false;
                wVrm.isStandingShowcase = true;
                PoseStandingIdleInEditMode(wInst);
            }
            // EntranceBouncer3D removed per user direction — keeping only FoyerTuxedoHost3D standing by the reception table

            gm.tables = new List<TableController>();
            float[] mainColsX = { -6.75f, -2.25f, 2.25f, 6.75f };
            for (int i = 0; i < 12; i++)
            {
                ClubWing wing = i < 8 ? ClubWing.Left : ClubWing.Right;
                int col, row;
                Vector3 pos;
                if (i < 8)
                {
                    // 6-booth cluster (cols 0..2) shifted right (+0.65f) and forward (row 0 = 1.90f, row 1 = -2.05f) so all 6 barstools & Koi bar front stay clearly visible
                    if (i < 6) { col = i % 3; row = i / 3; }
                    else       { col = 3;     row = i - 6; }
                    float tierY = (row == 0) ? 0.16f : 0f; // +0.16m elevated back tier so back booths are never occluded!
                    float xPos = (i < 6) ? (mainColsX[col] + 0.65f) : mainColsX[col];
                    float zPos = (row == 0) ? 1.90f : -2.05f;
                    pos = new Vector3(xPos, tierY, zPos);
                }
                else
                {
                    int localIdx = i - 8;
                    col = localIdx % 2;
                    row = localIdx / 2;
                    float tierY = (row == 0) ? 0.16f : 0f;
                    pos = new Vector3(13.5f + col * 4.5f, tierY, 2.35f - row * 4.20f);
                }

                var boothObj = new GameObject($"Booth3D_{i + 1}");
                boothObj.transform.SetParent(room.transform);
                boothObj.transform.position = pos;

                var tc = boothObj.AddComponent<TableController>();
                tc.tableNumber = i + 1;
                tc.wing = wing;
                gm.tables.Add(tc);

                var colBox = boothObj.AddComponent<BoxCollider>();
                colBox.size = new Vector3(3.4f, 1.8f, 2.6f);
                colBox.center = new Vector3(0, 0.9f, 0.4f);
                var click = boothObj.AddComponent<Booth3DClickHandler>();
                click.table = tc;
                click.benchUI = bench;
                click.signalPopup = signalPopup;
                click.checkoutPopup = checkoutPopup;

                // Sculpted 3D Velvet Sofa (2 Curved Corner Ends on col 0 & col 3, 2 Straight U-Booth Middles on col 1 & col 2)
                bool isEndBooth = (i < 8) ? (col == 0 || col == 3) : (col != 1);
                var chosenSofa = (isEndBooth && cornerSofaPrefab != null) ? cornerSofaPrefab : sofaPrefab;
                if (chosenSofa != null)
                {
                    var sofaInst = (GameObject)PrefabUtility.InstantiatePrefab(chosenSofa, boothObj.transform);
                    sofaInst.name = "VelvetSofa3D";
                    // Apply multi-color Tiffany mosaic texture directly in URP so corner orb lamps NEVER turn magenta!
                    var tiffTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR/tiffany_mosaic.png");
                    if (tiffTex != null)
                    {
                        var tiffMat = MakeMat(Color.white, metallic: 0.05f, smoothness: 0.78f, emission: 1.15f);
                        tiffMat.SetTexture("_BaseMap", tiffTex);
                        tiffMat.mainTexture = tiffTex;
                        tiffMat.SetTexture("_EmissionMap", tiffTex);
                        tiffMat.SetColor("_EmissionColor", new Color(1.15f, 0.92f, 0.62f));
                        foreach (var r in sofaInst.GetComponentsInChildren<Renderer>(true))
                        {
                            if (r.name.Contains("Orb")) r.sharedMaterial = tiffMat;
                            else if (r.name.StartsWith("Stained") || r.name.StartsWith("CurveGlass"))
                            {
                                var gMat = MakeMat(new Color(0.76f, 0.58f, 0.24f), metallic: 0.45f, smoothness: 0.65f, emission: 0.18f);
                                r.sharedMaterial = gMat;
                            }
                            else if (r.name.Contains("Pillar") || r.name.Contains("Column") || r.name.Contains("Pedestal"))
                            {
                                var ivMat = MakeMat(new Color(0.84f, 0.78f, 0.66f), metallic: 0.05f, smoothness: 0.42f);
                                r.sharedMaterial = ivMat;
                            }
                        }
                    }
                    // Eliminate coplanar Z-fighting on Booth_Sofa diamond stained strips (StainedBack/StainedSide)
                    // and overlapping curved cushion wedges (CurveSeat_*)!
                    int curveSeatIdx = 0;
                    foreach (Transform ch in sofaInst.GetComponentsInChildren<Transform>(true))
                    {
                        string cn = ch.name;
                        if (cn.StartsWith("StainedBack_"))
                            ch.localPosition += new Vector3(0f, 0f, -0.010f); // Clear BackWoodRail cleanly (no flickering black/white triangles!)
                        else if (cn.StartsWith("StainedSide_L_"))
                            ch.localPosition += new Vector3(0.010f, 0f, 0f);
                        else if (cn.StartsWith("StainedSide_R_"))
                            ch.localPosition += new Vector3(-0.010f, 0f, 0f);
                        else if (cn.StartsWith("CurveSeat") || cn.StartsWith("SeatBack") || cn.StartsWith("CurveBack") ||
                                 cn.StartsWith("CurveWood") || cn.StartsWith("CurveBrass") || cn.StartsWith("CurveGlass"))
                        {
                            // Micro-stagger alternating curved wedges & trim so adjacent faces never Z-fight on corner booths!
                            ch.localPosition += new Vector3(0f, (curveSeatIdx % 2) * 0.003f, (curveSeatIdx % 2) * -0.002f);
                            curveSeatIdx++;
                        }
                    }
                }
                else
                {
                    CreateBox(boothObj.transform, "VelvetSofaBack", new Vector3(0, 0.48f, 1.25f), new Vector3(3.3f, 0.95f, 0.85f), new Color(0.58f, 0.05f, 0.26f));
                    CreateBox(boothObj.transform, "VelvetSofaLeft", new Vector3(-1.45f, 0.42f, 0.35f), new Vector3(0.55f, 0.82f, 1.6f), new Color(0.52f, 0.04f, 0.22f));
                    CreateBox(boothObj.transform, "VelvetSofaRight", new Vector3(1.45f, 0.42f, 0.35f), new Vector3(0.55f, 0.82f, 1.6f), new Color(0.52f, 0.04f, 0.22f));
                }

                GameObject lamp;
                var chosenTable = col == 0 && vipTablePrefab != null ? vipTablePrefab
                                : (!isEndBooth && midTablePrefab != null) ? midTablePrefab
                                : tablePrefab;
                if (chosenTable != null)
                {
                    var tblInst = (GameObject)PrefabUtility.InstantiatePrefab(chosenTable, boothObj.transform);
                    tblInst.name = "CocktailTable3D";
                    var shade = tblInst.transform.Find("LampShade");
                    lamp = shade != null ? shade.gameObject : CreateCylinder(boothObj.transform, "TableLamp", new Vector3(0.8f, 0.92f, -0.25f), new Vector3(0.16f, 0.14f, 0.16f), new Color(1f, 0.8f, 0.2f), emission: 1.5f);
                }
                else
                {
                    CreateBox(boothObj.transform, "GlassTable", new Vector3(0, 0.35f, -0.2f), new Vector3(2.1f, 0.68f, 1.2f), new Color(0.12f, 0.14f, 0.22f));
                    lamp = CreateCylinder(boothObj.transform, "TableLamp", new Vector3(0.8f, 0.85f, -0.2f), new Vector3(0.25f, 0.2f, 0.25f), new Color(1f, 0.8f, 0.2f));
                }
                // Per-booth practical 2600K-2900K table lamp pool (dominant light source with tight intimate falloff!)
                Color[] boothLampKelvins = {
                    new Color(1.00f, 0.72f, 0.38f),
                    new Color(1.00f, 0.78f, 0.46f),
                    new Color(1.00f, 0.74f, 0.42f),
                    new Color(1.00f, 0.70f, 0.36f),
                    new Color(1.00f, 0.79f, 0.48f),
                    new Color(1.00f, 0.73f, 0.40f)
                };
                CreatePointLight(boothObj.transform, "BoothTablePoolLight", new Vector3(0.35f, 1.22f, -0.15f), boothLampKelvins[i % boothLampKelvins.Length], 2.0f, 2.35f);
                // Subtle warm back-rim light on back-row booths so seated 3D hostesses & guests separate cleanly from dark velvet backrests
                if (row == 0)
                    CreatePointLight(boothObj.transform, "BoothBackRimLight", new Vector3(0f, 1.95f, 1.55f), new Color(1.0f, 0.78f, 0.45f), 1.45f, 2.25f);

                // Grounded furniture contact shadow beneath booth base & pedestal table (anchors booth into high-pile carpet)
                var csTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR/contact_shadow.png");
                if (csTex != null)
                {
                    var csMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    csMat.SetTexture("_BaseMap", csTex);
                    csMat.SetColor("_BaseColor", new Color(0.02f, 0.005f, 0.01f, 0.78f));
                    csMat.SetFloat("_Surface", 1f);
                    csMat.SetFloat("_Blend", 0f);
                    csMat.SetFloat("_ZWrite", 0f);
                    csMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    csMat.renderQueue = 3000;
                    var csQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    csQuad.name = "BoothContactShadow";
                    csQuad.transform.SetParent(boothObj.transform, false);
                    csQuad.transform.localPosition = new Vector3(0f, 0.022f, 0.15f);
                    csQuad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    csQuad.transform.localScale = new Vector3(3.45f, 2.45f, 1f);
                    Object.DestroyImmediate(csQuad.GetComponent<Collider>());
                    csQuad.GetComponent<Renderer>().sharedMaterial = csMat;

                    // Soft grounded contact shadow beneath front ottomans
                    if (row == 1)
                    {
                        foreach (float ox in new[] { -0.58f, 0.58f })
                        {
                            var oQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                            oQuad.name = "OttomanContactShadow";
                            oQuad.transform.SetParent(boothObj.transform, false);
                            oQuad.transform.localPosition = new Vector3(ox, 0.020f, -1.28f);
                            oQuad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                            oQuad.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
                            Object.DestroyImmediate(oQuad.GetComponent<Collider>());
                            oQuad.GetComponent<Renderer>().sharedMaterial = csMat;
                        }
                    }
                }

                // Lived-in Booth Micro-Props (Sleek Lacquer Oshibori tray + Frosted Amber Votive, cleanly separated from DrinkProps)
                CreateBox(boothObj.transform, "MicroProp_OshiboriTray", new Vector3(-0.56f, 0.705f, -0.40f), new Vector3(0.18f, 0.016f, 0.11f), new Color(0.12f, 0.06f, 0.06f), metallic: 0.15f, smoothness: 0.72f);
                CreateCylinder(boothObj.transform, "MicroProp_OshiboriTowel_1", new Vector3(-0.59f, 0.724f, -0.40f), new Vector3(0.028f, 0.038f, 0.028f), new Color(0.95f, 0.94f, 0.92f));
                CreateCylinder(boothObj.transform, "MicroProp_OshiboriTowel_2", new Vector3(-0.53f, 0.724f, -0.40f), new Vector3(0.028f, 0.038f, 0.028f), new Color(0.95f, 0.94f, 0.92f));
                CreateCylinder(boothObj.transform, "MicroProp_Votive", new Vector3(0.52f, 0.725f, -0.40f), new Vector3(0.068f, 0.050f, 0.068f), new Color(0.98f, 0.74f, 0.36f), emission: 1.15f);

                // Sculpted 3D Bar & Smokes Table Props (Ice Bucket, Champagne Bottle, Flutes, Crystal Ashtray)
                GameObject propsRoot;
                if (champagnePrefab != null)
                {
                    propsRoot = (GameObject)PrefabUtility.InstantiatePrefab(champagnePrefab, boothObj.transform);
                    propsRoot.name = "TableDrinkProps";
                    propsRoot.transform.localPosition = new Vector3(-0.22f, 0.74f, -0.18f);
                    propsRoot.transform.localScale = Vector3.one * 0.48f;
                }
                else
                {
                    propsRoot = new GameObject("TableDrinkProps");
                    propsRoot.transform.SetParent(boothObj.transform, false);
                    CreateCylinder(propsRoot.transform, "IceBucket", new Vector3(-0.3f, 0.84f, -0.2f), new Vector3(0.24f, 0.16f, 0.24f), new Color(0.82f, 0.86f, 0.92f));
                    CreateCylinder(propsRoot.transform, "ChampagneBottle", new Vector3(-0.3f, 0.98f, -0.2f), new Vector3(0.09f, 0.22f, 0.09f), new Color(0.12f, 0.45f, 0.18f));
                }
                propsRoot.SetActive(false);

                // Fallback base 3D Customer rig per booth; Booth3DVisuals lazily loads bespoke Resources/CustomerModels/Cust_00..39 on seat!
                var customerVariantMovers = new ClubNPCMover[1];
                GameObject cust = null;
                var baseCustPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Customers/Hero_Customer_Businessman.glb")
                                  ?? AssetDatabase.LoadAllAssetsAtPath("Assets/Models/Customers/Hero_Customer_Businessman.glb").OfType<GameObject>().FirstOrDefault()
                                  ?? (mpfbCustomerVariants.Count > 0 ? mpfbCustomerVariants[i % mpfbCustomerVariants.Count] : null);
                if (baseCustPrefab != null)
                {
                    var vGo = (GameObject)PrefabUtility.InstantiatePrefab(baseCustPrefab, boothObj.transform);
                    vGo.name = "Customer3D";
                    ApplyAnimeToonShader(vGo);
                    vGo.transform.localPosition = new Vector3(-0.6f, 0.24f, 0.86f);
                    vGo.transform.localScale = Vector3.one * 1.02f;
                    var vAnim = vGo.GetComponent<Animator>();
                    if (vAnim == null) vAnim = vGo.AddComponent<Animator>();
                    vAnim.runtimeAnimatorController = npcCtrl;
                    var vPose = vGo.AddComponent<CabaretVrmPoseDriver>();
                    vPose.isHostess = false;
                    var vMover = vGo.AddComponent<ClubNPCMover>();
                    vMover.isCustomer = true;
                    vMover.usesBespokeModel = false;
                    var vCharAnim = vGo.AddComponent<CustomerCharacterAnimator>();
                    vCharAnim.table = tc;
                    vGo.SetActive(false);
                    customerVariantMovers[0] = vMover;
                    cust = vGo;
                }
                if (cust == null)
                {
                    cust = CreateCapsule(boothObj.transform, "Customer3D", new Vector3(-0.6f, 0.9f, 0.9f), new Vector3(0.6f, 0.85f, 0.6f), new Color(0.2f, 0.6f, 0.95f));
                    var fallbackMover = cust.AddComponent<ClubNPCMover>();
                    fallbackMover.isCustomer = true;
                    customerVariantMovers[0] = fallbackMover;
                    cust.SetActive(false);
                }

                // Full-Detail 3D VRoid Anime Hostess (All 6 Physical 3D Hand Signals via CabaretVrmPoseDriver!)
                string hId = $"h{(i % 12) + 1}";
                var hostessPrefab = mpfbHostessVariants.Count > 0 ? mpfbHostessVariants[i % mpfbHostessVariants.Count] : AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/Hostesses/Hostess_{hId}.glb");
                GameObject host;
                if (hostessPrefab != null)
                {
                    host = (GameObject)PrefabUtility.InstantiatePrefab(hostessPrefab, boothObj.transform);
                    host.name = $"Hostess3D_{hId}";
                    ApplyAnimeToonShader(host);
                    host.transform.localPosition = new Vector3(0.56f, 0.24f, 0.84f);
                    // Hero_Hostess_Sakura raw height is 1.46m -> 1.16x = 1.70m adult hostess in heels
                    host.transform.localScale = Vector3.one * 1.16f;
                    var hAnim = host.GetComponent<Animator>();
                    if (hAnim == null) hAnim = host.AddComponent<Animator>();
                    hAnim.runtimeAnimatorController = hostessCtrl;
                    var hVrm = host.AddComponent<CabaretVrmPoseDriver>();
                    hVrm.isHostess = true;
                }
                else
                {
                    host = CreateCapsule(boothObj.transform, "Hostess3D", new Vector3(0.6f, 0.9f, 0.9f), new Vector3(0.55f, 0.85f, 0.55f), new Color(1f, 0.3f, 0.65f));
                }
                cust.SetActive(false);
                host.SetActive(false);

                var vis = boothObj.AddComponent<Booth3DVisuals>();
                vis.table = tc;
                vis.customerMover = customerVariantMovers[0] ?? cust.GetComponent<ClubNPCMover>();
                vis.customerVariantMovers = customerVariantMovers;

                var hostMover = host.AddComponent<ClubNPCMover>();
                hostMover.isCustomer = false;
                vis.hostessMover = hostMover;
                vis.lampRenderer = lamp.GetComponent<Renderer>();
                vis.tableDrinkProps = propsRoot;
                vis.whiskyGlassPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Props/Prop_Cust_WhiskyGlass.glb");
                vis.wristWatchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Props/Prop_Cust_Watch.glb");

                // Razor-Sharp Screen-Space Overlay 2-Slot Booth Speech Bubble (zero 3D bloom/DoF blur!)
                var whudObj = new GameObject($"BoothHUD_{i + 1}", typeof(RectTransform));
                whudObj.transform.SetParent(boothHudLayer.transform, false);
                var whudRt = whudObj.GetComponent<RectTransform>();
                whudRt.anchorMin = new Vector2(0.5f, 0.5f);
                whudRt.anchorMax = new Vector2(0.5f, 0.5f);
                whudRt.pivot = new Vector2(0.5f, 0.5f);
                whudRt.sizeDelta = new Vector2(168f, 88f);

                var wPanel = CreatePanel(whudObj.transform, "Bg", Color.white, "UI/Studio_HairlineBox");
                SetAnchors(wPanel, Vector2.zero, Vector2.one);
                var boothDrag = wPanel.AddComponent<BoothHudDragHandler>();
                boothDrag.table = tc;
                boothDrag.benchUI = bench;
                boothDrag.signalPopup = signalPopup;
                boothDrag.checkoutPopup = checkoutPopup;

                wPanel.SetActive(false); // Hidden by default until gameplay shift begins (never floats on TitleScreen!)

                // Left Square Slot (Table # badge + Hostess Portrait or "Open")
                var leftSlot = CreatePanel(wPanel.transform, "LeftSlot", Color.white, "UI/Studio_HairlineBox");
                SetAnchors(leftSlot, new Vector2(0.05f, 0.08f), new Vector2(0.48f, 0.92f));
                var hPortObj = new GameObject("HostessPortrait", typeof(RectTransform));
                hPortObj.transform.SetParent(leftSlot.transform, false);
                SetAnchors(hPortObj, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
                var hPortImg = hPortObj.AddComponent<Image>();
                hPortImg.preserveAspect = true;
                hPortImg.raycastTarget = false;
                hPortObj.SetActive(false);
                var leftOpen = CreateText(leftSlot.transform, "OpenL", "Open", 16, new Color(0.84f, 0.82f, 0.86f, 0.72f), Vector2.zero, Vector2.one);
                leftOpen.raycastTarget = false;
                var numBadge = CreatePanel(leftSlot.transform, "NumBadge", new Color(0.08f, 0.06f, 0.08f, 0.94f), "UI/Studio_HairlineBox");
                SetAnchors(numBadge, new Vector2(0.04f, 0.68f), new Vector2(0.36f, 0.96f));
                numBadge.GetComponent<Image>().raycastTarget = false;
                CreateText(numBadge.transform, "Num", $"{tc.tableNumber}", 18, Color.white, Vector2.zero, Vector2.one).raycastTarget = false;

                // Right Square Slot (Guest Mood Face + Affluence Pill or "Open")
                var rightSlot = CreatePanel(wPanel.transform, "RightSlot", Color.white, "UI/Studio_HairlineBox");
                SetAnchors(rightSlot, new Vector2(0.52f, 0.08f), new Vector2(0.95f, 0.92f));
                var moodObj = new GameObject("MoodIcon", typeof(RectTransform));
                moodObj.transform.SetParent(rightSlot.transform, false);
                SetAnchors(moodObj, new Vector2(0.16f, 0.32f), new Vector2(0.84f, 0.94f));
                var moodImg = moodObj.AddComponent<Image>();
                moodImg.preserveAspect = true;
                moodImg.raycastTarget = false;
                moodObj.SetActive(false);
                var rightOpen = CreateText(rightSlot.transform, "OpenR", "Open", 16, new Color(0.84f, 0.82f, 0.86f, 0.72f), Vector2.zero, Vector2.one);
                rightOpen.raycastTarget = false;
                var affTxt = CreateText(rightSlot.transform, "Affluence", "Average", 14, new Color(0.98f, 0.96f, 0.92f), new Vector2(0.00f, 0.02f), new Vector2(1.00f, 0.30f));
                affTxt.raycastTarget = false;
                affTxt.gameObject.SetActive(false);

                var whud = whudObj.AddComponent<BoothWorldHUD>();
                whud.table = tc;
                whud.benchUI = bench;
                whud.hudPanelRoot = wPanel;
                whud.worldAnchor = boothObj.transform;
                whud.useScreenSpaceOverlay = true;
                whud.bubbleBg = wPanel.GetComponent<Image>();
                whud.serviceHeaderText = CreateText(wPanel.transform, "ServiceHdr", "BANTER", 24, new Color(0.22f, 0.86f, 0.92f), new Vector2(-0.08f, 1.00f), new Vector2(1.08f, 1.32f));
                whud.serviceHeaderText.raycastTarget = false;
                whud.serviceHeaderText.gameObject.SetActive(false);
                whud.hostessPortrait = hPortImg;
                whud.leftOpenText = leftOpen;
                whud.guestMoodIcon = moodImg;
                whud.rightOpenText = rightOpen;
                whud.affluenceBadge = affTxt;
                whud.compatibilityBadge = CreateText(leftSlot.transform, "Compat", "S", 24, new Color(1f, 0.84f, 0f), Vector2.zero, Vector2.one);
                whud.compatibilityBadge.raycastTarget = false;
                whud.compatibilityBadge.gameObject.SetActive(false);
                whud.helpBannerText = CreateText(wPanel.transform, "HelpBanner", "Help please!", 24, new Color(1f, 0.86f, 0.15f), new Vector2(-0.18f, 1.30f), new Vector2(1.18f, 1.64f));
                whud.helpBannerText.raycastTarget = false;
                whud.helpBannerText.gameObject.SetActive(false);

                // Circular Red Radial Pie-Chart Session Timer (Classic Cabaret style)
                var pieObj = new GameObject("RadialPieTimer", typeof(RectTransform));
                pieObj.transform.SetParent(wPanel.transform, false);
                SetAnchors(pieObj, new Vector2(0.06f, -0.34f), new Vector2(0.24f, -0.02f));
                var pieImg = pieObj.AddComponent<Image>();
                pieImg.sprite = Resources.Load<Sprite>("UI/Badge_Circle");
                pieImg.type = Image.Type.Filled;
                pieImg.fillMethod = Image.FillMethod.Radial360;
                pieImg.fillOrigin = (int)Image.Origin360.Top;
                pieImg.fillClockwise = false;
                pieImg.color = new Color(0.95f, 0.16f, 0.24f, 0.95f);
                pieObj.SetActive(false);
                whud.radialPieTimer = pieImg;
            }

            // Step 3 & 4 Anime Conversion: Non-destructive stylized cel-shader pass across room, booths, furniture & props
            ApplyAnimeEnvironmentPass(room);

            Selection.activeGameObject = cam.gameObject;
            Debug.Log("[CabaretClub] 3D Club Scene built! 12 3D Velvet Booths + 3D Camera + 2D HUD ready. Press Play!");
        }

        private static void Ensure3DUniversalRenderer()
        {
            const string rendererPath = "Assets/Settings/Renderer3D.asset";
            var renderer3D = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer3D == null)
            {
                renderer3D = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer3D, rendererPath);
                AssetDatabase.SaveAssets();
            }

            var rpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/UniversalRP.asset");
            if (rpAsset != null)
            {
                var so = new SerializedObject(rpAsset);
                var listProp = so.FindProperty("m_RendererDataList");
                if (listProp != null && listProp.arraySize > 0)
                {
                    var elem = listProp.GetArrayElementAtIndex(0);
                    if (elem.objectReferenceValue != renderer3D)
                    {
                        elem.objectReferenceValue = renderer3D;
                        var depthProp = so.FindProperty("m_RequireDepthTexture");
                        if (depthProp != null) depthProp.boolValue = true;
                        var opaqueProp = so.FindProperty("m_RequireOpaqueTexture");
                        if (opaqueProp != null) opaqueProp.boolValue = true;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(rpAsset);
                        AssetDatabase.SaveAssets();
                        Debug.Log("[CabaretClub] Switched UniversalRP.asset from Renderer2D to 3D UniversalRendererData (Renderer3D.asset)!");
                    }
                }
            }
        }

        private static void EnsureUrpSSAOEnabled()
        {
            var ssaoType = typeof(UniversalRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
            if (ssaoType == null) return;
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var rData = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
                if (rData == null) continue;
                bool exists = false;
                foreach (var f in rData.rendererFeatures)
                    if (f != null && f.GetType() == ssaoType) { exists = true; break; }
                if (!exists)
                {
                    var feat = ScriptableObject.CreateInstance(ssaoType) as ScriptableRendererFeature;
                    if (feat != null)
                    {
                        feat.name = "ScreenSpaceAmbientOcclusion";
                        AssetDatabase.AddObjectToAsset(feat, rData);
                        var so = new SerializedObject(rData);
                        var prop = so.FindProperty("m_RendererFeatures");
                        prop.arraySize++;
                        prop.GetArrayElementAtIndex(prop.arraySize - 1).objectReferenceValue = feat;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(rData);
                        AssetDatabase.SaveAssets();
                    }
                }
            }
        }

        private static void ConfigureGeneratedTexturesAndSprites()
        {
            AssetDatabase.Refresh();
            var carpetAlbImp = AssetImporter.GetAtPath("Assets/Textures/cabaret_carpet.png") as TextureImporter;
            if (carpetAlbImp != null && (carpetAlbImp.textureType != TextureImporterType.Default || carpetAlbImp.wrapMode != TextureWrapMode.Repeat || !carpetAlbImp.mipmapEnabled))
            {
                carpetAlbImp.textureType = TextureImporterType.Default;
                carpetAlbImp.wrapMode = TextureWrapMode.Repeat;
                carpetAlbImp.mipmapEnabled = true;
                carpetAlbImp.anisoLevel = 8;
                carpetAlbImp.SaveAndReimport();
            }
            foreach (var texName in new[] { "marble_normal", "velvet_normal", "carpet_normal", "wood_normal" })
            {
                string path = $"Assets/Textures/{texName}.png";
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null && (imp.textureType != TextureImporterType.NormalMap || imp.wrapMode != TextureWrapMode.Repeat))
                {
                    imp.textureType = TextureImporterType.NormalMap;
                    imp.wrapMode = TextureWrapMode.Repeat;
                    imp.anisoLevel = 8;
                    imp.SaveAndReimport();
                }
            }
            for (int ci = 1; ci <= 70; ci++)
            {
                var cImp = AssetImporter.GetAtPath($"Assets/Resources/Portraits/Customers/cust_{ci:00}.png") as TextureImporter;
                if (cImp != null && cImp.textureType != TextureImporterType.Sprite)
                {
                    cImp.textureType = TextureImporterType.Sprite;
                    cImp.mipmapEnabled = false;
                    cImp.SaveAndReimport();
                }
            }
            for (int bi = 1; bi <= 10; bi++)
            {
                var bImp = AssetImporter.GetAtPath($"Assets/Resources/Portraits/Bosses/boss_{bi:00}.png") as TextureImporter;
                if (bImp != null && (bImp.textureType != TextureImporterType.Sprite || bImp.spriteImportMode != SpriteImportMode.Single))
                {
                    bImp.textureType = TextureImporterType.Sprite;
                    bImp.spriteImportMode = SpriteImportMode.Single;
                    bImp.mipmapEnabled = false;
                    bImp.SaveAndReimport();
                }
            }
            var rImp = AssetImporter.GetAtPath("Assets/Resources/Portraits/Bosses/renji.png") as TextureImporter;
            if (rImp != null && (rImp.textureType != TextureImporterType.Sprite || rImp.spriteImportMode != SpriteImportMode.Single))
            {
                rImp.textureType = TextureImporterType.Sprite;
                rImp.spriteImportMode = SpriteImportMode.Single;
                rImp.mipmapEnabled = false;
                rImp.SaveAndReimport();
            }
            for (int hi = 1; hi <= 12; hi++)
            {
                var hImp = AssetImporter.GetAtPath($"Assets/Resources/Portraits/h{hi}.png") as TextureImporter;
                if (hImp != null && (hImp.textureType != TextureImporterType.Sprite || hImp.spriteImportMode != SpriteImportMode.Single))
                {
                    hImp.textureType = TextureImporterType.Sprite;
                    hImp.spriteImportMode = SpriteImportMode.Single;
                    hImp.mipmapEnabled = false;
                    hImp.SaveAndReimport();
                }
            }
            for (int ai = 1; ai <= 40; ai++)
            {
                var aImp = AssetImporter.GetAtPath($"Assets/Resources/Portraits/arch_h{ai:00}.png") as TextureImporter;
                if (aImp != null && (aImp.textureType != TextureImporterType.Sprite || aImp.spriteImportMode != SpriteImportMode.Single))
                {
                    aImp.textureType = TextureImporterType.Sprite;
                    aImp.spriteImportMode = SpriteImportMode.Single;
                    aImp.mipmapEnabled = false;
                    aImp.SaveAndReimport();
                }
            }
            foreach (var mName in new[] { "Match_DoubleCircle", "Match_Circle", "Match_Triangle", "Match_Cross" })
            {
                var mImp = AssetImporter.GetAtPath($"Assets/Resources/UI/Icons/{mName}.png") as TextureImporter;
                if (mImp != null && (mImp.textureType != TextureImporterType.Sprite || mImp.spriteImportMode != SpriteImportMode.Single))
                {
                    mImp.textureType = TextureImporterType.Sprite;
                    mImp.spriteImportMode = SpriteImportMode.Single;
                    mImp.mipmapEnabled = false;
                    mImp.SaveAndReimport();
                }
            }
            foreach (var uiName in new[] { "Panel_Glass", "Card_Velvet", "Btn_NeonPink", "Btn_Gold", "Btn_DarkGlass", "Bar_Track", "Bar_Fill", "Badge_Circle", "Cabaret_Frame", "Cabaret_Bubble", "Cabaret_BubbleGold", "Cabaret_Slot", "Cabaret_AlertPill", "Cabaret_TailDown", "Cabaret_CountBadge", "Studio_HairlineBox", "Studio_ThinCell", "Studio_SelectedRow", "Studio_GaugeTrack", "Studio_GaugeFill", "Studio_GoldRule" })
            {
                string path = $"Assets/Resources/UI/{uiName}.png";
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null)
                {
                    bool dirty = false;
                    if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
                    // MUST be Single: in Multiple mode the 9-slice spriteBorder is ignored and stale sheet rects
                    // (e.g. 128x128 rect on a 64x64 PNG) produce no valid sprite -> Resources.Load returns null -> solid white panel.
                    if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                    if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                    if (imp.filterMode != FilterMode.Bilinear) { imp.filterMode = FilterMode.Bilinear; dirty = true; }
                    if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                    Vector4 border = (uiName == "Studio_GoldRule" || uiName == "Cabaret_TailDown") ? Vector4.zero :
                                     (uiName.StartsWith("Bar_") || uiName == "Badge_Circle") ? new Vector4(14, 14, 14, 14) :
                                     new Vector4(4, 4, 4, 4);
                    if (imp.spriteBorder != border) { imp.spriteBorder = border; dirty = true; }
                    if (dirty) imp.SaveAndReimport();
                }
            }
            foreach (var icName in new[] { "Icon_Champagne", "Icon_Cocktail", "Icon_Ice", "Icon_Cigar", "Icon_Menu", "Icon_Towel", "Icon_Crown", "Icon_Heart", "Icon_Dress", "Icon_HandUp", "Mood_PurpleHappy", "Mood_GreenHappy", "Mood_OrangeNeutral", "Mood_RedAngry" })
            {
                string path = $"Assets/Resources/UI/Icons/{icName}.png";
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single))
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.mipmapEnabled = false;
                    imp.SaveAndReimport();
                }
            }

            // Path B: Auto-import all drop-in 2.5D character & wardrobe PNGs with BottomCenter pivot (PPU 320)
            string[] charFolders = {
                "Assets/Resources/Characters/Hostesses",
                "Assets/Resources/Characters/Customers",
                "Assets/Resources/Characters/Wardrobe"
            };
            foreach (var folder in charFolders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(guid);
                    var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                    if (imp == null) continue;
                    bool dirty = false;
                    if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
                    if (Mathf.Abs(imp.spritePixelsPerUnit - 320f) > 0.1f) { imp.spritePixelsPerUnit = 320f; dirty = true; }
                    if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                    var settings = new TextureImporterSettings();
                    imp.ReadTextureSettings(settings);
                    if (settings.spriteAlignment != (int)SpriteAlignment.BottomCenter)
                    {
                        settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                        settings.spritePivot = new Vector2(0.5f, 0f);
                        imp.SetTextureSettings(settings);
                        dirty = true;
                    }
                    if (dirty) imp.SaveAndReimport();
                }
            }

            // Path B: Auto-import all Hand-Signal Gestures & Live Social Emotes (Center pivot, PPU 256)
            string[] fxFolders = {
                "Assets/Resources/Characters/Gestures",
                "Assets/Resources/Characters/Emotes"
            };
            foreach (var folder in fxFolders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(guid);
                    var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                    if (imp == null) continue;
                    bool dirty = false;
                    if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
                    if (Mathf.Abs(imp.spritePixelsPerUnit - 256f) > 0.1f) { imp.spritePixelsPerUnit = 256f; dirty = true; }
                    if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                    if (dirty) imp.SaveAndReimport();
                }
            }
        }

        private static GameObject CreateTexturedBox(Transform p, string n, Vector3 pos, Vector3 scale, string texPrefix, Vector2 tiling, float metallic = 0f, float smoothness = 0.5f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = n; g.transform.SetParent(p, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader);
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/{texPrefix}_albedo.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/{texPrefix}_normal.png");
            if (albedo != null)
            {
                m.SetTexture("_BaseMap", albedo);
                m.mainTexture = albedo;
                m.mainTextureScale = tiling;
            }
            if (normal != null)
            {
                m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", 0.9f);
            }
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            g.GetComponent<Renderer>().sharedMaterial = m;
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
            return g;
        }

        private static GameObject CreateBox(Transform p, string n, Vector3 pos, Vector3 scale, Color c, float metallic = 0f, float smoothness = 0.35f, float emission = 0f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = n; g.transform.SetParent(p, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = MakeMat(c, metallic, smoothness, emission);
            return g;
        }
        private static GameObject CreateCylinder(Transform p, string n, Vector3 pos, Vector3 scale, Color c, float metallic = 0.2f, float smoothness = 0.6f, float emission = 0f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = n; g.transform.SetParent(p, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = MakeMat(c, metallic, smoothness, emission);
            return g;
        }
        private static void PoseStandingIdleInEditMode(GameObject npc)
        {
            if (npc == null) return;
            var anim = npc.GetComponent<Animator>();
            if (anim != null && anim.isHuman)
            {
                var lua = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                var rua = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                var lla = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                var rla = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
                if (lua != null) lua.localRotation = Quaternion.Euler(10f, 0f, -74f);
                if (rua != null) rua.localRotation = Quaternion.Euler(10f, 0f, 74f);
                if (lla != null) lla.localRotation = Quaternion.Euler(0f, 18f, 0f);
                if (rla != null) rla.localRotation = Quaternion.Euler(0f, -18f, 0f);
                return;
            }
            foreach (var tf in npc.GetComponentsInChildren<Transform>(true))
            {
                string n = tf.name.ToLower();
                if (n.Contains("upperarm") || n.Contains("upper_arm") || n.Contains("leftarm") || n.Contains("rightarm"))
                {
                    if (n.Contains("left") || n.Contains("_l"))
                        tf.localRotation = Quaternion.Euler(0f, 0f, -72f);
                    else if (n.Contains("right") || n.Contains("_r"))
                        tf.localRotation = Quaternion.Euler(0f, 0f, 72f);
                }
            }
        }
        private static GameObject CreateSphere(Transform p, string n, Vector3 pos, Vector3 scale, Color c, float metallic = 0f, float smoothness = 0.2f, float emission = 0f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.name = n; g.transform.SetParent(p, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = MakeMat(c, metallic, smoothness, emission);
            return g;
        }
        private static void CreatePointLight(Transform p, string n, Vector3 pos, Color c, float intensity, float range, bool castShadows = false)
        {
            var g = new GameObject(n, typeof(Light));
            g.transform.SetParent(p, false);
            g.transform.localPosition = pos;
            var lt = g.GetComponent<Light>();
            lt.type = LightType.Point;
            lt.color = c;
            lt.intensity = intensity;
            lt.range = range;
            // Mobile & Anime URP best practice: keep real-time shadows on the 1 main directional light only
            // (eliminates 24-cubemap shadow atlas overflow, GPU thrashing, and cushion shadow jitter!)
            lt.shadows = LightShadows.None;
        }
        private static GameObject CreateCapsule(Transform p, string n, Vector3 pos, Vector3 scale, Color c)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            g.name = n; g.transform.SetParent(p, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = MakeMat(c);
            return g;
        }
        private static Material MakeMat(Color c, float metallic = 0f, float smoothness = 0.35f, float emission = 0f)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader);
            m.color = c;
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emission);
            }
            return m;
        }
        private static GameObject CreatePanel(Transform parent, string name, Color color, string spritePath = "UI/Panel_Glass")
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var img = obj.AddComponent<Image>();
            var sp = string.IsNullOrEmpty(spritePath) ? null : Resources.Load<Sprite>(spritePath);
            if (sp != null)
            {
                img.sprite = sp;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
                img.color = spritePath == "UI/Panel_Glass" && color.a > 0.85f ? new Color(1f, 1f, 1f, color.a) : color;
            }
            else if (!string.IsNullOrEmpty(spritePath))
            {
                // Sprite failed to load: NEVER fall back to the white tint (that is what produced the blinding white panels).
                Debug.LogWarning($"[Cabaret3DSceneBuilder] UI sprite '{spritePath}' not found for '{name}'; using dark-glass fallback.");
                img.color = new Color(0.05f, 0.047f, 0.063f, 0.80f);
            }
            else
            {
                img.color = color;
            }
            return obj;
        }
        private static Button CreateButton(Transform parent, string name, string label, Color bg, Vector2 min, Vector2 max, string spritePath = "UI/Studio_HairlineBox", float fontSize = 20f)
        {
            var obj = CreatePanel(parent, name, bg, spritePath);
            SetAnchors(obj, min, max);
            var btn = obj.AddComponent<Button>();
            obj.AddComponent<StudioButtonPolish>();
            CreateText(obj.transform, "Label", label, fontSize, Color.white, Vector2.zero, Vector2.one);
            return btn;
        }
        private static void AddButtonIcon(Button btn, string iconName)
        {
            if (btn == null) return;
            var sp = Resources.Load<Sprite>($"UI/Icons/{iconName}");
            if (sp == null) return;
            var iconObj = new GameObject("Icon", typeof(RectTransform));
            iconObj.transform.SetParent(btn.transform, false);
            SetAnchors(iconObj, new Vector2(0.04f, 0.14f), new Vector2(0.20f, 0.86f));
            var img = iconObj.AddComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
            var lbl = btn.transform.Find("Label");
            if (lbl != null) SetAnchors(lbl.gameObject, new Vector2(0.22f, 0.04f), new Vector2(0.96f, 0.96f));
        }
        private static Slider CreateSlider(Transform parent, string name, Color fillColor, Vector2 min, Vector2 max)
        {
            var obj = CreatePanel(parent, name, Color.white, "UI/Studio_GaugeTrack");
            SetAnchors(obj, min, max);
            var slider = obj.AddComponent<Slider>();
            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(obj.transform, false);
            SetAnchors(fillArea, Vector2.zero, Vector2.one);
            var fill = CreatePanel(fillArea.transform, "Fill", fillColor, "UI/Studio_GaugeFill");
            SetAnchors(fill, Vector2.zero, Vector2.one);
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.value = 1f;
            return slider;
        }
        private static void CreateGoldRule(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            SetAnchors(obj, min, max);
            var img = obj.AddComponent<Image>();
            var sp = Resources.Load<Sprite>("UI/Studio_GoldRule");
            if (sp != null) img.sprite = sp;
            else img.color = new Color(1f, 0.86f, 0.35f, 0.85f);
            img.raycastTarget = false;
        }
        private static Button CreateStudioMenuRow(Transform parent, string name, string label, string spritePath, string iconName)
        {
            var obj = CreatePanel(parent, name, Color.white, spritePath);
            var btn = obj.AddComponent<Button>();
            btn.targetGraphic = obj.GetComponent<Image>();
            // Authentic Classic Cabaret vivid Magenta-Fuchsia hover/selected state!
            var cb = btn.colors;
            cb.normalColor      = Color.white;
            cb.highlightedColor = new Color(0.92f, 0.22f, 0.56f, 1f);
            cb.pressedColor     = new Color(0.72f, 0.12f, 0.42f, 1f);
            cb.selectedColor    = new Color(0.92f, 0.22f, 0.56f, 1f);
            cb.colorMultiplier  = 1f;
            btn.colors = cb;
            obj.AddComponent<StudioButtonPolish>();
            var txt = CreateText(obj.transform, "Label", label, 27, new Color(0.98f, 0.96f, 0.92f), new Vector2(0.05f, 0.04f), new Vector2(0.96f, 0.96f));
            txt.alignment = TextAlignmentOptions.Left;
            if (!string.IsNullOrEmpty(iconName)) AddButtonIcon(btn, iconName);
            return btn;
        }
        private static Material cachedCrispTmpMat;
        private static Material GetCrispTMPMaterial(TMP_FontAsset font)
        {
            if (cachedCrispTmpMat != null) return cachedCrispTmpMat;
            if (font == null || font.material == null) return null;
            const string matPath = "Assets/Resources/UI/Studio_TMP_Crisp.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(font.material);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            // Refined Classic Cabaret AAA typography: slender strokes (0 dilate), delicate hairline edge, tight soft studio shadow!
            mat.SetFloat("_FaceDilate", 0.00f);
            mat.EnableKeyword("OUTLINE_ON");
            mat.SetFloat("_OutlineWidth", 0.032f);
            mat.SetColor("_OutlineColor", new Color(0f, 0f, 0f, 0.72f));
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.72f));
            mat.SetFloat("_UnderlayOffsetX", 0.14f);
            mat.SetFloat("_UnderlayOffsetY", -0.22f);
            mat.SetFloat("_UnderlayDilate", 0.00f);
            mat.SetFloat("_UnderlaySoftness", 0.10f);
            EditorUtility.SetDirty(mat);
            cachedCrispTmpMat = mat;
            return mat;
        }
        private static TMP_FontAsset s_editorCleanFont;
        private static TMP_FontAsset s_editorFlareFont;
        private static TMP_FontAsset GetOrCreatecabaretFontAsset(bool isFlareStat)
        {
            var cached = isFlareStat ? s_editorFlareFont : s_editorCleanFont;
            if (cached != null && cached.material != null && cached.atlasTexture != null) return cached;

            string assetPath = isFlareStat ? "Assets/Resources/UI/CabaretFlareStat_SDF.asset" : "Assets/Resources/UI/CabaretCleanSans_SDF.asset";
            string ttfPath   = isFlareStat ? "Assets/Resources/Fonts/CabaretFlareStat.ttf"    : "Assets/Resources/Fonts/CabaretCleanSans.ttf";

            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (fa != null && (fa.material == null || fa.atlasTexture == null))
            {
                AssetDatabase.DeleteAsset(assetPath);
                fa = null;
            }
            if (fa == null)
            {
                var ttf = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
                if (ttf != null)
                {
                    fa = TMP_FontAsset.CreateFontAsset(ttf);
                    fa.name = isFlareStat ? "CabaretFlareStat_SDF" : "CabaretCleanSans_SDF";
                    AssetDatabase.CreateAsset(fa, assetPath);
                    if (fa.atlasTextures != null && fa.atlasTextures.Length > 0 && fa.atlasTextures[0] != null)
                    {
                        fa.atlasTextures[0].name = fa.name + " Atlas";
                        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                    }
                    if (fa.material != null)
                    {
                        fa.material.name = fa.name + " Material";
                        CabaretUITheme.StyleFontMaterial(fa.material, isFlareStat);
                        AssetDatabase.AddObjectToAsset(fa.material, fa);
                    }
                    EditorUtility.SetDirty(fa);
                    AssetDatabase.SaveAssets();
                }
            }
            else if (fa.material != null)
            {
                CabaretUITheme.StyleFontMaterial(fa.material, isFlareStat);
                EditorUtility.SetDirty(fa.material);
            }

            // Pre-bake the ellipsis (…) + HUD glyphs so TMP never warns "character used for Ellipsis is not available"
            if (fa != null)
            {
                fa.TryAddCharacters(CabaretUITheme.PrebakedGlyphs, out _);
                EditorUtility.SetDirty(fa);
            }

            if (isFlareStat) s_editorFlareFont = fa;
            else s_editorCleanFont = fa;
            return fa;
        }

        private static TMP_Text CreateText(Transform parent, string name, string text, float size, Color color, Vector2 min, Vector2 max)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            SetAnchors(obj, min, max);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            bool isStatTag = name == "ServiceHdr" || name == "LblHP" || name == "LblTalk" || name == "LblParty" || name == "LblLove" || name == "LblSkill"
                          || text == "HP" || text == "BANTER" || text == "ENERGY" || text == "ROMANCE" || text == "SERVICE";
            var cabaretFont = GetOrCreatecabaretFontAsset(isFlareStat: isStatTag);
            if (cabaretFont != null)
            {
                tmp.font = cabaretFont;
                if (cabaretFont.material != null)
                    tmp.fontSharedMaterial = cabaretFont.material;
            }
            // Crisp Classic Cabaret typography scale: honor requested readable font sizes with tight box margins
            float uniformSize = Mathf.Clamp(size, 15f, 54f);
            tmp.fontSize = uniformSize;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = Mathf.Max(13f, uniformSize * 0.74f);
            tmp.fontSizeMax = uniformSize;
            tmp.color = color;
            tmp.fontStyle = (isStatTag || size >= 34f) ? FontStyles.Bold : FontStyles.Normal;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.characterSpacing = isStatTag ? 3.5f : 0.2f;
            tmp.lineSpacing = 2f;
            tmp.margin = new Vector4(3f, 1f, 3f, 1f);
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.extraPadding = true;
            if (cabaretFont == null)
            {
                var crispMat = GetCrispTMPMaterial(tmp.font);
                if (crispMat != null) tmp.fontSharedMaterial = crispMat;
            }
            return tmp;
        }
        private static void SetAnchors(GameObject obj, Vector2 min, Vector2 max)
        {
            if (!obj.TryGetComponent<RectTransform>(out var rt))
                rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }
        private static void RelaxVRoidPose(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "J_Bip_L_UpperArm") t.localRotation *= Quaternion.Euler(0f, 0f, 65f);
                else if (t.name == "J_Bip_R_UpperArm") t.localRotation *= Quaternion.Euler(0f, 0f, -65f);
            }
        }
        private static void CreateWorldText(Transform p, string n, string txt, Vector3 pos, float size, Color c)
        {
            var go = new GameObject(n);
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            var tmp = go.AddComponent<TextMeshPro>();
            var cleanFont = GetOrCreatecabaretFontAsset(isFlareStat: false);
            if (cleanFont != null) tmp.font = cleanFont;
            tmp.text = txt;
            tmp.fontSize = size;
            tmp.color = c;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(7.4f, 1.2f);
        }

        private static void ApplyAnimeToonShader(GameObject root)
        {
            if (root == null) return;
            var toonShader = Shader.Find("CabaretClub/URP/AnimeToon");
            if (toonShader == null) return;

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.name.ToLower();
                var srcMats = r.sharedMaterials;
                var newMats = new Material[srcMats.Length];
                for (int i = 0; i < srcMats.Length; i++)
                {
                    var sm = srcMats[i];
                    if (sm == null) continue;
                    var nm = new Material(toonShader);
                    nm.name = sm.name + "_AnimeToon";
                    string mn = sm.name.ToLower();
                    Texture mainTex = sm.HasProperty("_BaseMap") ? sm.GetTexture("_BaseMap")
                                    : (sm.HasProperty("_MainTex") ? sm.GetTexture("_MainTex") : sm.mainTexture);
                    if (mainTex != null) nm.SetTexture("_BaseMap", mainTex);
                    Color baseCol = sm.HasProperty("_BaseColor") ? sm.GetColor("_BaseColor")
                                  : (sm.HasProperty("_Color") ? sm.GetColor("_Color") : Color.white);
                    nm.SetColor("_BaseColor", baseCol);

                    bool needsCutout = mn.Contains("eyelash") || mn.Contains("lash") || mn.Contains("brow")
                                    || mn.Contains("eyeline") || mn.Contains("eyehighlight") || mn.Contains("eyeextra")
                                    || mn.Contains("hair") || mn.Contains("lace") || mn.Contains("cloth")
                                    || mn.Contains("onepiece") || mn.Contains("tops");
                    nm.SetFloat("_Cutoff", needsCutout ? 0.35f : 0.0f);

                    if (rn.Contains("body_skin") || mn.Contains("skin") || (mn.Contains("face") && !needsCutout))
                    {
                        // Matte luminous anime skin with warm rose-peach shadow (zero oily plastic shine)
                        nm.SetColor("_ShadowTint", new Color(0.86f, 0.72f, 0.75f, 1f));
                        nm.SetFloat("_ShadowSmooth", 0.18f);
                        nm.SetFloat("_SpecStrength", 0.02f);
                        nm.SetFloat("_RimStrength", 0.28f);
                    }
                    else if (rn.Contains("eye") || mn.Contains("eye"))
                    {
                        nm.SetColor("_ShadowTint", new Color(0.95f, 0.93f, 0.96f, 1f));
                        nm.SetFloat("_ShadowSmooth", 0.25f);
                        nm.SetFloat("_SpecStrength", 0.28f);
                        nm.SetFloat("_RimStrength", 0.08f);
                    }
                    else if (rn.Contains("hair") || mn.Contains("hair"))
                    {
                        // Crisp anime hair sheen & golden club rim separation
                        nm.SetColor("_ShadowTint", new Color(0.72f, 0.60f, 0.68f, 1f));
                        nm.SetFloat("_SpecStrength", 0.22f);
                        nm.SetFloat("_SpecSmooth", 32f);
                        nm.SetFloat("_RimStrength", 0.45f);
                    }
                    else
                    {
                        bool isSatinDress = rn.Contains("dress") || mn.Contains("onepiece") || mn.Contains("dress");
                        nm.SetColor("_ShadowTint", isSatinDress ? new Color(0.70f, 0.58f, 0.66f, 1f) : new Color(0.68f, 0.62f, 0.68f, 1f));
                        nm.SetFloat("_SpecStrength", isSatinDress ? 0.14f : 0.04f);
                        nm.SetFloat("_SpecSmooth", isSatinDress ? 24f : 12f);
                        nm.SetFloat("_RimStrength", isSatinDress ? 0.42f : 0.35f);
                    }
                    newMats[i] = nm;
                }
                r.sharedMaterials = newMats;
            }
        }

        /// <summary>
        /// Non-destructively restyles environment, booth, furniture, and prop materials into our
        /// cohesive 3D anime cel-shaded style (CabaretClub/URP/AnimeEnv) while preserving all meshes,
        /// UV tiling, textures, glowing emissives, transparent glassware, and 12-booth spatial layout.
        /// </summary>
        private static void ApplyAnimeEnvironmentPass(GameObject roomRoot)
        {
            if (roomRoot == null) return;
            var envShader = Shader.Find("CabaretClub/URP/AnimeEnv");
            if (envShader == null)
            {
                Debug.LogWarning("[Cabaret3DSceneBuilder] Shader 'CabaretClub/URP/AnimeEnv' not found; skipping anime environment pass.");
                return;
            }

            var matCache = new Dictionary<Material, Material>();
            int convertedCount = 0;

            foreach (var r in roomRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is SpriteRenderer) continue;
                if (r.GetComponent<TMPro.TMP_Text>() != null) continue;

                string objName = r.name.ToLower();
                if (objName.Contains("caustic") || objName.Contains("contactshadow")) continue;
                var srcMats = r.sharedMaterials;
                if (srcMats == null || srcMats.Length == 0) continue;

                var newMats = new Material[srcMats.Length];
                bool changed = false;

                for (int i = 0; i < srcMats.Length; i++)
                {
                    var sm = srcMats[i];
                    if (sm == null || sm.shader == null) { newMats[i] = sm; continue; }

                    string sName = sm.shader.name;
                    bool isTransparent = sm.renderQueue >= 2900 ||
                                         sm.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") ||
                                         (sm.HasProperty("_Surface") && sm.GetFloat("_Surface") > 0.5f);
                    // Never overwrite character AnimeToon, TextMeshPro, Sprites, Particles, or Transparent caustics/glass/shadows
                    if (isTransparent ||
                        sName.Contains("AnimeToon") || sName.Contains("AnimeEnv") ||
                        sName.Contains("TextMeshPro") || sName.Contains("TMP") ||
                        sName.Contains("Sprite") || sName.Contains("Particle"))
                    {
                        newMats[i] = sm;
                        continue;
                    }

                    if (!matCache.TryGetValue(sm, out var nm))
                    {
                        nm = new Material(envShader);
                        nm.name = sm.name + "_AnimeEnv";
                        string key = (objName + "_" + sm.name).ToLower();

                        Texture baseTex = sm.HasProperty("_BaseMap") ? sm.GetTexture("_BaseMap")
                                        : (sm.HasProperty("baseColorTexture") ? sm.GetTexture("baseColorTexture")
                                        : (sm.HasProperty("_MainTex") ? sm.GetTexture("_MainTex") : sm.mainTexture));
                        if (baseTex != null)
                        {
                            nm.SetTexture("_BaseMap", baseTex);
                            Vector2 scale = sm.HasProperty("_BaseMap") ? sm.GetTextureScale("_BaseMap") : sm.mainTextureScale;
                            Vector2 offset = sm.HasProperty("_BaseMap") ? sm.GetTextureOffset("_BaseMap") : sm.mainTextureOffset;
                            nm.SetTextureScale("_BaseMap", scale);
                            nm.SetTextureOffset("_BaseMap", offset);
                        }

                        Color baseCol = sm.HasProperty("baseColorFactor") ? sm.GetColor("baseColorFactor")
                                      : (sm.HasProperty("_BaseColor") ? sm.GetColor("_BaseColor")
                                      : (sm.HasProperty("_Color") ? sm.GetColor("_Color") : Color.white));
                        // Gently lift overly dark realistic albedos so anime cel bands read cleanly
                        baseCol.r = Mathf.Clamp01(baseCol.r * 1.12f);
                        baseCol.g = Mathf.Clamp01(baseCol.g * 1.08f);
                        baseCol.b = Mathf.Clamp01(baseCol.b * 1.10f);
                        nm.SetColor("_BaseColor", baseCol);

                        // Preserve glowing emissives (lamps, neon strips, trophy showcase, chandeliers)
                        if (sm.HasProperty("emissiveFactor"))
                        {
                            Color em = sm.GetColor("emissiveFactor");
                            if (em.maxColorComponent > 0.01f && nm.HasProperty("_EmissionColor"))
                                nm.SetColor("_EmissionColor", em);
                        }
                        else if (sm.HasProperty("_EmissionColor"))
                        {
                            Color emCol = sm.GetColor("_EmissionColor");
                            if (sm.IsKeywordEnabled("_EMISSION") || emCol.maxColorComponent > 0.02f)
                            {
                                nm.SetColor("_EmissionColor", emCol);
                                if (sm.HasProperty("_EmissionMap"))
                                {
                                    var emTex = sm.GetTexture("_EmissionMap");
                                    if (emTex != null) nm.SetTexture("_EmissionMap", emTex);
                                }
                            }
                        }

                        // Surface-aware anime palette & specular tuning
                        if (key.Contains("gold") || key.Contains("brass") || key.Contains("trim") ||
                            key.Contains("rail") || key.Contains("trophy") || key.Contains("chandelier") ||
                            key.Contains("rim") || key.Contains("crown"))
                        {
                            nm.SetColor("_ShadowTint", new Color(0.58f, 0.38f, 0.22f, 1f));
                            nm.SetFloat("_ShadowSmooth", 0.12f);
                            nm.SetFloat("_SpecStrength", 0.62f);
                            nm.SetFloat("_SpecSmooth", 44f);
                            nm.SetFloat("_RimStrength", 0.40f);
                        }
                        else if (key.Contains("sofa") || key.Contains("booth") || key.Contains("velvet") ||
                                 key.Contains("cushion") || key.Contains("ottoman") || key.Contains("curtain"))
                        {
                            nm.SetColor("_ShadowTint", new Color(0.46f, 0.22f, 0.34f, 1f));
                            nm.SetFloat("_ShadowSmooth", 0.18f);
                            nm.SetFloat("_SpecStrength", 0.08f);
                            nm.SetFloat("_RimStrength", 0.28f);
                            nm.SetColor("_AmbientLift", new Color(0.18f, 0.09f, 0.14f, 1f));
                        }
                        else if (key.Contains("table") || key.Contains("marble") || key.Contains("bar") ||
                                 key.Contains("counter") || key.Contains("podium") || key.Contains("champagne") ||
                                 key.Contains("bottle") || key.Contains("glass"))
                        {
                            nm.SetColor("_ShadowTint", new Color(0.44f, 0.34f, 0.44f, 1f));
                            nm.SetFloat("_ShadowSmooth", 0.12f);
                            nm.SetFloat("_SpecStrength", 0.46f);
                            nm.SetFloat("_SpecSmooth", 52f);
                            nm.SetFloat("_RimStrength", 0.24f);
                        }
                        else if (key.Contains("carpet") || key.Contains("floor") || key.Contains("aisle") || key.Contains("stage"))
                        {
                            // Keep crimson-gold anime cabaret carpet rich, matte, and luminous (zero floor glare oval!)
                            nm.SetColor("_BaseColor", new Color(
                                Mathf.Clamp01(baseCol.r * 1.45f),
                                Mathf.Clamp01(baseCol.g * 1.30f),
                                Mathf.Clamp01(baseCol.b * 1.32f), 1f));
                            nm.SetColor("_ShadowTint", new Color(0.62f, 0.36f, 0.44f, 1f));
                            nm.SetColor("_AmbientLift", new Color(0.36f, 0.16f, 0.22f, 1f));
                            nm.SetFloat("_ShadowSmooth", 0.24f);
                            nm.SetFloat("_SpecStrength", 0.0f);
                            nm.SetFloat("_RimStrength", 0.0f);
                        }
                        else
                        {
                            nm.SetColor("_ShadowTint", new Color(0.45f, 0.30f, 0.38f, 1f));
                            nm.SetFloat("_ShadowSmooth", 0.16f);
                            nm.SetFloat("_SpecStrength", 0.12f);
                            nm.SetFloat("_RimStrength", 0.16f);
                        }

                        matCache[sm] = nm;
                        convertedCount++;
                    }

                    newMats[i] = nm;
                    changed = true;
                }

                if (changed) r.sharedMaterials = newMats;
            }

            Debug.Log($"[Cabaret3DSceneBuilder] Anime Environment Pass complete: restyled {convertedCount} unique environment/prop materials to CabaretClub/URP/AnimeEnv.");
        }
    }
}
#endif
