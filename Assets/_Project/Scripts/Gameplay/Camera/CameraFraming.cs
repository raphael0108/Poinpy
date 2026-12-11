using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Cỡ camera dọc vừa khít bề rộng màn chơi (gồm cả 2 tường):
    /// <c>orthographicSize = ((levelWidth + widthMargin) / 2) / aspect</c>, aspect = width / height màn hình.
    /// Đúng với mọi tỉ lệ màn hình dọc (aspect &lt; 1): bề rộng nhìn thấy luôn = levelWidth + widthMargin.
    /// </summary>
    public static class CameraFraming
    {
        public static float OrthoSize(float levelWidth, float widthMargin, float aspect)
        {
            if (aspect <= 0.0001f) return 0.5f * (levelWidth + widthMargin);
            return 0.5f * (levelWidth + widthMargin) / aspect;
        }
    }
}
