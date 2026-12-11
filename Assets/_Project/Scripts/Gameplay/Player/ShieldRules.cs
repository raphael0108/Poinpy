using Poinpy.Core;

namespace Poinpy.Gameplay
{
    /// <summary>Khiên Legendary chặn được loại chết nào. Thuần C# để test.</summary>
    public static class ShieldRules
    {
        /// <summary>Chỉ chết do trúng đòn (quái, bẫy, skill boss) mới chặn được; rơi vực theo <paramref name="shieldBlocksFall"/>; hết giờ không bao giờ.</summary>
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
