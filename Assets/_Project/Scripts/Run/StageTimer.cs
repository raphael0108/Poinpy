using System;

namespace Poinpy.Run
{
    /// <summary>
    /// Đồng hồ đếm ngược Speed Rush. Chủ sở hữu chỉ gọi <see cref="Tick"/> khi đang chơi
    /// (không Pause/Hồi sinh/Fade); hết giờ + xem quảng cáo → <see cref="Extend"/> (+15s).
    /// </summary>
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

        /// <returns>true ở lần Tick làm đồng hồ vừa hết giờ.</returns>
        public bool Tick(float deltaSeconds)
        {
            if (IsExpired || deltaSeconds <= 0f) return false;
            Elapsed += deltaSeconds;
            return IsExpired;
        }

        /// <summary>Quảng cáo hồi sinh sau khi hết giờ: đồng hồ còn đúng <paramref name="seconds"/> giây.</summary>
        public void Extend(float seconds)
        {
            Elapsed = Math.Min(Elapsed, Limit);
            Limit += seconds;
        }

        public bool IsWarning(float warningSeconds) => !IsExpired && Remaining <= warningSeconds;

        /// <summary>"m:ss", làm tròn lên (còn 0.2s vẫn hiện 0:01).</summary>
        public static string Format(float seconds)
        {
            var total = (int)Math.Ceiling(Math.Max(0f, seconds) - 1e-4f);
            return $"{total / 60}:{total % 60:00}";
        }
    }
}
