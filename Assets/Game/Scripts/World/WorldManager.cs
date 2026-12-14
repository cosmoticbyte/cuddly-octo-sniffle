using System;

namespace SheruBhai.World
{
    public sealed class WorldManager
    {
        public float Hour { get; private set; }
        private readonly float daySeconds;
        public WorldManager(float hour, float dayLengthMinutes)
        {
            if (float.IsNaN(dayLengthMinutes) || float.IsInfinity(dayLengthMinutes) || dayLengthMinutes < 1f)
                throw new ArgumentOutOfRangeException(nameof(dayLengthMinutes));
            daySeconds = dayLengthMinutes * 60f;
            Restore(hour);
        }
        public void Tick(float seconds)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0f) return;
            Hour = (float)(((double)Hour + seconds * 24.0 / daySeconds) % 24.0);
        }
        public void Restore(float hour)
        {
            if (float.IsNaN(hour) || float.IsInfinity(hour) || hour < 0f || hour >= 24f)
                throw new ArgumentOutOfRangeException(nameof(hour));
            Hour = hour;
        }
    }
}
