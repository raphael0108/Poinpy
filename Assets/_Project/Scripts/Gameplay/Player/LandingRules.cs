namespace Poinpy.Gameplay
{
    /// <summary>
    /// "Đáp xuống mặt trên của Ground". Phải đủ cả ba:
    /// 1) đang rơi: vận tốc dọc ≤ <c>maxVerticalSpeed</c> (dương nhỏ để bù sai số solver khi đứng yên);
    /// 2) pháp tuyến tiếp xúc hướng lên: normal.y ≥ <c>normalThreshold</c> (loại cạnh/đáy platform);
    /// 3) đáy collider player nằm trên mặt tiếp xúc (≥ surfaceY − tolerance), loại trường hợp đang ở giữa
    ///    thân platform một chiều lúc bay xuyên rồi đổi chiều.
    /// </summary>
    public static class LandingRules
    {
        public static bool IsLanding(float velocityY, float contactNormalY, float colliderBottomY, float surfaceY,
            float normalThreshold, float maxVerticalSpeed, float surfaceTolerance) =>
            velocityY <= maxVerticalSpeed
            && contactNormalY >= normalThreshold
            && colliderBottomY >= surfaceY - surfaceTolerance;
    }
}
