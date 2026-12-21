namespace Poinpy.Core
{
    public static class TimeScaleRules
    {
        public static float Resolve(bool paused, bool hitStopActive, float hitStopScale, float slowMo) =>
            Resolve(paused, hitStopActive, hitStopScale, false, 1f, slowMo);

        public static float Resolve(bool paused, bool hitStopActive, float hitStopScale, bool promptActive, float promptScale, float slowMo) =>
            Resolve(paused, false, hitStopActive, hitStopScale, promptActive, promptScale, slowMo);

        public static float Resolve(bool paused, bool held, bool hitStopActive, float hitStopScale, bool promptActive, float promptScale, float slowMo)
        {
            if (paused || held) return 0f;
            if (hitStopActive) return hitStopScale < 0f ? 0f : hitStopScale;
            if (promptActive) return promptScale < 0f ? 0f : promptScale;
            return slowMo;
        }
    }

    public struct HitStopTimer
    {
        private double until;

        public void Begin(double now, float seconds)
        {
            if (seconds <= 0f) return;
            until = System.Math.Max(until, now + seconds);
        }

        public bool IsActive(double now) => now < until;

        public void Clear() => until = 0d;
    }
}
