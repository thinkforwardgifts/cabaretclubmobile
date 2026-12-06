using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CabaretClub.Editor
{
    /// <summary>
    /// 1-Key Unity QA Viewport Capture Tool (Editor-only, zero runtime/mobile footprint).
    /// Press K (no Fn key needed!) or F12 during Play Mode, or click CabaretClub -> Capture Viewport Screenshot,
    /// to save a crisp PNG directly into QACaptures/ for visual inspection.
    /// </summary>
    [InitializeOnLoad]
    public static class CabaretQACapture
    {
        private static readonly string CaptureDir = Path.Combine(Directory.GetCurrentDirectory(), "QACaptures");
        private static float lastCaptureRealtime = -10f;
        private static bool wasKeyDown = false;

        static CabaretQACapture()
        {
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.update += OnEditorUpdate;
        }

        private static void OnEditorUpdate()
        {
            if (!EditorApplication.isPlaying) { wasKeyDown = false; return; }

            // Press K (no Fn key required) or F12 during Play Mode to snap the live Game View!
            bool keyDown = Input.GetKey(KeyCode.K) || Input.GetKey(KeyCode.F12);
            if (keyDown && !wasKeyDown && (Time.realtimeSinceStartup - lastCaptureRealtime > 0.35f))
            {
                lastCaptureRealtime = Time.realtimeSinceStartup;
                CaptureViewport();
            }
            wasKeyDown = keyDown;
        }

        [MenuItem("CabaretClub/Capture Viewport Screenshot %#k")]
        public static void CaptureViewport()
        {
            Directory.CreateDirectory(CaptureDir);
            string fileName = $"qa_{DateTime.Now:yyyyMMdd_HHmmss}.png";
            string fullPath = Path.Combine(CaptureDir, fileName);

            if (EditorApplication.isPlaying)
            {
                // Captures the exact Game View including all UI overlays, HUD bubbles, and popups!
                ScreenCapture.CaptureScreenshot(fullPath);
                Debug.Log($"[CabaretQA] Captured Game View screenshot -> {fullPath}");
            }
            else
            {
                // Edit Mode fallback: render Main Camera directly to PNG
                Camera cam = Camera.main;
                if (cam == null) cam = UnityEngine.Object.FindAnyObjectByType<Camera>();
                if (cam == null)
                {
                    Debug.LogWarning("[CabaretQA] No camera found to capture.");
                    return;
                }

                int w = 1920, h = 1080;
                var rt = new RenderTexture(w, h, 24);
                var prevTarget = cam.targetTexture;
                var prevActive = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;

                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();

                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                UnityEngine.Object.DestroyImmediate(rt);

                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log($"[CabaretQA] Captured Edit Mode camera screenshot -> {fullPath}");
            }
        }

        [MenuItem("CabaretClub/QA/Build Scenes & Capture 6-Booth HUD QA")]
        public static void Capture6BoothHudQA()
        {
            Cabaret3DSceneBuilder.BuildSeparateScenes();
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity");

            Directory.CreateDirectory(CaptureDir);

            var cam = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>();
            var camCtrl = UnityEngine.Object.FindAnyObjectByType<CabaretClub.Floor.Club3DCameraController>();
            var gm = UnityEngine.Object.FindAnyObjectByType<CabaretClub.Core.ClubGameManager>();
            var office = UnityEngine.Object.FindAnyObjectByType<CabaretClub.UI.ClubOfficeScreen>(FindObjectsInactive.Include);
            var hud = UnityEngine.Object.FindAnyObjectByType<CabaretClub.UI.ShiftHudUI>(FindObjectsInactive.Include);
            var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);

            if (office != null && office.officeRoot != null) office.officeRoot.SetActive(false);
            if (office != null && office.titleDecorRoot != null) office.titleDecorRoot.SetActive(false);
            if (office != null && office.gameplayHudObjects != null)
                foreach (var g in office.gameplayHudObjects)
                    if (g != null) g.SetActive(true);

            // Configure 6-booth active tables (v12-05 baseline) without modifying 3D geometry/lighting
            if (gm != null) gm.ConfigureActiveTables();

            // Position Main Camera at exact v12-05 runtime gameplay framing (clamped inside ceiling y<=5.15f just like Club3DCameraController.Update)
            if (cam != null && camCtrl != null)
            {
                Vector3 p = camCtrl.leftWingCamPos;
                p.y = Mathf.Clamp(p.y, 2.8f, 5.15f);
                p.z = Mathf.Clamp(p.z, -9.85f, -3.2f);
                cam.transform.position = p;
                cam.transform.rotation = camCtrl.gameplayRot;
            }

            RenderMode prevMode = RenderMode.ScreenSpaceOverlay;
            Camera prevCam = null;
            float prevPlaneDist = 100f;
            if (canvas != null)
            {
                prevMode = canvas.renderMode;
                prevCam = canvas.worldCamera;
                prevPlaneDist = canvas.planeDistance;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 0.5f;
            }
            if (cam != null) cam.nearClipPlane = 0.1f;

            void Snap(string fileName, bool bossHud)
            {
                if (hud != null) hud.RefreshHudLayoutForQA(bossHud);
                Canvas.ForceUpdateCanvases();
                RenderCameraToPng(cam, Path.Combine(CaptureDir, fileName));
            }

            // Warm up ReflectionProbe so both normal and boss captures have identical rich crimson lighting
            foreach (var rp in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None))
                rp.RenderProbe();
            if (cam != null) cam.Render();

            Snap("qa_6booth_hud_normal.png", false);
            Snap("qa_6booth_hud_boss.png", true);

            // Also capture All-6-Add-Ons QA shot for visual verification
            CabaretClub.Floor.ClubDecorManager.ApplyQAState("theme_classic", new System.Collections.Generic.List<string>
            {
                "cp_champagne", "cp_disco", "cp_koi", "cp_vip_statue", "cp_chandelier", "cp_orchid"
            });
            Snap("qa_6booth_all_addons.png", false);
            CabaretClub.Floor.ClubDecorManager.ApplyQAState("theme_classic", new System.Collections.Generic.List<string>());

            if (canvas != null)
            {
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevCam;
                canvas.planeDistance = prevPlaneDist;
            }

            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity");
            Debug.Log("[CabaretQA] Saved qa_6booth_hud_normal.png & qa_6booth_hud_boss.png into QACaptures/");
        }

        public static void Capture6BoothThemesQA()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity");
            bool removedDiamonds = false;
            foreach (var tf in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (tf != null && (tf.name.StartsWith("WallDiamond_L_") || tf.name.StartsWith("LeftWallDiamond_")))
                {
                    UnityEngine.Object.DestroyImmediate(tf.gameObject);
                    removedDiamonds = true;
                }
            }
            if (removedDiamonds)
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            }
            Directory.CreateDirectory(CaptureDir);

            var cam = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>();
            var camCtrl = UnityEngine.Object.FindAnyObjectByType<CabaretClub.Floor.Club3DCameraController>();
            var gm = UnityEngine.Object.FindAnyObjectByType<CabaretClub.Core.ClubGameManager>();
            var office = UnityEngine.Object.FindAnyObjectByType<CabaretClub.UI.ClubOfficeScreen>(FindObjectsInactive.Include);
            var hud = UnityEngine.Object.FindAnyObjectByType<CabaretClub.UI.ShiftHudUI>(FindObjectsInactive.Include);
            var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);

            if (office != null && office.officeRoot != null) office.officeRoot.SetActive(false);
            if (office != null && office.titleDecorRoot != null) office.titleDecorRoot.SetActive(false);
            if (office != null && office.gameplayHudObjects != null)
                foreach (var g in office.gameplayHudObjects)
                    if (g != null) g.SetActive(true);
            if (gm != null) gm.ConfigureActiveTables();

            if (cam != null && camCtrl != null)
            {
                Vector3 p = camCtrl.leftWingCamPos;
                p.y = Mathf.Clamp(p.y, 2.8f, 5.15f);
                p.z = Mathf.Clamp(p.z, -9.85f, -3.2f);
                cam.transform.position = p;
                cam.transform.rotation = camCtrl.gameplayRot;
            }

            RenderMode prevMode = RenderMode.ScreenSpaceOverlay;
            Camera prevCam = null;
            float prevPlaneDist = 100f;
            if (canvas != null)
            {
                prevMode = canvas.renderMode;
                prevCam = canvas.worldCamera;
                prevPlaneDist = canvas.planeDistance;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 0.5f;
            }
            if (cam != null) cam.nearClipPlane = 0.1f;

            var addons = new System.Collections.Generic.List<string>
            {
                "cp_champagne", "cp_disco", "cp_koi", "cp_vip_statue", "cp_chandelier", "cp_orchid"
            };
            foreach (var tid in new[] { "theme_classic", "theme_imperial", "theme_roppongi", "theme_sakura" })
            {
                CabaretClub.Floor.ClubDecorManager.ApplyQAState(tid, addons);
                if (tid == "theme_imperial")
                {
                    foreach (var bName in new[] { "Booth3D_1", "Booth3D_3" })
                    {
                        var b = GameObject.Find(bName);
                        if (b == null) continue;
                        foreach (var rr in b.GetComponentsInChildren<Renderer>(true))
                        {
                            if (rr.bounds.size.x > 1.2f || rr.name.Contains("Plinth") || rr.name.Contains("Brass") || rr.name.Contains("Wood") || rr.name.Contains("Trim"))
                            {
                                var pb = new MaterialPropertyBlock();
                                rr.GetPropertyBlock(pb);
                                Debug.Log($"[DiagImp] {bName}/{rr.name} mat={rr.sharedMaterial?.name} hasPB={rr.HasPropertyBlock()} matCol={rr.sharedMaterial?.GetColor("_BaseColor")} pbCol={pb.GetColor("_BaseColor")}");
                            }
                        }
                    }
                }
                if (hud != null) hud.RefreshHudLayoutForQA(false);
                Canvas.ForceUpdateCanvases();
                foreach (var rp in UnityEngine.Object.FindObjectsByType<ReflectionProbe>())
                    rp.RenderProbe();
                if (cam != null) cam.Render();
                RenderCameraToPng(cam, Path.Combine(CaptureDir, $"qa_{tid}.png"));
            }

            CabaretClub.Floor.ClubDecorManager.ApplyQAState("theme_classic", new System.Collections.Generic.List<string>());
            if (canvas != null)
            {
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevCam;
                canvas.planeDistance = prevPlaneDist;
            }
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity");
            Debug.Log("[CabaretQA] Saved all 4 theme captures into QACaptures/");
        }

        private static void RenderCameraToPng(Camera cam, string fullPath)
        {
            if (cam == null) return;
            const int w = 1920, h = 1080;
            var rt = new RenderTexture(w, h, 24);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;

            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            UnityEngine.Object.DestroyImmediate(rt);

            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log($"[CabaretQA] Saved {fullPath}");
        }
    }
}
