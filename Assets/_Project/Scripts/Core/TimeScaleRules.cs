namespace Poinpy.Core
{
    /// <summary>Luật chọn <c>Time.timeScale</c> (thuần): Tạm dừng &gt; hit-stop &gt; khung dừng hướng dẫn &gt; slow-mo ngắm.</summary>
    public static class TimeScaleRules
    {
        public static float Resolve(bool paused, bool hitStopActive, float hitStopScale, float slowMo) =>
            Resolve(paused, hitStopActive, hitStopScale, false, 1f, slowMo);

        public static float Resolve(bool paused, bool hitStopActive, float hitStopScale, bool promptActive, float promptScale, float slowMo)
        {
            if (paused) return 0f;
            if (hitStopActive) return hitStopScale < 0f ? 0f : hitStopScale;
            if (promptActive) return promptScale < 0f ? 0f : promptScale;
            return slowMo;
        }
    }

    /// <summary>Đồng hồ hit-stop (thuần, nhận "bây giờ" từ ngoài – dùng thời gian thật). Gọi lại khi đang chạy = kéo dài, không rút ngắn.</summary>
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
