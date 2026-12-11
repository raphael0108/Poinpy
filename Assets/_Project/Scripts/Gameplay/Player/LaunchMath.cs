using System;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Tính vận tốc phóng từ độ kéo: độ cao đỉnh h nội suy tuyến tính
    /// minLaunchHeight → maxLaunchHeight theo độ kéo, rồi v = sqrt(2·g·h). Thuần C# để test.
    /// </summary>
    public static class LaunchMath
    {
        /// <summary>v = sqrt(2·g·h); g = gia tốc trọng trường thực tế (đã nhân gravityScale), luôn dương.</summary>
        public static float SpeedForHeight(float height, float gravity)
        {
            if (height <= 0f || gravity <= 0f) return 0f;
            return (float)Math.Sqrt(2.0 * gravity * height);
        }

        /// <summary>Độ cao đỉnh (khi phóng thẳng đứng) ứng với độ kéo; kẹp trong [minDrag, maxDrag].</summary>
        public static float HeightForDrag(float drag, float minDrag, float maxDrag, float minHeight, float maxHeight)
        {
            if (maxDrag <= minDrag) return maxHeight;
            var t = Math.Min(1f, Math.Max(0f, (drag - minDrag) / (maxDrag - minDrag)));
            return minHeight + (maxHeight - minHeight) * t;
        }

        public static float SpeedForDrag(float drag, float minDrag, float maxDrag,
            float minHeight, float maxHeight, float gravity, float forceMultiplier = 1f)
        {
            var h = HeightForDrag(drag, minDrag, maxDrag, minHeight, maxHeight);
            return SpeedForHeight(h, gravity) * forceMultiplier;
        }
    }
}
