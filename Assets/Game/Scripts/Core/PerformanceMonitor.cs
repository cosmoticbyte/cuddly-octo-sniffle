using UnityEngine;

namespace SheruBhai.Core
{
    /// <summary>
    /// Zero-allocation rolling frame-time and FPS monitor for Android performance measurement.
    /// </summary>
    public sealed class PerformanceMonitor
    {
        private const int WindowSize = 60;
        private readonly float[] samples = new float[WindowSize];
        private int cursor;
        private int count;
        private float sumSeconds;

        public int SampleCount => count;
        public float AverageFrameTimeMs => count > 0 ? (sumSeconds / count) * 1000f : 0f;
        public float AverageFps => count > 0 && sumSeconds > 0.0001f ? count / sumSeconds : 0f;
        public float WorstFrameTimeMs { get; private set; }
        public float MinFps => WorstFrameTimeMs > 0.001f ? 1000f / WorstFrameTimeMs : 0f;

        public void RecordFrame(float unscaledDeltaTime)
        {
            if (float.IsNaN(unscaledDeltaTime) || float.IsInfinity(unscaledDeltaTime) || unscaledDeltaTime <= 0f)
                return;

            float clamped = Mathf.Min(unscaledDeltaTime, 0.5f);
            if (count == WindowSize)
                sumSeconds -= samples[cursor];
            else
                count++;

            samples[cursor] = clamped;
            sumSeconds += clamped;
            cursor = (cursor + 1) % WindowSize;

            float worst = 0f;
            for (int i = 0; i < count; i++)
                if (samples[i] > worst) worst = samples[i];
            WorstFrameTimeMs = worst * 1000f;
        }

        public void Reset()
        {
            cursor = 0;
            count = 0;
            sumSeconds = 0f;
            WorstFrameTimeMs = 0f;
        }

        public string Summary() => count == 0
            ? "FPS: measuring..."
            : "FPS: " + Mathf.RoundToInt(AverageFps) + " avg (min " + Mathf.RoundToInt(MinFps) + ", " + AverageFrameTimeMs.ToString("0.0") + " ms)";
    }
}
