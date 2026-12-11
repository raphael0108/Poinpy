namespace Poinpy.Gameplay
{
    /// <summary>Luật camera chỉ đi lên + rơi vực theo camera. Thuần C# để test.</summary>
    public static class FallRules
    {
        /// <summary>Camera chỉ đi lên: giữ độ cao cao nhất đã đạt, không theo player xuống.</summary>
        public static float RiseOnly(float currentY, float targetY) => targetY > currentY ? targetY : currentY;

        /// <summary>Rơi vực: player thấp hơn đáy khung camera quá <paramref name="margin"/>.</summary>
        public static bool IsFallen(float playerY, float cameraBottomY, float margin) => playerY < cameraBottomY - margin;
    }
}
