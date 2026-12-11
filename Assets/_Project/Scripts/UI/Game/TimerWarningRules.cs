using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>Logic thuần của cảnh báo đồng hồ Speed Rush: mức khẩn cấp, nhịp "đập" chữ số, nhấp nháy khung.</summary>
    public static class TimerWarningRules
    {
        /// <summary>Khẩn cấp: còn &gt; 0 và ≤ ngưỡng (đập mạnh/nhanh hơn).</summary>
        public static bool IsUrgent(float remainingSeconds, float urgentSeconds) =>
            remainingSeconds > 0f && remainingSeconds <= urgentSeconds;

        /// <summary>
        /// Hệ số scale của chữ số sau <paramref name="elapsed"/> giây kể từ nhịp đập: nhảy ngay lên <paramref name="peak"/> rồi
        /// thu về 1 (giảm nhanh ở đầu, êm ở cuối). Hết <paramref name="duration"/> = 1.
        /// </summary>
        public static float PulseScale(float elapsed, float duration, float peak)
        {
            if (duration <= 0f || elapsed >= duration) return 1f;
            var u = Mathf.Clamp01(elapsed / duration);
            var k = 1f - u;
            return 1f + (peak - 1f) * k * k;
        }

        /// <summary>Khung đang ở pha "sáng" của nhấp nháy <paramref name="hz"/> lần/giây tại thời điểm <paramref name="time"/>.</summary>
        public static bool BlinkOn(float time, float hz)
        {
            if (hz <= 0f) return true;
            return Mathf.FloorToInt(time * hz * 2f) % 2 == 0;
        }
    }
}
