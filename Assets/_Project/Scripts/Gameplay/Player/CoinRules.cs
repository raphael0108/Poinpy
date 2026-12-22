using System;
using Poinpy.Core;

namespace Poinpy.Gameplay
{
    public static class CoinRules
    {
        public static int StompCoins(GameBalance balance) => balance == null ? 0 : Math.Max(0, balance.coinPerStomp);

        public static float ExpectedCoins(int coins, int enemies, GameBalance balance) =>
            (coins + enemies * StompCoins(balance)) * balance.coinExpectedPickupRatio;
    }
}
