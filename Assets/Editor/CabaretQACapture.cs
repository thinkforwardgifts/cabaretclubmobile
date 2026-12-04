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
    }
}
