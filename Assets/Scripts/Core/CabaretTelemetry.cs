using System;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;

namespace CabaretClub.Core
{
    /// <summary>
    /// Lightweight frame-time & memory telemetry recorder for PlayMode soak & device lab gates.
    /// </summary>
    public sealed class CabaretTelemetry
    {
        private readonly float[] frameMs;
        private readonly float[] sortedScratch;
        private int count;
        private int cursor;

        public CabaretTelemetry(int capacity = 300)
        {
            frameMs = new float[Mathf.Max(32, capacity)];
            sortedScratch = new float[frameMs.Length];
        }

        public void RecordFrame(float unscaledDeltaTime)
        {
            frameMs[cursor] = unscaledDeltaTime * 1000f;
            cursor = (cursor + 1) % frameMs.Length;
            if (count < frameMs.Length) count++;
        }

        public string ExportMetricsJson(string outPath = null)
        {
            int n = Mathf.Max(1, count);
            for (int i = 0; i < count; i++) sortedScratch[i] = frameMs[i];
            Array.Sort(sortedScratch, 0, count);

            float p50 = count > 0 ? sortedScratch[Mathf.Clamp((int)(n * 0.50f), 0, n - 1)] : 0f;
            float p95 = count > 0 ? sortedScratch[Mathf.Clamp((int)(n * 0.95f), 0, n - 1)] : 0f;
            float p99 = count > 0 ? sortedScratch[Mathf.Clamp((int)(n * 0.99f), 0, n - 1)] : 0f;
            float managedMb = Profiler.GetMonoUsedSizeLong() / (1024f * 1024f);
            float totalAllocatedMb = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);

            string json = $"{{\"samples\":{count},\"p50Ms\":{p50:F2},\"p95Ms\":{p95:F2},\"p99Ms\":{p99:F2},\"managedMb\":{managedMb:F2},\"totalAllocatedMb\":{totalAllocatedMb:F2},\"device\":\"{SystemInfo.deviceModel}\"}}";
            if (!string.IsNullOrEmpty(outPath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(outPath));
                File.WriteAllText(outPath, json);
            }
            return json;
        }
    }
}
