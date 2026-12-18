namespace Poinpy.Gameplay
{
    public static class FallRules
    {
        public static float RiseOnly(float currentY, float targetY) => targetY > currentY ? targetY : currentY;

        /// <summary>Chân player (đáy collider) thấp hơn mép dưới khung camera là rơi vực. margin tính từ chân, dương = cho lọt thêm.</summary>
        public static bool IsFeetBelowFrame(float feetY, float cameraBottomY, float margin) => feetY < cameraBottomY - margin;

        public static bool IsFallen(float playerY, float cameraBottomY, float margin) => playerY < cameraBottomY - margin;
    }
}
