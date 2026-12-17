using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Delta thời gian thật đã chặn trần: chuyển tab (WebGL) làm một frame dài hàng chục giây;
    /// giới hạn bằng <see cref="Time.maximumDeltaTime"/> để đồng hồ không mất giờ oan.
    /// </summary>
    public static class FrameTime
    {
        public static float Clamp(float unscaledDelta, float maxDelta) => Mathf.Clamp(unscaledDelta, 0f, maxDelta);

        public static float UnscaledDelta => Clamp(Time.unscaledDeltaTime, Time.maximumDeltaTime);
    }
}
