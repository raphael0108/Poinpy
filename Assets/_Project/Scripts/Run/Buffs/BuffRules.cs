using Poinpy.Core;

namespace Poinpy.Run
{
    public readonly struct BuffRules
    {
        public readonly float LaunchHeightPerStack;
        public readonly float MagnetRadius;
        public readonly int ExtraLifePerStack;
        public readonly int ExtraLaunchPerStack;
        public readonly int ExtraLaunchCap;
        public readonly float CoinBonusPerStack;
        public readonly float RopeRangePerStack;

        public BuffRules(float launchHeightPerStack, float magnetRadius, int extraLifePerStack, int extraLaunchPerStack,
            int extraLaunchCap, float coinBonusPerStack, float ropeRangePerStack)
        {
            LaunchHeightPerStack = launchHeightPerStack;
            MagnetRadius = magnetRadius;
            ExtraLifePerStack = extraLifePerStack;
            ExtraLaunchPerStack = extraLaunchPerStack;
            ExtraLaunchCap = extraLaunchCap;
            CoinBonusPerStack = coinBonusPerStack;
            RopeRangePerStack = ropeRangePerStack;
        }

        public static BuffRules FromBalance(GameBalance b) => new BuffRules(
            b.roguelikeLaunchHeightBonus, b.roguelikeFruitMagnetRadius, b.roguelikeExtraLifeCount,
            b.roguelikeExtraLaunches, b.roguelikeExtraLaunchesCap, b.roguelikeCoinBonus, b.roguelikeRopeRangeBonus);
    }
}
