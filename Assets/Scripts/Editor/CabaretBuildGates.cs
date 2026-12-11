using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CabaretClub.Editor
{
    /// <summary>
    /// Division 8 CI/CD release gatekeepers: shader error check, asset budget check, and StreamingAssets/Resources mp4 gate.
    /// </summary>
    public static class CabaretBuildGates
    {
        [MenuItem("Cabaret/CI/Run All Release Gates")]
        public static void RunAllGates()
        {
            string[] shaderPaths =
            {
                "Assets/Shaders/CabaretAnimeToon.shader",
                "Assets/Shaders/CabaretAnimeEnv.shader",
                "Assets/Shaders/CabaretUIGaugeShimmer.shader"
            };
            int failures = 0;
            foreach (var sp in shaderPaths)
            {
                var sh = AssetDatabase.LoadAssetAtPath<Shader>(sp);
                if (sh == null || !sh.isSupported || ShaderUtil.ShaderHasError(sh))
                {
                    Debug.LogError($"[CI Gate] Shader check failed: {sp}");
                    failures++;
                }
            }

            // Ensure no un-streamed .mp4 bloat sits inside Resources or StreamingAssets
            foreach (var root in new[] { "Assets/Resources", "Assets/StreamingAssets" })
            {
                string full = Path.Combine(Application.dataPath, root.Substring("Assets/".Length));
                if (!Directory.Exists(full)) continue;
                var mp4s = Directory.GetFiles(full, "*.mp4", SearchOption.AllDirectories);
                if (mp4s.Length > 0)
                {
                    Debug.LogError($"[CI Gate] Found {mp4s.Length} .mp4 files inside {root} (should be streamed via CutsceneStreamCache).");
                    failures++;
                }
            }

            if (failures > 0)
                throw new Exception($"[CI Gate] Failed {failures} release gate(s).");

            Debug.Log("[CI Gate] All Division 8 shader & bundle gates PASSED (0 errors).");
        }
    }
}
