using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace CabaretClub.Core
{
    /// <summary>
    /// On-demand mobile cutscene streamer & disk cache for Chapters 2+ and Special Training (.mp4).
    /// Keeps Chapter 1 / Onboarding clips local; resolves remote/cached clips with still-frame fallback.
    /// </summary>
    public static class CutsceneStreamCache
    {
        private const string RemoteBasePrefKey = "Cabaret_CutsceneCdnBaseUrl";
        private static readonly HashSet<string> ActiveDownloads = new HashSet<string>();

        public static string RemoteBaseUrl
        {
            get => PlayerPrefs.GetString(RemoteBasePrefKey, "");
            set { PlayerPrefs.SetString(RemoteBasePrefKey, value ?? ""); PlayerPrefs.Save(); }
        }

        public static bool IsLocalOnboardingClip(string clipFile)
        {
            if (string.IsNullOrEmpty(clipFile)) return true;
            string l = clipFile.ToLowerInvariant();
            return l.StartsWith("ch0") || l.StartsWith("ch1") || l.Contains("intro") || l.Contains("tutorial");
        }

        public static string GetCachePath(string subFolder, string clipFile)
        {
            return Path.Combine(Application.persistentDataPath, "CutsceneCache", subFolder, clipFile);
        }

        /// <summary>
        /// Returns a file:// or streaming URL if available locally or in persistent cache; null if not yet cached.
        /// </summary>
        public static string ResolveLocalOrCachedUrl(string subFolder, string clipFile)
        {
            if (string.IsNullOrEmpty(clipFile)) return null;

#if UNITY_EDITOR
            string editorPath = Path.Combine(Application.dataPath, "Videos", subFolder, clipFile);
            if (File.Exists(editorPath))
                return "file://" + editorPath.Replace("\\", "/");
#endif

            string streamingPath = Path.Combine(Application.streamingAssetsPath, "Videos", subFolder, clipFile);
            if (File.Exists(streamingPath))
                return "file://" + streamingPath.Replace("\\", "/");

            string cachePath = GetCachePath(subFolder, clipFile);
            if (File.Exists(cachePath))
                return "file://" + cachePath.Replace("\\", "/");

            return null;
        }

        /// <summary>
        /// Downloads a Chapter 2+ or Special Training clip into persistentDataPath/CutsceneCache on demand.
        /// </summary>
        public static IEnumerator EnsureCachedAsync(string subFolder, string clipFile, Action<string> onReadyOrNull)
        {
            string localUrl = ResolveLocalOrCachedUrl(subFolder, clipFile);
            if (!string.IsNullOrEmpty(localUrl))
            {
                onReadyOrNull?.Invoke(localUrl);
                yield break;
            }

            string baseUrl = RemoteBaseUrl;
            if (string.IsNullOrEmpty(baseUrl))
            {
                onReadyOrNull?.Invoke(null);
                yield break;
            }

            string cachePath = GetCachePath(subFolder, clipFile);
            string key = subFolder + "/" + clipFile;
            if (ActiveDownloads.Contains(key))
            {
                while (ActiveDownloads.Contains(key)) yield return null;
                onReadyOrNull?.Invoke(File.Exists(cachePath) ? "file://" + cachePath.Replace("\\", "/") : null);
                yield break;
            }

            ActiveDownloads.Add(key);
            Directory.CreateDirectory(Path.GetDirectoryName(cachePath));
            string tmpPath = cachePath + ".part";
            string remoteUrl = $"{baseUrl.TrimEnd('/')}/Videos/{subFolder}/{clipFile}";

            using (var req = UnityWebRequest.Get(remoteUrl))
            {
                req.downloadHandler = new DownloadHandlerFile(tmpPath) { removeFileOnAbort = true };
                req.timeout = 20;
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success && File.Exists(tmpPath))
                {
                    if (File.Exists(cachePath)) File.Delete(cachePath);
                    File.Move(tmpPath, cachePath);
                }
                else if (File.Exists(tmpPath))
                {
                    File.Delete(tmpPath);
                }
            }

            ActiveDownloads.Remove(key);
            onReadyOrNull?.Invoke(File.Exists(cachePath) ? "file://" + cachePath.Replace("\\", "/") : null);
        }
    }
}
