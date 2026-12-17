namespace Poinpy.Gameplay
{
    public static class LaunchRules
    {
        public static bool CanLaunch(bool grounded, bool groundLaunchConsumesCharge, LaunchCharges charges) =>
            (grounded && !groundLaunchConsumesCharge) || charges.HasCharge;

        public static bool TryPay(bool grounded, bool groundLaunchConsumesCharge, LaunchCharges charges)
        {
            if (grounded && !groundLaunchConsumesCharge) return true;
            return charges.TryConsume();
        }
    }
}
