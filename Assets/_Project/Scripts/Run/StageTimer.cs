using System;

namespace Poinpy.Run
{
    public class StageTimer
    {
        public float Limit { get; private set; }
        public float Elapsed { get; private set; }
        public float Remaining => Math.Max(0f, Limit - Elapsed);
        public bool IsExpired => Remaining <= 0f;

        public StageTimer(float limitSeconds)
        {
            Limit = limitSeconds;
        }

        public bool Tick(float deltaSeconds)
        {
            if (IsExpired || deltaSeconds <= 0f) return false;
            Elapsed += deltaSeconds;
            return IsExpired;
        }

        public void Extend(float seconds)
        {
            Elapsed = Math.Min(Elapsed, Limit);
            Limit += seconds;
        }

        public bool IsWarning(float warningSeconds) => !IsExpired && Remaining <= warningSeconds;

        public static string Format(float seconds)
        {
            var total = (int)Math.Ceiling(Math.Max(0f, seconds) - 1e-4f);
            return $"{total / 60}:{total % 60:00}";
        }
    }
}
