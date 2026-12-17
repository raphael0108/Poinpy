using UnityEngine;

namespace Poinpy.UI
{
    public static class TimerWarningRules
    {
        public static bool IsUrgent(float remainingSeconds, float urgentSeconds) =>
            remainingSeconds > 0f && remainingSeconds <= urgentSeconds;

        public static float PulseScale(float elapsed, float duration, float peak)
        {
            if (duration <= 0f || elapsed >= duration) return 1f;
            var u = Mathf.Clamp01(elapsed / duration);
            var k = 1f - u;
            return 1f + (peak - 1f) * k * k;
        }

        public static bool BlinkOn(float time, float hz)
        {
            if (hz <= 0f) return true;
            return Mathf.FloorToInt(time * hz * 2f) % 2 == 0;
        }
    }
}
