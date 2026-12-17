namespace Poinpy.Gameplay
{
    public static class LandingRules
    {
        public static bool IsLanding(float velocityY, float contactNormalY, float colliderBottomY, float surfaceY,
            float normalThreshold, float maxVerticalSpeed, float surfaceTolerance) =>
            velocityY <= maxVerticalSpeed
            && contactNormalY >= normalThreshold
            && colliderBottomY >= surfaceY - surfaceTolerance;
    }
}
