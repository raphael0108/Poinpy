namespace Poinpy.Gameplay
{
    /// <summary>
    /// Chi phí một cú phóng: mặc định mọi cú phóng – kể cả từ mặt đất – trừ 1 lượt,
    /// tổng = maxLaunches. <c>groundLaunchConsumesCharge = false</c> giữ kiểu cũ (đất miễn phí).
    /// </summary>
    public static class LaunchRules
    {
        public static bool CanLaunch(bool grounded, bool groundLaunchConsumesCharge, LaunchCharges charges) =>
            (grounded && !groundLaunchConsumesCharge) || charges.HasCharge;

        /// <returns>true nếu được phóng (đã trừ lượt khi cần).</returns>
        public static bool TryPay(bool grounded, bool groundLaunchConsumesCharge, LaunchCharges charges)
        {
            if (grounded && !groundLaunchConsumesCharge) return true;
            return charges.TryConsume();
        }
    }
}
