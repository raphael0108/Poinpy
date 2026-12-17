using Poinpy.Core;

namespace Poinpy.Gameplay
{
    public static class ShieldRules
    {
        public static bool CanBlock(DeathCause cause, bool shieldBlocksFall)
        {
            switch (cause)
            {
                case DeathCause.Enemy:
                case DeathCause.Hazard:
                case DeathCause.BossProjectile:
                    return true;
                case DeathCause.Fall:
                    return shieldBlocksFall;
                default:
                    return false;
            }
        }
    }
}
