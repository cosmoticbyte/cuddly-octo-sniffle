using System;
using UnityEngine;

namespace SheruBhai.World
{
    public enum WeatherKind { Clear, Haze, Overcast }
    public sealed class WeatherModel
    {
        private readonly System.Random random;
        private float remaining = 180f;
        public WeatherKind Target { get; private set; }
        public float Cloudiness { get; private set; }
        public WeatherModel(int seed) => random = new System.Random(seed);
        public void SetWeather(WeatherKind kind) => Target = kind;
        public void Tick(float dt)
        {
            if (float.IsNaN(dt) || float.IsInfinity(dt) || dt <= 0f) return;
            remaining -= dt;
            if (remaining <= 0f) { Target = (WeatherKind)random.Next(0, 3); remaining = 180f + random.Next(180); }
            float target = Target == WeatherKind.Overcast ? 0.85f : Target == WeatherKind.Haze ? 0.4f : 0.05f;
            Cloudiness = Mathf.MoveTowards(Cloudiness, target, dt / 35f);
        }
        public static float Daylight(float hour)
        {
            float altitude = Mathf.Sin((hour - 6f) * Mathf.PI / 12f);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.10f, 0.30f, altitude));
        }
    }
}
