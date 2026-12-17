namespace Poinpy.Gameplay
{
    public static class FallRules
    {
        public static float RiseOnly(float currentY, float targetY) => targetY > currentY ? targetY : currentY;

        public static bool IsFallen(float playerY, float cameraBottomY, float margin) => playerY < cameraBottomY - margin;
    }
}
